using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HammerGame.Integration
{
    public sealed class GameOverSceneController : MonoBehaviour
    {
        [Header("メニュー")]
        [SerializeField] private Text returnToTitleText;
        [SerializeField] private Text retryText;
        [SerializeField] private Color selectedColor = new Color(1f, 0.75f, 0.1f, 1f);
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField, Min(0f)] private float inputLockSeconds = 0.5f;

        [Header("シーン遷移")]
        [SerializeField] private SceneFadeController sceneFader;
        [SerializeField] private string titleSceneName = "TitleScene";
        [SerializeField] private string gameSceneName = "GameScene";

        private int selectedIndex;
        private float readyAt;
        private string returnToTitleLabel;
        private string retryLabel;

        public int SelectedIndex => selectedIndex;

        private void Awake()
        {
            if (returnToTitleText == null || retryText == null)
            {
                BuildFallbackMenu();
            }

            returnToTitleLabel = returnToTitleText != null ? returnToTitleText.text : string.Empty;
            retryLabel = retryText != null ? retryText.text : string.Empty;
        }

        private void Start()
        {
            readyAt = Time.unscaledTime + inputLockSeconds;
            RefreshSelection();
        }

        private void Update()
        {
            if (Time.unscaledTime < readyAt || (sceneFader != null && sceneFader.IsTransitioning) || Keyboard.current == null)
            {
                return;
            }

            if (Keyboard.current.wKey.wasPressedThisFrame || Keyboard.current.upArrowKey.wasPressedThisFrame)
            {
                SetSelection(selectedIndex - 1);
            }
            else if (Keyboard.current.sKey.wasPressedThisFrame || Keyboard.current.downArrowKey.wasPressedThisFrame)
            {
                SetSelection(selectedIndex + 1);
            }
            else if (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                ConfirmSelection();
            }
        }

        public void SetSelection(int index)
        {
            selectedIndex = WrapSelection(index, 2);
            RefreshSelection();
        }

        public static int WrapSelection(int index, int optionCount)
        {
            if (optionCount <= 0)
            {
                return 0;
            }

            return (index % optionCount + optionCount) % optionCount;
        }

        private void ConfirmSelection()
        {
            var targetScene = selectedIndex == 0 ? titleSceneName : gameSceneName;
            if (sceneFader != null)
            {
                sceneFader.LoadScene(targetScene);
            }
            else
            {
                SceneManager.LoadScene(targetScene);
            }
        }

        private void RefreshSelection()
        {
            ApplyState(returnToTitleText, returnToTitleLabel, selectedIndex == 0);
            ApplyState(retryText, retryLabel, selectedIndex == 1);
        }

        private void ApplyState(Text target, string label, bool selected)
        {
            if (target == null)
            {
                return;
            }

            target.text = selected ? $"> {label} <" : label;
            target.color = selected ? selectedColor : normalColor;
        }

        private void BuildFallbackMenu()
        {
            if (UnityEngine.Camera.main == null)
            {
                var cameraObject = new GameObject("Main Camera", typeof(UnityEngine.Camera), typeof(AudioListener));
                cameraObject.tag = "MainCamera";
                cameraObject.transform.position = new Vector3(0f, 0f, -10f);
                var camera = cameraObject.GetComponent<UnityEngine.Camera>();
                camera.orthographic = true;
                camera.backgroundColor = new Color(0.09f, 0.025f, 0.035f, 1f);
            }

            var canvasObject = new GameObject("GameOverCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            CreateMenuText(canvas.transform, "GameOverTitle", "GAME OVER", 86, new Vector2(0f, 190f));
            returnToTitleText = CreateMenuText(canvas.transform, "TitleOption", "TITLE", 44, new Vector2(0f, -20f));
            retryText = CreateMenuText(canvas.transform, "RetryOption", "RETRY", 44, new Vector2(0f, -120f));
            CreateMenuText(canvas.transform, "Prompt", "W / S : SELECT    ENTER / SPACE : CONFIRM", 26, new Vector2(0f, -260f));
        }

        private static Text CreateMenuText(Transform parent, string name, string value, int fontSize, Vector2 position)
        {
            var textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            textObject.transform.SetParent(parent, false);
            var text = textObject.GetComponent<Text>();
            text.text = value;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            var rect = text.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(1100f, 120f);
            return text;
        }
    }
}
