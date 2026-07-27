using System;
using HammerGame.Core.Damage;
using UnityEngine;
using UnityEngine.Events;

namespace HammerGame.Stage.Enemies
{
    public sealed class EnemyHealthReceiver : MonoBehaviour, IDamageReceiver
    {
        [Header("敵の体力")]
        [SerializeField, Min(0.01f), Tooltip("敵の最大HPです。")]
        private float maximumHealth = 30f;
        [SerializeField, Tooltip("有効にすると、撃破時にこの敵と子オブジェクトのCollider2Dを無効化します。")]
        private bool disableCollidersOnDefeat = true;
        [SerializeField, Tooltip("HPが0になったとき一度だけ呼ばれます。撃破演出や効果音に使用できます。")]
        private UnityEvent defeated = new UnityEvent();
        [SerializeField, Tooltip("撃破時に敵のRendererを非表示にします。")]
        private bool hideRenderersOnDefeat = true;

        [Header("血しぶき")]
        [SerializeField, Min(0.01f), Tooltip("撃破時に表示する血しぶきの大きさです。1で標準サイズになります。")]
        private float bloodSplatterSize = 1f;

        [Header("効果音")]
        [SerializeField, Tooltip("敵がダメージを受けたときに再生する音です。")]
        private AudioClip damageClip;
        [SerializeField, Tooltip("ダメージ音を再生するAudioSourceです。未設定時は自動作成します。")]
        private AudioSource damageAudioSource;

        private float currentHealth;
        private GameObject bloodDecal;

        public float CurrentHealth => currentHealth;
        public float MaximumHealth => Mathf.Max(0.01f, maximumHealth);
        public bool CanReceiveDamage => currentHealth > 0f;
        public event Action Depleted;

        private void Awake()
        {
            if (damageAudioSource == null)
            {
                damageAudioSource = gameObject.AddComponent<AudioSource>();
                damageAudioSource.playOnAwake = false;
            }
            RestoreFullHealth();
        }

        public DamageResult ReceiveDamage(DamageInfo damage)
        {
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
            var isDefeated = currentHealth <= 0f;
            if (isDefeated)
            {
                bloodDecal = BloodSplatterDecal.Spawn(
                    damage.HitPoint == default ? (Vector2)transform.position : damage.HitPoint,
                    damage.Direction,
                    bloodSplatterSize);

                foreach (var behaviour in GetComponents<EnemyBrain2D>())
                {
                    behaviour.enabled = false;
                }

                if (disableCollidersOnDefeat)
                {
                    foreach (var hitbox in GetComponentsInChildren<Collider2D>())
                    {
                        hitbox.enabled = false;
                    }
                }

                if (hideRenderersOnDefeat)
                {
                    foreach (var enemyRenderer in GetComponentsInChildren<Renderer>())
                    {
                        enemyRenderer.enabled = false;
                    }
                }

                defeated.Invoke();
                Depleted?.Invoke();
            }

            return DamageResult.Applied(applied, isDefeated);
        }

        public void RestoreFullHealth()
        {
            if (bloodDecal != null)
            {
                Destroy(bloodDecal);
                bloodDecal = null;
            }

            currentHealth = MaximumHealth;
            foreach (var hitbox in GetComponentsInChildren<Collider2D>())
            {
                hitbox.enabled = true;
            }

            foreach (var behaviour in GetComponents<EnemyBrain2D>())
            {
                behaviour.enabled = true;
            }

            if (hideRenderersOnDefeat)
            {
                foreach (var enemyRenderer in GetComponentsInChildren<Renderer>(true))
                {
                    enemyRenderer.enabled = true;
                }
            }
        }

        private void OnValidate()
        {
            maximumHealth = Mathf.Max(0.01f, maximumHealth);
            bloodSplatterSize = Mathf.Max(0.01f, bloodSplatterSize);
        }
    }
}
