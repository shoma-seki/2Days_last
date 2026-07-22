using HammerGame.Camera.Prediction;
using NUnit.Framework;
using UnityEngine;

namespace HammerGame.Camera.Tests
{
    public sealed class TrajectoryPredictor2DTests
    {
        [Test]
        public void EvaluatePosition_UsesBallisticEquation()
        {
            var point = TrajectoryPredictor2D.EvaluatePosition(
                new Vector2(1f, 2f),
                new Vector2(3f, 4f),
                new Vector2(0f, -10f),
                2f);

            Assert.That(point.x, Is.EqualTo(7f).Within(0.0001f));
            Assert.That(point.y, Is.EqualTo(-10f).Within(0.0001f));
        }

        [Test]
        public void Predict_StopsAtFirstCollisionPoint()
        {
            var query = new CollisionAtXQuery(2f);

            var result = TrajectoryPredictor2D.Predict(
                Vector2.zero,
                new Vector2(2f, 0f),
                Vector2.zero,
                0.25f,
                3f,
                ~0,
                null,
                query);

            Assert.That(result.Hit, Is.True);
            Assert.That(result.Point.x, Is.EqualTo(2f).Within(0.0001f));
            Assert.That(result.FlightTime, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void Predict_WithoutCollisionReturnsMaximumTimePoint()
        {
            var result = TrajectoryPredictor2D.Predict(
                Vector2.zero,
                Vector2.right,
                Vector2.zero,
                0.2f,
                1f,
                ~0,
                null,
                new NeverHitQuery());

            Assert.That(result.Hit, Is.False);
            Assert.That(result.Point.x, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void Predict_SamplesExactMaximumTimeWhenStepDoesNotDivideIt()
        {
            var result = TrajectoryPredictor2D.Predict(
                Vector2.zero,
                Vector2.right,
                Vector2.zero,
                0.2f,
                1.05f,
                ~0,
                null,
                new NeverHitQuery());

            Assert.That(result.Point.x, Is.EqualTo(1.05f).Within(0.0001f));
            Assert.That(result.FlightTime, Is.EqualTo(1.05f).Within(0.0001f));
        }

        [Test]
        public void PhysicsQuery_IgnoresTriggerColliders()
        {
            const int testLayer = 30;
            var triggerObject = new GameObject("Trajectory trigger") { layer = testLayer };
            var landingObject = new GameObject("Trajectory landing surface") { layer = testLayer };

            try
            {
                var trigger = triggerObject.AddComponent<BoxCollider2D>();
                trigger.isTrigger = true;
                triggerObject.transform.position = Vector2.zero;

                landingObject.AddComponent<BoxCollider2D>();
                landingObject.transform.position = new Vector2(2f, 0f);
                Physics2D.SyncTransforms();

                var query = new PhysicsTrajectoryCollisionQuery2D();
                var hit = query.TryLinecast(
                    new Vector2(-1f, 0f),
                    new Vector2(3f, 0f),
                    1 << testLayer,
                    null,
                    out var hitPoint);

                Assert.That(hit, Is.True);
                Assert.That(hitPoint.x, Is.EqualTo(1.5f).Within(0.01f));
            }
            finally
            {
                Object.DestroyImmediate(triggerObject);
                Object.DestroyImmediate(landingObject);
            }
        }

        private sealed class CollisionAtXQuery : ITrajectoryCollisionQuery2D
        {
            private readonly float x;

            public CollisionAtXQuery(float x)
            {
                this.x = x;
            }

            public bool TryLinecast(Vector2 start, Vector2 end, LayerMask layerMask, Transform ignoredRoot, out Vector2 hitPoint)
            {
                if (start.x <= x && end.x >= x)
                {
                    hitPoint = new Vector2(x, 0f);
                    return true;
                }

                hitPoint = default;
                return false;
            }
        }

        private sealed class NeverHitQuery : ITrajectoryCollisionQuery2D
        {
            public bool TryLinecast(Vector2 start, Vector2 end, LayerMask layerMask, Transform ignoredRoot, out Vector2 hitPoint)
            {
                hitPoint = default;
                return false;
            }
        }
    }
}
