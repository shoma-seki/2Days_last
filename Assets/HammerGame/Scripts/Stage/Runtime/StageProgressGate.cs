using System;
using UnityEngine;

namespace HammerGame.Stage
{
    public interface IStageProgressGate
    {
        bool CanProgress { get; }
        event Action<bool> ProgressPermissionChanged;
    }

    public sealed class StageProgressGate : MonoBehaviour, IStageProgressGate
    {
        [SerializeField] private bool initiallyAllowed;
        [SerializeField] private bool allowWithoutExternalSignalInDebug = true;

        private bool externallyAllowed;

        public bool CanProgress => externallyAllowed || (Debug.isDebugBuild && allowWithoutExternalSignalInDebug);
        public event Action<bool> ProgressPermissionChanged;

        private void Awake()
        {
            externallyAllowed = initiallyAllowed;
        }

        public void SetProgressAllowed(bool allowed)
        {
            var previous = CanProgress;
            externallyAllowed = allowed;
            if (previous != CanProgress)
            {
                ProgressPermissionChanged?.Invoke(CanProgress);
            }
        }

        [ContextMenu("Allow Progress")]
        public void AllowProgress()
        {
            SetProgressAllowed(true);
        }

        [ContextMenu("Block Progress")]
        public void BlockProgress()
        {
            SetProgressAllowed(false);
        }
    }
}
