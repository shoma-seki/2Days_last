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
        [SerializeField, Min(1), Tooltip("ハンマーの回転速度が1段階上がるごとに必要な、現在ステージの敵撃破数です。この撃破数ごとに上限まで繰り返し速度が上がり、死亡時とステージクリア時にリセットされます。")]
        private int requiredDefeatsForSpinIncrease = 3;
        [SerializeField, Min(0f), Tooltip("必要撃破数に到達するたびに増加する回転速度（度/秒）です。")]
        private float spinSpeedIncrease = 45f;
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

        [Header("ホーミング")]
        [SerializeField, Tooltip("有効にすると、投げたハンマーが投擲時に近くの敵を捕捉して追尾します。")]
        private bool enableHoming = true;
        [SerializeField, Min(0.01f), Tooltip("投擲時にホーミング対象を探す半径です。ハンマーの位置を中心に検索します。")]
        private float homingSearchRadius = 6f;
        [SerializeField, Min(0f), Tooltip("ホーミング中に1秒あたり方向転換できる最大角度です。0にすると対象へ即座に向きます。")]
        private float homingTurnSpeed = 360f;
        [SerializeField, Tooltip("ホーミング対象となる敵を検索するレイヤーです。")]
        private LayerMask homingTargetLayers = ~0;

        [Header("衝突とダメージ")]
        [SerializeField, Tooltip("ハンマーまたは紐が接触したとき、障害物として扱うレイヤーです。")]
        private LayerMask obstacleLayers;
        [SerializeField, Min(0f), Tooltip("ハンマーが敵へ与える基本ダメージです。強化回転時は2倍になります。")]
        private float baseDamage = 10f;
        [SerializeField, Tooltip("ダメージ原因を識別するための内部文字列です。特別な連携を追加しない限り変更不要です。")]
        private string damageKind = "hammer";

        [Header("爆発")]
        [SerializeField, Tooltip("有効な場合、手持ち中のハンマーの導火線が進み、時間切れで爆発します。タイトル画面などでは無効にしてください。")]
        private bool enableHeldFuse = true;
        [SerializeField, InspectorName("爆発するまでの秒数"), Min(0.01f),
         Tooltip("投げていないハンマーが爆発し、プレイヤーが死亡するまでの時間（秒）です。カウントダウンUIにも反映されます。")]
        private float fuseDurationSeconds = 10f;
        [SerializeField, Min(0f), Tooltip("敵を1体倒したときに、爆発までの残り時間を回復する秒数です。残り時間は爆発するまでの秒数を超えません。")]
        private float fuseRecoverySecondsPerDefeat = 2f;
        [SerializeField, Min(0f), Tooltip("周回中のハンマーが壁に当たったとき、爆発までの残り時間から減らす秒数です。")]
        private float wallHitFusePenaltySeconds = 2f;
        [SerializeField, Min(0.01f), Tooltip("着地点の周囲にいる敵を倒す爆発の半径です。")]
        private float explosionRadius = 3f;
        [SerializeField, Tooltip("ハンマーの爆発時に敵を検索するレイヤーです。")]
        private LayerMask explosionTargetLayers = ~0;
        [SerializeField, Tooltip("着弾時の爆発から送信するダメージ種別です。")]
        private string explosionDamageKind = "hammer-explosion";

        [Header("イベント")]
        [SerializeField, Tooltip("投擲開始・解放・着弾・爆発などを他システムへ通知するイベントアセットです。")]
        private HammerThrowEventChannel throwEvents;
        [SerializeField, Tooltip("爆発位置を引数として呼ばれるUnityEventです。パーティクルや効果音の再生に使用できます。")]
        private UnityEvent<Vector2> explosionVisual = new UnityEvent<Vector2>();

        [Header("爆発エフェクト")]
        [SerializeField, Tooltip("ハンマーの爆発位置に生成するエフェクトPrefabです。未設定の場合は生成しません。")]
        private GameObject explosionEffectPrefab;
        [SerializeField, Min(0f), Tooltip("生成した爆発エフェクトを自動で破棄するまでの時間（秒）です。0の場合は自動破棄しません。")]
        private float explosionEffectLifetime = 3f;

        [Header("効果音")]
        [SerializeField, Tooltip("通常速度でハンマーが回転している間にループ再生する音です。")]
        private AudioClip normalRotationClip;
        [SerializeField, Tooltip("高速状態でハンマーが回転している間にループ再生する音です。")]
        private AudioClip fastRotationClip;
        [SerializeField, Tooltip("壁との接触でハンマーの回転方向が切り替わったときに再生する音です。")]
        private AudioClip rotationChangedClip;
        [SerializeField, Tooltip("ハンマーが爆発した位置で再生する音です。")]
        private AudioClip explosionClip;
        [SerializeField, Tooltip("ハンマー回転音を再生するAudioSourceです。未設定時は自動作成します。")]
        private AudioSource rotationAudioSource;
        [SerializeField, Tooltip("回転切替音と爆発音を再生するAudioSourceです。未設定時は自動作成します。")]
        private AudioSource effectAudioSource;

        private readonly HashSet<Collider2D> damagedColliders = new HashSet<Collider2D>();
        private const float WallContactDebounceSeconds = 0.2f;
        private float lastObstacleBounceTime;
        private float lastHammerWallHitTime;
        private bool hasObstacleBounceTime;
        private bool hasHammerWallHitTime;
        private HammerMotionModel model;
        private HammerFuseTimer fuseTimer;
        private Rigidbody2D playerBody;
        private PlayerLifeRespawnBridge playerLife;
        private Coroutine returnRoutine;
        private bool keyboardThrowWasPressed;
        private Transform homingTarget;
        private IDamageReceiver homingTargetReceiver;
        private System.Func<Vector2, bool> throwPermission;

        public HammerMotionState State => model?.State ?? HammerMotionState.Orbiting;
        public float OrbitRadius => Mathf.Max(0.01f, orbitRadius);
        public float SpinSpeed => model?.SpinSpeed ?? 0f;
        public float AccumulatedThrowDistanceBonus => model?.AccumulatedThrowDistanceBonus ?? 0f;
        public bool IsPowered => model != null && model.IsPowered;
        public float FuseDurationSeconds => Mathf.Max(0.01f, fuseDurationSeconds);
        public float RemainingFuseSeconds => fuseTimer?.RemainingSeconds ?? Mathf.Max(0.01f, fuseDurationSeconds);
        public bool IsFuseArmed => enableHeldFuse && fuseTimer != null && fuseTimer.IsArmed && State == HammerMotionState.Orbiting;

        private Transform Anchor => orbitAnchor != null ? orbitAnchor : transform;
        private HammerThrowProfile ActiveProfile => useBossThrowProfile ? bossThrow : normalThrow;

        private void Awake()
        {
            EnsureRuntimeState();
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
            ConfigureAudioSources();
            UpdateOrbitPosition();
            UpdateHammerSprite();
            UpdateRotationAudio();
            UpdateTetherCollider();
            UpdateTetherRenderer();
            UpdateVisualVisibility();
        }

        private void OnEnable()
        {
            EnsureRuntimeState();
            GameRunKillCounter.EnemyDefeated += OnEnemyDefeated;
            GameRunKillCounter.KillCountsChanged += RefreshSpinSpeedFromDefeats;
            RefreshSpinSpeedFromDefeats();
            if (model.State != HammerMotionState.Orbiting)
            {
                RestoreHammerToOrbit();
            }
            throwAction?.action.Enable();
            UpdateVisualVisibility();
        }

        private void OnDisable()
        {
            GameRunKillCounter.EnemyDefeated -= OnEnemyDefeated;
            GameRunKillCounter.KillCountsChanged -= RefreshSpinSpeedFromDefeats;
            throwAction?.action.Disable();
            rotationAudioSource?.Stop();
            keyboardThrowWasPressed = false;
            hasObstacleBounceTime = false;
            hasHammerWallHitTime = false;
            if (returnRoutine != null)
            {
                StopCoroutine(returnRoutine);
                returnRoutine = null;
            }

            if (model != null && model.State != HammerMotionState.Orbiting)
            {
                RestoreHammerToOrbit();
            }

            UpdateVisualVisibility();
        }

        private void Update()
        {
            EnsureRuntimeState();
            if (enableHeldFuse && model.State == HammerMotionState.Orbiting && fuseTimer.Tick(Time.deltaTime))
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
            UpdateVisualVisibility();
        }

        private void FixedUpdate()
        {
            EnsureRuntimeState();
            if (model.State == HammerMotionState.Orbiting)
            {
                RefreshSpinSpeedFromDefeats();
                model.TickOrbit(Time.fixedDeltaTime);
                UpdateOrbitPosition();
            }
            else if (model.State == HammerMotionState.Flying)
            {
                UpdateHomingDirection(Time.fixedDeltaTime);
                var distance = model.TickFlight(Time.fixedDeltaTime, ActiveProfile);
                hammerBody.MovePosition(hammerBody.position + model.ThrowDirection * distance);
                if (model.State == HammerMotionState.Landed)
                {
                    ExplodeAndReturn(hammerBody.position);
                }
            }

            UpdateHammerSprite();
            UpdateRotationAudio();
            UpdateTetherCollider();

            var currentSpinSpeed = model.State == HammerMotionState.Orbiting
                ? model.SpinSpeed
                : model.ThrowSpinSpeed;
            Debug.Log($"ハンマーのスピード: {currentSpinSpeed:F1} 度/秒", this);
        }

        private void EnsureRuntimeState()
        {
            model ??= new HammerMotionModel(initialSpinSpeed, spinSpeedIncrease, maximumSpinSpeed, poweredDamageThreshold);
            fuseTimer ??= new HammerFuseTimer(fuseDurationSeconds);
        }

        private void OnEnemyDefeated()
        {
            if (enableHeldFuse && model != null && model.State == HammerMotionState.Orbiting)
            {
                fuseTimer?.Recover(fuseRecoverySecondsPerDefeat, fuseDurationSeconds);
            }
        }

        private void RefreshSpinSpeedFromDefeats()
        {
            if (model == null)
            {
                return;
            }

            var speedIncreaseLevel = GameRunKillCounter.CurrentStageKills /
                Mathf.Max(1, requiredDefeatsForSpinIncrease);
            model.SetSpeedIncreaseLevel(speedIncreaseLevel);
        }

        public bool TryThrow(Vector2 direction)
        {
            if (throwPermission != null && !throwPermission(Anchor.position))
            {
                return false;
            }

            if (!model.StartThrow(direction, ActiveProfile))
            {
                return false;
            }

            ResetRotationSpeed();
            fuseTimer.Disarm();
            damagedColliders.Clear();
            AcquireHomingTarget();
            UpdateTetherCollider();
            UpdateTetherRenderer();
            RaiseThrowEvent(HammerThrowPhase.Started, Anchor.position);
            RaiseThrowEvent(HammerThrowPhase.Released, hammerBody.position);
            return true;
        }

        public void SetThrowPermission(System.Func<Vector2, bool> permission)
        {
            throwPermission = permission;
        }

        public void SetBossThrowProfile(bool enabled)
        {
            useBossThrowProfile = enabled;
        }

        public void RedirectActiveThrow(Vector2 direction)
        {
            ClearHomingTarget();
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
            if (returnRoutine != null)
            {
                StopCoroutine(returnRoutine);
                returnRoutine = null;
            }

            ResetRotationSpeed();
            model?.ResetThrowDistanceBonus();
            RestoreHammerToOrbit();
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

            if (IsInLayerMaskHierarchy(other.transform, obstacleLayers))
            {
                // ロープが壁を横切っただけでは、ハンマー本体が壁に当たったことにはしない。
                if (part != HammerContactPart.Hammer)
                {
                    return;
                }

                // 複数のWall Colliderへ同時接触しても、反転はハンマー全体で1回だけ行う。
                var shouldBounce = TryRegisterWallContact(ref hasObstacleBounceTime, ref lastObstacleBounceTime);
                var shouldApplyHammerPenalty =
                    TryRegisterWallContact(ref hasHammerWallHitTime, ref lastHammerWallHitTime);
                if (model.State == HammerMotionState.Orbiting && shouldBounce)
                {
                    model.ReverseOrbit();
                    PlayEffect(rotationChangedClip);
                }

                if (enableHeldFuse && model.State == HammerMotionState.Orbiting && shouldApplyHammerPenalty &&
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

            if (part == HammerContactPart.Hammer && model.State != HammerMotionState.Landed && TryDamage(other, point))
            {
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

        private static bool TryRegisterWallContact(ref bool hasContactTime, ref float lastContactTime)
        {
            var now = Time.time;
            if (hasContactTime && now - lastContactTime < WallContactDebounceSeconds)
            {
                return false;
            }

            hasContactTime = true;
            lastContactTime = now;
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

            var impactDirection = GetImpactDirection();
            var damage = new DamageInfo(baseDamage * model.DamageMultiplier, gameObject, point, impactDirection, damageKind);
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
            DamageFeedback.RaiseHammerHit(point, feedbackStrength, impactDirection);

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
            PlayEffect(explosionClip);
            DamageExplosion(point, model.ThrowDirection);
            SpawnExplosionEffect(point);
            explosionVisual?.Invoke(point);
            returnRoutine = StartCoroutine(ReturnToOrbit());
        }

        private void DetonateHeldHammer()
        {
            var point = (Vector2)Anchor.position;
            RaiseThrowEvent(HammerThrowPhase.Exploded, point);
            PlayEffect(explosionClip);
            DamageExplosion(point, GetImpactDirection());
            SpawnExplosionEffect(point);
            explosionVisual?.Invoke(point);

            playerLife = playerLife != null ? playerLife : GetComponent<PlayerLifeRespawnBridge>();
            playerLife?.Kill(new DamageInfo(float.MaxValue, gameObject, point, Vector2.zero, explosionDamageKind));
        }

        private void SpawnExplosionEffect(Vector2 point)
        {
            if (explosionEffectPrefab == null)
            {
                return;
            }

            var effectPosition = hammerBody != null ? hammerBody.position : point;
            var effect = Instantiate(explosionEffectPrefab, effectPosition, Quaternion.identity);
            if (explosionEffectLifetime > 0f)
            {
                Destroy(effect, explosionEffectLifetime);
            }
        }

        private int DamageExplosion(Vector2 point, Vector2 hammerDirection)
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
                DamageFeedback.RaiseHammerHit(point, 1.5f, hammerDirection);
            }

            return defeatedCount;
        }

        private IEnumerator ReturnToOrbit()
        {
            if (returnDelay > 0f)
            {
                yield return new WaitForSeconds(returnDelay);
            }

            RestoreHammerToOrbit();
            returnRoutine = null;
        }

        private void RestoreHammerToOrbit()
        {
            if (model == null)
            {
                return;
            }

            model.ResetToOrbit(model.OrbitAngleDegrees);
            ClearHomingTarget();
            ResetFuse();
            damagedColliders.Clear();
            hasObstacleBounceTime = false;
            hasHammerWallHitTime = false;

            if (hammerBody != null)
            {
                hammerBody.gameObject.SetActive(true);
                hammerBody.simulated = true;
            }
            if (hammerRenderer != null)
            {
                hammerRenderer.enabled = true;
            }
            if (hammerCollider != null)
            {
                hammerCollider.enabled = true;
            }

            UpdateOrbitPosition();
            UpdateHammerSprite();
            UpdateTetherCollider();
            UpdateTetherRenderer();
            UpdateVisualVisibility();
        }

        private void ResetFuse()
        {
            fuseTimer?.Reset(fuseDurationSeconds);
        }

        private void RaiseThrowEvent(HammerThrowPhase phase, Vector2 position)
        {
            throwEvents?.Raise(new HammerThrowEvent(
                phase,
                hammerBody != null ? hammerBody.gameObject : gameObject,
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

        private void ConfigureAudioSources()
        {
            if (rotationAudioSource == null)
            {
                rotationAudioSource = gameObject.AddComponent<AudioSource>();
            }
            rotationAudioSource.playOnAwake = false;
            rotationAudioSource.loop = true;

            if (effectAudioSource == null)
            {
                effectAudioSource = gameObject.AddComponent<AudioSource>();
            }
            effectAudioSource.playOnAwake = false;
            effectAudioSource.loop = false;
        }

        private void UpdateRotationAudio()
        {
            if (rotationAudioSource == null)
            {
                return;
            }

            var spinSpeed = model.State == HammerMotionState.Orbiting
                ? model.SpinSpeed
                : model.ThrowSpinSpeed;
            var clip = spinSpeed >= spriteSwitchSpinSpeed ? fastRotationClip : normalRotationClip;
            if (rotationAudioSource.clip == clip && rotationAudioSource.isPlaying)
            {
                return;
            }

            rotationAudioSource.Stop();
            rotationAudioSource.clip = clip;
            if (clip != null && isActiveAndEnabled)
            {
                rotationAudioSource.Play();
            }
        }

        private void PlayEffect(AudioClip clip)
        {
            if (clip != null && effectAudioSource != null)
            {
                effectAudioSource.PlayOneShot(clip);
            }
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
            tetherRenderer.useWorldSpace = true;
            tetherRenderer.positionCount = 2;
            tetherRenderer.SetPosition(0, start);
            tetherRenderer.SetPosition(1, end);
        }

        private void UpdateVisualVisibility()
        {
            var playerCanMove = isActiveAndEnabled && movement != null && movement.isActiveAndEnabled;
            if (playerCanMove)
            {
                playerLife = playerLife != null ? playerLife : GetComponent<PlayerLifeRespawnBridge>();
                playerCanMove = playerLife == null || playerLife.LifeCycle.IsAlive;
            }

            if (hammerRenderer != null)
            {
                hammerRenderer.enabled = playerCanMove;
            }
            if (tetherRenderer != null)
            {
                tetherRenderer.enabled = playerCanMove && model != null && model.State == HammerMotionState.Orbiting;
            }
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
            var actionPressed = throwAction != null && throwAction.action.WasPressedThisFrame();
            var gamepadPressed = Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame;

            var keyboard = Keyboard.current;
            var pressed = keyboard != null && keyboard.spaceKey.isPressed;
            var justPressed = pressed && !keyboardThrowWasPressed;
            keyboardThrowWasPressed = pressed;
            return actionPressed || gamepadPressed || justPressed;
        }

        private void OnValidate()
        {
            requiredDefeatsForSpinIncrease = Mathf.Max(1, requiredDefeatsForSpinIncrease);
            spinSpeedIncrease = Mathf.Max(0f, spinSpeedIncrease);
            fuseDurationSeconds = Mathf.Max(0.01f, fuseDurationSeconds);
            fuseRecoverySecondsPerDefeat = Mathf.Max(0f, fuseRecoverySecondsPerDefeat);
            wallHitFusePenaltySeconds = Mathf.Max(0f, wallHitFusePenaltySeconds);
            explosionRadius = Mathf.Max(0.01f, explosionRadius);
            spriteSwitchSpinSpeed = Mathf.Max(0f, spriteSwitchSpinSpeed);
            homingSearchRadius = Mathf.Max(0.01f, homingSearchRadius);
            homingTurnSpeed = Mathf.Max(0f, homingTurnSpeed);
        }

        private void OnDrawGizmosSelected()
        {
            if (hammerBody == null)
            {
                return;
            }

            Gizmos.color = new Color(1f, 0.25f, 0f, 0.35f);
            Gizmos.DrawWireSphere(hammerBody.position, Mathf.Max(0.01f, explosionRadius));

            if (enableHoming)
            {
                Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.35f);
                Gizmos.DrawWireSphere(hammerBody.position, Mathf.Max(0.01f, homingSearchRadius));
            }
        }

        private void AcquireHomingTarget()
        {
            ClearHomingTarget();
            if (!enableHoming || hammerBody == null)
            {
                return;
            }

            var origin = hammerBody.position;
            var nearestSqrDistance = float.PositiveInfinity;
            var candidates = Physics2D.OverlapCircleAll(origin, homingSearchRadius, homingTargetLayers);
            foreach (var candidate in candidates)
            {
                if (candidate == null || candidate == hammerCollider ||
                    candidate.transform == transform || candidate.transform.IsChildOf(transform))
                {
                    continue;
                }

                var receiver = candidate.GetComponentInParent<IDamageReceiver>();
                if (receiver == null || !receiver.CanReceiveDamage)
                {
                    continue;
                }

                var targetPoint = candidate.ClosestPoint(origin);
                var sqrDistance = (targetPoint - origin).sqrMagnitude;
                if (sqrDistance >= nearestSqrDistance)
                {
                    continue;
                }

                nearestSqrDistance = sqrDistance;
                homingTarget = candidate.transform;
                homingTargetReceiver = receiver;
            }

            if (homingTarget != null)
            {
                UpdateHomingDirection(0f);
            }
        }

        private void UpdateHomingDirection(float deltaTime)
        {
            if (!IsHomingTargetValid() || hammerBody == null)
            {
                ClearHomingTarget();
                return;
            }

            var toTarget = (Vector2)homingTarget.position - hammerBody.position;
            if (toTarget.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            var targetDirection = toTarget.normalized;
            var currentDirection = model.ThrowDirection;
            Vector2 nextDirection = homingTurnSpeed <= 0f || deltaTime <= 0f
                ? targetDirection
                : (Vector2)Vector3.RotateTowards(
                    currentDirection,
                    targetDirection,
                    homingTurnSpeed * Mathf.Deg2Rad * deltaTime,
                    0f);
            model.RedirectThrow(nextDirection);
        }

        private bool IsHomingTargetValid()
        {
            if (homingTarget == null || homingTargetReceiver == null)
            {
                return false;
            }

            if (homingTargetReceiver is Object receiverObject && receiverObject == null)
            {
                return false;
            }

            return homingTargetReceiver.CanReceiveDamage;
        }

        private void ClearHomingTarget()
        {
            homingTarget = null;
            homingTargetReceiver = null;
        }

        private static bool IsInLayerMask(int layer, LayerMask mask)
        {
            return (mask.value & (1 << layer)) != 0;
        }

        private static bool IsInLayerMaskHierarchy(Transform target, LayerMask mask)
        {
            // Colliderのレイヤーは自身または親から判断する。
            // 子階層の別オブジェクトがWallでも、接触したCollider自体を壁扱いしない。
            for (var current = target; current != null; current = current.parent)
            {
                if (IsInLayerMask(current.gameObject.layer, mask))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
