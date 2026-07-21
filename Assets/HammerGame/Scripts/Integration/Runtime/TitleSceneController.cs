using HammerGame.Core.Events;
using HammerGame.Core.Flow;
using UnityEngine;

namespace HammerGame.Integration
{
    public sealed class TitleSceneController : MonoBehaviour
    {
        [Header("タイトル画面")]
        [SerializeField, Tooltip("タイトル画面でのハンマー投擲を開始入力として受信するイベントです。")]
        private HammerThrowEventChannel hammerThrowEvents;
        [SerializeField, Tooltip("ゲームシーンへ移動する前の画面フェードを制御します。")]
        private SceneFadeController sceneFader;
        [SerializeField, Tooltip("開始時に読み込むゲームシーン名です。Build Settingsの名前と一致させてください。")]
        private string gameSceneName = "GameScene";

        private bool throwStarted;

        private void OnEnable()
        {
            if (hammerThrowEvents != null)
            {
                hammerThrowEvents.Raised += OnHammerThrow;
            }
        }

        private void OnDisable()
        {
            if (hammerThrowEvents != null)
            {
                hammerThrowEvents.Raised -= OnHammerThrow;
            }
        }

        private void OnHammerThrow(HammerThrowEvent payload)
        {
            if (payload.Phase == HammerThrowPhase.Started)
            {
                throwStarted = true;
            }
            else if (throwStarted && payload.Phase == HammerThrowPhase.Exploded)
            {
                throwStarted = false;
                sceneFader?.LoadScene(gameSceneName);
            }
        }
    }
}
