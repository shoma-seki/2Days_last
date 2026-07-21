using HammerGame.Player;
using HammerGame.Stage;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HammerGame.Integration
{
    /// <summary>
    /// Scene-level glue only: revives the persistent player after a stage reload and
    /// exposes development controls while the future enemy-clear system remains external.
    /// </summary>
    public sealed class IntegrationFlowBridge : MonoBehaviour
    {
        [Header("シーン参照")]
        [SerializeField, Tooltip("ステージ移動・再スタートを実行するStage Progression Controllerです。")]
        private StageProgressionController stageProgression;
        [SerializeField, Tooltip("死亡テストに使用するPlayer Life Respawn Bridgeです。")]
        private PlayerLifeRespawnBridge playerLife;

        [Header("開発用キーボード操作")]
        [SerializeField, Tooltip("有効にすると、以下のキーでステージ進行や死亡をテストできます。製品版では無効化してください。")]
        private bool enableDebugKeyboard = true;
        [SerializeField, Tooltip("次のステージへ進むデバッグキーです。")]
        private Key advanceStageKey = Key.N;
        [SerializeField, Tooltip("現在のステージを最初からやり直すデバッグキーです。")]
        private Key restartStageKey = Key.R;
        [SerializeField, Tooltip("プレイヤー死亡を発生させるデバッグキーです。")]
        private Key simulateDeathKey = Key.K;

        private bool observedTransition;

        private void Update()
        {
            if (stageProgression != null && stageProgression.IsTransitioning)
            {
                observedTransition = true;
            }
            else if (observedTransition)
            {
                observedTransition = false;
                playerLife?.Revive();
            }

            if (!enableDebugKeyboard || !Debug.isDebugBuild || Keyboard.current == null)
            {
                return;
            }

            if (Keyboard.current[advanceStageKey].wasPressedThisFrame)
            {
                stageProgression?.TryAdvanceToNextStage();
            }
            else if (Keyboard.current[restartStageKey].wasPressedThisFrame)
            {
                stageProgression?.RestartCurrentStage();
            }
            else if (Keyboard.current[simulateDeathKey].wasPressedThisFrame)
            {
                playerLife?.Kill();
            }
        }

    }
}
