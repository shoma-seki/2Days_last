using System;
using UnityEngine;

namespace HammerGame.Core.Flow
{
    /// <summary>Runtime stage identifier shared without referencing scenes or stage implementations.</summary>
    [CreateAssetMenu(fileName = "StageRuntimeState", menuName = "Hammer Game/Core/Stage Runtime State")]
    public sealed class StageRuntimeState : ScriptableObject, IStageState
    {
        [SerializeField, Tooltip("ゲーム開始時に現在ステージとして使用するステージIDです。Stage DefinitionのIDと一致させてください。")]
        private string initialStageId = "stage-01";
        [NonSerialized] private string currentStageId;

        public string CurrentStageId => string.IsNullOrWhiteSpace(currentStageId)
            ? initialStageId ?? string.Empty
            : currentStageId;

        public event Action<string> CurrentStageChanged;

        public void SetCurrentStage(string stageId)
        {
            var normalized = stageId ?? string.Empty;
            if (string.Equals(CurrentStageId, normalized, StringComparison.Ordinal))
            {
                return;
            }
            currentStageId = normalized;
            CurrentStageChanged?.Invoke(CurrentStageId);
        }

        public void ResetToInitial()
        {
            var previous = CurrentStageId;
            currentStageId = string.Empty;
            if (!string.Equals(previous, CurrentStageId, StringComparison.Ordinal))
            {
                CurrentStageChanged?.Invoke(CurrentStageId);
            }
        }
    }
}
