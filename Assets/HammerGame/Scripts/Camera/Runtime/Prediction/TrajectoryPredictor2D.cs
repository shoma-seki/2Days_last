using UnityEngine;

namespace HammerGame.Camera.Prediction
{
    public readonly struct TrajectoryPredictionResult
    {
        public TrajectoryPredictionResult(Vector2 point, float flightTime, bool hit)
        {
            Point = point;
            FlightTime = flightTime;
            Hit = hit;
        }

        public Vector2 Point { get; }
        public float FlightTime { get; }
        public bool Hit { get; }
    }

    public interface ITrajectoryCollisionQuery2D
    {
        bool TryLinecast(Vector2 start, Vector2 end, LayerMask layerMask, Transform ignoredRoot, out Vector2 hitPoint);
    }

    public sealed class PhysicsTrajectoryCollisionQuery2D : ITrajectoryCollisionQuery2D
    {
        public bool TryLinecast(Vector2 start, Vector2 end, LayerMask layerMask, Transform ignoredRoot, out Vector2 hitPoint)
        {
            var hits = Physics2D.LinecastAll(start, end, layerMask);
            for (var index = 0; index < hits.Length; index++)
            {
                var collider = hits[index].collider;
                if (collider == null ||
                    collider.isTrigger ||
                    (ignoredRoot != null && collider.transform.IsChildOf(ignoredRoot)))
                {
                    continue;
                }

                hitPoint = hits[index].point;
                return true;
            }

            hitPoint = default;
            return false;
        }
    }

    public static class TrajectoryPredictor2D
    {
        public static Vector2 EvaluatePosition(Vector2 origin, Vector2 velocity, Vector2 gravity, float time)
        {
            var safeTime = Mathf.Max(0f, time);
            return origin + velocity * safeTime + 0.5f * gravity * safeTime * safeTime;
        }

        public static TrajectoryPredictionResult Predict(
            Vector2 origin,
            Vector2 velocity,
            Vector2 gravity,
            float timeStep,
            float maximumTime,
            LayerMask layerMask,
            Transform ignoredRoot,
            ITrajectoryCollisionQuery2D collisionQuery)
        {
            var safeStep = Mathf.Max(0.001f, timeStep);
            var safeMaximumTime = Mathf.Max(safeStep, maximumTime);
            var previous = origin;

            var sampleCount = Mathf.CeilToInt(safeMaximumTime / safeStep);
            for (var sample = 1; sample <= sampleCount; sample++)
            {
                var sampleTime = Mathf.Min(sample * safeStep, safeMaximumTime);
                var current = EvaluatePosition(origin, velocity, gravity, sampleTime);
                if (collisionQuery != null && collisionQuery.TryLinecast(previous, current, layerMask, ignoredRoot, out var hitPoint))
                {
                    return new TrajectoryPredictionResult(hitPoint, sampleTime, true);
                }

                previous = current;
                if (sampleTime >= safeMaximumTime)
                {
                    break;
                }
            }

            return new TrajectoryPredictionResult(previous, safeMaximumTime, false);
        }
    }
}
