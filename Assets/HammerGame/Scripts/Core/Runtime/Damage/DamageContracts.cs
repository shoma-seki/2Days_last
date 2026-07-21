using System;
using UnityEngine;

namespace HammerGame.Core.Damage
{
    /// <summary>Immutable data passed from any damage source to an arbitrary receiver.</summary>
    [Serializable]
    public readonly struct DamageInfo
    {
        public DamageInfo(
            float amount,
            GameObject source = null,
            Vector2 hitPoint = default,
            Vector2 direction = default,
            string kind = "")
        {
            Amount = float.IsNaN(amount) || float.IsInfinity(amount) ? 0f : Mathf.Max(0f, amount);
            Source = source;
            HitPoint = hitPoint;
            Direction = direction;
            Kind = kind ?? string.Empty;
        }

        public float Amount { get; }
        public GameObject Source { get; }
        public Vector2 HitPoint { get; }
        public Vector2 Direction { get; }
        public string Kind { get; }
    }

    /// <summary>Receiver-provided outcome. Core does not make assumptions about hit points.</summary>
    public readonly struct DamageResult
    {
        private DamageResult(bool accepted, float appliedAmount, bool defeated)
        {
            Accepted = accepted;
            AppliedAmount = appliedAmount;
            Defeated = defeated;
        }

        public bool Accepted { get; }
        public float AppliedAmount { get; }
        public bool Defeated { get; }

        public static DamageResult Rejected => new DamageResult(false, 0f, false);

        public static DamageResult Applied(float amount, bool defeated = false)
        {
            var safeAmount = float.IsNaN(amount) || float.IsInfinity(amount) ? 0f : Mathf.Max(0f, amount);
            return new DamageResult(true, safeAmount, defeated);
        }
    }

    /// <summary>Implemented by bosses or future targets. No enemy implementation lives in Core.</summary>
    public interface IDamageReceiver
    {
        bool CanReceiveDamage { get; }
        DamageResult ReceiveDamage(DamageInfo damage);
    }
}
