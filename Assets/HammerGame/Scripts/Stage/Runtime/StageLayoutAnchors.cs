using UnityEngine;

namespace HammerGame.Stage
{
    public sealed class StageLayoutAnchors : MonoBehaviour
    {
        [Header("ステージ内の基準位置")]
        [SerializeField, Tooltip("ステージ生成時にワールド座標 (0, 0) へ合わせる基準位置です。")]
        private Transform stageOrigin;
        [SerializeField, Tooltip("ステージ開始時・再スタート時にPlayerを移動させる位置です。")]
        private Transform playerStart;
        [SerializeField, Tooltip("このステージでボス向け投擲が有効になる円の中心です。ボス自身の位置ではありません。")]
        private Transform bossAimOrigin;
        [SerializeField, Min(0f), Tooltip("旧PrefabをBoxCollider2Dへ変換するときだけ使う半径です。")]
        private float bossThrowRadius = 10f;
        [SerializeField, Tooltip("ボスへ投げられる矩形範囲です。")]
        private BoxCollider2D bossThrowArea;

        public Vector2 PlayerStart
        {
            get
            {
                playerStart = ResolveNamedAnchor(playerStart, "PlayerStart");
                return playerStart != null ? playerStart.position : transform.position;
            }
        }
        public Vector2 BossAimOrigin => bossAimOrigin != null ? bossAimOrigin.position : transform.position;
        public float BossThrowRadius => Mathf.Max(0f, bossThrowRadius);

        private Transform ResolveNamedAnchor(Transform configuredAnchor, string anchorName)
        {
            if (configuredAnchor != null)
            {
                return configuredAnchor;
            }

            foreach (var candidate in GetComponentsInChildren<Transform>(true))
            {
                if (candidate != transform && candidate.name == anchorName)
                {
                    return candidate;
                }
            }

            return null;
        }

        public void AlignStageToWorldOrigin(Transform stageRoot)
        {
            if (stageOrigin == null || stageRoot == null)
            {
                return;
            }

            var offset = new Vector3(-stageOrigin.position.x, -stageOrigin.position.y, 0f);
            stageRoot.position += offset;
        }

        public BoxCollider2D ResolveBossThrowArea()
        {
            if (bossThrowArea == null && bossAimOrigin != null)
            {
                bossThrowArea = bossAimOrigin.GetComponent<BoxCollider2D>();
                if (bossThrowArea == null)
                {
                    bossThrowArea = bossAimOrigin.gameObject.AddComponent<BoxCollider2D>();
                    bossThrowArea.size = Vector2.one * (Mathf.Max(0.01f, bossThrowRadius) * 2f);
                }
            }

            if (bossThrowArea != null)
            {
                bossThrowArea.isTrigger = true;
            }

            return bossThrowArea;
        }

#if UNITY_EDITOR
        public void Configure(Transform start, Transform aimOrigin, float throwRadius, Transform origin = null)
        {
            stageOrigin = origin;
            playerStart = start;
            bossAimOrigin = aimOrigin;
            bossThrowRadius = Mathf.Max(0f, throwRadius);
            bossThrowArea = aimOrigin != null ? aimOrigin.GetComponent<BoxCollider2D>() : null;
            if (bossThrowArea != null)
            {
                bossThrowArea.isTrigger = true;
            }
        }
#endif
    }
}
