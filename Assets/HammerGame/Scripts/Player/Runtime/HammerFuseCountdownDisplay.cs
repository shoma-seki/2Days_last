using UnityEngine;
using UnityEngine.UI;

namespace HammerGame.Player
{
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    public sealed class HammerFuseCountdownDisplay : MonoBehaviour
    {
        [Header("参照")]
        [SerializeField, Tooltip("爆発までの残り時間を取得するコントローラーです。")]
        private HammerOrbitThrowController controller;
        [SerializeField, Tooltip("爆発までの秒数を表示するTextです。位置はこのTextの親にあるRectTransformから変更できます。")]
        private Text countdownText;
        [SerializeField, Tooltip("残り時間に合わせてfillAmountを変更する導火線画像です。")]
        private Image fuseImage;
        [SerializeField, Tooltip("導火線のfillAmountの右端に追従させる火のRectTransformです。")]
        private RectTransform fireRect;

        [Header("表示")]
        [SerializeField, Tooltip("通常時の文字色です。")]
        private Color normalColor = Color.white;
        [SerializeField, Tooltip("残り時間が警告秒数以下になったときの文字色です。")]
        private Color warningColor = new Color(1f, 0.2f, 0.15f, 1f);
        [SerializeField, Min(0), Tooltip("文字色を警告色へ切り替える残り秒数です。")]
        private int warningAtSeconds = 3;

        private GameObject generatedCanvas;
        private int lastDisplayedSeconds = int.MinValue;
        private bool lastVisible;

        public void Bind(HammerOrbitThrowController owner)
        {
            controller = owner;
        }

        private void Awake()
        {
            controller = controller != null ? controller : GetComponent<HammerOrbitThrowController>();
            FindFuseVisuals();
        }

        private void Start()
        {
            if (countdownText == null)
            {
                CreateDefaultDisplay();
            }

            Refresh(true);
        }

        private void LateUpdate()
        {
            Refresh(false);
        }

        private void OnDestroy()
        {
            if (generatedCanvas != null)
            {
                Destroy(generatedCanvas);
            }
        }

        private void Refresh(bool force)
        {
            if (controller == null)
            {
                return;
            }

            if (fuseImage == null || fireRect == null)
            {
                FindFuseVisuals();
            }

            var visible = controller.IsFuseArmed;
            var fillAmount = Mathf.Clamp01(controller.RemainingFuseSeconds / controller.FuseDurationSeconds);
            UpdateFuseVisual(fillAmount);

            if (countdownText == null)
            {
                return;
            }

            var seconds = Mathf.Max(0, Mathf.CeilToInt(controller.RemainingFuseSeconds));
            if (!force && visible == lastVisible && (!visible || seconds == lastDisplayedSeconds))
            {
                return;
            }

            countdownText.gameObject.SetActive(visible);
            if (visible)
            {
                countdownText.text = seconds.ToString();
                countdownText.color = seconds <= warningAtSeconds ? warningColor : normalColor;
            }

            lastVisible = visible;
            lastDisplayedSeconds = seconds;
        }

        private void FindFuseVisuals()
        {
            var root = transform.parent != null ? transform.parent : transform.root;
            var fuseTransform = FindDescendant(root, "doukasen");
            var fireTransform = FindDescendant(root, "fire");
            fuseImage = fuseImage != null
                ? fuseImage
                : fuseTransform != null ? fuseTransform.GetComponent<Image>() : null;
            fireRect = fireRect != null
                ? fireRect
                : fireTransform as RectTransform;
        }

        private static Transform FindDescendant(Transform parent, string objectName)
        {
            foreach (Transform child in parent)
            {
                if (child.name == objectName)
                {
                    return child;
                }

                var result = FindDescendant(child, objectName);
                if (result != null)
                {
                    return result;
                }
            }

            return null;
        }

        private void UpdateFuseVisual(float fillAmount)
        {
            if (fuseImage == null)
            {
                return;
            }

            fuseImage.type = Image.Type.Filled;
            fuseImage.fillMethod = Image.FillMethod.Horizontal;
            fuseImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            fuseImage.fillAmount = fillAmount;
            if (fireRect == null)
            {
                return;
            }

            var fuseRect = fuseImage.rectTransform;
            if (fireRect.parent == fuseRect.parent)
            {
                var position = fireRect.anchoredPosition;
                position.x = fuseRect.anchoredPosition.x + Mathf.Lerp(fuseRect.rect.xMin, fuseRect.rect.xMax, fillAmount);
                position.y = fuseRect.anchoredPosition.y;
                fireRect.anchoredPosition = position;
                return;
            }

            var edgePosition = new Vector3(
                Mathf.Lerp(fuseRect.rect.xMin, fuseRect.rect.xMax, fillAmount),
                fuseRect.rect.center.y);
            var worldPosition = fuseRect.TransformPoint(edgePosition);
            worldPosition.z = fireRect.position.z;
            fireRect.position = worldPosition;
        }

        private void CreateDefaultDisplay()
        {
            generatedCanvas = new GameObject("HammerFuseCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = generatedCanvas.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;

            var scaler = generatedCanvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            var panel = new GameObject("FusePanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panel.transform.SetParent(generatedCanvas.transform, false);
            var panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = Vector2.one;
            panelRect.anchorMax = Vector2.one;
            panelRect.pivot = Vector2.one;
            panelRect.anchoredPosition = new Vector2(-40f, -40f);
            panelRect.sizeDelta = new Vector2(180f, 120f);
            panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);

            var label = new GameObject("Countdown", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            label.transform.SetParent(panel.transform, false);
            var labelRect = label.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            countdownText = label.GetComponent<Text>();
            countdownText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            countdownText.fontSize = 72;
            countdownText.fontStyle = FontStyle.Bold;
            countdownText.alignment = TextAnchor.MiddleCenter;
            countdownText.raycastTarget = false;
        }
    }
}
