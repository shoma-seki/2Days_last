using UnityEngine;

namespace HammerGame.Player
{
    /// <summary>Tracks the dangerous fuse while a fresh hammer is held by the player.</summary>
    public sealed class HammerFuseTimer
    {
        public HammerFuseTimer(float durationSeconds)
        {
            Reset(durationSeconds);
        }

        public float RemainingSeconds { get; private set; }
        public bool IsArmed { get; private set; }

        public bool Tick(float deltaTime)
        {
            if (!IsArmed || deltaTime <= 0f)
            {
                return false;
            }

            RemainingSeconds = Mathf.Max(0f, RemainingSeconds - deltaTime);
            if (RemainingSeconds > 0f)
            {
                return false;
            }

            IsArmed = false;
            return true;
        }

        public bool Shorten(float seconds)
        {
            if (!IsArmed || seconds <= 0f)
            {
                return false;
            }

            RemainingSeconds = Mathf.Max(0f, RemainingSeconds - seconds);
            if (RemainingSeconds > 0f)
            {
                return false;
            }

            IsArmed = false;
            return true;
        }

        public void Disarm()
        {
            IsArmed = false;
        }

        public void Recover(float seconds, float maximumSeconds)
        {
            if (!IsArmed || seconds <= 0f)
            {
                return;
            }

            RemainingSeconds = Mathf.Min(
                Mathf.Max(0.01f, maximumSeconds),
                RemainingSeconds + seconds);
        }

        public void Reset(float durationSeconds)
        {
            RemainingSeconds = Mathf.Max(0.01f, durationSeconds);
            IsArmed = true;
        }
    }
}
