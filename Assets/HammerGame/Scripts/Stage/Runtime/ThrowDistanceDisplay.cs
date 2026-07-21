using System.Collections.Generic;
using HammerGame.Core.Events;
using HammerGame.Core.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace HammerGame.Stage
{
    public sealed class ThrowDistanceDisplay : MonoBehaviour
    {
        [SerializeField] private HammerThrowEventChannel throwEvents;
        [SerializeField] private Text distanceText;
        [SerializeField] private string prefix = "DIST ";
        [SerializeField] private string suffix = " m";
        [SerializeField] private string numberFormat = "0.0";
        [SerializeField] private bool trackSourceWhileFlying = true;

        private readonly Dictionary<GameObject, Vector2> origins = new Dictionary<GameObject, Vector2>();
        private GameObject trackedSource;
        private Vector2 trackedOrigin;
        private float displayedDistance;

        public float DisplayedDistance => displayedDistance;

        private void OnEnable()
        {
            if (throwEvents != null)
            {
                throwEvents.Raised += OnThrow;
            }
            RefreshText();
        }

        private void OnDisable()
        {
            if (throwEvents != null)
            {
                throwEvents.Raised -= OnThrow;
            }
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
            if (payload.Phase == HammerThrowPhase.Started || payload.Phase == HammerThrowPhase.Released)
            {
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
    }
}
