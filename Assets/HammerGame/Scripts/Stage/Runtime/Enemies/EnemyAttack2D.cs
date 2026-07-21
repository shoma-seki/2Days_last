using HammerGame.Player;
using UnityEngine;

namespace HammerGame.Stage.Enemies
{
    public abstract class EnemyAttack2D : MonoBehaviour
    {
        public abstract bool TryAttack(Transform target, PlayerLifeRespawnBridge playerLife, Vector2 facingDirection);
    }
}
