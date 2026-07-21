using System;

namespace HammerGame.Core.Life
{
    /// <summary>
    /// Health-free alive/dead state for the player. Damage detection and enemy attacks stay outside Core.
    /// </summary>
    public sealed class LifeState : ILifeCycle
    {
        public LifeState(bool startsAlive = true)
        {
            IsAlive = startsAlive;
        }

        public bool IsAlive { get; private set; }
        public event Action<DeathContext> Died;
        public event Action Revived;

        public bool Kill(DeathContext context)
        {
            if (!IsAlive)
            {
                return false;
            }
            IsAlive = false;
            Died?.Invoke(context);
            return true;
        }

        public bool Revive()
        {
            if (IsAlive)
            {
                return false;
            }
            IsAlive = true;
            Revived?.Invoke();
            return true;
        }
    }
}
