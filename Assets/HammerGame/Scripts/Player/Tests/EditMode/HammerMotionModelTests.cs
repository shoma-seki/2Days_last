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
        public void Orbit_AcceleratesCapsAndDoublesDamageAtThreshold()
        {
            var model = new HammerMotionModel(100f, 50f, 200f, 175f);

            model.TickOrbit(1f);
            Assert.That(model.SpinSpeed, Is.EqualTo(150f));
            Assert.That(model.DamageMultiplier, Is.EqualTo(1f));

            model.TickOrbit(1f);
            model.TickOrbit(10f);
            Assert.That(model.SpinSpeed, Is.EqualTo(200f));
            Assert.That(model.DamageMultiplier, Is.EqualTo(2f));
        }

        [Test]
        public void ObstacleContact_ReversesOrbitDirection()
        {
            var model = new HammerMotionModel(90f, 0f, 90f, 999f);
            model.TickOrbit(1f);
            var forwardAngle = model.OrbitAngleDegrees;

            model.ReverseOrbit();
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

            var moved = model.TickFlight(1f, profile);
            Assert.That(moved, Is.EqualTo(5f));
            Assert.That(model.State, Is.EqualTo(HammerMotionState.Landed));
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
    }
}
