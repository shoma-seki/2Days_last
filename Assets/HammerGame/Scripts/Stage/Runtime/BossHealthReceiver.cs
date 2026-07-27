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
        [Header("ボスの体力")]
        [SerializeField, Min(0.01f), Tooltip("ボスの最大HPです。")]
        private float maximumHealth = 100f;
        [SerializeField, Tooltip("有効にすると、オブジェクト生成時にHPを最大まで回復します。")]
        private bool restoreOnAwake = true;

        [Header("投擲距離によるダメージ")]
        [SerializeField, Min(0f), Tooltip("最小ダメージとして扱う投擲距離です。")]
        private float minimumDistance;
        [SerializeField, Min(0.01f), Tooltip("最大ダメージとして扱う投擲距離です。これより遠くても最大ダメージを超えません。")]
        private float maximumDistance = 30f;
        [SerializeField, Min(0f), Tooltip("短距離投擲時に与える最小ダメージです。")]
        private float minimumDamage = 5f;
        [SerializeField, Min(0f), Tooltip("長距離投擲時に与える最大ダメージです。")]
        private float maximumDamage = 30f;
        [SerializeField, Tooltip("正規化した投擲距離とダメージの増え方を調整するカーブです。")]
        private AnimationCurve distanceDamageCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
        [SerializeField, Tooltip("ダメージ種類を識別する内部文字列です。通常は変更不要です。")]
        private string damageKind = "hammer-distance";
        [SerializeField, Tooltip("ボス方向へ補正された投擲イベントを受信するアセットです。")]
        private HammerThrowEventChannel directedThrowEvents;
        [SerializeField, Tooltip("ボス向けハンマーが爆発した段階でダメージを与えます。")]
        private HammerThrowPhase damagePhase = HammerThrowPhase.Exploded;

        [Header("血しぶき")]
        [SerializeField, Min(0.01f), Tooltip("撃破時に表示する血しぶきの大きさです。1で標準サイズになります。")]
        private float bloodSplatterSize = 1f;

        [Header("効果音")]
        [SerializeField, Tooltip("ボスがダメージを受けたときに再生する音です。")]
        private AudioClip damageClip;
        [SerializeField, Tooltip("ダメージ音を再生するAudioSourceです。未設定時は自動作成します。")]
        private AudioSource damageAudioSource;

        [Header("通知イベント")]
        [SerializeField, Tooltip("HP変化時に現在HPと最大HPを通知します。HUDや演出に使用できます。")]
        private FloatPairEvent healthChanged = new FloatPairEvent();
        [SerializeField, Tooltip("ボスHPが0になったとき一度だけ呼ばれます。")]
        private UnityEvent depleted = new UnityEvent();

        [NonSerialized] private float currentHealth;
        [NonSerialized] private bool initialized;
        [NonSerialized] private GameObject bloodDecal;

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
            if (damageAudioSource == null)
            {
                damageAudioSource = gameObject.AddComponent<AudioSource>();
                damageAudioSource.playOnAwake = false;
            }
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

        public DamageResult ReceiveDistanceDamage(
            float distance,
            GameObject source = null,
            Vector2 hitPoint = default,
            Vector2 direction = default)
        {
            var impactDirection = direction.sqrMagnitude > 0.0001f
                ? direction.normalized
                : source != null
                    ? ((Vector2)transform.position - (Vector2)source.transform.position).normalized
                    : Vector2.zero;
            return ReceiveDamage(new DamageInfo(
                EvaluateDamageForDistance(distance),
                source,
                hitPoint,
                impactDirection,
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
            if (damageClip != null && damageAudioSource != null)
            {
                damageAudioSource.PlayOneShot(damageClip);
            }
            NotifyHealthChanged();
            var isDepleted = currentHealth <= 0f;
            if (isDepleted)
            {
                bloodDecal = BloodSplatterDecal.Spawn(
                    damage.HitPoint == default ? (Vector2)transform.position : damage.HitPoint,
                    damage.Direction,
                    bloodSplatterSize);
                depleted.Invoke();
                Depleted?.Invoke();
            }

            return DamageResult.Applied(applied, isDepleted);
        }

        [ContextMenu("HPを全回復")]
        public void RestoreFullHealth()
        {
            if (bloodDecal != null)
            {
                Destroy(bloodDecal);
                bloodDecal = null;
            }

            initialized = true;
            currentHealth = MaximumHealth;
            NotifyHealthChanged();
        }

        private void OnDirectedThrow(HammerThrowEvent payload)
        {
            if (payload.Phase == damagePhase && payload.AimedAtBoss)
            {
                ReceiveDistanceDamage(payload.ExpectedDistance, payload.Source, payload.Position, payload.Direction);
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
            bloodSplatterSize = Mathf.Max(0.01f, bloodSplatterSize);
        }
    }
}
