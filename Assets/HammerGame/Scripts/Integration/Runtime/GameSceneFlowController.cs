using UnityEngine;

namespace HammerGame.Integration
{
    public sealed class GameSceneFlowController : MonoBehaviour
    {
        [Header("ゲーム終了時の遷移")]
        [SerializeField, Tooltip("クリアシーンへ移動する前の画面フェードを制御します。")]
        private SceneFadeController sceneFader;
        [SerializeField, Tooltip("全ステージ完了後に読み込むクリアシーン名です。")]
        private string clearSceneName = "ClearScene";

        public void ShowClearScene()
        {
            sceneFader?.LoadScene(clearSceneName);
        }
    }
}
