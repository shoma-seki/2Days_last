using System.Collections;
using System.Collections.Generic;
using HammerGame.Core.Events;
using HammerGame.Core.Flow;
using HammerGame.Core.Life;
using UnityEngine;
using UnityEngine.Events;

namespace HammerGame.Stage
{
    public sealed class StageProgressionController : MonoBehaviour
    {
        [Header("Sequence")]
        [SerializeField] private StageSequence sequence;
        [SerializeField] private StageRuntimeState stageState;
        [SerializeField] private StageProgressGate progressGate;
        [SerializeField] private Transform contentParent;
        [SerializeField] private Transform player;
        [SerializeField] private BossThrowAimBridge bossThrowAimBridge;
        [SerializeField] private bool loadOnStart = true;

        [Header("Transition")]
        [SerializeField] private CanvasGroup fadeCanvasGroup;
        [SerializeField, Min(0f)] private float fadeOutSeconds = 0.25f;
        [SerializeField, Min(0f)] private float fadeInSeconds = 0.25f;
        [SerializeField] private StageTransitionEventChannel transitionEvents;

        [Header("Restart")]
        [SerializeField] private PlayerDeathEventChannel playerDeathEvents;
        [SerializeField] private RespawnEventChannel respawnEvents;
        [SerializeField] private RespawnSettings respawnSettings = new RespawnSettings();

        [Header("Notifications")]
        [SerializeField] private UnityEvent stageLoaded = new UnityEvent();
        [SerializeField] private UnityEvent sequenceCompleted = new UnityEvent();

        private GameObject loadedContent;
        private RespawnService respawnService;
        private readonly List<BossHealthReceiver> trackedEnemies = new List<BossHealthReceiver>();
        private readonly HashSet<BossHealthReceiver> defeatedEnemies = new HashSet<BossHealthReceiver>();
        private bool transitioning;

        public bool IsTransitioning => transitioning;
        public string CurrentStageId => stageState != null ? stageState.CurrentStageId : string.Empty;
        public GameObject LoadedContent => loadedContent;
        public UnityEvent SequenceCompleted => sequenceCompleted;

        private void Awake()
        {
            respawnService = new RespawnService(respawnSettings);
            respawnService.RespawnRequested += OnRespawnRequested;
        }

        private void OnEnable()
        {
            if (playerDeathEvents != null)
            {
                playerDeathEvents.Raised += OnPlayerDied;
            }
        }

        private void Start()
        {
            if (loadOnStart && sequence != null)
            {
                var definition = sequence.Find(CurrentStageId) ?? sequence.First;
                if (definition != null)
                {
                    StartCoroutine(TransitionTo(definition, true, 0f));
                }
            }
        }

        private void OnDisable()
        {
            if (playerDeathEvents != null)
            {
                playerDeathEvents.Raised -= OnPlayerDied;
            }
        }

        private void OnDestroy()
        {
            UnsubscribeEnemies();
            if (respawnService != null)
            {
                respawnService.RespawnRequested -= OnRespawnRequested;
            }
        }

        public bool TryAdvanceToNextStage()
        {
            if (transitioning || progressGate == null || !progressGate.CanProgress || sequence == null)
            {
                return false;
            }

            var next = sequence.GetNext(CurrentStageId);
            GameRunKillCounter.CommitStageClear();
            if (next == null)
            {
                sequenceCompleted.Invoke();
                return false;
            }

            StartCoroutine(TransitionTo(next, false, 0f));
            return true;
        }

        public bool RestartCurrentStage()
        {
            if (transitioning || sequence == null)
            {
                return false;
            }

            var current = sequence.Find(CurrentStageId) ?? sequence.First;
            if (current == null)
            {
                return false;
            }

            StartCoroutine(TransitionTo(current, true, 0f));
            return true;
        }

        public bool LoadStage(string stageId)
        {
            if (transitioning || sequence == null)
            {
                return false;
            }

            var target = sequence.Find(stageId);
            if (target == null)
            {
                return false;
            }

            StartCoroutine(TransitionTo(target, false, 0f));
            return true;
        }

        private void OnPlayerDied(DeathContext context)
        {
            GameRunKillCounter.ResetCurrentStage();
            if (transitioning)
            {
                return;
            }

            respawnService.SetCurrentStage(CurrentStageId);
            respawnService.RequestRespawn();
        }

        private void OnRespawnRequested(RespawnRequest request)
        {
            respawnEvents?.Raise(request);
            var target = sequence != null ? sequence.Find(request.StageId) : null;
            if (target != null)
            {
                StartCoroutine(TransitionTo(target, true, request.DelaySeconds));
            }
        }

