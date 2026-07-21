using HammerGame.Core.Events;
using HammerGame.Core.Flow;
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
        [Header("Targets")]
        [SerializeField] private Transform playerTarget;
        [SerializeField] private Rigidbody2D playerBody;
        [Tooltip("Used when the throw event does not expose the hammer object as Source.")]
        [SerializeField] private Transform hammerTargetOverride;

        [Header("Core events")]
        [SerializeField] private HammerThrowEventChannel hammerThrowEvents;
        [SerializeField] private PlayerDeathEventChannel playerDeathEvents;
        [SerializeField] private RespawnEventChannel respawnEvents;

        [Header("Follow")]
        [SerializeField] private CameraFollowSmoothing smoothing = CameraFollowSmoothing.SmoothDamp;
        [SerializeField, Min(0.001f)] private float smoothTime = 0.22f;
        [SerializeField, Min(0f)] private float lerpSpeed = 7f;
        [SerializeField, Min(0f)] private float maximumSpeed = 100f;
        [SerializeField] private Vector2 framingOffset;
        [SerializeField] private bool useUnscaledTime;

        [Header("Player look-ahead")]
        [SerializeField, Min(0f)] private float lookAheadDistance = 2.5f;
        [SerializeField, Min(0f)] private float lookAheadResponsiveness = 6f;
        [SerializeField, Min(0f)] private float directionSpeedThreshold = 0.05f;
        [SerializeField] private bool horizontalLookAheadOnly = true;

        private readonly CameraFollowState followState = new CameraFollowState();
        private Transform eventHammerTarget;
        private Vector3 smoothVelocity;
        private Vector2 smoothedLookAhead;
        private Vector2 lastPlayerPosition;
        private Vector2 lastTravelDirection;
        private bool hasLastPlayerPosition;

        public CameraFollowMode Mode => followState.Mode;
        public Transform PlayerTarget { get => playerTarget; set => playerTarget = value; }
        public Transform HammerTargetOverride { get => hammerTargetOverride; set => hammerTargetOverride = value; }

        private void OnEnable()
        {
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
            var deltaTime = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            if (deltaTime <= 0f)
            {
                return;
            }

            var followTarget = ResolveFollowTarget();
            if (followTarget == null)
            {
                return;
            }

            var desired = followTarget.position + (Vector3)framingOffset;
            if (followState.Mode == CameraFollowMode.Player)
            {
                desired += (Vector3)UpdateLookAhead(deltaTime);
            }

            desired.z = transform.position.z;
            transform.position = smoothing == CameraFollowSmoothing.SmoothDamp
                ? Vector3.SmoothDamp(transform.position, desired, ref smoothVelocity, smoothTime, maximumSpeed, deltaTime)
                : Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-lerpSpeed * deltaTime));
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
