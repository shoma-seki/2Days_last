using System;
using System.Collections.Generic;
using UnityEngine;

namespace HammerGame.Stage
{
    [CreateAssetMenu(fileName = "StageSequence", menuName = "Hammer Game/Stage/Sequence")]
    public sealed class StageSequence : ScriptableObject
    {
        [Header("ステージ進行順")]
        [SerializeField, Tooltip("ゲームで読み込むStage Definitionを進行順に並べます。")]
        private List<StageDefinition> stages = new List<StageDefinition>();
        [SerializeField, Tooltip("有効にすると、最後のステージ完了後に最初のステージへ戻ります。")]
        private bool loopAfterLastStage;

        public IReadOnlyList<StageDefinition> Stages => stages;
        public int Count => stages.Count;
        public StageDefinition First => stages.Count > 0 ? stages[0] : null;

        public int IndexOf(StageDefinition stage)
        {
            return stages.IndexOf(stage);
        }

        public StageDefinition Find(string stageId)
        {
            for (var i = 0; i < stages.Count; i++)
            {
                var candidate = stages[i];
                if (candidate != null && string.Equals(candidate.StageId, stageId, StringComparison.Ordinal))
                {
                    return candidate;
                }
            }
            return null;
        }

        public StageDefinition GetNext(string currentStageId)
        {
            for (var i = 0; i < stages.Count; i++)
            {
                var current = stages[i];
                if (current == null || !string.Equals(current.StageId, currentStageId, StringComparison.Ordinal))
                {
                    continue;
                }
                if (i + 1 < stages.Count)
                {
                    return stages[i + 1];
                }
                return loopAfterLastStage ? First : null;
            }
            return First;
        }

#if UNITY_EDITOR
        public void Configure(IReadOnlyList<StageDefinition> orderedStages, bool loop)
        {
            stages.Clear();
            if (orderedStages != null)
            {
                for (var i = 0; i < orderedStages.Count; i++)
                {
                    stages.Add(orderedStages[i]);
                }
            }
            loopAfterLastStage = loop;
        }
#endif
    }
}
