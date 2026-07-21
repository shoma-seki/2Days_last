using HammerGame.Core.Events;
using HammerGame.Core.Flow;
using HammerGame.Core.Damage;
using UnityEngine;

namespace HammerGame.Camera.Follow
{
    public enum CameraFollowSmoothing
    {
        SmoothDamp,
        Lerp
    }

    [DisallowMultipleComponent]
    public sealed class CameraRig2D : MonoBehaviour
    {
        [Header("追従対象")]
        [SerializeField, Tooltip("通常時にカメラが追従するプレイヤーのTransformです。")]
        private Transform playerTarget;
        [SerializeField, Tooltip("移動方向の先読み計算に使うプレイヤーのRigidbody2Dです。")]
        private Rigidbody2D playerBody;
        [SerializeField, Tooltip("ボス向け投擲中に追従するハンマーのTransformです。未設定時は投擲イベントのSourceを使用します。")]
        private Transform hammerTargetOverride;

        [Header("イベント参照")]
        [SerializeField, Tooltip("ハンマーの投擲状態を受信し、追従対象を切り替えるイベントです。")]
        private HammerThrowEventChannel hammerThrowEvents;
        [SerializeField, Tooltip("プレイヤー死亡時にカメラをプレイヤーへ戻すためのイベントです。")]
        private PlayerDeathEventChannel playerDeathEvents;
        [SerializeField, Tooltip("リスポーン開始時にカメラをプレイヤーへ戻すためのイベントです。")]
        private RespawnEventChannel respawnEvents;

        [Header("追従の滑らかさ")]
        [SerializeField, Tooltip("カメラ位置を補間する方式です。Smooth Dampは自然な減速、Lerpは一定割合で追従します。")]
        private CameraFollowSmoothing smoothing = CameraFollowSmoothing.SmoothDamp;
        [SerializeField, Min(0.001f), Tooltip("Smooth Damp使用時に目標位置へ近づくまでのおおよその時間（秒）です。")]
        private float smoothTime = 0.22f;
        [SerializeField, Min(0f), Tooltip("Lerp使用時の追従速度です。")]
        private float lerpSpeed = 7f;
        [SerializeField, Min(0f), Tooltip("Smooth Damp使用時のカメラ最大移動速度です。")]
        private float maximumSpeed = 100f;
        [SerializeField, Tooltip("追従対象からカメラ中心をずらす距離です。")]
        private Vector2 framingOffset;
        [SerializeField, Tooltip("有効にするとTime Scaleが0でもカメラ追従を更新します。")]
        private bool useUnscaledTime;

        [Header("プレイヤー進行方向の先読み")]
        [SerializeField, Min(0f), Tooltip("プレイヤーの進行方向へカメラを先行させる距離です。")]
        private float lookAheadDistance = 2.5f;
        [SerializeField, Min(0f), Tooltip("先読み位置が方向転換へ追従する速さです。")]
        private float lookAheadResponsiveness = 6f;
        [SerializeField, Min(0f), Tooltip("これ未満の移動速度では進行方向を更新しません。小さな揺れによる反転を防ぎます。")]
        private float directionSpeedThreshold = 0.05f;
        [SerializeField, Tooltip("有効にすると左右方向だけを先読みし、上下移動ではカメラをずらしません。")]
        private bool horizontalLookAheadOnly = true;

        [Header("ハンマーヒット演出")]
        [SerializeField, Min(0f), Tooltip("敵への命中時にゲームを停止する実時間（秒）です。")]
        private float hitStopDuration = 0.06f;
        [SerializeField, Min(0f), Tooltip("敵への命中時にカメラを揺らす実時間（秒）です。")]
        private float shakeDuration = 0.14f;
        [SerializeField, Min(0f), Tooltip("敵への命中時の画面シェイク最大幅です。")]
        private float shakeStrength = 0.22f;
        [SerializeField, Tooltip("ズーム演出を適用するカメラです。未設定時は子オブジェクトから自動取得します。")]
        private UnityEngine.Camera zoomCamera;
        [SerializeField, Min(0f), Tooltip("敵への命中時にズームして戻る実時間（秒）です。")]
        private float zoomDuration = 0.16f;
        [SerializeField, Min(0f), Tooltip("敵への命中時にカメラを寄せる量です。")]
        private float zoomAmount = 0.6f;

