using UnityEngine;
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
        [SerializeField, Tooltip("HP数値の前に表示する文字列です。")]
        private string label = "BOSS ";
        [SerializeField, Tooltip("有効にするとHPバーが右から左へ減ります。")]
        private bool fillFromRight = true;
        [SerializeField, Min(0f), Tooltip("ダメージ後、遅延バーが減り始めるまでの待ち時間（秒）です。")]
        private float delayedBarWait = 0.35f;
        [SerializeField, Min(0.01f), Tooltip("遅延バーが1秒間に減る割合です。1で最大HP分を1秒で減らします。")]
        private float delayedBarDrainPerSecond = 0.5f;

        private float targetFill = 1f;
        private float delayedFillValue = 1f;
        private float nextDrainTime;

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
                healthText.text = label + Mathf.CeilToInt(current) + " / " + Mathf.CeilToInt(maximum);
            }
        }

        private void ApplyFill(Image image, float value)
        {
            if (image == null)
            {
                return;
            }
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.fillOrigin = fillFromRight ? (int)Image.OriginHorizontal.Right : (int)Image.OriginHorizontal.Left;
            image.fillAmount = Mathf.Clamp01(value);
        }
    }
}
