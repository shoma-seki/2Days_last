using HammerGame.Player;
using UnityEngine;

namespace HammerGame.Stage.Enemies
{
    public sealed class EnemyProjectileAttack2D : EnemyAttack2D
    {
        [Header("遠距離攻撃")]
        [SerializeField, Tooltip("発射するEnemy Projectile 2DのPrefabです。")]
        private EnemyProjectile2D projectilePrefab;
        [SerializeField, Tooltip("弾の発射位置です。未設定の場合は敵自身の位置から発射します。")]
        private Transform muzzle;
        [SerializeField, Min(0f), Tooltip("発射した弾の移動速度です。")]
        private float projectileSpeed = 8f;

        public override bool TryAttack(Transform target, PlayerLifeRespawnBridge playerLife, Vector2 facingDirection)
        {
            if (target == null || playerLife == null || projectilePrefab == null)
            {
                return false;
            }

            var origin = muzzle != null ? muzzle.position : transform.position;
            var direction = (Vector2)target.position - (Vector2)origin;
            if (direction.sqrMagnitude <= 0.0001f)
            {
                direction = facingDirection;
            }

            var projectile = Instantiate(projectilePrefab, origin, Quaternion.identity);
            projectile.Launch(gameObject, direction, projectileSpeed);
            return true;
        }

        private void OnValidate()
        {
            projectileSpeed = Mathf.Max(0f, projectileSpeed);
        }
    }
}
