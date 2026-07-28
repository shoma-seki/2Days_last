using HammerGame.Core.Damage;
using HammerGame.Core.Events;
using HammerGame.Core.Flow;
using NUnit.Framework;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace HammerGame.Player.Tests
{
    public sealed class HammerMotionModelTests
    {
        [Test]
        public void Orbit_IncreasesSpeedAfterDefeatRequirementAndCapsAtMaximum()
        {
            var model = new HammerMotionModel(100f, 50f, 220f, 175f);

            model.TickOrbit(10f);
            Assert.That(model.SpinSpeed, Is.EqualTo(100f));
            Assert.That(model.DamageMultiplier, Is.EqualTo(1f));

            model.SetSpeedIncreaseLevel(1);
            Assert.That(model.SpinSpeed, Is.EqualTo(150f));
            Assert.That(model.DamageMultiplier, Is.EqualTo(1f));

            model.SetSpeedIncreaseLevel(2);
            Assert.That(model.SpinSpeed, Is.EqualTo(200f));
            Assert.That(model.DamageMultiplier, Is.EqualTo(2f));

            model.SetSpeedIncreaseLevel(3);
            Assert.That(model.SpinSpeed, Is.EqualTo(220f));

            model.SetSpeedIncreaseLevel(99);
            Assert.That(model.SpinSpeed, Is.EqualTo(220f));
        }

        [Test]
        public void HammerSprite_SwitchesAtConfiguredSpinSpeed()
        {
            var player = new GameObject("HammerSpriteSwitchTest");
            var texture = new Texture2D(2, 1);
            var normalSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), Vector2.one * 0.5f);
            var fastSprite = Sprite.Create(texture, new Rect(1f, 0f, 1f, 1f), Vector2.one * 0.5f);
            try
            {
                var renderer = player.AddComponent<SpriteRenderer>();
                var controller = player.AddComponent<HammerOrbitThrowController>();
                SetField(controller, "hammerRenderer", renderer);
                SetField(controller, "normalHammerSprite", normalSprite);
                SetField(controller, "fastHammerSprite", fastSprite);
                SetField(controller, "spriteSwitchSpinSpeed", 100f);

                InvokePrivate(controller, "UpdateHammerSprite");
                Assert.That(renderer.sprite, Is.SameAs(normalSprite));

                GetModel(controller).SetSpeedIncreaseUnlocked(true);
                InvokePrivate(controller, "UpdateHammerSprite");
                Assert.That(renderer.sprite, Is.SameAs(fastSprite));
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(normalSprite);
                Object.DestroyImmediate(fastSprite);
                Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void ObstacleContact_ReversesOrbitDirection()
        {
            var model = new HammerMotionModel(90f, 0f, 90f, 999f);
            model.TickOrbit(1f);
            var forwardAngle = model.OrbitAngleDegrees;
            Assert.That(model.OrbitFacingAngleDegrees, Is.EqualTo(180f));

            model.ReverseOrbit();
            Assert.That(model.OrbitFacingAngleDegrees, Is.EqualTo(0f));
            model.TickOrbit(0.5f);

            Assert.That(model.OrbitDirection, Is.EqualTo(-1));
            Assert.That(model.OrbitAngleDegrees, Is.LessThan(forwardAngle));
        }

        [Test]
        public void Throw_DistanceIsSpinScaledAndClampedThenLands()
        {
            var profile = CreateProfile(5f, 10f, 0.1f);
            var model = new HammerMotionModel(100f, 0f, 100f, 50f);

            Assert.That(model.StartThrow(Vector2.up, profile), Is.True);
            Assert.That(model.TargetDistance, Is.EqualTo(5f));
            Assert.That(model.ThrowDirection, Is.EqualTo(Vector2.up));
            Assert.That(model.ThrowSpinSpeed, Is.EqualTo(100f));
            Assert.That(model.SpinSpeed, Is.EqualTo(100f));

            var moved = model.TickFlight(1f, profile);
            Assert.That(moved, Is.EqualTo(5f));
            Assert.That(model.State, Is.EqualTo(HammerMotionState.Landed));
        }

        [Test]
        public void Throw_ResetsSpinSpeedButKeepsChargedThrowPower()
        {
            var profile = CreateProfile(20f, 10f, 0.1f);
            var model = new HammerMotionModel(100f, 100f, 300f, 150f);
            model.SetSpeedIncreaseUnlocked(true);

            Assert.That(model.StartThrow(Vector2.right, profile), Is.True);
            Assert.That(model.SpinSpeed, Is.EqualTo(100f));
            Assert.That(model.ThrowSpinSpeed, Is.EqualTo(200f));
            Assert.That(model.TargetDistance, Is.EqualTo(20f));
            Assert.That(model.DamageMultiplier, Is.EqualTo(2f));
        }

        [Test]
        public void Defeats_ExtendNextThrowAndBonusResetsWhenThrown()
        {
            var profile = CreateProfile(20f, 10f, 0.1f);
            var model = new HammerMotionModel(100f, 0f, 100f, 999f);
            model.AddDefeatDistanceBonus(2f);
            model.AddDefeatDistanceBonus(2f);

            Assert.That(model.AccumulatedThrowDistanceBonus, Is.EqualTo(4f));
            Assert.That(model.StartThrow(Vector2.right, profile), Is.True);
            Assert.That(model.TargetDistance, Is.EqualTo(19f));
            Assert.That(model.AccumulatedThrowDistanceBonus, Is.Zero);

            model.ResetToOrbit();
            Assert.That(model.StartThrow(Vector2.right, profile), Is.True);
            Assert.That(model.TargetDistance, Is.EqualTo(15f));
        }

        [Test]
        public void LifeBridge_DeathResetsHammerSpinSpeed()
        {
            var player = new GameObject("PlayerDeathSpinResetTest");
            try
            {
                var controller = player.AddComponent<HammerOrbitThrowController>();
                var model = GetModel(controller);
                model.TickOrbit(1f);
                model.AddDefeatDistanceBonus(3f);
                Assert.That(controller.SpinSpeed, Is.GreaterThan(90f));
                Assert.That(controller.AccumulatedThrowDistanceBonus, Is.EqualTo(3f));

                var bridge = player.AddComponent<PlayerLifeRespawnBridge>();
                Assert.That(bridge.Kill(new DamageInfo(1f)), Is.True);
                Assert.That(controller.SpinSpeed, Is.EqualTo(90f));
                Assert.That(controller.AccumulatedThrowDistanceBonus, Is.Zero);
            }
            finally
            {
                Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void InterruptedThrow_RestoresHammerToOrbitWhenControllerIsDisabled()
        {
            var player = new GameObject("InterruptedThrowRecoveryTest");
            try
            {
                var controller = player.AddComponent<HammerOrbitThrowController>();
                var model = GetModel(controller);
                Assert.That(model.StartThrow(Vector2.right, CreateProfile(5f, 10f, 0.1f)), Is.True);
                Assert.That(model.Land(), Is.True);

                InvokePrivate(controller, "OnDisable");

                Assert.That(controller.State, Is.EqualTo(HammerMotionState.Orbiting));
            }
            finally
            {
                Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void HammerVisuals_AreVisibleOnlyWhilePlayerCanMove()
        {
            var player = new GameObject("HammerVisibilityPlayerTest");
            var hammer = new GameObject("HammerVisibilityHammerTest");
            try
            {
                player.AddComponent<Rigidbody2D>();
                player.AddComponent<CircleCollider2D>();
                var movement = player.AddComponent<PlayerMovement2D>();
                var controller = player.AddComponent<HammerOrbitThrowController>();
                var hammerRenderer = hammer.AddComponent<SpriteRenderer>();
                var tetherRenderer = player.AddComponent<LineRenderer>();
                SetField(controller, "hammerRenderer", hammerRenderer);
                SetField(controller, "tetherRenderer", tetherRenderer);

                InvokePrivate(controller, "UpdateVisualVisibility");
                Assert.That(hammerRenderer.enabled, Is.True);
                Assert.That(tetherRenderer.enabled, Is.True);

                movement.enabled = false;
                InvokePrivate(controller, "UpdateVisualVisibility");
                Assert.That(hammerRenderer.enabled, Is.False);
                Assert.That(tetherRenderer.enabled, Is.False);

                movement.enabled = true;
                controller.enabled = false;
                Assert.That(hammerRenderer.enabled, Is.False);
                Assert.That(tetherRenderer.enabled, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(hammer);
                Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void LifeBridge_DeathRequestsCurrentStageRespawn()
        {
            var stage = ScriptableObject.CreateInstance<StageRuntimeState>();
            stage.SetCurrentStage("stage-test");
            var respawnEvents = ScriptableObject.CreateInstance<RespawnEventChannel>();
            var deathEvents = ScriptableObject.CreateInstance<PlayerDeathEventChannel>();
            var player = new GameObject("player-life-test");
            var bridge = player.AddComponent<PlayerLifeRespawnBridge>();
            SetReference(bridge, "stageState", stage);
            SetReference(bridge, "respawnEvents", respawnEvents);
            SetReference(bridge, "deathEvents", deathEvents);
            var respawns = 0;
            var deaths = 0;
            respawnEvents.Raised += request =>
            {
                respawns++;
                Assert.That(request.StageId, Is.EqualTo("stage-test"));
            };
            deathEvents.Raised += _ => deaths++;

            Assert.That(bridge.Kill(new DamageInfo(1f)), Is.True);
            Assert.That(bridge.Kill(new DamageInfo(1f)), Is.False);
            Assert.That(respawns, Is.EqualTo(1));
            Assert.That(deaths, Is.EqualTo(1));

            Object.DestroyImmediate(player);
            Object.DestroyImmediate(stage);
            Object.DestroyImmediate(respawnEvents);
            Object.DestroyImmediate(deathEvents);
        }

        [Test]
        public void LifeBridge_CanDieAgainAfterRevive()
        {
            var player = new GameObject("PlayerLifeReviveTest");
            try
            {
                var bridge = player.AddComponent<PlayerLifeRespawnBridge>();

                Assert.That(bridge.Kill(new DamageInfo(1f)), Is.True);
                Assert.That(bridge.Revive(), Is.True);
                Assert.That(bridge.Kill(new DamageInfo(1f)), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void LifeBridge_ReviveResetsPlayerRotationAndAngularVelocity()
        {
            var player = new GameObject("PlayerRespawnRotationResetTest");
            try
            {
                var body = player.AddComponent<Rigidbody2D>();
                var bridge = player.AddComponent<PlayerLifeRespawnBridge>();
                body.rotation = 123f;
                body.angularVelocity = 45f;

                Assert.That(bridge.Kill(new DamageInfo(1f)), Is.True);
                Assert.That(bridge.Revive(), Is.True);
                Assert.That(body.rotation, Is.Zero.Within(0.001f));
                Assert.That(body.angularVelocity, Is.Zero.Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void OrbitingHammerContact_DamagesEnemyAndRaisesHitFeedback()
        {
            var player = new GameObject("OrbitingHammerContactTest");
            var enemy = new GameObject("EnemyDamageReceiverTest");
            var feedbackCount = 0;
            var feedbackDirection = Vector2.zero;
            System.Action<HammerHitFeedback> onFeedback = feedback =>
            {
                feedbackCount++;
                feedbackDirection = feedback.Direction;
            };
            DamageFeedback.HammerHit += onFeedback;

            try
            {
                var controller = player.AddComponent<HammerOrbitThrowController>();
                var receiver = enemy.AddComponent<TestDamageReceiver>();
                var hitbox = enemy.AddComponent<CircleCollider2D>();

                controller.HandleContact(HammerContactPart.Hammer, hitbox, Vector2.zero);

                Assert.That(receiver.HitCount, Is.EqualTo(1));
                Assert.That(feedbackCount, Is.EqualTo(1));
                Assert.That(feedbackDirection, Is.EqualTo(Vector2.right));
                Assert.That(controller.State, Is.EqualTo(HammerMotionState.Orbiting));
            }
            finally
            {
                DamageFeedback.HammerHit -= onFeedback;
                Object.DestroyImmediate(enemy);
                Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void HammerContactRelay_ForwardsTriggerContactToDamageReceiver()
        {
            var player = new GameObject("HammerContactRelayPlayerTest");
            var hammer = new GameObject("HammerContactRelayHammerTest");
            var enemy = new GameObject("HammerContactRelayEnemyTest");
            try
            {
                hammer.transform.SetParent(player.transform);
                var controller = player.AddComponent<HammerOrbitThrowController>();
                var relay = hammer.AddComponent<HammerContactRelay>();
                relay.Configure(controller, HammerContactPart.Hammer);
                var receiver = enemy.AddComponent<TestDamageReceiver>();
                var hitbox = enemy.AddComponent<CircleCollider2D>();

                typeof(HammerContactRelay)
                    .GetMethod("OnTriggerEnter2D", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(relay, new object[] { hitbox });

                Assert.That(receiver.HitCount, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(enemy);
                Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void DefeatingEnemyWithHammer_AccumulatesThrowDistanceBonus()
        {
            var player = new GameObject("DefeatDistanceBonusTest");
            var enemy = new GameObject("DefeatedEnemyTest");
            try
            {
                var controller = player.AddComponent<HammerOrbitThrowController>();
                SetField(controller, "throwDistanceGainPerDefeat", 2f);
                var receiver = enemy.AddComponent<TestDamageReceiver>();
                receiver.Defeated = true;
                var hitbox = enemy.AddComponent<CircleCollider2D>();

                controller.HandleContact(HammerContactPart.Hammer, hitbox, Vector2.zero);

                Assert.That(controller.AccumulatedThrowDistanceBonus, Is.EqualTo(2f));
            }
            finally
            {
                Object.DestroyImmediate(enemy);
                Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void FuseTimer_ExpiresOnlyWhileArmedAndResetsForNewHammer()
        {
            var fuse = new HammerFuseTimer(5f);

            Assert.That(fuse.Tick(2f), Is.False);
            Assert.That(fuse.RemainingSeconds, Is.EqualTo(3f));
            fuse.Disarm();
            Assert.That(fuse.Tick(10f), Is.False);
            Assert.That(fuse.RemainingSeconds, Is.EqualTo(3f));

            fuse.Reset(4f);
            Assert.That(fuse.IsArmed, Is.True);
            Assert.That(fuse.Tick(4f), Is.True);
            Assert.That(fuse.IsArmed, Is.False);
            Assert.That(fuse.RemainingSeconds, Is.Zero);
        }

        [Test]
        public void FuseTimer_RecoversWhileArmedWithoutExceedingMaximum()
        {
            var fuse = new HammerFuseTimer(10f);

            fuse.Tick(4f);
            fuse.Recover(2f, 10f);
            Assert.That(fuse.RemainingSeconds, Is.EqualTo(8f));

            fuse.Recover(5f, 10f);
            Assert.That(fuse.RemainingSeconds, Is.EqualTo(10f));

            fuse.Disarm();
            fuse.Recover(2f, 10f);
            Assert.That(fuse.RemainingSeconds, Is.EqualTo(10f));
        }

        [Test]
        public void EnemyDefeat_RecoversOrbitingHammerFuse()
        {
            var player = new GameObject("FuseRecoveryPlayerTest");
            GameRunKillCounter.BeginRun();
            try
            {
                var controller = player.AddComponent<HammerOrbitThrowController>();
                var fuse = (HammerFuseTimer)typeof(HammerOrbitThrowController)
                    .GetField("fuseTimer", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(controller);
                fuse.Tick(4f);

                GameRunKillCounter.RecordEnemyDefeated();

                Assert.That(controller.RemainingFuseSeconds, Is.EqualTo(8f));
            }
            finally
            {
                Object.DestroyImmediate(player);
                GameRunKillCounter.BeginRun();
            }
        }

        [Test]
        public void EnemyDefeats_KeepIncreasingOrbitSpinSpeedUntilMaximum()
        {
            var player = new GameObject("DefeatSpinIncreasePlayerTest");
            GameRunKillCounter.BeginRun();
            try
            {
                var controller = player.AddComponent<HammerOrbitThrowController>();
                SetField(controller, "requiredDefeatsForSpinIncrease", 1);

                var initialSpeed = controller.SpinSpeed;
                GameRunKillCounter.RecordEnemyDefeated();
                var speedAfterOneDefeat = controller.SpinSpeed;
                GameRunKillCounter.RecordEnemyDefeated();

                Assert.That(speedAfterOneDefeat, Is.GreaterThan(initialSpeed));
                Assert.That(controller.SpinSpeed, Is.GreaterThan(speedAfterOneDefeat));

                for (var i = 0; i < 100; i++)
                {
                    GameRunKillCounter.RecordEnemyDefeated();
                }

                Assert.That(controller.SpinSpeed, Is.EqualTo(540f));

                GameRunKillCounter.CommitStageClear();
                Assert.That(controller.SpinSpeed, Is.EqualTo(initialSpeed),
                    "ステージクリア時に初速へ戻る必要があります。");

                GameRunKillCounter.RecordEnemyDefeated();
                Assert.That(controller.SpinSpeed, Is.GreaterThan(initialSpeed));

                GameRunKillCounter.ResetCurrentStage();
                Assert.That(controller.SpinSpeed, Is.EqualTo(initialSpeed),
                    "死亡時のステージ撃破数リセットで初速へ戻る必要があります。");
            }
            finally
            {
                Object.DestroyImmediate(player);
                GameRunKillCounter.BeginRun();
            }
        }

        [Test]
        public void OrbitingHammerWallHit_ShortensFuse()
        {
            var player = new GameObject("FuseWallHitPlayerTest");
            var wall = new GameObject("FuseWallHitObstacleTest");
            try
            {
                var controller = player.AddComponent<HammerOrbitThrowController>();
                SetField(controller, "wallHitFusePenaltySeconds", 2f);
                SetField(controller, "obstacleLayers", (LayerMask)(1 << 6));
                wall.layer = 6;
                var wallCollider = wall.AddComponent<BoxCollider2D>();

                controller.HandleContact(HammerContactPart.Hammer, wallCollider, Vector2.zero);

                Assert.That(controller.RemainingFuseSeconds, Is.EqualTo(8f));
                Assert.That(controller.IsFuseArmed, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(wall);
                Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void TetherWallContact_DoesNotReverseOrConsumeHammerContact()
        {
            var player = new GameObject("SharedWallContactPlayerTest");
            var wall = new GameObject("SharedWallContactObstacleTest");
            try
            {
                var controller = player.AddComponent<HammerOrbitThrowController>();
                SetField(controller, "obstacleLayers", (LayerMask)(1 << 6));
                wall.layer = 6;
                var wallCollider = wall.AddComponent<BoxCollider2D>();

                controller.HandleContact(HammerContactPart.Tether, wallCollider, Vector2.zero);

                Assert.That(GetModel(controller).OrbitDirection, Is.EqualTo(1));
                Assert.That(controller.RemainingFuseSeconds, Is.EqualTo(10f));

                controller.HandleContact(HammerContactPart.Hammer, wallCollider, Vector2.zero);
                controller.HandleContact(HammerContactPart.Hammer, wallCollider, Vector2.zero);
                controller.HandleContact(HammerContactPart.Hammer, wallCollider, Vector2.zero);

                Assert.That(GetModel(controller).OrbitDirection, Is.EqualTo(-1));
                Assert.That(controller.RemainingFuseSeconds, Is.EqualTo(8f));
            }
            finally
            {
                Object.DestroyImmediate(wall);
                Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void MultipleWallCollidersHitTogether_ReverseOrbitOnlyOnce()
        {
            var player = new GameObject("MultipleWallContactPlayerTest");
            var firstWall = new GameObject("FirstWallColliderTest");
            var secondWall = new GameObject("SecondWallColliderTest");
            try
            {
                var controller = player.AddComponent<HammerOrbitThrowController>();
                SetField(controller, "obstacleLayers", (LayerMask)(1 << 6));
                firstWall.layer = 6;
                secondWall.layer = 6;
                var firstCollider = firstWall.AddComponent<BoxCollider2D>();
                var secondCollider = secondWall.AddComponent<BoxCollider2D>();

                controller.HandleContact(HammerContactPart.Hammer, firstCollider, Vector2.zero);
                controller.HandleContact(HammerContactPart.Hammer, secondCollider, Vector2.zero);

                Assert.That(GetModel(controller).OrbitDirection, Is.EqualTo(-1));
                Assert.That(controller.RemainingFuseSeconds, Is.EqualTo(8f));
            }
            finally
            {
                Object.DestroyImmediate(secondWall);
                Object.DestroyImmediate(firstWall);
                Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void ChildColliderUnderWallLayerParent_ReversesOrbitDirection()
        {
            var player = new GameObject("ChildWallColliderPlayerTest");
            var wallParent = new GameObject("WallLayerParentTest");
            var wallChild = new GameObject("DefaultLayerColliderChildTest");
            try
            {
                var controller = player.AddComponent<HammerOrbitThrowController>();
                SetField(controller, "obstacleLayers", (LayerMask)(1 << 6));
                wallParent.layer = 6;
                wallChild.layer = 0;
                wallChild.transform.SetParent(wallParent.transform);
                var wallCollider = wallChild.AddComponent<BoxCollider2D>();

                controller.HandleContact(HammerContactPart.Hammer, wallCollider, Vector2.zero);

                Assert.That(GetModel(controller).OrbitDirection, Is.EqualTo(-1));
            }
            finally
            {
                Object.DestroyImmediate(wallParent);
                Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void ParentColliderWithWallLayerChild_DoesNotReverseOrbitDirection()
        {
            var player = new GameObject("ParentWallColliderPlayerTest");
            var colliderParent = new GameObject("DefaultLayerColliderParentTest");
            var wallChild = new GameObject("WallLayerChildTest");
            try
            {
                var controller = player.AddComponent<HammerOrbitThrowController>();
                SetField(controller, "obstacleLayers", (LayerMask)(1 << 6));
                colliderParent.layer = 0;
                wallChild.layer = 6;
                wallChild.transform.SetParent(colliderParent.transform);
                var wallCollider = colliderParent.AddComponent<BoxCollider2D>();

                controller.HandleContact(HammerContactPart.Hammer, wallCollider, Vector2.zero);

                Assert.That(GetModel(controller).OrbitDirection, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(colliderParent);
                Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void RuntimeStateLostByScriptReload_IsRestoredBeforePhysicsUpdate()
        {
            var player = new GameObject("ScriptReloadStateRestoreTest");
            try
            {
                var controller = player.AddComponent<HammerOrbitThrowController>();
                SetField(controller, "model", null);
                SetField(controller, "fuseTimer", null);

                InvokePrivate(controller, "FixedUpdate");

                Assert.That(GetModel(controller), Is.Not.Null);
                Assert.That(controller.State, Is.EqualTo(HammerMotionState.Orbiting));
            }
            finally
            {
                Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void LandingExplosion_DefeatsOnlyReceiversInsideRadius()
        {
            var player = new GameObject("ExplosionPlayerTest");
            var nearEnemy = new GameObject("NearExplosionEnemyTest");
            var farEnemy = new GameObject("FarExplosionEnemyTest");
            try
            {
                var controller = player.AddComponent<HammerOrbitThrowController>();
                SetField(controller, "explosionRadius", 3f);
                SetField(controller, "explosionTargetLayers", (LayerMask)~0);

                nearEnemy.transform.position = Vector2.right;
                var nearReceiver = nearEnemy.AddComponent<TestDamageReceiver>();
                nearReceiver.Defeated = true;
                nearEnemy.AddComponent<CircleCollider2D>();

                farEnemy.transform.position = Vector2.right * 10f;
                var farReceiver = farEnemy.AddComponent<TestDamageReceiver>();
                farReceiver.Defeated = true;
                farEnemy.AddComponent<CircleCollider2D>();
                Physics2D.SyncTransforms();

                var defeated = (int)typeof(HammerOrbitThrowController)
                    .GetMethod("DamageExplosion", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(controller, new object[] { Vector2.zero });

                Assert.That(defeated, Is.EqualTo(1));
                Assert.That(nearReceiver.HitCount, Is.EqualTo(1));
                Assert.That(farReceiver.HitCount, Is.Zero);
            }
            finally
            {
                Object.DestroyImmediate(farEnemy);
                Object.DestroyImmediate(nearEnemy);
                Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void Throw_HomesTowardNearestDamageReceiver()
        {
            var player = new GameObject("HomingThrowPlayerTest");
            var hammer = new GameObject("HomingThrowHammerTest");
            var nearEnemy = new GameObject("NearHomingEnemyTest");
            var farEnemy = new GameObject("FarHomingEnemyTest");
            try
            {
                hammer.transform.SetParent(player.transform);
                var hammerBody = hammer.AddComponent<Rigidbody2D>();
                var hammerCollider = hammer.AddComponent<CircleCollider2D>();
                var controller = player.AddComponent<HammerOrbitThrowController>();
                SetField(controller, "hammerBody", hammerBody);
                SetField(controller, "hammerCollider", hammerCollider);
                SetField(controller, "homingSearchRadius", 10f);
                SetField(controller, "homingTargetLayers", (LayerMask)(1 << 7));

                nearEnemy.layer = 7;
                nearEnemy.transform.position = new Vector2(0f, 2f);
                nearEnemy.AddComponent<CircleCollider2D>();
                nearEnemy.AddComponent<TestDamageReceiver>();

                farEnemy.layer = 7;
                farEnemy.transform.position = new Vector2(4f, 0f);
                farEnemy.AddComponent<CircleCollider2D>();
                farEnemy.AddComponent<TestDamageReceiver>();
                Physics2D.SyncTransforms();

                Assert.That(controller.TryThrow(Vector2.right), Is.True);
                Assert.That(Vector2.Angle(GetModel(controller).ThrowDirection, Vector2.up), Is.LessThan(0.01f));
            }
            finally
            {
                Object.DestroyImmediate(farEnemy);
                Object.DestroyImmediate(nearEnemy);
                Object.DestroyImmediate(player);
            }
        }

        private static HammerThrowProfile CreateProfile(float maxDistance, float speed, float spinScale)
        {
            var profile = new HammerThrowProfile();
            SetField(profile, "maxDistance", maxDistance);
            SetField(profile, "baseTravelSpeed", speed);
            SetField(profile, "spinDistanceScale", spinScale);
            return profile;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }

        private static void SetReference(Object target, string property, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(property).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static HammerMotionModel GetModel(HammerOrbitThrowController controller)
        {
            return (HammerMotionModel)typeof(HammerOrbitThrowController)
                .GetField("model", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(controller);
        }

        private static void InvokePrivate(object target, string methodName)
        {
            var method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(target, null);
        }
    }

    internal sealed class TestDamageReceiver : MonoBehaviour, IDamageReceiver
    {
        public int HitCount { get; private set; }
        public bool Defeated { get; set; }
        public bool CanReceiveDamage => true;

        public DamageResult ReceiveDamage(DamageInfo damage)
        {
            HitCount++;
            return DamageResult.Applied(damage.Amount, Defeated);
        }
    }
}
