using UnityEngine;

namespace HammerGame.Stage
{
    [CreateAssetMenu(fileName = "StageDefinition", menuName = "Hammer Game/Stage/Definition")]
    public sealed class StageDefinition : ScriptableObject
    {
        [SerializeField] private string stageId = "stage-01";
        [SerializeField] private GameObject contentPrefab;
        [SerializeField] private Vector2 fallbackPlayerStart;
        [SerializeField] private Vector2 fallbackBossAimOrigin;
        [SerializeField, Min(0f)] private float fallbackBossThrowRadius = 10f;

        public string StageId => stageId ?? string.Empty;
        public GameObject ContentPrefab => contentPrefab;
        public Vector2 FallbackPlayerStart => fallbackPlayerStart;
        public Vector2 FallbackBossAimOrigin => fallbackBossAimOrigin;
        public float FallbackBossThrowRadius => Mathf.Max(0f, fallbackBossThrowRadius);

#if UNITY_EDITOR
        public void Configure(
            string id,
            GameObject prefab,
            Vector2 playerStart,
            Vector2 bossAimOrigin,
            float bossThrowRadius)
        {
            stageId = id ?? string.Empty;
            contentPrefab = prefab;
            fallbackPlayerStart = playerStart;
            fallbackBossAimOrigin = bossAimOrigin;
            fallbackBossThrowRadius = Mathf.Max(0f, bossThrowRadius);
        }
#endif
    }

}
