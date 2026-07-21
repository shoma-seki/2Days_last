using System;
using UnityEngine;

namespace HammerGame.Core.Life
{
    /// <summary>Inspector-friendly restart policy for a downstream player component.</summary>
    [Serializable]
    public sealed class RespawnSettings
    {
        [SerializeField, Min(0f), Tooltip("死亡してからステージを再開するまでの待ち時間（秒）です。")]
        private float delaySeconds;
        [SerializeField, Tooltip("有効にすると、設定済みのチェックポイントIDをリスポーン要求へ含めます。")]
        private bool useCheckpoint = true;

        public RespawnSettings(float delaySeconds = 0.3f, bool useCheckpoint = true)
        {
            this.delaySeconds = Mathf.Max(0f, delaySeconds);
            this.useCheckpoint = useCheckpoint;
        }

        public float DelaySeconds => delaySeconds;
        public bool UseCheckpoint => useCheckpoint;
    }

    public readonly struct RespawnRequest
    {
        public RespawnRequest(string stageId, string checkpointId, float delaySeconds)
        {
            StageId = stageId ?? string.Empty;
            CheckpointId = checkpointId ?? string.Empty;
            DelaySeconds = Mathf.Max(0f, delaySeconds);
        }

        public string StageId { get; }
        public string CheckpointId { get; }
        public float DelaySeconds { get; }
    }

    public interface IRespawnService
    {
        string CurrentStageId { get; }
        string CurrentCheckpointId { get; }
        event Action<RespawnRequest> RespawnRequested;
        void SetCurrentStage(string stageId);
        void SetCheckpoint(string checkpointId);
        RespawnRequest RequestRespawn();
    }

    /// <summary>
    /// Records the current stage/checkpoint and emits a restart request. Scene loading is owned by Stage.
    /// </summary>
    public sealed class RespawnService : IRespawnService
    {
        private readonly RespawnSettings settings;

        public RespawnService(RespawnSettings settings = null)
        {
            this.settings = settings ?? new RespawnSettings();
        }

        public string CurrentStageId { get; private set; } = string.Empty;
        public string CurrentCheckpointId { get; private set; } = string.Empty;
        public event Action<RespawnRequest> RespawnRequested;

        public void SetCurrentStage(string stageId)
        {
            CurrentStageId = stageId ?? string.Empty;
            CurrentCheckpointId = string.Empty;
        }

        public void SetCheckpoint(string checkpointId)
        {
            CurrentCheckpointId = checkpointId ?? string.Empty;
        }

        public RespawnRequest RequestRespawn()
        {
            var checkpoint = settings.UseCheckpoint ? CurrentCheckpointId : string.Empty;
            var request = new RespawnRequest(CurrentStageId, checkpoint, settings.DelaySeconds);
            RespawnRequested?.Invoke(request);
            return request;
        }
    }
}
