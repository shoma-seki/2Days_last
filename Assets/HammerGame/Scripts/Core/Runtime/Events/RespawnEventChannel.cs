using HammerGame.Core.Life;
using UnityEngine;

namespace HammerGame.Core.Events
{
    [CreateAssetMenu(fileName = "RespawnEvents", menuName = "Hammer Game/Core/Events/Respawn")]
    public sealed class RespawnEventChannel : GameEventChannel<RespawnRequest>
    {
    }

}
