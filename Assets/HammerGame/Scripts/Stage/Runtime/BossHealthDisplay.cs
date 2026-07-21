using UnityEngine;
using UnityEngine.UI;

namespace HammerGame.Stage
{
    public sealed class BossHealthDisplay : MonoBehaviour
    {
        [SerializeField] private BossHealthReceiver healthSource;
        [SerializeField] private Image immediateFill;
        [SerializeField] private Image delayedFill;
        [SerializeField] private Text healthText;
        [SerializeField] private string label = "BOSS ";
        [SerializeField] private bool fillFromRight = true;
        [SerializeField, Min(0f)] private float delayedBarWait = 0.35f;
        [SerializeField, Min(0.01f)] private float delayedBarDrainPerSecond = 0.5f;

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
