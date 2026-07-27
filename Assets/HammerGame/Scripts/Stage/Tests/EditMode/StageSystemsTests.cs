using HammerGame.Core.Damage;
using HammerGame.Player;
using HammerGame.Stage.Enemies;
using NUnit.Framework;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace HammerGame.Stage.Tests
{
    public sealed class StageSystemsTests
    {
        [TestCase("enemy-melee", "死亡理由：敵の近接攻撃")]
        [TestCase("enemy-projectile", "死亡理由：敵の弾に命中")]
        [TestCase("unknown", "死亡理由：原因不明")]
        public void DeathReasonText_ResolvesConfiguredDamageKind(string damageKind, string expected)
        {
            var settings = new DeathReasonTextSettings();

            Assert.That(settings.Resolve(damageKind), Is.EqualTo(expected));
        }

        [Test]
        public void BossHealth_PersistsUntilExplicitRestore()
        {
            var gameObject = new GameObject("BossHealthTest");
            try
            {
                var health = gameObject.AddComponent<BossHealthReceiver>();
                health.RestoreFullHealth();
                var before = health.CurrentHealth;

                var result = health.ReceiveDamage(new DamageInfo(12f));
                var damagedHealth = health.CurrentHealth;
                gameObject.SetActive(false);
                gameObject.SetActive(true);

                Assert.That(result.Accepted, Is.True);
                Assert.That(damagedHealth, Is.EqualTo(before - 12f).Within(0.001f));
                Assert.That(health.CurrentHealth, Is.EqualTo(damagedHealth).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void DistanceDamage_IncreasesAcrossConfiguredRange()
        {
            var gameObject = new GameObject("BossDistanceTest");
            try
            {
                var health = gameObject.AddComponent<BossHealthReceiver>();

                var near = health.EvaluateDamageForDistance(0f);
                var middle = health.EvaluateDamageForDistance(15f);
                var far = health.EvaluateDamageForDistance(30f);

                Assert.That(middle, Is.GreaterThan(near));
                Assert.That(far, Is.GreaterThan(middle));
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void BossHealthDisplay_UpdatesSolidColorGaugeWithoutConfiguredSprite()
        {
            var bossObject = new GameObject("BossGaugeHealthTest");
            var displayObject = new GameObject("BossGaugeDisplayTest");
            var fillObject = new GameObject("BossGaugeFillTest");
            try
            {
                displayObject.SetActive(false);
                var health = bossObject.AddComponent<BossHealthReceiver>();
                var fill = fillObject.AddComponent<Image>();
                var display = displayObject.AddComponent<BossHealthDisplay>();
                typeof(BossHealthDisplay)
                    .GetField("healthSource", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.SetValue(display, health);
                typeof(BossHealthDisplay)
                    .GetField("immediateFill", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.SetValue(display, fill);

                displayObject.SetActive(true);
                health.ReceiveDamage(new DamageInfo(25f));

                Assert.That(fill.sprite, Is.Not.Null);
                Assert.That(fill.type, Is.EqualTo(Image.Type.Filled));
                Assert.That(fill.fillAmount, Is.EqualTo(0.75f).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(fillObject);
                Object.DestroyImmediate(displayObject);
                Object.DestroyImmediate(bossObject);
            }
        }

        [Test]
        public void StageSequence_ResolvesCurrentAndNextInOrder()
        {
            var first = ScriptableObject.CreateInstance<StageDefinition>();
            var second = ScriptableObject.CreateInstance<StageDefinition>();
            var sequence = ScriptableObject.CreateInstance<StageSequence>();
            try
            {
                first.Configure("stage-a", null, Vector2.zero, Vector2.zero, 5f);
                second.Configure("stage-b", null, Vector2.zero, Vector2.zero, 5f);
                sequence.Configure(new[] { first, second }, false);

                Assert.That(sequence.Find("stage-a"), Is.SameAs(first));
                Assert.That(sequence.GetNext("stage-a"), Is.SameAs(second));
                Assert.That(sequence.GetNext("stage-b"), Is.Null);
                Assert.That(sequence.Count, Is.EqualTo(2));
                Assert.That(sequence.IndexOf(second), Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(sequence);
                Object.DestroyImmediate(second);
                Object.DestroyImmediate(first);
            }
        }

        [Test]
        public void BossThrowArea_UsesBoxColliderShape()
        {
            var bridgeObject = new GameObject("BossThrowBridgeTest");
            var areaObject = new GameObject("BossThrowBoxTest");
            try
            {
                var bridge = bridgeObject.AddComponent<BossThrowAimBridge>();
                var area = areaObject.AddComponent<BoxCollider2D>();
                area.size = new Vector2(4f, 2f);
                areaObject.transform.position = new Vector2(3f, -1f);
                bridge.SetThrowArea(area);
                Physics2D.SyncTransforms();

                Assert.That(bridge.IsInsideBossThrowArea(new Vector2(4.9f, -1f)), Is.True);
                Assert.That(bridge.IsInsideBossThrowArea(new Vector2(3f, 0.1f)), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(areaObject);
                Object.DestroyImmediate(bridgeObject);
            }
        }

        [Test]
        public void BossThrowDirection_UsesPlayerPositionForAreaCheckAndHammerPositionForAim()
        {
            var bridgeObject = new GameObject("BossThrowBridgeTest");
            var areaObject = new GameObject("BossThrowBoxTest");
            var bossObject = new GameObject("BossTargetTest");
            try
            {
                var bridge = bridgeObject.AddComponent<BossThrowAimBridge>();
                var area = areaObject.AddComponent<BoxCollider2D>();
                area.size = new Vector2(4f, 2f);
                bridge.SetThrowArea(area);
                bossObject.transform.position = new Vector2(10f, 5f);
                typeof(BossThrowAimBridge)
                    .GetField("bossTarget", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.SetValue(bridge, bossObject.transform);
                Physics2D.SyncTransforms();

                var resolved = bridge.TryResolveBossDirection(
                    Vector2.zero,
                    new Vector2(0f, 3f),
                    out var direction);

                Assert.That(resolved, Is.True);
                Assert.That(direction, Is.EqualTo(new Vector2(10f, 2f).normalized));
            }
            finally
            {
                Object.DestroyImmediate(bossObject);
                Object.DestroyImmediate(areaObject);
                Object.DestroyImmediate(bridgeObject);
            }
        }

        [Test]
        public void GridPathfinder_RoutesAroundBlockedCells()
        {
            var path = GridPathfinder2D.FindPath(
                Vector2.zero,
                new Vector2(3f, 0f),
                1f,
                128,
                point => Mathf.Approximately(point.x, 1f) && Mathf.Abs(point.y) < 0.5f);

            Assert.That(path, Is.Not.Empty);
            Assert.That(path[path.Count - 1], Is.EqualTo(new Vector2(3f, 0f)));
            Assert.That(path.Exists(point => Mathf.Abs(point.y) >= 1f), Is.True);
        }

        [Test]
        public void EnemyHealth_AcceptsHammerDamageAndDefeatsOnce()
        {
            var gameObject = new GameObject("EnemyHealthTest");
            try
            {
                var health = gameObject.AddComponent<EnemyHealthReceiver>();
                health.RestoreFullHealth();
                var defeatedCount = 0;
                health.Depleted += () => defeatedCount++;

                var result = health.ReceiveDamage(new DamageInfo(float.MaxValue, kind: "hammer"));
                var duplicate = health.ReceiveDamage(new DamageInfo(1f, kind: "hammer"));

                Assert.That(result.Accepted, Is.True);
                Assert.That(result.Defeated, Is.True);
                Assert.That(duplicate.Accepted, Is.False);
                Assert.That(defeatedCount, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void GameplayPause_DoesNotRestoreTransientHitStopTimeScale()
        {
            var originalTimeScale = Time.timeScale;
            var gameObject = new GameObject("StagePauseTimeScaleTest");
            try
            {
                var controller = gameObject.AddComponent<StageProgressionController>();
                var setGameplayPaused = typeof(StageProgressionController)
                    .GetMethod("SetGameplayPaused", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(setGameplayPaused, Is.Not.Null);

                Time.timeScale = 0f;
                setGameplayPaused.Invoke(controller, new object[] { true, 0f });
                setGameplayPaused.Invoke(controller, new object[] { false, 0f });

                Assert.That(Time.timeScale, Is.EqualTo(1f));
            }
            finally
            {
                Time.timeScale = originalTimeScale;
                Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void MeleeAttack_KillsPlayerInsideAttackArea()
        {
            var enemy = new GameObject("MeleeEnemyAttackTest");
            var player = new GameObject("PlayerAttackTargetTest");
            try
            {
                var attack = enemy.AddComponent<EnemyMeleeAttack2D>();
                var playerLife = player.AddComponent<PlayerLifeRespawnBridge>();
                player.AddComponent<CircleCollider2D>();
                player.transform.position = new Vector3(0.5f, 0f, 0f);
                Physics2D.SyncTransforms();

                var attacked = attack.TryAttack(player.transform, playerLife, Vector2.right);

                Assert.That(attacked, Is.True);
                Assert.That(playerLife.LifeCycle.IsAlive, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(enemy);
            }
        }
    }
}
