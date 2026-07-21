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
        [Header("ステージ進行許可")]
        [SerializeField, Tooltip("有効にすると、ゲーム開始直後から次ステージへの進行を許可します。通常は敵が残っているため無効です。")]
        private bool initiallyAllowed;
        [SerializeField, Tooltip("Debug Buildでは敵撃破などの外部通知がなくても進行できるようにします。開発確認用です。")]
        private bool allowWithoutExternalSignalInDebug = true;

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
