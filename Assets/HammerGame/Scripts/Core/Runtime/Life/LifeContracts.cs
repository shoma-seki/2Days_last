using System;
using HammerGame.Core.Damage;

namespace HammerGame.Core.Life
{
    public readonly struct DeathContext
    {
        public DeathContext(string stageId, DamageInfo cause = default)
        {
            StageId = stageId ?? string.Empty;
            Cause = cause;
        }

        public string StageId { get; }
        public DamageInfo Cause { get; }
    }

    public interface ILifeCycle
    {
        bool IsAlive { get; }
        event Action<DeathContext> Died;
        event Action Revived;
        bool Kill(DeathContext context);
        bool Revive();
    }

}
