using HammerGame.Core.Flow;
using UnityEngine;

namespace HammerGame.Integration
{
    public sealed class GameSceneFlowController : MonoBehaviour
    {
        [SerializeField] private SceneFadeController sceneFader;
        [SerializeField] private string clearSceneName = "ClearScene";

        private void Awake()
        {
            GameRunKillCounter.BeginRun();
        }

        public void ShowClearScene()
        {
            sceneFader?.LoadScene(clearSceneName);
        }
    }
}
