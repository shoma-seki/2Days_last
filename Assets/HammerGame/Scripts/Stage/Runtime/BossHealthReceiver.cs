using System;
using HammerGame.Core.Damage;
using HammerGame.Core.Events;
using HammerGame.Core.Flow;
using UnityEngine;
using UnityEngine.Events;

namespace HammerGame.Stage
{
    [Serializable]
    public sealed class FloatPairEvent : UnityEvent<float, float>
    {
    }

    public sealed class BossHealthReceiver : MonoBehaviour, IDamageReceiver
    {
        [Header("Persistent health")]
        [SerializeField, Min(0.01f)] private float maximumHealth = 100f;
        [SerializeField] private bool restoreOnAwake = true;

        [Header("Distance damage")]
        [SerializeField, Min(0f)] private float minimumDistance;
        [SerializeField, Min(0.01f)] private float maximumDistance = 30f;
        [SerializeField, Min(0f)] private float minimumDamage = 5f;
        [SerializeField, Min(0f)] private float maximumDamage = 30f;
        [SerializeField] private AnimationCurve distanceDamageCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
        [SerializeField] private string damageKind = "hammer-distance";
        [SerializeField] private HammerThrowEventChannel directedThrowEvents;
        [SerializeField] private HammerThrowPhase damagePhase = HammerThrowPhase.Impacted;

        [Header("Notifications")]
        [SerializeField] private FloatPairEvent healthChanged = new FloatPairEvent();
        [SerializeField] private UnityEvent depleted = new UnityEvent();

        [NonSerialized] private float currentHealth;
        [NonSerialized] private bool initialized;

        public float CurrentHealth
        {
            get
            {
                EnsureInitialized();
                return currentHealth;
            }
        }

        public float MaximumHealth => Mathf.Max(0.01f, maximumHealth);
        public float NormalizedHealth => CurrentHealth / MaximumHealth;
        public bool CanReceiveDamage => CurrentHealth > 0f;
        public event Action<float, float> HealthChanged;
        public event Action Depleted;

        private void Awake()
        {
            if (restoreOnAwake || !initialized)
            {
                RestoreFullHealth();
            }
        }

        private void OnEnable()
        {
            if (directedThrowEvents != null)
            {
                directedThrowEvents.Raised += OnDirectedThrow;
            }
        }

        private void OnDisable()
        {
            if (directedThrowEvents != null)
            {
                directedThrowEvents.Raised -= OnDirectedThrow;
            }
        }

        public float EvaluateDamageForDistance(float distance)
        {
            var low = Mathf.Max(0f, minimumDistance);
            var high = Mathf.Max(low + 0.0001f, maximumDistance);
            var t = Mathf.InverseLerp(low, high, Mathf.Max(0f, distance));
            var curveValue = distanceDamageCurve == null ? t : distanceDamageCurve.Evaluate(t);
            return Mathf.Lerp(minimumDamage, maximumDamage, Mathf.Clamp01(curveValue));
        }

        public DamageResult ReceiveDistanceDamage(float distance, GameObject source = null, Vector2 hitPoint = default)
        {
            var direction = source != null
                ? ((Vector2)transform.position - (Vector2)source.transform.position).normalized
                : Vector2.zero;
            return ReceiveDamage(new DamageInfo(
                EvaluateDamageForDistance(distance),
                source,
                hitPoint,
                direction,
                damageKind));
        }

        public DamageResult ReceiveDamage(DamageInfo damage)
        {
            EnsureInitialized();
            if (!CanReceiveDamage || damage.Amount <= 0f)
            {
                return DamageResult.Rejected;
            }

            var applied = Mathf.Min(currentHealth, damage.Amount);
            currentHealth -= applied;
            NotifyHealthChanged();
            var isDepleted = currentHealth <= 0f;
            if (isDepleted)
            {
                depleted.Invoke();
                Depleted?.Invoke();
            }

            return DamageResult.Applied(applied, isDepleted);
        }

        [ContextMenu("Restore Full Health")]
        public void RestoreFullHealth()
        {
            initialized = true;
            currentHealth = MaximumHealth;
            NotifyHealthChanged();
        }

        private void OnDirectedThrow(HammerThrowEvent payload)
        {
            if (payload.Phase == damagePhase && payload.AimedAtBoss)
            {
                ReceiveDistanceDamage(payload.ExpectedDistance, payload.Source, payload.Position);
            }
        }

        private void EnsureInitialized()
        {
            if (!initialized)
            {
                initialized = true;
                currentHealth = MaximumHealth;
            }
        }

        private void NotifyHealthChanged()
        {
            healthChanged.Invoke(currentHealth, MaximumHealth);
            HealthChanged?.Invoke(currentHealth, MaximumHealth);
        }

        private void OnValidate()
        {
            maximumHealth = Mathf.Max(0.01f, maximumHealth);
            maximumDistance = Mathf.Max(minimumDistance + 0.01f, maximumDistance);
            minimumDamage = Mathf.Max(0f, minimumDamage);
            maximumDamage = Mathf.Max(0f, maximumDamage);
        }
    }
}