        private IEnumerator TransitionTo(StageDefinition target, bool restart, float delay)
        {
            transitioning = true;
            if (delay > 0f)
            {
                yield return new WaitForSeconds(delay);
            }

            var fromStageId = CurrentStageId;
            RaiseTransition(fromStageId, target.StageId, StageTransitionPhase.Requested);
            RaiseTransition(fromStageId, target.StageId, StageTransitionPhase.FadeOutStarted);
            yield return Fade(1f, fadeOutSeconds);

            RaiseTransition(fromStageId, target.StageId, StageTransitionPhase.ContentUnloadStarted);
            UnsubscribeEnemies();
            if (loadedContent != null)
            {
                Destroy(loadedContent);
                loadedContent = null;
                yield return null;
            }

            RaiseTransition(fromStageId, target.StageId, StageTransitionPhase.ContentLoadStarted);
            if (target.ContentPrefab != null)
            {
                loadedContent = Instantiate(target.ContentPrefab, contentParent != null ? contentParent : transform);
            }

            ApplyStage(target);
            TrackStageEnemies();
            if (stageState != null && (!restart || stageState.CurrentStageId != target.StageId))
            {
                stageState.SetCurrentStage(target.StageId);
            }

            respawnService.SetCurrentStage(target.StageId);
            RaiseTransition(fromStageId, target.StageId, StageTransitionPhase.FadeInStarted);
            yield return Fade(0f, fadeInSeconds);
            transitioning = false;
            RaiseTransition(fromStageId, target.StageId, StageTransitionPhase.Completed);
            stageLoaded.Invoke();
        }

        private void ApplyStage(StageDefinition definition)
        {
            var playerStart = definition.FallbackPlayerStart;
            var aimOrigin = definition.FallbackBossAimOrigin;
            var throwRadius = definition.FallbackBossThrowRadius;
            var anchors = loadedContent != null ? loadedContent.GetComponentInChildren<StageLayoutAnchors>() : null;
            if (anchors != null)
            {
                playerStart = anchors.PlayerStart;
                aimOrigin = anchors.BossAimOrigin;
                throwRadius = anchors.BossThrowRadius;
            }

            if (player != null)
            {
                player.position = new Vector3(playerStart.x, playerStart.y, player.position.z);
            }

            if (bossThrowAimBridge != null)
            {
                bossThrowAimBridge.SetThrowArea(aimOrigin, throwRadius);
            }

            progressGate?.BlockProgress();
            foreach (var enemy in GetComponentsInChildren<BossHealthReceiver>(true))
            {
                enemy.RestoreFullHealth();
            }
        }

        private void TrackStageEnemies()
        {
            defeatedEnemies.Clear();
            trackedEnemies.AddRange(GetComponentsInChildren<BossHealthReceiver>(true));
            foreach (var enemy in trackedEnemies)
            {
                enemy.Depleted += OnEnemyDefeated;
            }

            if (trackedEnemies.Count == 0)
            {
                progressGate?.AllowProgress();
            }
        }

        private void UnsubscribeEnemies()
        {
            foreach (var enemy in trackedEnemies)
            {
                if (enemy != null)
                {
                    enemy.Depleted -= OnEnemyDefeated;
                }
            }
            trackedEnemies.Clear();
            defeatedEnemies.Clear();
        }

        private void OnEnemyDefeated()
        {
            foreach (var enemy in trackedEnemies)
            {
                if (enemy != null && !enemy.CanReceiveDamage && defeatedEnemies.Add(enemy))
                {
                    GameRunKillCounter.RecordEnemyDefeated();
                }
            }

            if (defeatedEnemies.Count < trackedEnemies.Count)
            {
                return;
            }

            progressGate?.AllowProgress();
            TryAdvanceToNextStage();
        }

        private IEnumerator Fade(float targetAlpha, float duration)
        {
            if (fadeCanvasGroup == null)
            {
                yield break;
            }

            fadeCanvasGroup.blocksRaycasts = targetAlpha > 0.5f;
            var startAlpha = fadeCanvasGroup.alpha;
            if (duration <= 0f)
            {
                fadeCanvasGroup.alpha = targetAlpha;
                yield break;
            }

            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                fadeCanvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            fadeCanvasGroup.alpha = targetAlpha;
        }

        private void RaiseTransition(string fromStageId, string toStageId, StageTransitionPhase phase)
        {
            transitionEvents?.Raise(new StageTransitionEvent(fromStageId, toStageId, phase));
        }
    }
}
