using System.Collections;
using System.Collections.Generic;
using HammerGame.Core.Events;
using HammerGame.Core.Flow;
using HammerGame.Core.Life;
using HammerGame.Player;
using HammerGame.Stage.Enemies;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace HammerGame.Stage
{
    public sealed class StageProgressionController : MonoBehaviour
    {
        [Header("ステージ読み込み")]
        [SerializeField, Tooltip("読み込むステージと進行順を定義するStage Sequenceです。")]
        private StageSequence sequence;
        [SerializeField, Tooltip("現在のステージIDを他システムと共有するランタイム状態です。")]
        private StageRuntimeState stageState;
        [SerializeField, Tooltip("次ステージへ進めるかを管理するStage Progress Gateです。")]
        private StageProgressGate progressGate;
        [SerializeField, Tooltip("生成したステージContent Prefabの親にするTransformです。通常はLoadedContentです。")]
        private Transform contentParent;
        [SerializeField, Tooltip("ステージ開始位置へ移動させるPlayerのTransformです。")]
        private Transform player;
        [SerializeField, Tooltip("ステージごとのボス投擲エリアを設定するBoss Throw Aim Bridgeです。")]
        private BossThrowAimBridge bossThrowAimBridge;
        [SerializeField, Tooltip("有効にすると、ゲーム開始時に現在または最初のステージを自動読み込みします。")]
        private bool loadOnStart = true;

        [Header("ステージ切り替え演出")]
        [SerializeField, Tooltip("ステージ切り替え時の暗転に使うCanvas Groupです。")]
        private CanvasGroup fadeCanvasGroup;
        [SerializeField, Min(0f), Tooltip("暗転にかける時間（秒）です。")]
        private float fadeOutSeconds = 0.25f;
        [SerializeField, Min(0f), Tooltip("新ステージ表示までの明転にかける時間（秒）です。")]
        private float fadeInSeconds = 0.25f;
        [SerializeField, Tooltip("ステージ切り替えの各段階を他システムへ通知するイベントです。")]
        private StageTransitionEventChannel transitionEvents;

        [Header("死亡・再スタート")]
        [SerializeField, Tooltip("Player死亡を受信して現在ステージを再読み込みするイベントです。")]
        private PlayerDeathEventChannel playerDeathEvents;
        [SerializeField, Tooltip("リスポーン開始をカメラなどへ通知するイベントです。")]
        private RespawnEventChannel respawnEvents;
        [SerializeField, Tooltip("死亡後の再読み込み待ち時間とチェックポイント利用設定です。")]
        private RespawnSettings respawnSettings = new RespawnSettings();

        [Header("死亡理由表示")]
        [SerializeField, Tooltip("死亡理由を表示するTextです。未設定の場合は実行時に自動生成します。")]
        private Text deathReasonText;
        [SerializeField, Tooltip("死亡原因ごとの表示文章です。Inspectorから自由に変更できます。")]
        private DeathReasonTextSettings deathReasonMessages = new DeathReasonTextSettings();

        [Header("ステージメッセージ")]
        [SerializeField, Tooltip("ステージ開始時とボス着弾時の文章を表示するTextです。未設定なら自動生成します。")]
        private Text stageMessageText;
        [SerializeField, Tooltip("{0}が現在のステージ数、{1}が最大ステージ数です。")]
        private string stageNumberFormat = "STAGE {0}/{1}";
        [SerializeField, Min(0f), Tooltip("ステージ数を表示する秒数です。")]
        private float stageNumberDisplaySeconds = 1f;
        [SerializeField, TextArea, Tooltip("ボス向けの投擲が着弾したときに表示する文章です。")]
        private string bossImpactMessage = "ボスに命中！";
        [SerializeField, Min(0f), Tooltip("ボス着弾メッセージからステージ進行までの秒数です。")]
        private float bossImpactAdvanceDelay = 0.5f;
        [SerializeField, Tooltip("ボス向け投擲イベントです。未設定ならBoss Throw Aim Bridgeから取得します。")]
        private HammerThrowEventChannel directedThrowEvents;

        [Header("完了通知")]
        [SerializeField, Tooltip("ステージの生成とフェードインが完了したときに呼ばれます。")]
        private UnityEvent stageLoaded = new UnityEvent();
        [SerializeField, Tooltip("Stage Sequenceの最後のステージをクリアしたときに呼ばれます。")]
        private UnityEvent sequenceCompleted = new UnityEvent();
        [SerializeField]
        private UnityEvent stageCleared = new UnityEvent();

        private GameObject loadedContent;
        private RespawnService respawnService;
        private readonly List<BossHealthReceiver> trackedEnemies = new List<BossHealthReceiver>();
        private readonly HashSet<BossHealthReceiver> defeatedEnemies = new HashSet<BossHealthReceiver>();
        private readonly List<EnemyHealthReceiver> trackedStandardEnemies = new List<EnemyHealthReceiver>();
        private readonly HashSet<EnemyHealthReceiver> defeatedStandardEnemies = new HashSet<EnemyHealthReceiver>();
        private bool transitioning;
        private bool stageClearRaised;
        private bool gameplayPaused;
        private float timeScaleBeforePause = 1f;
        private PlayerMovement2D pausedMovement;
        private HammerOrbitThrowController pausedHammer;
        private bool resumeMovement;
        private bool resumeHammer;
        private readonly List<EnemyBrain2D> pausedEnemyBrains = new List<EnemyBrain2D>();

        public bool IsTransitioning => transitioning;
        public string CurrentStageId => stageState != null ? stageState.CurrentStageId : string.Empty;
        public GameObject LoadedContent => loadedContent;
        public UnityEvent SequenceCompleted => sequenceCompleted;
        public UnityEvent StageCleared => stageCleared;

        public void ResetToInitialStage()
        {
            stageState?.ResetToInitial();
        }

        private void Awake()
        {
            respawnService = new RespawnService(respawnSettings);
            respawnService.RespawnRequested += OnRespawnRequested;
            EnsureDeathReasonText();
            EnsureStageMessageText();
            SetDeathReasonVisible(false);
            SetStageMessageVisible(false);
            directedThrowEvents = directedThrowEvents != null
                ? directedThrowEvents
                : bossThrowAimBridge != null ? bossThrowAimBridge.DirectedThrowEvents : null;
            var distanceDisplay = GetComponentInChildren<ThrowDistanceDisplay>(true);
            distanceDisplay?.Bind(directedThrowEvents);
        }

        private void OnEnable()
        {
            if (playerDeathEvents != null)
            {
                playerDeathEvents.Raised += OnPlayerDied;
            }
            if (directedThrowEvents != null)
            {
                directedThrowEvents.Raised += OnDirectedThrow;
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
            if (directedThrowEvents != null)
            {
                directedThrowEvents.Raised -= OnDirectedThrow;
            }
            SetGameplayPaused(false);
        }

        private void OnDestroy()
        {
            UnsubscribeEnemies();
            SetGameplayPaused(false);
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
            ShowDeathReason(context);
            SetGameplayPaused(true);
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
                yield return new WaitForSecondsRealtime(delay);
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
            RevivePlayer();
            SetDeathReasonVisible(false);
            yield return ShowStageNumber(target);
            transitioning = false;
            RaiseTransition(fromStageId, target.StageId, StageTransitionPhase.Completed);
            stageLoaded.Invoke();
            TryCompleteStage();
        }

        private void RevivePlayer()
        {
            if (player == null)
            {
                return;
            }

            var playerLife = player.GetComponent<PlayerLifeRespawnBridge>();
            if (playerLife == null)
            {
                playerLife = player.GetComponentInParent<PlayerLifeRespawnBridge>();
            }
            if (playerLife == null)
            {
                playerLife = player.GetComponentInChildren<PlayerLifeRespawnBridge>();
            }

            playerLife?.Revive();
        }

        private void ShowDeathReason(DeathContext context)
        {
            EnsureDeathReasonText();
            if (deathReasonText == null)
            {
                return;
            }

            deathReasonText.text = deathReasonMessages != null
                ? deathReasonMessages.Resolve(context.Cause.Kind)
                : string.Empty;
            SetDeathReasonVisible(true);
        }

        private void SetDeathReasonVisible(bool visible)
        {
            if (deathReasonText != null)
            {
                deathReasonText.gameObject.SetActive(visible);
            }
        }

        private void EnsureDeathReasonText()
        {
            if (deathReasonText != null)
            {
                return;
            }

            var canvas = fadeCanvasGroup != null ? fadeCanvasGroup.GetComponentInParent<Canvas>() : null;
            if (canvas == null)
            {
                canvas = GetComponentInChildren<Canvas>(true);
            }
            if (canvas == null)
            {
                return;
            }

            var display = new GameObject("DeathReasonText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            display.transform.SetParent(canvas.transform, false);
            display.transform.SetAsLastSibling();
            deathReasonText = display.GetComponent<Text>();
            deathReasonText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            deathReasonText.fontSize = 42;
            deathReasonText.fontStyle = FontStyle.Bold;
            deathReasonText.alignment = TextAnchor.MiddleCenter;
            deathReasonText.color = Color.white;
            deathReasonText.raycastTarget = false;

            var outline = display.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            outline.effectDistance = new Vector2(2f, -2f);

            var rect = deathReasonText.rectTransform;
            rect.anchorMin = new Vector2(0.1f, 0.35f);
            rect.anchorMax = new Vector2(0.9f, 0.65f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void EnsureStageMessageText()
        {
            if (stageMessageText != null)
            {
                return;
            }

            var canvas = fadeCanvasGroup != null ? fadeCanvasGroup.GetComponentInParent<Canvas>() : null;
            if (canvas == null)
            {
                canvas = GetComponentInChildren<Canvas>(true);
            }
            if (canvas == null)
            {
                return;
            }

            var display = new GameObject("StageMessageText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            display.transform.SetParent(canvas.transform, false);
            display.transform.SetAsLastSibling();
            stageMessageText = display.GetComponent<Text>();
            stageMessageText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            stageMessageText.fontSize = 48;
            stageMessageText.fontStyle = FontStyle.Bold;
            stageMessageText.alignment = TextAnchor.MiddleCenter;
            stageMessageText.color = Color.white;
            stageMessageText.raycastTarget = true;

            var outline = display.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            outline.effectDistance = new Vector2(3f, -3f);

            var rect = stageMessageText.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private IEnumerator ShowStageNumber(StageDefinition target)
        {
            EnsureStageMessageText();
            var current = sequence != null ? sequence.IndexOf(target) + 1 : 1;
            var maximum = sequence != null ? Mathf.Max(1, sequence.Count) : 1;
            current = Mathf.Max(1, current);
            stageMessageText.text = FormatStageNumber(current, maximum);
            SetGameplayPaused(true);
            SetStageMessageVisible(true);
            if (stageNumberDisplaySeconds > 0f)
            {
                yield return new WaitForSecondsRealtime(stageNumberDisplaySeconds);
            }
            SetStageMessageVisible(false);
            SetGameplayPaused(false);
        }

        private string FormatStageNumber(int current, int maximum)
        {
            try
            {
                return string.Format(stageNumberFormat ?? string.Empty, current, maximum);
            }
            catch (System.FormatException)
            {
                return $"STAGE {current}/{maximum}";
            }
        }

        private void OnDirectedThrow(HammerThrowEvent payload)
        {
            if (payload.Phase != HammerThrowPhase.Impacted || !payload.AimedAtBoss || transitioning ||
                stageClearRaised || progressGate == null || !progressGate.CanProgress)
            {
                return;
            }

            StartCoroutine(CompleteStageAfterBossImpact());
        }

        private IEnumerator CompleteStageAfterBossImpact()
        {
            stageClearRaised = true;
            EnsureStageMessageText();
            stageMessageText.text = bossImpactMessage ?? string.Empty;
            SetGameplayPaused(true);
            SetStageMessageVisible(true);
            if (bossImpactAdvanceDelay > 0f)
            {
                yield return new WaitForSecondsRealtime(bossImpactAdvanceDelay);
            }
            SetStageMessageVisible(false);
            SetGameplayPaused(false);
            stageCleared.Invoke();
        }

        private void SetStageMessageVisible(bool visible)
        {
            if (stageMessageText != null)
            {
                stageMessageText.gameObject.SetActive(visible);
            }
        }

        private void SetGameplayPaused(bool paused)
        {
            if (gameplayPaused == paused)
            {
                return;
            }

            gameplayPaused = paused;
            if (paused)
            {
                timeScaleBeforePause = Time.timeScale;
                Time.timeScale = 0f;
                pausedMovement = player != null ? player.GetComponentInParent<PlayerMovement2D>() : null;
                pausedHammer = player != null ? player.GetComponentInParent<HammerOrbitThrowController>() : null;
                resumeMovement = pausedMovement != null && pausedMovement.enabled;
                resumeHammer = pausedHammer != null && pausedHammer.enabled;
                if (pausedMovement != null)
                {
                    pausedMovement.enabled = false;
                }
                if (pausedHammer != null)
                {
                    pausedHammer.enabled = false;
                }

                pausedEnemyBrains.Clear();
                if (loadedContent != null)
                {
                    foreach (var brain in loadedContent.GetComponentsInChildren<EnemyBrain2D>(true))
                    {
                        if (brain.enabled)
                        {
                            brain.enabled = false;
                            pausedEnemyBrains.Add(brain);
                        }
                    }
                }
                return;
            }

            Time.timeScale = timeScaleBeforePause;
            if (pausedMovement != null)
            {
                pausedMovement.enabled = resumeMovement;
            }
            if (pausedHammer != null)
            {
                pausedHammer.enabled = resumeHammer;
            }
            foreach (var brain in pausedEnemyBrains)
            {
                if (brain != null)
                {
                    brain.enabled = true;
                }
            }
            pausedEnemyBrains.Clear();
            pausedMovement = null;
            pausedHammer = null;
        }

        private void ApplyStage(StageDefinition definition)
        {
            var playerStart = definition.FallbackPlayerStart;
            var aimOrigin = definition.FallbackBossAimOrigin;
            var throwAreaSize = definition.FallbackBossThrowSize;
            BoxCollider2D throwArea = null;
            var anchors = loadedContent != null ? loadedContent.GetComponentInChildren<StageLayoutAnchors>() : null;
            if (anchors != null)
            {
                playerStart = anchors.PlayerStart;
                aimOrigin = anchors.BossAimOrigin;
                throwArea = anchors.ResolveBossThrowArea();
            }

            if (player != null)
            {
                player.position = new Vector3(playerStart.x, playerStart.y, player.position.z);
            }

            if (bossThrowAimBridge != null)
            {
                if (throwArea != null)
                {
                    bossThrowAimBridge.SetThrowArea(throwArea);
                }
                else
                {
                    bossThrowAimBridge.SetThrowArea(aimOrigin, throwAreaSize);
                }
            }

            progressGate?.BlockProgress();
            foreach (var enemy in GetComponentsInChildren<EnemyHealthReceiver>(true))
            {
                enemy.RestoreFullHealth();
            }
        }

        private void TrackStageEnemies()
        {
            stageClearRaised = false;
            defeatedEnemies.Clear();
            defeatedStandardEnemies.Clear();
            trackedEnemies.AddRange(GetComponentsInChildren<BossHealthReceiver>(true));
            foreach (var enemy in trackedEnemies)
            {
                enemy.Depleted += OnEnemyDefeated;
            }

            trackedStandardEnemies.AddRange(GetComponentsInChildren<EnemyHealthReceiver>(true));
            foreach (var enemy in trackedStandardEnemies)
            {
                enemy.Depleted += OnEnemyDefeated;
            }

            if (trackedStandardEnemies.Count == 0)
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
            foreach (var enemy in trackedStandardEnemies)
            {
                if (enemy != null)
                {
                    enemy.Depleted -= OnEnemyDefeated;
                }
            }
            trackedStandardEnemies.Clear();
            defeatedStandardEnemies.Clear();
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

            foreach (var enemy in trackedStandardEnemies)
            {
                if (enemy != null && !enemy.CanReceiveDamage && defeatedStandardEnemies.Add(enemy))
                {
                    GameRunKillCounter.RecordEnemyDefeated();
                }
            }

            TryCompleteStage();
        }

        private void TryCompleteStage()
        {
            if (transitioning || defeatedStandardEnemies.Count < trackedStandardEnemies.Count)
            {
                return;
            }

            progressGate?.AllowProgress();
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
