using HammerGame.Core.Flow;
using HammerGame.Stage;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HammerGame.Integration
{
    public enum GameRunResult
    {
        Ongoing,
        Clear,
        GameOver
    }

    [DefaultExecutionOrder(-1000)]
    public sealed class GameManager : MonoBehaviour
    {
        [Header("Game Rules")]
        [SerializeField, Min(1)] private int requiredStageClearCount = 2;
        [SerializeField] private StageProgressionController stageProgression;
        [SerializeField] private BossHealthReceiver bossHealth;

        [Header("Scene Flow")]
        [SerializeField] private SceneFadeController sceneFader;
        [SerializeField] private string clearSceneName = "ClearScene";
        [SerializeField] private string gameOverSceneName = "GameOverScene";

        private int clearedStageCount;
        private bool runFinished;

        public int ClearedStageCount => clearedStageCount;
        public int RequiredStageClearCount => Mathf.Max(1, requiredStageClearCount);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureGameManager()
        {
            var sceneName = SceneManager.GetActiveScene().name;
            if (sceneName != "GameScene" && sceneName != "SampleScene")
            {
                return;
            }

            if (FindFirstObjectByType<GameManager>(FindObjectsInactive.Include) == null)
            {
                new GameObject(nameof(GameManager)).AddComponent<GameManager>();
            }
        }

        private void Awake()
        {
            ResolveReferences();
            GameRunKillCounter.BeginRun();
            stageProgression?.ResetToInitialStage();
            bossHealth?.RestoreFullHealth();
        }

        private void OnEnable()
        {
            ResolveReferences();
            stageProgression?.StageCleared.AddListener(OnStageCleared);
        }

        private void OnDisable()
        {
            stageProgression?.StageCleared.RemoveListener(OnStageCleared);
        }

        public static GameRunResult DetermineResult(int completedStages, int requiredStages, bool bossDefeated)
        {
            if (completedStages < Mathf.Max(1, requiredStages))
            {
                return GameRunResult.Ongoing;
            }

            return bossDefeated ? GameRunResult.Clear : GameRunResult.GameOver;
        }

        private void OnStageCleared()
        {
            if (runFinished)
            {
                return;
            }

            GameRunKillCounter.CommitStageClear();
            clearedStageCount++;
            var result = DetermineResult(clearedStageCount, RequiredStageClearCount, IsBossDefeated());
            if (result == GameRunResult.Ongoing && stageProgression != null && stageProgression.TryAdvanceToNextStage())
            {
                return;
            }

            FinishRun(result == GameRunResult.Clear ? GameRunResult.Clear : GameRunResult.GameOver);
        }

        private bool IsBossDefeated()
        {
            return bossHealth != null && !bossHealth.CanReceiveDamage;
        }

        private void FinishRun(GameRunResult result)
        {
            runFinished = true;
            var targetScene = result == GameRunResult.Clear ? clearSceneName : gameOverSceneName;
            if (sceneFader != null)
            {
                sceneFader.LoadScene(targetScene);
            }
            else if (!string.IsNullOrWhiteSpace(targetScene))
            {
                SceneManager.LoadScene(targetScene);
            }
        }

        private void ResolveReferences()
        {
            if (stageProgression == null)
            {
                stageProgression = FindFirstObjectByType<StageProgressionController>(FindObjectsInactive.Include);
            }
            if (bossHealth == null)
            {
                bossHealth = FindFirstObjectByType<BossHealthReceiver>(FindObjectsInactive.Include);
            }
            if (sceneFader == null)
            {
                sceneFader = FindFirstObjectByType<SceneFadeController>(FindObjectsInactive.Include);
            }
        }
    }
}
