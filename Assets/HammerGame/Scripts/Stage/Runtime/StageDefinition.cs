using UnityEngine;

namespace HammerGame.Stage
{
    [CreateAssetMenu(fileName = "StageDefinition", menuName = "Hammer Game/Stage/Definition")]
    public sealed class StageDefinition : ScriptableObject
    {
        [Header("ステージ定義")]
        [SerializeField, Tooltip("ステージを識別する一意のIDです。Stage SequenceやRuntime Stateから参照されます。")]
        private string stageId = "stage-01";
        [SerializeField, Tooltip("このステージで生成する地形・敵・アンカーを含むPrefabです。")]
        private GameObject contentPrefab;
        [SerializeField, Tooltip("Content Prefab内にStage Layout Anchorsがない場合に使うPlayer開始位置です。")]
        private Vector2 fallbackPlayerStart;
        [SerializeField, Tooltip("Stage Layout Anchorsがない場合に使うボス投擲エリアの中心です。")]
        private Vector2 fallbackBossAimOrigin;
        [SerializeField, Min(0f), Tooltip("Stage Layout Anchorsがない場合に使うボス投擲エリアの半径です。")]
        private float fallbackBossThrowRadius = 10f;
        [SerializeField, Tooltip("Stage Layout Anchorsがない場合に使うボス投擲範囲の矩形サイズです。0以下なら旧半径から正方形へ変換します。")]
        private Vector2 fallbackBossThrowSize;

        public string StageId => stageId ?? string.Empty;
        public GameObject ContentPrefab => contentPrefab;
        public Vector2 FallbackPlayerStart => fallbackPlayerStart;
        public Vector2 FallbackBossAimOrigin => fallbackBossAimOrigin;
        public float FallbackBossThrowRadius => Mathf.Max(0f, fallbackBossThrowRadius);
        public Vector2 FallbackBossThrowSize => fallbackBossThrowSize.x > 0f && fallbackBossThrowSize.y > 0f
            ? fallbackBossThrowSize
            : Vector2.one * (FallbackBossThrowRadius * 2f);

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
            fallbackBossThrowSize = Vector2.one * (fallbackBossThrowRadius * 2f);
        }
#endif
    }

}
