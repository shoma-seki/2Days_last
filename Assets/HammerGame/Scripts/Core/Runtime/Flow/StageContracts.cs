using System;
using UnityEngine;

namespace HammerGame.Core.Flow
{
    public enum StageTransitionPhase
    {
        Requested,
        FadeOutStarted,
        ContentUnloadStarted,
        ContentLoadStarted,
        FadeInStarted,
        Completed,
        Failed
    }

    public readonly struct StageTransitionEvent
    {
        public StageTransitionEvent(string fromStageId, string toStageId, StageTransitionPhase phase)
        {
            FromStageId = fromStageId ?? string.Empty;
            ToStageId = toStageId ?? string.Empty;
            Phase = phase;
        }

        public string FromStageId { get; }
        public string ToStageId { get; }
        public StageTransitionPhase Phase { get; }
    }

    public interface IStageState
    {
        string CurrentStageId { get; }
        event Action<string> CurrentStageChanged;
        void SetCurrentStage(string stageId);
    }

    public interface IPlayerCameraReadiness
    {
        bool IsPlayerCameraReady { get; }
        void BeginPlayerTransitionWait();
        void EndPlayerTransitionWait();
    }

    public enum HammerThrowPhase
    {
        Started,
        Released,
        Impacted,
        Exploded,
        Cancelled
    }

    public readonly struct HammerThrowEvent
    {
        public HammerThrowEvent(
            HammerThrowPhase phase,
            GameObject source,
            Vector2 position,
            Vector2 direction,
            float spinSpeed,
            float expectedDistance,
            bool aimedAtBoss)
        {
            Phase = phase;
            Source = source;
            Position = position;
            Direction = direction;
            SpinSpeed = Mathf.Max(0f, spinSpeed);
            ExpectedDistance = Mathf.Max(0f, expectedDistance);
            AimedAtBoss = aimedAtBoss;
        }

        public HammerThrowPhase Phase { get; }
        public GameObject Source { get; }
        public Vector2 Position { get; }
        public Vector2 Direction { get; }
        public float SpinSpeed { get; }
        public float ExpectedDistance { get; }
        public bool AimedAtBoss { get; }
    }
}
