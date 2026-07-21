using HammerGame.Core.Damage;
using NUnit.Framework;
using UnityEngine;

namespace HammerGame.Stage.Tests
{
    public sealed class StageSystemsTests
    {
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
            }
            finally
            {
                Object.DestroyImmediate(sequence);
                Object.DestroyImmediate(second);
                Object.DestroyImmediate(first);
            }
        }
    }
}
