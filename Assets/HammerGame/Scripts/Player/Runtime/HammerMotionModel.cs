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

    public static class HammerOrbitInertia
    {
        public static float CalculateAngularSpeedOffset(
            Vector2 playerVelocity,
            float orbitAngleDegrees,
            int orbitDirection,
            float orbitRadius,
            float influence,
            float maximumAngularSpeed)
        {
            if (playerVelocity.sqrMagnitude <= 0.0001f || orbitDirection == 0 ||
                orbitRadius <= 0f || influence <= 0f || maximumAngularSpeed <= 0f)
            {
                return 0f;
            }

            var radians = orbitAngleDegrees * Mathf.Deg2Rad;
            var radial = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
            var orbitTangent = new Vector2(-radial.y, radial.x) * Mathf.Sign(orbitDirection);
            var relativeTangentialSpeed = -Vector2.Dot(playerVelocity, orbitTangent);
            var angularSpeed = relativeTangentialSpeed / orbitRadius * Mathf.Rad2Deg * influence;
            return Mathf.Clamp(angularSpeed, -maximumAngularSpeed, maximumAngularSpeed);
        }
    }

    [Serializable]
    public sealed class HammerThrowProfile
    {
        [SerializeField, Min(0.01f), Tooltip("ハンマーが飛べる最大距離です。実際の飛距離は回転速度から計算され、この値を上限とします。")]
        private float maxDistance = 8f;
        [SerializeField, Min(0.01f), Tooltip("投げたハンマーの移動速度です。")]
        private float baseTravelSpeed = 10f;
        [SerializeField, Min(0f), Tooltip("回転速度を飛距離へ変換する倍率です。大きくすると回転を溜めたときの飛距離が伸びます。")]
        private float spinDistanceScale = 0.025f;
        [SerializeField, Tooltip("有効にすると、障害物へ当たった場所でハンマーが停止して戻ります。")]
        private bool stopOnObstacle = true;
        [SerializeField, Tooltip("有効にすると、ダメージを与えた場所でハンマーが停止して戻ります。")]
        private bool stopOnDamageHit = true;

        public float MaxDistance => Mathf.Max(0.01f, maxDistance);
        public float BaseTravelSpeed => Mathf.Max(0.01f, baseTravelSpeed);
        public float SpinDistanceScale => Mathf.Max(0f, spinDistanceScale);
        public bool StopOnObstacle => stopOnObstacle;
        public bool StopOnDamageHit => stopOnDamageHit;
    }

    public sealed class HammerMotionModel
    {
        private readonly float initialSpinSpeed;
        private readonly float spinSpeedIncrease;
        private readonly float maximumSpinSpeed;
        private readonly float poweredThreshold;

        public HammerMotionModel(float initialSpinSpeed, float spinSpeedIncrease, float maximumSpinSpeed, float poweredThreshold)
        {
            this.initialSpinSpeed = Mathf.Max(0f, initialSpinSpeed);
            this.spinSpeedIncrease = Mathf.Max(0f, spinSpeedIncrease);
            this.maximumSpinSpeed = Mathf.Max(this.initialSpinSpeed, maximumSpinSpeed);
            this.poweredThreshold = Mathf.Max(0f, poweredThreshold);
            SpinSpeed = this.initialSpinSpeed;
            OrbitDirection = 1;
            State = HammerMotionState.Orbiting;
            ThrowDirection = Vector2.right;
        }

        public HammerMotionState State { get; private set; }
        public float SpinSpeed { get; private set; }
        public float ThrowSpinSpeed { get; private set; }
        public float OrbitAngleDegrees { get; private set; }
        public int OrbitDirection { get; private set; }
        public float OrbitFacingAngleDegrees => Mathf.Repeat(OrbitAngleDegrees + 90f * OrbitDirection, 360f);
        public Vector2 ThrowDirection { get; private set; }
        public float TargetDistance { get; private set; }
        public float DistanceTravelled { get; private set; }
        public float AccumulatedThrowDistanceBonus { get; private set; }
        public bool IsSpeedIncreaseUnlocked { get; private set; }
        public bool IsPowered => (State == HammerMotionState.Orbiting ? SpinSpeed : ThrowSpinSpeed) >= poweredThreshold;
        public float DamageMultiplier => IsPowered ? 2f : 1f;

        public void SetSpeedIncreaseUnlocked(bool unlocked)
        {
            IsSpeedIncreaseUnlocked = unlocked;
            if (State == HammerMotionState.Orbiting)
            {
                ResetSpinSpeed();
            }
        }

        public void TickOrbit(float deltaTime, float angularSpeedOffset = 0f)
        {
            if (State != HammerMotionState.Orbiting || deltaTime <= 0f)
            {
                return;
            }

            // 移動慣性は回転速度だけに作用させ、既存の回転方向は変更しない。
            var effectiveSpinSpeed = Mathf.Max(0f, SpinSpeed + angularSpeedOffset);
            OrbitAngleDegrees = Mathf.Repeat(
                OrbitAngleDegrees + effectiveSpinSpeed * OrbitDirection * deltaTime,
                360f);
        }

        public bool StartThrow(Vector2 direction, HammerThrowProfile profile)
        {
            if (State != HammerMotionState.Orbiting || profile == null)
            {
                return false;
            }

            ThrowDirection = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
            ThrowSpinSpeed = SpinSpeed;
            TargetDistance = Mathf.Min(profile.MaxDistance, profile.MaxDistance * 0.25f + ThrowSpinSpeed * profile.SpinDistanceScale);
            TargetDistance = Mathf.Max(0.01f, TargetDistance + AccumulatedThrowDistanceBonus);
            ResetThrowDistanceBonus();
            DistanceTravelled = 0f;
            State = HammerMotionState.Flying;
            SpinSpeed = initialSpinSpeed;
            return true;
        }

        public void AddDefeatDistanceBonus(float distance)
        {
            AccumulatedThrowDistanceBonus += Mathf.Max(0f, distance);
        }

        public void ResetThrowDistanceBonus()
        {
            AccumulatedThrowDistanceBonus = 0f;
        }

        public void ResetSpinSpeed()
        {
            SpinSpeed = IsSpeedIncreaseUnlocked
                ? Mathf.Min(maximumSpinSpeed, initialSpinSpeed + spinSpeedIncrease)
                : initialSpinSpeed;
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
            ResetSpinSpeed();
            ThrowSpinSpeed = 0f;
            OrbitAngleDegrees = Mathf.Repeat(angleDegrees, 360f);
            DistanceTravelled = 0f;
            TargetDistance = 0f;
        }
    }
}
