using HammerGame.Core.Events;
using HammerGame.Core.Flow;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace HammerGame.Stage
{
    [System.Serializable]
    public sealed class Vector2Event : UnityEvent<Vector2>
    {
    }

    public sealed class BossThrowAimBridge : MonoBehaviour
    {
        [SerializeField] private Transform bossTarget;
        [SerializeField] private HammerThrowEventChannel inputThrowEvents;
        [SerializeField] private HammerThrowEventChannel directedThrowEvents;
        [SerializeField] private HammerThrowPhase redirectPhase = HammerThrowPhase.Released;
        [SerializeField] private bool useStageThrowArea = true;
        [SerializeField] private Vector2 fallbackAreaCenter;
        [SerializeField, Min(0f)] private float fallbackAreaRadius = 10f;
        [SerializeField] private Vector2Event bossDirectionResolved = new Vector2Event();

        private Vector2 areaCenter;
        private float areaRadius;
        private readonly HashSet<GameObject> bossAimedSources = new HashSet<GameObject>();
        private readonly Dictionary<GameObject, Vector2> throwOrigins = new Dictionary<GameObject, Vector2>();

        public Vector2Event BossDirectionResolved => bossDirectionResolved;

        public bool IsInsideBossThrowArea(Vector2 position)
        {
            return Vector2.SqrMagnitude(position - areaCenter) <= areaRadius * areaRadius;
        }

        private void Awake()
        {
            areaCenter = fallbackAreaCenter;
            areaRadius = Mathf.Max(0f, fallbackAreaRadius);
        }

        private void OnEnable()
        {
            if (inputThrowEvents != null)
            {
                inputThrowEvents.Raised += OnThrow;
            }
        }

        private void OnDisable()
        {
            if (inputThrowEvents != null)
            {
                inputThrowEvents.Raised -= OnThrow;
            }
        }

        public void SetThrowArea(Vector2 center, float radius)
        {
            if (!useStageThrowArea)
            {
                return;
            }

            areaCenter = center;
            areaRadius = Mathf.Max(0f, radius);
        }

        public bool TryResolveBossDirection(Vector2 throwPosition, out Vector2 direction)
        {
            if (bossTarget == null || !IsInsideBossThrowArea(throwPosition))
            {
                direction = Vector2.zero;
                return false;
            }

            direction = ((Vector2)bossTarget.position - throwPosition).normalized;
            return direction.sqrMagnitude > 0f;
        }

        private void OnThrow(HammerThrowEvent payload)
        {
            if (payload.AimedAtBoss || directedThrowEvents == null)
            {
                return;
            }

            if (payload.Phase == redirectPhase)
            {
                if (!TryResolveBossDirection(payload.Position, out var resolvedDirection))
                {
                    return;
                }

                if (payload.Source != null)
                {
                    bossAimedSources.Add(payload.Source);
                    throwOrigins[payload.Source] = payload.Position;
                }

                RaiseDirected(payload, resolvedDirection);
                return;
            }

            if (payload.Source == null || !bossAimedSources.Contains(payload.Source))
            {
                return;
            }

            var direction = bossTarget != null
                ? ((Vector2)bossTarget.position - payload.Position).normalized
                : payload.Direction;
            var distance = payload.ExpectedDistance;
            if (throwOrigins.TryGetValue(payload.Source, out var origin))
            {
                distance = Vector2.Distance(origin, payload.Position);
            }

            RaiseDirected(payload, direction, distance);

            if (payload.Phase == HammerThrowPhase.Impacted ||
                payload.Phase == HammerThrowPhase.Exploded ||
                payload.Phase == HammerThrowPhase.Cancelled)
            {
                bossAimedSources.Remove(payload.Source);
                throwOrigins.Remove(payload.Source);
            }
        }

        private void RaiseDirected(HammerThrowEvent payload, Vector2 direction, float? distanceOverride = null)
        {
            bossDirectionResolved.Invoke(direction);
            directedThrowEvents.Raise(new HammerThrowEvent(
                payload.Phase,
                payload.Source,
                payload.Position,
                direction,
                payload.SpinSpeed,
                distanceOverride ?? payload.ExpectedDistance,
                true));
        }

        private void OnValidate()
        {
            fallbackAreaRadius = Mathf.Max(0f, fallbackAreaRadius);
        }
    }
}
