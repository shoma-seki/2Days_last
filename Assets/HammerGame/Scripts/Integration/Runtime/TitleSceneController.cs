using HammerGame.Core.Events;
using HammerGame.Core.Flow;
using UnityEngine;

namespace HammerGame.Integration
{
    public sealed class TitleSceneController : MonoBehaviour
    {
        [SerializeField] private HammerThrowEventChannel hammerThrowEvents;
        [SerializeField] private SceneFadeController sceneFader;
        [SerializeField] private string gameSceneName = "SampleScene";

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
