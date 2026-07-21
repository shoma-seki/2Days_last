using HammerGame.Core.Damage;
using HammerGame.Player;
using UnityEngine;

namespace HammerGame.Stage.Enemies
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public sealed class EnemyProjectile2D : MonoBehaviour
    {
        [Header("敵の弾")]
        [SerializeField, Min(0.01f), Tooltip("発射後、衝突しなくても自動消滅するまでの時間（秒）です。")]
        private float lifetime = 5f;
        [SerializeField, Tooltip("死亡原因を識別するための内部文字列です。通常は変更不要です。")]
        private string damageKind = "enemy-projectile";

        private Rigidbody2D body;
        private GameObject owner;
        private Vector2 direction;
        private float speed;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            GetComponent<Collider2D>().isTrigger = true;
        }

        private void Start()
        {
            Destroy(gameObject, lifetime);
        }

        private void FixedUpdate()
        {
            body.MovePosition(body.position + direction * (speed * Time.fixedDeltaTime));
        }

        public void Launch(GameObject source, Vector2 launchDirection, float launchSpeed)
        {
            owner = source;
            direction = launchDirection.sqrMagnitude > 0.0001f ? launchDirection.normalized : Vector2.right;
            speed = Mathf.Max(0f, launchSpeed);
            transform.right = direction;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null || (owner != null && (other.transform.IsChildOf(owner.transform) || owner.transform.IsChildOf(other.transform))))
            {
                return;
            }

            var victim = other.GetComponentInParent<PlayerLifeRespawnBridge>();
            if (victim != null)
            {
                victim.Kill(new DamageInfo(float.MaxValue, gameObject, transform.position, direction, damageKind));
                Destroy(gameObject);
                return;
            }

            if (!other.isTrigger && other.GetComponentInParent<EnemyBrain2D>() == null)
            {
                Destroy(gameObject);
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision != null)
            {
                OnTriggerEnter2D(collision.collider);
            }
        }

        private void OnValidate()
        {
            lifetime = Mathf.Max(0.01f, lifetime);
        }
    }
}
