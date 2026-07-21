using HammerGame.Core.Damage;
using HammerGame.Player;
using UnityEngine;

namespace HammerGame.Stage.Enemies
{
    public sealed class EnemyMeleeAttack2D : EnemyAttack2D
    {
        [Header("近接攻撃")]
        [SerializeField, Min(0f), Tooltip("敵の正面に伸びる攻撃判定の長さです。")]
        private float reach = 1.5f;
        [SerializeField, Min(0f), Tooltip("攻撃判定の上下方向の半径です。")]
        private float radius = 0.45f;
        [SerializeField, Tooltip("攻撃判定の対象にするレイヤーです。Playerのレイヤーを含めてください。")]
        private LayerMask targetLayers = ~0;
        [SerializeField, Tooltip("死亡原因を識別するための内部文字列です。通常は変更不要です。")]
        private string damageKind = "enemy-melee";

        private readonly Collider2D[] hitBuffer = new Collider2D[8];

        public override bool TryAttack(Transform target, PlayerLifeRespawnBridge playerLife, Vector2 facingDirection)
        {
            if (target == null || playerLife == null)
            {
                return false;
            }

            var direction = facingDirection.sqrMagnitude > 0.0001f ? facingDirection.normalized : Vector2.right;
            var origin = (Vector2)transform.position + direction * (reach * 0.5f);
            var filter = new ContactFilter2D();
            filter.SetLayerMask(targetLayers);
            filter.useTriggers = true;
            var angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            var count = Physics2D.OverlapBox(origin, new Vector2(reach, radius * 2f), angle, filter, hitBuffer);
            for (var i = 0; i < count; i++)
            {
                var victim = hitBuffer[i] != null
                    ? hitBuffer[i].GetComponentInParent<PlayerLifeRespawnBridge>()
                    : null;
                if (victim == playerLife)
                {
                    victim.Kill(new DamageInfo(float.MaxValue, gameObject, origin, direction, damageKind));
                    return true;
                }
            }

            return false;
        }

        private void OnValidate()
        {
            reach = Mathf.Max(0f, reach);
            radius = Mathf.Max(0f, radius);
        }

        private void OnDrawGizmosSelected()
        {
            var brain = GetComponent<EnemyBrain2D>();
            var direction = brain != null ? brain.FacingDirection : Vector2.right;
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube((Vector2)transform.position + direction.normalized * (reach * 0.5f), new Vector2(reach, radius * 2f));
        }
    }
}
