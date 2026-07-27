using HammerGame.Integration;
using HammerGame.Player;
using NUnit.Framework;

namespace HammerGame.Integration.Tests
{
    public sealed class BossThrowOpportunityFeedbackTests
    {
        [TestCase(true, HammerMotionState.Orbiting, true)]
        [TestCase(false, HammerMotionState.Orbiting, false)]
        [TestCase(true, HammerMotionState.Flying, false)]
        [TestCase(true, HammerMotionState.Landed, false)]
        public void PromptVisibility_RequiresInsideAreaAndUnthrownHammer(
            bool insideArea,
            HammerMotionState hammerState,
            bool expected)
        {
            Assert.That(
                BossThrowOpportunityFeedback.ShouldShowPrompt(insideArea, hammerState),
                Is.EqualTo(expected));
        }
    }
}
