using HammerGame.Core.Damage;
using HammerGame.Core.Events;
using HammerGame.Core.Flow;
using HammerGame.Core.Life;
using UnityEngine;

namespace HammerGame.Player
{
    public sealed class PlayerLifeRespawnBridge : MonoBehaviour
    {
        [Header("死亡・リスポーン設定")]
        [SerializeField, Tooltip("現在のステージIDを共有するランタイム状態アセットです。")]
        private StageRuntimeState stageState;
        [SerializeField, Tooltip("死亡してから再開するまでの待ち時間と、チェックポイントを使用するかを設定します。")]
        private RespawnSettings respawnSettings = new RespawnSettings();
        [SerializeField, Tooltip("プレイヤー死亡をステージなどへ通知するイベントアセットです。")]
        private PlayerDeathEventChannel deathEvents;
        [SerializeField, Tooltip("リスポーン要求をカメラやステージへ通知するイベントアセットです。")]
        private RespawnEventChannel respawnEvents;

        [Header("効果音")]
        [SerializeField, Tooltip("プレイヤーが死亡したときに再生する音です。")]
        private AudioClip deathClip;
        [SerializeField, Tooltip("死亡音を再生するAudioSourceです。未設定時は自動作成します。")]
        private AudioSource deathAudioSource;

        private LifeState lifeState;
        private RespawnService respawnService;
        private HammerOrbitThrowController hammerController;

        public ILifeCycle LifeCycle => lifeState;
        public IRespawnService RespawnService => respawnService;

        private void Awake()
        {
            if (deathAudioSource == null)
            {
                deathAudioSource = gameObject.AddComponent<AudioSource>();
                deathAudioSource.playOnAwake = false;
            }
            hammerController = GetComponent<HammerOrbitThrowController>();
            EnsureInitialized();
        }

        private void OnEnable()
        {
            if (stageState != null)
            {
                stageState.CurrentStageChanged += OnStageChanged;
            }
        }

        private void OnDisable()
        {
            if (stageState != null)
            {
                stageState.CurrentStageChanged -= OnStageChanged;
            }
        }

        private void OnDestroy()
        {
            if (lifeState != null)
            {
                lifeState.Died -= OnDied;
            }
        }

        public bool Kill(DamageInfo cause = default)
        {
            EnsureInitialized();
            var stageId = stageState != null ? stageState.CurrentStageId : respawnService.CurrentStageId;
            return lifeState.Kill(new DeathContext(stageId, cause));
        }

        public bool Revive()
        {
            EnsureInitialized();
            if (!lifeState.Revive())
            {
                return false;
            }

            ResetPlayerRotation();
            return true;
        }

        private void ResetPlayerRotation()
        {
            var body = GetComponent<Rigidbody2D>();
            if (body != null)
            {
                body.angularVelocity = 0f;
                body.rotation = 0f;
                return;
            }

            transform.rotation = Quaternion.identity;
        }

        public void SetCheckpoint(string checkpointId)
        {
            EnsureInitialized();
            respawnService.SetCheckpoint(checkpointId);
        }

        private void EnsureInitialized()
        {
            if (lifeState == null)
            {
                lifeState = new LifeState();
                lifeState.Died += OnDied;
            }

            if (respawnService == null)
            {
                respawnService = new RespawnService(respawnSettings);
            }

            SynchronizeStage();
        }

        private void OnDied(DeathContext context)
        {
            if (deathClip != null && deathAudioSource != null)
            {
                deathAudioSource.PlayOneShot(deathClip);
            }
            hammerController?.ResetAfterDeath();
            deathEvents?.Raise(context);
            SynchronizeStage();
            var request = respawnService.RequestRespawn();
            respawnEvents?.Raise(request);
        }

        private void OnStageChanged(string stageId)
        {
            respawnService.SetCurrentStage(stageId);
        }

        private void SynchronizeStage()
        {
            var stageId = stageState != null ? stageState.CurrentStageId : string.Empty;
            if (respawnService.CurrentStageId != stageId)
            {
                respawnService.SetCurrentStage(stageId);
            }
        }
    }

}
