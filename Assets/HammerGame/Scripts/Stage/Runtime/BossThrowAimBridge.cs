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
        [Header("ボスへの投擲補正")]
        [SerializeField, Tooltip("ハンマーの投擲方向を補正する対象のボスです。")]
        private Transform bossTarget;
        [SerializeField, Tooltip("Playerが発行する通常の投擲イベントです。")]
        private HammerThrowEventChannel inputThrowEvents;
        [SerializeField, Tooltip("ボス方向へ補正済みの投擲を通知するイベントです。")]
        private HammerThrowEventChannel directedThrowEvents;
        [SerializeField, Tooltip("どの投擲段階でボス方向へ進行方向を変更するかを指定します。")]
        private HammerThrowPhase redirectPhase = HammerThrowPhase.Released;
        [SerializeField, Tooltip("有効にすると、ステージPrefabのBoss Throw Areaと半径を使用します。")]
        private bool useStageThrowArea = true;
        [SerializeField, Tooltip("ステージ側の投擲エリアを使えない場合の判定中心です。")]
        private Vector2 fallbackAreaCenter;
        [SerializeField, Tooltip("ステージ側のBoxCollider2Dを使えない場合の矩形サイズです。")]
        private Vector2 fallbackAreaSize = new Vector2(20f, 20f);
        [SerializeField, Tooltip("ボスへ向かう方向が決定したとき、その方向を通知します。Playerの投擲方向変更に使用します。")]
        private Vector2Event bossDirectionResolved = new Vector2Event();

        private BoxCollider2D activeThrowArea;
        private readonly HashSet<GameObject> bossAimedSources = new HashSet<GameObject>();
        private readonly Dictionary<GameObject, Vector2> throwOrigins = new Dictionary<GameObject, Vector2>();
        private readonly Dictionary<GameObject, Vector2> throwAreaCheckPositions = new Dictionary<GameObject, Vector2>();

        public Vector2Event BossDirectionResolved => bossDirectionResolved;
        public HammerThrowEventChannel DirectedThrowEvents => directedThrowEvents;

        public bool IsInsideBossThrowArea(Vector2 position)
        {
            return activeThrowArea != null && activeThrowArea.OverlapPoint(position);
        }

        private void Awake()
        {
            activeThrowArea = GetComponent<BoxCollider2D>();
            if (activeThrowArea == null)
            {
                activeThrowArea = gameObject.AddComponent<BoxCollider2D>();
            }

            ConfigureArea(activeThrowArea, fallbackAreaCenter, fallbackAreaSize);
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

        public void SetThrowArea(BoxCollider2D area)
        {
            if (!useStageThrowArea || area == null)
            {
                return;
            }

            activeThrowArea = area;
        }

        public void SetThrowArea(Vector2 center, Vector2 size)
        {
            if (!useStageThrowArea || activeThrowArea == null)
            {
                return;
            }

            ConfigureArea(activeThrowArea, center, size);
        }

        public bool TryResolveBossDirection(Vector2 throwPosition, out Vector2 direction)
        {
            return TryResolveBossDirection(throwPosition, throwPosition, out direction);
        }

        public bool TryResolveBossDirection(
            Vector2 areaCheckPosition,
            Vector2 throwPosition,
            out Vector2 direction)
        {
            if (bossTarget == null || !IsInsideBossThrowArea(areaCheckPosition))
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

            // Startedはプレイヤー（回転軸）の位置、Releasedは回転中のハンマー位置を持つ。
            // エリア判定にReleasedを使うと、回転角によってハンマーだけが範囲外になり補正が不安定になる。
            if (payload.Phase == HammerThrowPhase.Started && payload.Source != null)
            {
                throwAreaCheckPositions[payload.Source] = payload.Position;
            }

            if (payload.Phase == redirectPhase)
            {
                var areaCheckPosition = payload.Position;
                if (payload.Source != null &&
                    throwAreaCheckPositions.TryGetValue(payload.Source, out var startedPosition))
                {
                    areaCheckPosition = startedPosition;
                }

                if (!TryResolveBossDirection(areaCheckPosition, payload.Position, out var resolvedDirection))
                {
                    if (payload.Source != null && payload.Phase == HammerThrowPhase.Released)
                    {
                        throwAreaCheckPositions.Remove(payload.Source);
                    }

                    return;
                }

                if (payload.Source != null)
                {
                    bossAimedSources.Add(payload.Source);
                    throwOrigins[payload.Source] = payload.Position;
                    throwAreaCheckPositions.Remove(payload.Source);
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

            if (payload.Phase == HammerThrowPhase.Exploded ||
                payload.Phase == HammerThrowPhase.Cancelled)
            {
                bossAimedSources.Remove(payload.Source);
                throwOrigins.Remove(payload.Source);
                throwAreaCheckPositions.Remove(payload.Source);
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
            fallbackAreaSize = new Vector2(
                Mathf.Max(0.01f, fallbackAreaSize.x),
                Mathf.Max(0.01f, fallbackAreaSize.y));
        }

        private static void ConfigureArea(BoxCollider2D area, Vector2 center, Vector2 size)
        {
            area.isTrigger = true;
            area.offset = area.transform.InverseTransformPoint(center);
            area.size = new Vector2(Mathf.Max(0.01f, size.x), Mathf.Max(0.01f, size.y));
        }
    }
}
