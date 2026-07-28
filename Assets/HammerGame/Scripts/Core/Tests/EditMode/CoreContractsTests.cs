using HammerGame.Core.Damage;
using HammerGame.Core.Events;
using HammerGame.Core.Flow;
using HammerGame.Core.Life;
using NUnit.Framework;
using UnityEngine;

namespace HammerGame.Core.Tests
{
    public sealed class CoreContractsTests
    {
        [Test]
        public void RespawnSettings_DefaultDelayIsPointThreeSeconds()
        {
            var service = new RespawnService();
            var request = service.RequestRespawn();

            Assert.That(request.DelaySeconds, Is.EqualTo(0.3f).Within(0.0001f));
        }

        [Test]
        public void DamageInfo_NormalizesInvalidAmount()
        {
            Assert.That(new DamageInfo(-5f).Amount, Is.Zero);
            Assert.That(new DamageInfo(float.NaN).Amount, Is.Zero);
        }

        [Test]
        public void HammerHitFeedback_NormalizesTravelDirection()
        {
            var feedback = new HammerHitFeedback(Vector2.zero, 1f, new Vector2(3f, 4f));

            Assert.That(feedback.Direction.x, Is.EqualTo(0.6f).Within(0.0001f));
            Assert.That(feedback.Direction.y, Is.EqualTo(0.8f).Within(0.0001f));
        }

        [Test]
        public void LifeState_EmitsEachStateTransitionOnce()
        {
            var state = new LifeState();
            var deaths = 0;
            var revives = 0;
            state.Died += _ => deaths++;
            state.Revived += () => revives++;

            Assert.That(state.Kill(new DeathContext("stage-02")), Is.True);
            Assert.That(state.Kill(new DeathContext("stage-02")), Is.False);
            Assert.That(state.Revive(), Is.True);
            Assert.That(state.Revive(), Is.False);
            Assert.That(deaths, Is.EqualTo(1));
            Assert.That(revives, Is.EqualTo(1));
        }

        [Test]
        public void RespawnService_RequestsCurrentStageAndCheckpoint()
        {
            var service = new RespawnService(new RespawnSettings(0.25f, true));
            RespawnRequest observed = default;
            service.RespawnRequested += request => observed = request;
            service.SetCurrentStage("stage-03");
            service.SetCheckpoint("entry");

            var request = service.RequestRespawn();

            Assert.That(request.StageId, Is.EqualTo("stage-03"));
            Assert.That(request.CheckpointId, Is.EqualTo("entry"));
            Assert.That(request.DelaySeconds, Is.EqualTo(0.25f));
            Assert.That(observed.StageId, Is.EqualTo(request.StageId));
        }

        [Test]
        public void EventChannel_RaisesTypedPayload()
        {
            var channel = ScriptableObject.CreateInstance<StageTransitionEventChannel>();
            StageTransitionEvent observed = default;
            channel.Raised += value => observed = value;

            channel.Raise(new StageTransitionEvent("stage-01", "stage-02", StageTransitionPhase.Requested));

            Assert.That(observed.ToStageId, Is.EqualTo("stage-02"));
            Object.DestroyImmediate(channel);
        }

        [Test]
        public void KillCounter_OnlyConfirmsKillsOnStageClear()
        {
            GameRunKillCounter.BeginRun();
            GameRunKillCounter.RecordEnemyDefeated();
            GameRunKillCounter.ResetCurrentStage();
            Assert.That(GameRunKillCounter.ConfirmedKills, Is.Zero);

            GameRunKillCounter.RecordEnemyDefeated();
            GameRunKillCounter.RecordEnemyDefeated();
            GameRunKillCounter.CommitStageClear();

            Assert.That(GameRunKillCounter.ConfirmedKills, Is.EqualTo(2));
            Assert.That(GameRunKillCounter.CurrentStageKills, Is.Zero);
        }
    }
}
