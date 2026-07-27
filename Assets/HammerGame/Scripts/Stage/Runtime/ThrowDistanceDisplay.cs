using System.Collections;
using System.Collections.Generic;
using HammerGame.Core.Events;
using HammerGame.Core.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace HammerGame.Stage
{
    public sealed class ThrowDistanceDisplay : MonoBehaviour
    {
        [Header("投擲距離表示")]
        [SerializeField, Tooltip("距離表示に使用するハンマー投擲イベントです。")]
        private HammerThrowEventChannel throwEvents;
        [SerializeField, Tooltip("投擲距離を表示するTextです。")]
        private Text distanceText;
        [SerializeField, InspectorName("数値の前につけるテキスト"), Tooltip("距離数値の前に表示する文字列です。")]
        private string prefix = "DIST ";
        [SerializeField, InspectorName("数値の後ろにつけるテキスト"), Tooltip("距離数値の後に表示する単位などの文字列です。")]
        private string suffix = " m";
        [SerializeField, Tooltip("数値の表示形式です。例：0.0は小数第1位まで表示します。")]
        private string numberFormat = "0.0";
        [SerializeField, Tooltip("有効にすると、飛行中のハンマー位置から実際の移動距離を更新します。")]
        private bool trackSourceWhileFlying = true;
        [SerializeField, Min(0f), Tooltip("着弾後に飛距離を表示し続ける秒数です。")]
        private float hideDelayAfterImpact = 0.5f;

        private readonly Dictionary<GameObject, Vector2> origins = new Dictionary<GameObject, Vector2>();
        private GameObject trackedSource;
        private Vector2 trackedOrigin;
        private float displayedDistance;
        private Coroutine hideRoutine;

        public float DisplayedDistance => displayedDistance;

        private void OnEnable()
        {
            if (throwEvents != null)
            {
                throwEvents.Raised += OnThrow;
            }
            SetVisible(false);
        }

        private void OnDisable()
        {
            if (throwEvents != null)
            {
                throwEvents.Raised -= OnThrow;
            }
            if (hideRoutine != null)
            {
                StopCoroutine(hideRoutine);
                hideRoutine = null;
            }
        }

        public void Bind(HammerThrowEventChannel eventChannel)
        {
            if (throwEvents == eventChannel)
            {
                return;
            }

            if (isActiveAndEnabled && throwEvents != null)
            {
                throwEvents.Raised -= OnThrow;
            }

            throwEvents = eventChannel;
            if (isActiveAndEnabled && throwEvents != null)
            {
                throwEvents.Raised += OnThrow;
            }

            SetVisible(false);
        }

        private void Update()
        {
            if (trackSourceWhileFlying && trackedSource != null)
            {
                SetDistance(Vector2.Distance(trackedOrigin, trackedSource.transform.position));
            }
        }

        private void OnThrow(HammerThrowEvent payload)
        {
            if (!payload.AimedAtBoss)
            {
                SetVisible(false);
                return;
            }

            if (payload.Phase == HammerThrowPhase.Started || payload.Phase == HammerThrowPhase.Released)
            {
                CancelHide();
                SetVisible(true);
                trackedSource = payload.Source;
                trackedOrigin = payload.Position;
                if (payload.Source != null)
                {
                    origins[payload.Source] = payload.Position;
                }
                SetDistance(payload.ExpectedDistance);
                return;
            }

            if (payload.Phase == HammerThrowPhase.Impacted || payload.Phase == HammerThrowPhase.Exploded)
            {
                if (payload.Source != null && origins.TryGetValue(payload.Source, out var origin))
                {
                    SetDistance(Vector2.Distance(origin, payload.Position));
                    origins.Remove(payload.Source);
                }
                else
                {
                    SetDistance(payload.ExpectedDistance);
                }
                trackedSource = null;
                ScheduleHide();
                return;
            }

            if (payload.Phase == HammerThrowPhase.Cancelled)
            {
                trackedSource = null;
                SetVisible(false);
            }
        }

        public void SetDistance(float distance)
        {
            displayedDistance = Mathf.Max(0f, distance);
            RefreshText();
        }

        private void RefreshText()
        {
            if (distanceText != null)
            {
                distanceText.text = prefix + displayedDistance.ToString(numberFormat) + suffix;
            }
        }

        private void ScheduleHide()
        {
            CancelHide();
            hideRoutine = StartCoroutine(HideAfterDelay());
        }

        private IEnumerator HideAfterDelay()
        {
            if (hideDelayAfterImpact > 0f)
            {
                yield return new WaitForSecondsRealtime(hideDelayAfterImpact);
            }
            SetVisible(false);
            hideRoutine = null;
        }

        private void CancelHide()
        {
            if (hideRoutine == null)
            {
                return;
            }
            StopCoroutine(hideRoutine);
            hideRoutine = null;
        }

        private void SetVisible(bool visible)
        {
            if (distanceText != null)
            {
                distanceText.gameObject.SetActive(visible);
            }
        }
    }
}