        private readonly CameraFollowState followState = new CameraFollowState();
        private Transform eventHammerTarget;
        private Vector3 smoothVelocity;
        private Vector2 smoothedLookAhead;
        private Vector2 lastPlayerPosition;
        private Vector2 lastTravelDirection;
        private bool hasLastPlayerPosition;
        private float hitStopRemaining;
        private float shakeRemaining;
        private float activeShakeDuration;
        private float timeScaleBeforeHitStop = 1f;
        private float currentShakeStrength;
        private Vector2 currentShakeOffset;
        private bool hitStopActive;
        private float zoomRemaining;
        private float activeZoomDuration;
        private float currentZoomStrength;
        private float zoomBaseSize;
        private bool zoomActive;

        public CameraFollowMode Mode => followState.Mode;
        public Transform PlayerTarget { get => playerTarget; set => playerTarget = value; }
        public Transform HammerTargetOverride { get => hammerTargetOverride; set => hammerTargetOverride = value; }

        private void OnEnable()
        {
            DamageFeedback.HammerHit += ApplyHammerHitFeedback;
            zoomCamera = zoomCamera != null
                ? zoomCamera
                : GetComponentInChildren<UnityEngine.Camera>(true);

            if (hammerThrowEvents != null)
            {
                hammerThrowEvents.Raised += OnHammerThrow;
            }

            if (playerDeathEvents != null)
            {
                playerDeathEvents.Raised += OnPlayerUnavailable;
            }

            if (respawnEvents != null)
            {
                respawnEvents.Raised += OnPlayerUnavailable;
            }

            ResetPlayerMotionSample();
        }

        private void OnDisable()
        {
            DamageFeedback.HammerHit -= ApplyHammerHitFeedback;
            RestoreTimeScale();
            transform.position -= (Vector3)currentShakeOffset;
            currentShakeOffset = Vector2.zero;
            shakeRemaining = 0f;
            RestoreZoom();

            if (hammerThrowEvents != null)
            {
                hammerThrowEvents.Raised -= OnHammerThrow;
            }

            if (playerDeathEvents != null)
            {
                playerDeathEvents.Raised -= OnPlayerUnavailable;
            }

            if (respawnEvents != null)
            {
                respawnEvents.Raised -= OnPlayerUnavailable;
            }
        }

        private void LateUpdate()
        {
            var unscaledDeltaTime = Time.unscaledDeltaTime;
            UpdateHitStop(unscaledDeltaTime);
            UpdateZoom(unscaledDeltaTime);

            var deltaTime = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            var cameraPosition = transform.position - (Vector3)currentShakeOffset;
            var followTarget = ResolveFollowTarget();
            if (deltaTime > 0f && followTarget != null)
            {
                var desired = followTarget.position + (Vector3)framingOffset;
                if (followState.Mode == CameraFollowMode.Player)
                {
                    desired += (Vector3)UpdateLookAhead(deltaTime);
                }

                desired.z = cameraPosition.z;
                cameraPosition = smoothing == CameraFollowSmoothing.SmoothDamp
                    ? Vector3.SmoothDamp(cameraPosition, desired, ref smoothVelocity, smoothTime, maximumSpeed, deltaTime)
                    : Vector3.Lerp(cameraPosition, desired, 1f - Mathf.Exp(-lerpSpeed * deltaTime));
            }

            currentShakeOffset = CalculateShakeOffset(unscaledDeltaTime);
            transform.position = cameraPosition + (Vector3)currentShakeOffset;
        }

        public void ApplyHammerHitFeedback(HammerHitFeedback feedback)
        {
            var strength = Mathf.Max(0f, feedback.Strength);
            if (hitStopDuration > 0f)
            {
                if (hitStopRemaining <= 0f)
                {
                    timeScaleBeforeHitStop = Time.timeScale;
                    Time.timeScale = 0f;
                    hitStopActive = true;
                }

                hitStopRemaining = Mathf.Max(hitStopRemaining, hitStopDuration);
            }

            if (shakeDuration > 0f && shakeStrength > 0f && strength > 0f)
            {
                activeShakeDuration = shakeDuration;
                shakeRemaining = Mathf.Max(shakeRemaining, shakeDuration);
                currentShakeStrength = Mathf.Max(currentShakeStrength, shakeStrength * strength);
            }

            if (zoomCamera != null && zoomCamera.orthographic &&
                zoomDuration > 0f && zoomAmount > 0f && strength > 0f)
            {
                if (!zoomActive)
                {
                    zoomBaseSize = zoomCamera.orthographicSize;
                    zoomActive = true;
                }

                activeZoomDuration = zoomDuration;
                zoomRemaining = Mathf.Max(zoomRemaining, zoomDuration);
                currentZoomStrength = Mathf.Max(currentZoomStrength, strength);
            }
        }

        private void UpdateHitStop(float unscaledDeltaTime)
        {
            if (!hitStopActive)
            {
                return;
            }

            hitStopRemaining = Mathf.Max(0f, hitStopRemaining - unscaledDeltaTime);
            if (hitStopRemaining <= 0f)
            {
                RestoreTimeScale();
            }
        }

