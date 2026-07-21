using NUnit.Framework;

namespace HammerGame.Integration.Tests
{
    public sealed class GameFlowTests
    {
        [TestCase(1, 2, true, GameRunResult.Ongoing)]
        [TestCase(2, 2, true, GameRunResult.Clear)]
        [TestCase(2, 2, false, GameRunResult.GameOver)]
        public void Result_IsDecidedAfterRequiredStageCount(
            int completedStages,
            int requiredStages,
            bool bossDefeated,
            GameRunResult expected)
        {
            Assert.That(
                GameManager.DetermineResult(completedStages, requiredStages, bossDefeated),
                Is.EqualTo(expected));
        }

        [TestCase(-1, 2, 1)]
        [TestCase(2, 2, 0)]
        [TestCase(3, 2, 1)]
        public void GameOverMenu_WrapsVerticalSelection(int input, int optionCount, int expected)
        {
            Assert.That(GameOverSceneController.WrapSelection(input, optionCount), Is.EqualTo(expected));
        }
    }
}
