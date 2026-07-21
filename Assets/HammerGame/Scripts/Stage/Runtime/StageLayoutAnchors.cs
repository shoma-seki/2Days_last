using UnityEngine;

namespace HammerGame.Stage
{
    public sealed class StageLayoutAnchors : MonoBehaviour
    {
        [SerializeField] private Transform playerStart;
        [SerializeField] private Transform bossAimOrigin;
        [SerializeField, Min(0f)] private float bossThrowRadius = 10f;

        public Vector2 PlayerStart => playerStart != null ? playerStart.position : transform.position;
        public Vector2 BossAimOrigin => bossAimOrigin != null ? bossAimOrigin.position : transform.position;
        public float BossThrowRadius => Mathf.Max(0f, bossThrowRadius);

#if UNITY_EDITOR
        public void Configure(Transform start, Transform aimOrigin, float throwRadius)
        {
            playerStart = start;
            bossAimOrigin = aimOrigin;
            bossThrowRadius = Mathf.Max(0f, throwRadius);
        }
#endif
    }
}
