using HammerGame.Core.Flow;

namespace HammerGame.Camera.Follow
{
    public enum CameraFollowMode
    {
        Player,
        Hammer
    }

    /// <summary>Deterministic throw-to-follow state, kept separate from scene references.</summary>
    public sealed class CameraFollowState
    {
        public CameraFollowMode Mode { get; private set; } = CameraFollowMode.Player;

        public bool Apply(HammerThrowEvent throwEvent)
        {
            var previous = Mode;

            switch (throwEvent.Phase)
            {
                case HammerThrowPhase.Started:
                case HammerThrowPhase.Released:
                    Mode = throwEvent.AimedAtBoss ? CameraFollowMode.Hammer : CameraFollowMode.Player;
                    break;

                case HammerThrowPhase.Impacted:
                case HammerThrowPhase.Exploded:
                case HammerThrowPhase.Cancelled:
                    Mode = CameraFollowMode.Player;
                    break;
            }

            return Mode != previous;
        }

        public void ResetToPlayer()
        {
            Mode = CameraFollowMode.Player;
        }
    }
}
