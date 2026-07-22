using HammerGame.Core.Flow;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HammerGame.Integration
{
    public sealed class ClearSceneController : MonoBehaviour
    {
        [Header("クリア画面")]
        [SerializeField, Tooltip("倒した敵の合計数を表示するTextです。")]
        private Text defeatedCountText;
        [SerializeField, Tooltip("タイトルへ戻る際の画面フェードを制御します。")]
        private SceneFadeController sceneFader;
        [SerializeField, Tooltip("入力後に戻るタイトルシーン名です。Build Settingsの名前と一致させてください。")]
        private string titleSceneName = "TitleScene";
        [SerializeField, Min(0f), Tooltip("画面表示直後の誤入力を防ぐため、入力を受け付けない時間（秒）です。")]
        private float inputLockSeconds = 0.5f;

        private float readyAt;

        private void Start()
        {
            readyAt = Time.unscaledTime + inputLockSeconds;
            if (defeatedCountText != null)
            {
                defeatedCountText.text = FormatCountText(
                    defeatedCountText.text,
                    GameRunKillCounter.ConfirmedKills);
            }
        }

        public static string FormatCountText(string inspectorText, int count)
        {
            var template = inspectorText ?? string.Empty;
            var countText = Mathf.Max(0, count).ToString();
            return template.Contains("{count}")
                ? template.Replace("{count}", countText)
                : $"{template} {countText}".Trim();
        }

        private void Update()
        {
            if (Time.unscaledTime < readyAt || sceneFader == null || sceneFader.IsTransitioning)
            {
                return;
            }

            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                sceneFader.LoadScene(titleSceneName);
            }
        }
    }
}
