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
        [Header("ゲームルール")]
        [SerializeField, Min(1)] private int requiredStageClearCount = 2;
        [SerializeField] private StageProgressionController stageProgression;
        [SerializeField] private BossHealthReceiver bossHealth;

        [Header("シーン遷移")]
        [SerializeField] private SceneFadeController sceneFader;
        [SerializeField] private string clearSceneName = "ClearScene";
        [SerializeField] private string gameOverSceneName = "GameOverScene";

        [Header("BGM")]
        [SerializeField, Tooltip("ゲームシーン中にループ再生するBGMです。")]
        private AudioClip gameBgmClip;
        [SerializeField, Tooltip("BGMを再生するAudioSourceです。未設定時は自動作成します。")]
        private AudioSource bgmAudioSource;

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
            ConfigureAndPlayBgm();
            ResolveReferences();
            GameRunKillCounter.BeginRun();
            stageProgression?.ResetToInitialStage();
            bossHealth?.RestoreFullHealth();
        }

        private void ConfigureAndPlayBgm()
        {
            if (bgmAudioSource == null)
            {
                bgmAudioSource = gameObject.AddComponent<AudioSource>();
            }

            bgmAudioSource.playOnAwake = false;
            bgmAudioSource.loop = true;
            bgmAudioSource.clip = gameBgmClip;
            if (gameBgmClip != null)
            {
                bgmAudioSource.Play();
            }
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
            if (result == GameRunResult.Ongoing)
            {
                if (stageProgression != null && stageProgression.TryAdvanceToNextStage())
                {
                    return;
                }

                Debug.LogError("次のステージを読み込めません。Stage Sequence と必要クリア数の設定を確認してください。", this);
                return;
            }

            FinishRun(result);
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
