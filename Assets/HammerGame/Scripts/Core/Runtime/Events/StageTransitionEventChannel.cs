using HammerGame.Core.Flow;
using UnityEngine;

namespace HammerGame.Core.Events
{
    [CreateAssetMenu(fileName = "StageTransitionEvents", menuName = "Hammer Game/Core/Events/Stage Transition")]
    public sealed class StageTransitionEventChannel : GameEventChannel<StageTransitionEvent>
    {
    }
}
