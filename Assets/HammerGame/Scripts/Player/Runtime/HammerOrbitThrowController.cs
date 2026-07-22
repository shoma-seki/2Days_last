using System.Collections;
using System.Collections.Generic;
using HammerGame.Core.Damage;
using HammerGame.Core.Events;
using HammerGame.Core.Flow;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace HammerGame.Player
{
    public sealed class HammerOrbitThrowController : MonoBehaviour
    {
        [Header("参照（通常は変更不要）")]
        [SerializeField, Tooltip("ハンマーが周回する中心位置です。未設定の場合はPlayer自身の位置を使います。")]
        private Transform orbitAnchor;
        [SerializeField, Tooltip("周回・投擲させるハンマーのRigidbody2Dです。")]
        private Rigidbody2D hammerBody;
        [SerializeField, Tooltip("ハンマー画像を表示するSprite Rendererです。未設定時はHammerのRigidbody2Dから取得します。")]
        private SpriteRenderer hammerRenderer;
        [SerializeField, Tooltip("敵や障害物との接触判定に使うハンマーのCollider2Dです。")]
        private Collider2D hammerCollider;
        [SerializeField, Tooltip("プレイヤーとハンマーを結ぶ紐を描画するLine Rendererです。")]
        private LineRenderer tetherRenderer;
        [SerializeField, Tooltip("紐と障害物の接触判定に使うEdge Collider 2Dです。")]
        private EdgeCollider2D tetherCollider;
        [SerializeField, Tooltip("投擲方向の取得に使うPlayer Movement 2Dです。未設定の場合は同じオブジェクトから自動取得します。")]
        private PlayerMovement2D movement;
        [SerializeField, Tooltip("ハンマー投擲に使用するInput Systemのアクションです。未設定の場合はSpaceキーを使います。")]
        private InputActionReference throwAction;

        [Header("ハンマーの回転")]
        [SerializeField, Min(0.01f), Tooltip("プレイヤー中心からハンマーまでの周回半径です。")]
        private float orbitRadius = 1.5f;
        [SerializeField, Min(0f), Tooltip("周回開始時と、投擲から戻った直後の回転速度（度/秒）です。")]
        private float initialSpinSpeed = 90f;
        [SerializeField, Min(0f), Tooltip("周回中に1秒ごとに増加する回転速度です。")]
        private float spinAcceleration = 45f;
        [SerializeField, Min(0f), Tooltip("ハンマーの回転速度の上限です。")]
        private float maximumSpinSpeed = 540f;
        [SerializeField, Min(0f), Tooltip("強化攻撃になる回転速度です。この速度以上では基本ダメージが2倍になります。")]
        private float poweredDamageThreshold = 360f;

        [Header("ハンマー画像")]
        [SerializeField, Tooltip("通常時に表示するハンマー画像です。未設定時は開始時の画像を使用します。")]
        private Sprite normalHammerSprite;
        [SerializeField, Tooltip("一定以上の回転速度で表示するハンマー画像です。未設定時は通常画像のままです。")]
        private Sprite fastHammerSprite;
        [SerializeField, Min(0f), Tooltip("高速回転用の画像へ切り替える回転速度（度/秒）です。")]
        private float spriteSwitchSpinSpeed = 250f;

        [Header("紐の表示")]
        [Tooltip("プレイヤー側の中心から紐の開始地点まで空ける距離です。")]
        [SerializeField, Min(0f)] private float tetherStartOffset;

        [Header("投擲設定")]
        [SerializeField, Tooltip("通常の投擲に使用する飛距離・速度・停止条件です。")]
        private HammerThrowProfile normalThrow = new HammerThrowProfile();
        [SerializeField, Tooltip("ボス向け投擲に使用する飛距離・速度・停止条件です。")]
        private HammerThrowProfile bossThrow = new HammerThrowProfile();
        [SerializeField, Min(0f), Tooltip("敵を1体倒すごとに次の投擲距離へ加算する距離です。投擲時と死亡時にリセットされます。")]
        private float throwDistanceGainPerDefeat = 1f;
        [SerializeField, Tooltip("有効にすると通常設定ではなくボス向け投擲設定を使用します。通常はゲーム進行側から切り替えます。")]
        private bool useBossThrowProfile;
        [SerializeField, Min(0f), Tooltip("着弾・爆発してからハンマーが周回状態へ戻るまでの待ち時間（秒）です。")]
        private float returnDelay = 0.25f;

        [Header("衝突とダメージ")]
        [SerializeField, Tooltip("ハンマーまたは紐が接触したとき、障害物として扱うレイヤーです。")]
        private LayerMask obstacleLayers;
        [SerializeField, Min(0f), Tooltip("ハンマーが敵へ与える基本ダメージです。強化回転時は2倍になります。")]
        private float baseDamage = 10f;
        [SerializeField, Tooltip("ダメージ原因を識別するための内部文字列です。特別な連携を追加しない限り変更不要です。")]
        private string damageKind = "hammer";

        [Header("Explosion")]
        [SerializeField, Min(0.01f), Tooltip("Time before an unthrown hammer explodes and kills the player.")]
        private float fuseDurationSeconds = 10f;
        [SerializeField, Min(0f), Tooltip("Seconds removed from the fuse when the orbiting hammer hits a wall.")]
        private float wallHitFusePenaltySeconds = 2f;
        [SerializeField, Min(0.01f), Tooltip("Radius used to defeat enemies around the landing point.")]
        private float explosionRadius = 3f;
        [SerializeField, Tooltip("Layers searched for enemies when the hammer explodes.")]
        private LayerMask explosionTargetLayers = ~0;
        [SerializeField, Tooltip("Damage kind sent by the landing explosion.")]
        private string explosionDamageKind = "hammer-explosion";

        [Header("イベント")]
        [SerializeField, Tooltip("投擲開始・解放・着弾・爆発などを他システムへ通知するイベントアセットです。")]
        private HammerThrowEventChannel throwEvents;
        [SerializeField, Tooltip("爆発位置を引数として呼ばれるUnityEventです。パーティクルや効果音の再生に使用できます。")]
        private UnityEvent<Vector2> explosionVisual = new UnityEvent<Vector2>();

        private readonly HashSet<Collider2D> damagedColliders = new HashSet<Collider2D>();
        private readonly Dictionary<Collider2D, float> obstacleBounceTimes = new Dictionary<Collider2D, float>();
        private readonly Dictionary<Collider2D, float> hammerWallHitTimes = new Dictionary<Collider2D, float>();
        private const float WallContactDebounceSeconds = 0.2f;
        private HammerMotionModel model;
        private HammerFuseTimer fuseTimer;
        private Rigidbody2D playerBody;
        private PlayerLifeRespawnBridge playerLife;
        private Coroutine returnRoutine;
        private bool keyboardThrowWasPressed;

        public HammerMotionState State => model?.State ?? HammerMotionState.Orbiting;
        public float SpinSpeed => model?.SpinSpeed ?? 0f;
        public float AccumulatedThrowDistanceBonus => model?.AccumulatedThrowDistanceBonus ?? 0f;
        public bool IsPowered => model != null && model.IsPowered;
        public float RemainingFuseSeconds => fuseTimer?.RemainingSeconds ?? Mathf.Max(0.01f, fuseDurationSeconds);
        public bool IsFuseArmed => fuseTimer != null && fuseTimer.IsArmed && State == HammerMotionState.Orbiting;

        private Transform Anchor => orbitAnchor != null ? orbitAnchor : transform;
        private HammerThrowProfile ActiveProfile => useBossThrowProfile ? bossThrow : normalThrow;

        private void Awake()
        {
            model = new HammerMotionModel(initialSpinSpeed, spinAcceleration, maximumSpinSpeed, poweredDamageThreshold);
            fuseTimer = new HammerFuseTimer(fuseDurationSeconds);
            movement = movement != null ? movement : GetComponent<PlayerMovement2D>();
            playerBody = GetComponent<Rigidbody2D>();
            playerLife = GetComponent<PlayerLifeRespawnBridge>();
            hammerRenderer = hammerRenderer != null
                ? hammerRenderer
                : hammerBody != null ? hammerBody.GetComponent<SpriteRenderer>() : null;
            if (normalHammerSprite == null && hammerRenderer != null)
            {
                normalHammerSprite = hammerRenderer.sprite;
            }
            var fuseDisplay = GetComponent<HammerFuseCountdownDisplay>();
            if (fuseDisplay == null)
            {
                fuseDisplay = gameObject.AddComponent<HammerFuseCountdownDisplay>();
            }
            fuseDisplay.Bind(this);
            ConfigurePhysicsReferences();
            UpdateOrbitPosition();
            UpdateHammerSprite();
            UpdateTetherCollider();
            UpdateTetherRenderer();
        }

        private void OnEnable()
        {
            throwAction?.action.Enable();
        }

        private void OnDisable()
        {
            throwAction?.action.Disable();
            obstacleBounceTimes.Clear();
            hammerWallHitTimes.Clear();
            if (returnRoutine != null)
            {
                StopCoroutine(returnRoutine);
                returnRoutine = null;
            }
        }

        private void Update()
        {
            if (model.State == HammerMotionState.Orbiting && fuseTimer.Tick(Time.deltaTime))
            {
                DetonateHeldHammer();
                return;
            }

            if (ReadThrowPressed())
            {
                TryThrow(movement != null ? movement.FacingDirection : Vector2.right);
            }
        }

        private void LateUpdate()
        {
            // Rigidbody2D interpolation updates the rendered Transform after the
            // physics step. Following that pose here prevents the line from
            // visibly trailing the hammer between FixedUpdate calls.
            UpdateTetherRenderer();
        }

        private void FixedUpdate()
        {
            if (model.State == HammerMotionState.Orbiting)
            {
                model.TickOrbit(Time.fixedDeltaTime);
                UpdateOrbitPosition();
            }
            else if (model.State == HammerMotionState.Flying)
            {
                var distance = model.TickFlight(Time.fixedDeltaTime, ActiveProfile);
                hammerBody.MovePosition(hammerBody.position + model.ThrowDirection * distance);
                if (model.State == HammerMotionState.Landed)
                {
                    ExplodeAndReturn(hammerBody.position);
                }
            }

            UpdateHammerSprite();
            UpdateTetherCollider();
        }

        public bool TryThrow(Vector2 direction)
        {
            if (!model.StartThrow(direction, ActiveProfile))
            {
                return false;
            }

            ResetRotationSpeed();
            fuseTimer.Disarm();
            damagedColliders.Clear();
            UpdateTetherCollider();
            UpdateTetherRenderer();
            RaiseThrowEvent(HammerThrowPhase.Started, Anchor.position);
            RaiseThrowEvent(HammerThrowPhase.Released, hammerBody.position);
            return true;
        }

        public void SetBossThrowProfile(bool enabled)
        {
            useBossThrowProfile = enabled;
        }

        public void RedirectActiveThrow(Vector2 direction)
        {
            model?.RedirectThrow(direction);
        }

        public void ResetRotationSpeed()
        {
            model?.ResetSpinSpeed();
            if (playerBody != null)
            {
                playerBody.angularVelocity = 0f;
            }

            if (hammerBody != null)
            {
                hammerBody.angularVelocity = 0f;
            }

            UpdateHammerSprite();
        }

        public void ResetAfterDeath()
        {
            ResetRotationSpeed();
            model?.ResetThrowDistanceBonus();
            ResetFuse();
        }

        public void HandleContact(HammerContactPart part, Collider2D other, Vector2 point)
        {
            if (other == null || other == hammerCollider || other == tetherCollider)
            {
                return;
            }

            if (other.transform == transform || other.transform.IsChildOf(transform))
            {
                return;
            }

            if (part == HammerContactPart.Hammer && model.State != HammerMotionState.Landed && TryDamage(other, point))
            {
                return;
            }

            if (IsInLayerMask(other.gameObject.layer, obstacleLayers))
            {
                // MovePosition can briefly separate and overlap a trigger again
                // while the hammer is leaving a wall. Debounce by collider so
                // those rapid re-entry callbacks do not undo the first bounce.
                var shouldBounce = TryRegisterWallContact(obstacleBounceTimes, other);
                var shouldApplyHammerPenalty = part == HammerContactPart.Hammer &&
                    TryRegisterWallContact(hammerWallHitTimes, other);
                if (model.State == HammerMotionState.Orbiting && shouldBounce)
                {
                    model.ReverseOrbit();
                }

                if (model.State == HammerMotionState.Orbiting && shouldApplyHammerPenalty &&
                    fuseTimer.Shorten(wallHitFusePenaltySeconds))
                {
                    DetonateHeldHammer();
                    return;
                }

                if (model.State == HammerMotionState.Flying && ActiveProfile.StopOnObstacle && model.Land())
                {
                    RaiseThrowEvent(HammerThrowPhase.Impacted, point);
                    ExplodeAndReturn(point);
                }
                return;
            }
        }

        public void HandleContactExit(HammerContactPart part, Collider2D other)
        {
            if (part == HammerContactPart.Hammer && other != null)
            {
                damagedColliders.Remove(other);
            }
        }

        private static bool TryRegisterWallContact(Dictionary<Collider2D, float> contactTimes, Collider2D other)
        {
            var now = Time.time;
            if (contactTimes.TryGetValue(other, out var lastContactTime) &&
                now - lastContactTime < WallContactDebounceSeconds)
            {
                return false;
            }

            contactTimes[other] = now;
            return true;
        }

        private bool TryDamage(Collider2D other, Vector2 point)
        {
            var receiver = other.GetComponentInParent<IDamageReceiver>();
            if (receiver == null || !receiver.CanReceiveDamage)
            {
                return false;
            }

            if (!damagedColliders.Add(other))
            {
                return true;
            }

            var damage = new DamageInfo(baseDamage * model.DamageMultiplier, gameObject, point, GetImpactDirection(), damageKind);
            var result = receiver.ReceiveDamage(damage);
            if (!result.Accepted)
            {
                damagedColliders.Remove(other);
                return false;
            }

            Debug.Log(
                $"[HammerDamage] {other.name} に {result.AppliedAmount:0.##} ダメージ" +
                (result.Defeated ? "（撃破）" : string.Empty),
                this);

            var feedbackStrength = Mathf.Clamp(
                Mathf.Sqrt(result.AppliedAmount / Mathf.Max(baseDamage, 0.01f)),
                0.75f,
                1.5f);
            DamageFeedback.RaiseHammerHit(point, feedbackStrength);

            if (result.Defeated)
            {
                model.AddDefeatDistanceBonus(throwDistanceGainPerDefeat);
            }

            // Orbiting hits deal damage and feedback without ending the orbit.
            if (model.State != HammerMotionState.Flying)
            {
                return true;
            }

            RaiseThrowEvent(HammerThrowPhase.Impacted, point);
            if (!ActiveProfile.StopOnDamageHit || model.Land())
            {
                ExplodeAndReturn(point);
            }

            return true;
        }

        private Vector2 GetImpactDirection()
        {
            if (model.State == HammerMotionState.Flying)
            {
                return model.ThrowDirection;
            }

            if (hammerBody != null)
            {
                var radialDirection = hammerBody.position - (Vector2)Anchor.position;
                if (radialDirection.sqrMagnitude > 0.0001f)
                {
                    var tangent = new Vector2(-radialDirection.y, radialDirection.x) * model.OrbitDirection;
                    return tangent.normalized;
                }
            }

            return model.ThrowDirection.sqrMagnitude > 0.0001f ? model.ThrowDirection : Vector2.right;
        }

        private void ExplodeAndReturn(Vector2 point)
        {
            if (returnRoutine != null)
            {
                return;
            }

            RaiseThrowEvent(HammerThrowPhase.Exploded, point);
            DamageExplosion(point);
            explosionVisual?.Invoke(point);
            returnRoutine = StartCoroutine(ReturnToOrbit());
        }

        private void DetonateHeldHammer()
        {
            var point = (Vector2)Anchor.position;
            RaiseThrowEvent(HammerThrowPhase.Exploded, point);
            DamageExplosion(point);
            explosionVisual?.Invoke(point);

            playerLife = playerLife != null ? playerLife : GetComponent<PlayerLifeRespawnBridge>();
            playerLife?.Kill(new DamageInfo(float.MaxValue, gameObject, point, Vector2.zero, explosionDamageKind));
        }

        private int DamageExplosion(Vector2 point)
        {
            var hitColliders = Physics2D.OverlapCircleAll(point, Mathf.Max(0.01f, explosionRadius), explosionTargetLayers);
            var damagedReceivers = new HashSet<IDamageReceiver>();
            var defeatedCount = 0;

            foreach (var hitCollider in hitColliders)
            {
                if (hitCollider == null || hitCollider.transform == transform || hitCollider.transform.IsChildOf(transform))
                {
                    continue;
                }

                var receiver = hitCollider.GetComponentInParent<IDamageReceiver>();
                if (receiver == null || !receiver.CanReceiveDamage || !damagedReceivers.Add(receiver))
                {
                    continue;
                }

                var direction = (Vector2)hitCollider.bounds.center - point;
                var result = receiver.ReceiveDamage(new DamageInfo(
                    float.MaxValue,
                    gameObject,
                    point,
                    direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.up,
                    explosionDamageKind));
                if (result.Defeated)
                {
                    defeatedCount++;
                    model.AddDefeatDistanceBonus(throwDistanceGainPerDefeat);
                }
            }

            if (defeatedCount > 0)
            {
                DamageFeedback.RaiseHammerHit(point, 1.5f);
            }

            return defeatedCount;
        }

        private IEnumerator ReturnToOrbit()
        {
            if (returnDelay > 0f)
            {
                yield return new WaitForSeconds(returnDelay);
            }

            model.ResetToOrbit(model.OrbitAngleDegrees);
            ResetFuse();
            damagedColliders.Clear();
            UpdateOrbitPosition();
            UpdateHammerSprite();
            UpdateTetherCollider();
            UpdateTetherRenderer();
            returnRoutine = null;
        }

        private void ResetFuse()
        {
            fuseTimer?.Reset(fuseDurationSeconds);
        }

        private void RaiseThrowEvent(HammerThrowPhase phase, Vector2 position)
        {
            throwEvents?.Raise(new HammerThrowEvent(
                phase,
                gameObject,
                position,
                model.ThrowDirection,
                model.State == HammerMotionState.Orbiting ? model.SpinSpeed : model.ThrowSpinSpeed,
                model.TargetDistance,
                useBossThrowProfile));
        }

        private void UpdateOrbitPosition()
        {
            if (hammerBody == null)
            {
                return;
            }

            var radians = model.OrbitAngleDegrees * Mathf.Deg2Rad;
            var offset = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * orbitRadius;
            hammerBody.MovePosition((Vector2)Anchor.position + offset);
            hammerBody.MoveRotation(model.OrbitFacingAngleDegrees);
            playerBody?.MoveRotation(model.OrbitAngleDegrees);
        }

        private void UpdateHammerSprite()
        {
            if (hammerRenderer == null)
            {
                return;
            }

            var spinSpeed = model.State == HammerMotionState.Orbiting
                ? model.SpinSpeed
                : model.ThrowSpinSpeed;
            var useFastSprite = fastHammerSprite != null && spinSpeed >= spriteSwitchSpinSpeed;
            hammerRenderer.sprite = useFastSprite ? fastHammerSprite : normalHammerSprite;
        }

        private void UpdateTetherRenderer()
        {
            if (hammerBody == null || tetherRenderer == null)
            {
                return;
            }

            var anchorPosition = (Vector2)Anchor.position;
            var end = (Vector2)hammerBody.transform.position;
            var start = Vector2.MoveTowards(anchorPosition, end, Mathf.Max(0f, tetherStartOffset));
            tetherRenderer.enabled = model.State == HammerMotionState.Orbiting;
            tetherRenderer.useWorldSpace = true;
            tetherRenderer.positionCount = 2;
            tetherRenderer.SetPosition(0, start);
            tetherRenderer.SetPosition(1, end);
        }

        private void UpdateTetherCollider()
        {
            if (hammerBody == null || tetherCollider == null)
            {
                return;
            }

            var anchorPosition = (Vector2)Anchor.position;
            var end = hammerBody.position;
            var start = Vector2.MoveTowards(anchorPosition, end, Mathf.Max(0f, tetherStartOffset));
            tetherCollider.points = new[]
            {
                (Vector2)tetherCollider.transform.InverseTransformPoint(start),
                (Vector2)tetherCollider.transform.InverseTransformPoint(end)
            };
        }

        private void ConfigurePhysicsReferences()
        {
            if (hammerBody != null)
            {
                hammerBody.bodyType = RigidbodyType2D.Kinematic;
                hammerBody.gravityScale = 0f;
                hammerBody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                // Enemies are also driven as kinematic bodies. Without full
                // kinematic contacts Unity does not emit trigger callbacks for
                // the hammer/enemy pair, so HammerContactRelay never sees hits.
                hammerBody.useFullKinematicContacts = true;
            }

            if (hammerCollider != null)
            {
                hammerCollider.isTrigger = true;
            }

            if (tetherCollider != null)
            {
                tetherCollider.isTrigger = true;
                if (tetherCollider.attachedRigidbody != null)
                {
                    tetherCollider.attachedRigidbody.useFullKinematicContacts = true;
                }
            }
        }

        private bool ReadThrowPressed()
        {
            if (throwAction != null)
            {
                return throwAction.action.WasPressedThisFrame();
            }

            var keyboard = Keyboard.current;
            var pressed = keyboard != null && keyboard.spaceKey.isPressed;
            var justPressed = pressed && !keyboardThrowWasPressed;
            keyboardThrowWasPressed = pressed;
            return justPressed;
        }

        private void OnValidate()
        {
            fuseDurationSeconds = Mathf.Max(0.01f, fuseDurationSeconds);
            wallHitFusePenaltySeconds = Mathf.Max(0f, wallHitFusePenaltySeconds);
            explosionRadius = Mathf.Max(0.01f, explosionRadius);
            spriteSwitchSpinSpeed = Mathf.Max(0f, spriteSwitchSpinSpeed);
        }

        private void OnDrawGizmosSelected()
        {
            if (hammerBody == null)
            {
                return;
            }

            Gizmos.color = new Color(1f, 0.25f, 0f, 0.35f);
            Gizmos.DrawWireSphere(hammerBody.position, Mathf.Max(0.01f, explosionRadius));
        }

        private static bool IsInLayerMask(int layer, LayerMask mask)
        {
            return (mask.value & (1 << layer)) != 0;
        }
    }
}
