using System.Collections.Generic;
using HammerGame.Player;
using UnityEngine;

namespace HammerGame.Stage.Enemies
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(EnemyHealthReceiver))]
    public sealed class EnemyBrain2D : MonoBehaviour
    {
        private enum ActionState
        {
            Walking,
            Aiming,
            Attacking
        }

        [Header("標的")]
        [SerializeField, Tooltip("追跡する対象です。未設定の場合はシーン内のPlayerを自動検索します。")]
        private Transform target;
        [SerializeField, Min(0f), Tooltip("この距離以内にPlayerが入ると追跡を開始します。")]
        private float pursuitRange = 10f;
        [SerializeField, Min(0f), Tooltip("この距離以内にPlayerが入ると移動を止めて攻撃します。")]
        private float attackRange = 1.5f;
        [SerializeField, Min(0f), Tooltip("Playerにハンマー制御がない場合に使う最小距離です。通常はハンマーの周回半径を自動で使用します。")]
        private float minimumDistance = 2.5f;

        [Header("移動・経路探索")]
        [SerializeField, Min(0f), Tooltip("敵の移動速度です。")]
        private float movementSpeed = 3f;
        [SerializeField, Tooltip("経路探索で通行できない障害物として扱うレイヤーです。")]
        private LayerMask obstacleLayers = ~0;
        [SerializeField, Min(0.1f), Tooltip("経路探索グリッドの1マスの大きさです。小さいほど細かく探索しますが計算量が増えます。")]
        private float pathCellSize = 0.75f;
        [SerializeField, Min(0.05f), Tooltip("各経路点が障害物と重なっていないか調べる半径です。")]
        private float obstacleProbeRadius = 0.3f;
        [SerializeField, Min(8), Tooltip("1回の経路探索で調べる最大ノード数です。到達できない場合は増やします。")]
        private int maximumVisitedNodes = 384;
        [SerializeField, Min(0.05f), Tooltip("障害物を避ける経路を再計算する間隔（秒）です。")]
        private float repathInterval = 0.3f;

        [Header("攻撃")]
        [SerializeField, Tooltip("実際の攻撃を担当するEnemy Attack 2Dです。未設定の場合は同じオブジェクトから取得します。")]
        private EnemyAttack2D attack;
        [SerializeField, Min(0f), Tooltip("攻撃してから次に攻撃できるまでの待ち時間（秒）です。")]
        private float attackCooldown = 1.25f;
        [SerializeField, Min(0f), Tooltip("攻撃範囲に入ってから狙いを定める時間（秒）です。")]
        private float aimDuration = 0.5f;
        [SerializeField, Min(0f), Tooltip("攻撃画像を表示し続ける時間（秒）です。")]
        private float attackImageDuration = 0.15f;

        [Header("状態画像")]
        [SerializeField, Tooltip("敵の状態画像を表示するSprite Rendererです。未設定の場合は同じオブジェクトまたは子から自動取得します。")]
        private SpriteRenderer stateRenderer;
        [SerializeField, Tooltip("歩行中に表示する画像です。未設定の場合はSprite Rendererの初期画像を使用します。")]
        private Sprite walkingSprite;
        [SerializeField, Tooltip("狙いを定めている間に表示する画像です。未設定の場合はSprite Rendererの初期画像を使用します。")]
        private Sprite aimingSprite;
        [SerializeField, Tooltip("攻撃した直後に表示する画像です。未設定の場合はSprite Rendererの初期画像を使用します。")]
        private Sprite attackingSprite;

        private readonly Collider2D[] obstacleBuffer = new Collider2D[16];
        private readonly List<Vector2> path = new List<Vector2>();
        private Rigidbody2D body;
        private PlayerLifeRespawnBridge playerLife;
        private HammerOrbitThrowController hammerController;
        private float nextPathTime;
        private float nextAttackTime;
        private float stateEndTime;
        private int pathIndex;
        private Vector2 facingDirection = Vector2.right;
        private Sprite defaultSprite;
        private ActionState actionState;

        public Transform Target => target;
        public Vector2 FacingDirection => facingDirection;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.freezeRotation = true;
            attack = attack != null ? attack : GetComponent<EnemyAttack2D>();
            stateRenderer = stateRenderer != null ? stateRenderer : GetComponentInChildren<SpriteRenderer>();
            defaultSprite = stateRenderer != null ? stateRenderer.sprite : null;
            SetActionState(ActionState.Walking);
            ResolveTarget();
        }

        private void FixedUpdate()
        {
            if (!ResolveTarget())
            {
                return;
            }

            var toTarget = (Vector2)target.position - body.position;
            var distance = toTarget.magnitude;
            if (toTarget.sqrMagnitude > 0.0001f)
            {
                Face(toTarget.normalized);
            }

            if (distance > pursuitRange)
            {
                path.Clear();
                SetActionState(ActionState.Walking);
                return;
            }

            if (actionState == ActionState.Attacking)
            {
                if (Time.time < stateEndTime)
                {
                    path.Clear();
                    return;
                }

                SetActionState(ActionState.Walking);
            }

            if (actionState == ActionState.Aiming)
            {
                if (distance > attackRange)
                {
                    SetActionState(ActionState.Walking);
                }
                else
                {
                    path.Clear();
                    if (Time.time >= stateEndTime)
                    {
                        PerformAttack();
                    }

                    return;
                }
            }

            if (distance <= attackRange)
            {
                path.Clear();
                if (Time.time >= nextAttackTime)
                {
                    BeginAiming();
                }

                return;
            }

            if (distance <= ResolveStoppingDistance())
            {
                path.Clear();
                return;
            }

            FollowTarget();
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            playerLife = target != null ? target.GetComponentInParent<PlayerLifeRespawnBridge>() : null;
            hammerController = target != null ? target.GetComponentInParent<HammerOrbitThrowController>() : null;
            path.Clear();
            SetActionState(ActionState.Walking);
        }

        private bool ResolveTarget()
        {
            if (target != null)
            {
                playerLife = playerLife != null ? playerLife : target.GetComponentInParent<PlayerLifeRespawnBridge>();
                hammerController = hammerController != null
                    ? hammerController
                    : target.GetComponentInParent<HammerOrbitThrowController>();
                return playerLife != null;
            }

            playerLife = FindFirstObjectByType<PlayerLifeRespawnBridge>();
            target = playerLife != null ? playerLife.transform : null;
            hammerController = target != null ? target.GetComponentInParent<HammerOrbitThrowController>() : null;
            return target != null;
        }

        private float ResolveMinimumDistance()
        {
            return hammerController != null ? hammerController.OrbitRadius : minimumDistance;
        }

        private float ResolveStoppingDistance()
        {
            return attack is EnemyProjectileAttack2D ? attackRange : ResolveMinimumDistance();
        }

        private void FollowTarget()
        {
            if (HasClearPath(body.position, target.position))
            {
                path.Clear();
                MoveTowards(target.position);
                return;
            }

            if (Time.time >= nextPathTime)
            {
                nextPathTime = Time.time + repathInterval;
                path.Clear();
                path.AddRange(GridPathfinder2D.FindPath(
                    body.position,
                    target.position,
                    pathCellSize,
                    maximumVisitedNodes,
                    IsBlocked));
                pathIndex = 0;
            }

            while (pathIndex < path.Count && Vector2.Distance(body.position, path[pathIndex]) <= pathCellSize * 0.35f)
            {
                pathIndex++;
            }

            if (pathIndex < path.Count)
            {
                MoveTowards(path[pathIndex]);
            }
        }

        private void MoveTowards(Vector2 point)
        {
            var direction = point - body.position;
            if (direction.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            var maximumStep = movementSpeed * Time.fixedDeltaTime;
            if (target != null)
            {
                var distanceToTarget = Vector2.Distance(body.position, target.position);
                maximumStep = Mathf.Min(maximumStep, Mathf.Max(0f, distanceToTarget - ResolveStoppingDistance()));
            }

            if (maximumStep <= 0f)
            {
                return;
            }

            direction.Normalize();
            body.MovePosition(body.position + direction * maximumStep);
        }

        private void Face(Vector2 direction)
        {
            facingDirection = direction;
            var scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x);
            transform.localScale = scale;
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }

        private void BeginAiming()
        {
            if (attack == null)
            {
                return;
            }

            SetActionState(ActionState.Aiming);
            stateEndTime = Time.time + aimDuration;
            if (aimDuration <= 0f)
            {
                PerformAttack();
            }
        }

        private void PerformAttack()
        {
            if (attack.TryAttack(target, playerLife, facingDirection))
            {
                nextAttackTime = Time.time + attackCooldown;
                SetActionState(ActionState.Attacking);
                stateEndTime = Time.time + attackImageDuration;
            }
            else
            {
                SetActionState(ActionState.Walking);
            }
        }

        private void SetActionState(ActionState newState)
        {
            actionState = newState;
            if (stateRenderer == null)
            {
                return;
            }

            var sprite = newState switch
            {
                ActionState.Aiming => aimingSprite,
                ActionState.Attacking => attackingSprite,
                _ => walkingSprite
            };
            stateRenderer.sprite = sprite != null ? sprite : defaultSprite;
        }

        private bool HasClearPath(Vector2 from, Vector2 to)
        {
            var direction = to - from;
            var distance = direction.magnitude;
            if (distance <= 0.001f)
            {
                return true;
            }

            var hits = Physics2D.CircleCastAll(from, obstacleProbeRadius, direction / distance, distance, obstacleLayers);
            foreach (var hit in hits)
            {
                if (IsRelevantObstacle(hit.collider))
                {
                    return false;
                }
            }

            return true;
        }

        private bool IsBlocked(Vector2 point)
        {
            var filter = new ContactFilter2D();
            filter.SetLayerMask(obstacleLayers);
            filter.useTriggers = true;
            var count = Physics2D.OverlapCircle(point, obstacleProbeRadius, filter, obstacleBuffer);
            for (var i = 0; i < count; i++)
            {
                if (IsRelevantObstacle(obstacleBuffer[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsRelevantObstacle(Collider2D candidate)
        {
            if (candidate == null || candidate.isTrigger || candidate.transform.IsChildOf(transform) ||
                transform.IsChildOf(candidate.transform))
            {
                return false;
            }

            if (target != null && (candidate.transform.IsChildOf(target) || target.IsChildOf(candidate.transform)))
            {
                return false;
            }

            return candidate.GetComponentInParent<EnemyBrain2D>() == null;
        }

        private void OnValidate()
        {
            pursuitRange = Mathf.Max(0f, pursuitRange);
            attackRange = Mathf.Clamp(attackRange, 0f, pursuitRange);
            minimumDistance = Mathf.Clamp(minimumDistance, 0f, pursuitRange);
            movementSpeed = Mathf.Max(0f, movementSpeed);
            pathCellSize = Mathf.Max(0.1f, pathCellSize);
            obstacleProbeRadius = Mathf.Max(0.05f, obstacleProbeRadius);
            maximumVisitedNodes = Mathf.Max(8, maximumVisitedNodes);
            repathInterval = Mathf.Max(0.05f, repathInterval);
            attackCooldown = Mathf.Max(0f, attackCooldown);
            aimDuration = Mathf.Max(0f, aimDuration);
            attackImageDuration = Mathf.Max(0f, attackImageDuration);
        }
    }
}
