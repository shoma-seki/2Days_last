using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace HammerGame.Stage
{
    public sealed class BossHealthDisplay : MonoBehaviour
    {
        [Header("ボスHP表示")]
        [SerializeField, Tooltip("表示対象のBoss Health Receiverです。")]
        private BossHealthReceiver healthSource;
        [SerializeField, Tooltip("現在HPを即座に反映する手前側のImageです。")]
        private Image immediateFill;
        [SerializeField, Tooltip("ダメージ後に遅れて減る背面側のImageです。")]
        private Image delayedFill;
        [SerializeField, Tooltip("現在HPと最大HPを数値表示するTextです。")]
        private Text healthText;
        [FormerlySerializedAs("label")]
        [SerializeField, InspectorName("数値の前につけるテキスト"), Tooltip("HP数値の前に表示する文字列です。")]
        private string prefix = "BOSS ";
        [SerializeField, InspectorName("数値の後ろにつけるテキスト"), Tooltip("HP数値の後ろに表示する文字列です。単位などを設定できます。")]
        private string suffix = "";
        [SerializeField, Tooltip("有効にするとHPバーが右から左へ減ります。")]
        private bool fillFromRight = true;
        [SerializeField, Min(0f), Tooltip("ダメージ後、遅延バーが減り始めるまでの待ち時間（秒）です。")]
        private float delayedBarWait = 0.35f;
        [SerializeField, Min(0.01f), Tooltip("遅延バーが1秒間に減る割合です。1で最大HP分を1秒で減らします。")]
        private float delayedBarDrainPerSecond = 0.5f;

        private float targetFill = 1f;
        private float delayedFillValue = 1f;
        private float nextDrainTime;
        private static Sprite fallbackFillSprite;

        private void OnEnable()
        {
            if (healthSource != null)
            {
                healthSource.HealthChanged += OnHealthChanged;
                OnHealthChanged(healthSource.CurrentHealth, healthSource.MaximumHealth);
            }
        }

        private void OnDisable()
        {
            if (healthSource != null)
            {
                healthSource.HealthChanged -= OnHealthChanged;
            }
        }

        private void Update()
        {
            if (Time.unscaledTime < nextDrainTime || delayedFillValue <= targetFill)
            {
                return;
            }
            delayedFillValue = Mathf.MoveTowards(delayedFillValue, targetFill, delayedBarDrainPerSecond * Time.unscaledDeltaTime);
            ApplyFill(delayedFill, delayedFillValue);
        }

        private void OnHealthChanged(float current, float maximum)
        {
            targetFill = maximum > 0f ? Mathf.Clamp01(current / maximum) : 0f;
            ApplyFill(immediateFill, targetFill);
            if (targetFill > delayedFillValue)
            {
                delayedFillValue = targetFill;
                ApplyFill(delayedFill, delayedFillValue);
            }
            nextDrainTime = Time.unscaledTime + delayedBarWait;
            if (healthText != null)
            {
                healthText.text = prefix + Mathf.CeilToInt(current) + " / " + Mathf.CeilToInt(maximum) + suffix;
            }
        }

        private void ApplyFill(Image image, float value)
        {
            if (image == null)
            {
                return;
            }

            // Image.Type.Filled ignores fillAmount when no Sprite is assigned.
            // The HUD uses solid-color Images, so supply a shared white Sprite at runtime.
            if (image.sprite == null)
            {
                image.sprite = GetFallbackFillSprite();
            }

            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.fillOrigin = fillFromRight ? (int)Image.OriginHorizontal.Right : (int)Image.OriginHorizontal.Left;
            image.fillAmount = Mathf.Clamp01(value);
        }

        private static Sprite GetFallbackFillSprite()
        {
            if (fallbackFillSprite != null)
            {
                return fallbackFillSprite;
            }

            var texture = Texture2D.whiteTexture;
            fallbackFillSprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                100f);
            fallbackFillSprite.name = "BossHealthFillFallback";
            fallbackFillSprite.hideFlags = HideFlags.HideAndDontSave;
            return fallbackFillSprite;
        }
    }
}