        private void RestoreTimeScale()
        {
            if (!hitStopActive)
            {
                return;
            }

            Time.timeScale = timeScaleBeforeHitStop;
            hitStopRemaining = 0f;
            hitStopActive = false;
        }

        private Vector2 CalculateShakeOffset(float unscaledDeltaTime)
        {
            if (shakeRemaining <= 0f || activeShakeDuration <= 0f)
            {
                currentShakeStrength = 0f;
                return Vector2.zero;
            }

            shakeRemaining = Mathf.Max(0f, shakeRemaining - unscaledDeltaTime);
            var envelope = shakeRemaining / activeShakeDuration;
            var offset = Random.insideUnitCircle * (currentShakeStrength * envelope);
            if (shakeRemaining <= 0f)
            {
                currentShakeStrength = 0f;
            }

            return offset;
        }

        private void UpdateZoom(float unscaledDeltaTime)
        {
            if (!zoomActive || zoomCamera == null)
            {
                return;
            }

            if (zoomRemaining <= 0f || activeZoomDuration <= 0f)
            {
                RestoreZoom();
                return;
            }

            var envelope = zoomRemaining / activeZoomDuration;
            zoomCamera.orthographicSize = Mathf.Max(
                0.01f,
                zoomBaseSize - zoomAmount * currentZoomStrength * envelope);
            zoomRemaining = Mathf.Max(0f, zoomRemaining - unscaledDeltaTime);
            if (zoomRemaining <= 0f)
            {
                RestoreZoom();
            }
        }

        private void RestoreZoom()
        {
            if (zoomActive && zoomCamera != null)
            {
                zoomCamera.orthographicSize = zoomBaseSize;
            }

            zoomRemaining = 0f;
            currentZoomStrength = 0f;
            zoomActive = false;
        }

        public void ApplyThrowEvent(HammerThrowEvent throwEvent)
        {
            if (throwEvent.AimedAtBoss &&
                (throwEvent.Phase == HammerThrowPhase.Started || throwEvent.Phase == HammerThrowPhase.Released) &&
                throwEvent.Source != null)
            {
                eventHammerTarget = throwEvent.Source.transform;
            }

            followState.Apply(throwEvent);
            if (followState.Mode == CameraFollowMode.Player)
            {
                eventHammerTarget = null;
                ResetPlayerMotionSample();
            }
        }

        public void ReturnToPlayer()
        {
            followState.ResetToPlayer();
            eventHammerTarget = null;
            ResetPlayerMotionSample();
        }

        private Transform ResolveFollowTarget()
        {
            if (followState.Mode == CameraFollowMode.Hammer)
            {
                var hammer = hammerTargetOverride != null ? hammerTargetOverride : eventHammerTarget;
                if (hammer != null)
                {
                    return hammer;
                }
            }

            return playerTarget;
        }

        private Vector2 UpdateLookAhead(float deltaTime)
        {
            if (playerTarget == null)
            {
                return Vector2.zero;
            }

            var currentPosition = (Vector2)playerTarget.position;
            var travel = playerBody != null ? playerBody.linearVelocity : Vector2.zero;
            if (travel.sqrMagnitude < directionSpeedThreshold * directionSpeedThreshold && hasLastPlayerPosition)
            {
                travel = (currentPosition - lastPlayerPosition) / Mathf.Max(deltaTime, 0.0001f);
            }

            lastPlayerPosition = currentPosition;
            hasLastPlayerPosition = true;

            if (horizontalLookAheadOnly)
            {
                travel.y = 0f;
            }

            if (travel.sqrMagnitude >= directionSpeedThreshold * directionSpeedThreshold)
            {
                lastTravelDirection = travel.normalized;
            }

            var desiredLookAhead = lastTravelDirection * lookAheadDistance;
            var blend = 1f - Mathf.Exp(-lookAheadResponsiveness * deltaTime);
            smoothedLookAhead = Vector2.Lerp(smoothedLookAhead, desiredLookAhead, blend);
            return smoothedLookAhead;
        }

        private void ResetPlayerMotionSample()
        {
            hasLastPlayerPosition = false;
            smoothedLookAhead = Vector2.zero;
            smoothVelocity = Vector3.zero;
        }

        private void OnHammerThrow(HammerThrowEvent throwEvent) => ApplyThrowEvent(throwEvent);
        private void OnPlayerUnavailable(HammerGame.Core.Life.DeathContext _) => ReturnToPlayer();
        private void OnPlayerUnavailable(HammerGame.Core.Life.RespawnRequest _) => ReturnToPlayer();
    }
}
