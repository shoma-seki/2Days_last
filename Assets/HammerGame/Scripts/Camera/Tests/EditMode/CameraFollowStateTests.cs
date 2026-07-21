using HammerGame.Camera.Follow;
using HammerGame.Core.Flow;
using NUnit.Framework;
using UnityEngine;

namespace HammerGame.Camera.Tests
{
    public sealed class CameraFollowStateTests
    {
        [Test]
        public void BossThrow_FollowsHammer_ThenReturnsAfterExplosion()
        {
            var state = new CameraFollowState();

            state.Apply(CreateEvent(HammerThrowPhase.Released, true));
            Assert.That(state.Mode, Is.EqualTo(CameraFollowMode.Hammer));

            state.Apply(CreateEvent(HammerThrowPhase.Exploded, true));
            Assert.That(state.Mode, Is.EqualTo(CameraFollowMode.Player));
        }

        [Test]
        public void RegularThrow_DoesNotLeavePlayerFollow()
        {
            var state = new CameraFollowState();

            state.Apply(CreateEvent(HammerThrowPhase.Released, false));

            Assert.That(state.Mode, Is.EqualTo(CameraFollowMode.Player));
        }

        [TestCase(HammerThrowPhase.Impacted)]
        [TestCase(HammerThrowPhase.Cancelled)]
        public void TerminalThrowPhase_ReturnsToPlayer(HammerThrowPhase phase)
        {
            var state = new CameraFollowState();
            state.Apply(CreateEvent(HammerThrowPhase.Started, true));

            state.Apply(CreateEvent(phase, true));

            Assert.That(state.Mode, Is.EqualTo(CameraFollowMode.Player));
        }

        private static HammerThrowEvent CreateEvent(HammerThrowPhase phase, bool aimedAtBoss)
        {
            return new HammerThrowEvent(phase, null, Vector2.zero, Vector2.right, 0f, 0f, aimedAtBoss);
        }
    }
}
