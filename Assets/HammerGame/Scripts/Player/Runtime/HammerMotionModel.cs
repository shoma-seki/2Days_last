using System;
using UnityEngine;

namespace HammerGame.Player
{
    public enum HammerMotionState
    {
        Orbiting,
        Flying,
        Landed
    }

    [Serializable]
    public sealed class HammerThrowProfile
    {
        [SerializeField, Min(0.01f)] private float maxDistance = 8f;
        [SerializeField, Min(0.01f)] private float baseTravelSpeed = 10f;
        [SerializeField, Min(0f)] private float spinDistanceScale = 0.025f;
        [SerializeField] private bool stopOnObstacle = true;
        [SerializeField] private bool stopOnDamageHit = true;

        public float MaxDistance => Mathf.Max(0.01f, maxDistance);
        public float BaseTravelSpeed => Mathf.Max(0.01f, baseTravelSpeed);
        public float SpinDistanceScale => Mathf.Max(0f, spinDistanceScale);
        public bool StopOnObstacle => stopOnObstacle;
        public bool StopOnDamageHit => stopOnDamageHit;
    }

    public sealed class HammerMotionModel
    {
        private readonly float initialSpinSpeed;
        private readonly float spinAcceleration;
        private readonly float maximumSpinSpeed;
        private readonly float poweredThreshold;

        public HammerMotionModel(float initialSpinSpeed, float spinAcceleration, float maximumSpinSpeed, float poweredThreshold)
        {
            this.initialSpinSpeed = Mathf.Max(0f, initialSpinSpeed);
            this.spinAcceleration = Mathf.Max(0f, spinAcceleration);
            this.maximumSpinSpeed = Mathf.Max(this.initialSpinSpeed, maximumSpinSpeed);
            this.poweredThreshold = Mathf.Max(0f, poweredThreshold);
            SpinSpeed = this.initialSpinSpeed;
            OrbitDirection = 1;
            State = HammerMotionState.Orbiting;
            ThrowDirection = Vector2.right;
        }

        public HammerMotionState State { get; private set; }
        public float SpinSpeed { get; private set; }
        public float OrbitAngleDegrees { get; private set; }
        public int OrbitDirection { get; private set; }
        public Vector2 ThrowDirection { get; private set; }
        public float TargetDistance { get; private set; }
        public float DistanceTravelled { get; private set; }
        public bool IsPowered => SpinSpeed >= poweredThreshold;
        public float DamageMultiplier => IsPowered ? 2f : 1f;

        public void TickOrbit(float deltaTime)
        {
            if (State != HammerMotionState.Orbiting || deltaTime <= 0f)
            {
                return;
            }

            SpinSpeed = Mathf.Min(maximumSpinSpeed, SpinSpeed + spinAcceleration * deltaTime);
            OrbitAngleDegrees = Mathf.Repeat(OrbitAngleDegrees + SpinSpeed * OrbitDirection * deltaTime, 360f);
        }

        public bool StartThrow(Vector2 direction, HammerThrowProfile profile)
        {
            if (State != HammerMotionState.Orbiting || profile == null)
            {
                return false;
            }

            ThrowDirection = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
            TargetDistance = Mathf.Min(profile.MaxDistance, profile.MaxDistance * 0.25f + SpinSpeed * profile.SpinDistanceScale);
            TargetDistance = Mathf.Clamp(TargetDistance, 0.01f, profile.MaxDistance);
            DistanceTravelled = 0f;
            State = HammerMotionState.Flying;
            return true;
        }

        public float TickFlight(float deltaTime, HammerThrowProfile profile)
        {
            if (State != HammerMotionState.Flying || profile == null || deltaTime <= 0f)
            {
                return 0f;
            }

            var remaining = Mathf.Max(0f, TargetDistance - DistanceTravelled);
            var distance = Mathf.Min(remaining, profile.BaseTravelSpeed * deltaTime);
            DistanceTravelled += distance;
            if (DistanceTravelled >= TargetDistance - 0.0001f)
            {
                Land();
            }

            return distance;
        }

        public void ReverseOrbit()
        {
            OrbitDirection *= -1;
        }

        public bool RedirectThrow(Vector2 direction)
        {
            if (State != HammerMotionState.Flying || direction.sqrMagnitude <= 0.0001f)
            {
                return false;
            }

            ThrowDirection = direction.normalized;
            return true;
        }

        public bool Land()
        {
            if (State != HammerMotionState.Flying)
            {
                return false;
            }

            State = HammerMotionState.Landed;
            return true;
        }

        public void ResetToOrbit(float angleDegrees = 0f)
        {
            State = HammerMotionState.Orbiting;
            SpinSpeed = initialSpinSpeed;
            OrbitAngleDegrees = Mathf.Repeat(angleDegrees, 360f);
            DistanceTravelled = 0f;
            TargetDistance = 0f;
        }
    }
}
