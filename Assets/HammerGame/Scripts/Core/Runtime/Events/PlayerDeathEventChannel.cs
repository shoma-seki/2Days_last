using HammerGame.Core.Life;
using UnityEngine;

namespace HammerGame.Core.Events
{
    [CreateAssetMenu(fileName = "PlayerDeathEvents", menuName = "Hammer Game/Core/Events/Player Death")]
    public sealed class PlayerDeathEventChannel : GameEventChannel<DeathContext>
    {
    }
}
