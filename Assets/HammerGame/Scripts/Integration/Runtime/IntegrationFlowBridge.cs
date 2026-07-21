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
        [Header("Scene references")]
        [SerializeField] private StageProgressionController stageProgression;
        [SerializeField] private PlayerLifeRespawnBridge playerLife;

        [Header("Enemy-free development controls")]
        [SerializeField] private bool enableDebugKeyboard = true;
        [SerializeField] private Key advanceStageKey = Key.N;
        [SerializeField] private Key restartStageKey = Key.R;
        [SerializeField] private Key simulateDeathKey = Key.K;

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
