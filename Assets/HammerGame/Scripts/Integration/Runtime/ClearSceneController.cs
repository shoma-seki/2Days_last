using HammerGame.Core.Flow;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HammerGame.Integration
{
    public sealed class ClearSceneController : MonoBehaviour
    {
        [SerializeField] private Text defeatedCountText;
        [SerializeField] private SceneFadeController sceneFader;
        [SerializeField] private string titleSceneName = "TitleScene";
        [SerializeField, Min(0f)] private float inputLockSeconds = 0.5f;

        private float readyAt;

        private void Start()
        {
            readyAt = Time.unscaledTime + inputLockSeconds;
            if (defeatedCountText != null)
            {
                defeatedCountText.text = $"ENEMIES DEFEATED: {GameRunKillCounter.ConfirmedKills}";
            }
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
