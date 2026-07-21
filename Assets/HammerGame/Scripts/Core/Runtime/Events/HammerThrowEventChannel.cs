using HammerGame.Core.Flow;
using UnityEngine;

namespace HammerGame.Core.Events
{
    [CreateAssetMenu(fileName = "HammerThrowEvents", menuName = "Hammer Game/Core/Events/Hammer Throw")]
    public sealed class HammerThrowEventChannel : GameEventChannel<HammerThrowEvent>
    {
    }
}
