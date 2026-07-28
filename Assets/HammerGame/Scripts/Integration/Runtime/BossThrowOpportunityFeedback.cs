using HammerGame.Camera.Follow;
using HammerGame.Player;
using HammerGame.Stage;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HammerGame.Integration
{
    [DisallowMultipleComponent]
    public sealed class BossThrowOpportunityFeedback : MonoBehaviour
    {
        private const string Prompt = "投げろ！！";

        [SerializeField, Tooltip("ボスへ投げられる範囲を判定するブリッジです。")]
        private BossThrowAimBridge throwArea;
        [SerializeField, Tooltip("画面表示の開始位置を判定する投擲エリアです。")]
        private BoxCollider2D visibleThrowArea;
        [SerializeField, Tooltip("ハンマーを投げる前かどうかを判定するコントローラーです。")]
        private HammerOrbitThrowController hammerController;
        [SerializeField, Tooltip("投擲可能時のカメラ演出を切り替えるカメラリグです。")]
        private CameraRig2D cameraRig;
        [SerializeField, Tooltip("「投げろ！！」の表示に使う日本語対応フォントです。")]
        private Font promptFont;
        [SerializeField, Min(12), Tooltip("「投げろ！！」の文字サイズです。")]
        private int fontSize = 48;
        [SerializeField, Min(0f), Tooltip("文字同士の間隔です。")]
        private float characterSpacing = 4f;
        [SerializeField, Min(0f), Tooltip("文字を揺らす最大角度です。")]
        private float rotationAmount = 9f;
        [SerializeField, Min(0.1f), Tooltip("文字を揺らす速さです。")]
        private float rotationSpeed = 14f;
        [SerializeField, Tooltip("文字の色です。")]
        private Color textColor = new Color(1f, 0.86f, 0.05f, 1f);
        [SerializeField, Tooltip("文字の影の色です。")]
        private Color shadowColor = new Color(0.2f, 0.02f, 0f, 0.95f);

        private GUIStyle style;
        private bool visible;
        private HammerOrbitThrowController permissionController;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureFeedbackExists()
        {
            var sceneName = SceneManager.GetActiveScene().name;
            if (sceneName != "GameScene" && sceneName != "SampleScene")
            {
                return;
            }

            if (FindFirstObjectByType<BossThrowOpportunityFeedback>(FindObjectsInactive.Include) == null)
            {
                new GameObject(nameof(BossThrowOpportunityFeedback)).AddComponent<BossThrowOpportunityFeedback>();
            }
        }

        public static bool ShouldShowPrompt(bool isInsideThrowArea, HammerMotionState hammerState)
        {
            return isInsideThrowArea && hammerState == HammerMotionState.Orbiting;
        }

        private void Awake()
        {
            ResolveReferences();
            BindThrowPermission();
        }

        private void Update()
        {
            ResolveReferences();
            BindThrowPermission();
            var shouldShow = (visibleThrowArea != null || throwArea != null) && hammerController != null &&
                ShouldShowPrompt(
                    IsInsideVisibleThrowArea(hammerController.transform.position),
                    hammerController.State);
            if (visible == shouldShow)
            {
                return;
            }

            visible = shouldShow;
            cameraRig?.SetBossThrowOpportunityFeedback(visible);
        }

        private void OnDisable()
        {
            if (permissionController != null)
            {
                permissionController.SetThrowPermission(null);
                permissionController = null;
            }

            visible = false;
            cameraRig?.SetBossThrowOpportunityFeedback(false);
        }

        private void OnGUI()
        {
            if (!visible)
            {
                return;
            }

            EnsureStyle();
            var widths = new float[Prompt.Length];
            var totalWidth = 0f;
            for (var i = 0; i < Prompt.Length; i++)
            {
                widths[i] = style.CalcSize(new GUIContent(Prompt[i].ToString())).x;
                totalWidth += widths[i];
            }
            totalWidth += characterSpacing * (Prompt.Length - 1);

            var pulse = 1f + Mathf.Sin(Time.unscaledTime * 8f) * 0.035f;
            var x = (Screen.width - totalWidth * pulse) * 0.5f;
            var y = Screen.height * 0.16f;
            for (var i = 0; i < Prompt.Length; i++)
            {
                var width = widths[i] * pulse;
                var rect = new Rect(x, y, width, fontSize * 1.6f * pulse);
                var phase = Time.unscaledTime * rotationSpeed + i * 1.7f;
                DrawCharacter(Prompt[i].ToString(), rect, Mathf.Sin(phase) * rotationAmount);
                x += width + characterSpacing;
            }
        }

        private void DrawCharacter(string character, Rect rect, float angle)
        {
            var previousMatrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, rect.center);
            style.normal.textColor = shadowColor;
            GUI.Label(new Rect(rect.x + 3f, rect.y + 4f, rect.width, rect.height), character, style);
            style.normal.textColor = textColor;
            GUI.Label(rect, character, style);
            GUI.matrix = previousMatrix;
        }

        private void EnsureStyle()
        {
            if (style != null && style.fontSize == fontSize)
            {
                return;
            }

            style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                font = promptFont,
                fontSize = fontSize,
                fontStyle = FontStyle.Bold,
                clipping = TextClipping.Overflow
            };
        }

        private void ResolveReferences()
        {
            throwArea = throwArea != null
                ? throwArea
                : FindFirstObjectByType<BossThrowAimBridge>(FindObjectsInactive.Include);
            hammerController = hammerController != null
                ? hammerController
                : FindFirstObjectByType<HammerOrbitThrowController>(FindObjectsInactive.Include);
            cameraRig = cameraRig != null
                ? cameraRig
                : FindFirstObjectByType<CameraRig2D>(FindObjectsInactive.Include);
            if (visibleThrowArea == null)
            {
                var areaObject = GameObject.Find("BossThrowArea");
                visibleThrowArea = areaObject != null
                    ? areaObject.GetComponent<BoxCollider2D>()
                    : null;
            }
        }

        private bool IsInsideVisibleThrowArea(Vector2 position)
        {
            return visibleThrowArea != null
                ? visibleThrowArea.OverlapPoint(position)
                : throwArea != null && throwArea.IsInsideBossThrowArea(position);
        }

        private void BindThrowPermission()
        {
            if (permissionController == hammerController)
            {
                return;
            }

            if (permissionController != null)
            {
                permissionController.SetThrowPermission(null);
            }

            permissionController = hammerController;
            permissionController?.SetThrowPermission(IsInsideVisibleThrowArea);
        }
    }
}
