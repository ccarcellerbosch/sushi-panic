using NUnit.Framework;
using SushiPanic.Domain.Board;

namespace SushiPanic.Tests.EditMode.Domain
{
    public sealed class MergeRulesTests
    {
        private const int ChainLength = 15;

        // Arguments: dragged chain and level, target chain and level, highest reachable level, expected outcome.
        [TestCase(0, 1, 0, 2, 15, DropOutcome.Swapped, TestName = "DifferentLevels_Swap")]
        [TestCase(0, 3, 1, 3, 15, DropOutcome.Swapped, TestName = "SameLevelOfAnotherChain_Swaps")]
        [TestCase(0, 2, 0, 2, 5, DropOutcome.Merged, TestName = "EqualItemsBelowTheReach_Merge")]
        [TestCase(0, 2, 0, 2, 2, DropOutcome.GateLocked, TestName = "EqualItemsBelowAnUnboughtGate_AreGateLocked")]
        [TestCase(0, 15, 0, 15, 15, DropOutcome.Swapped, TestName = "TwoFinalDishes_Swap")]
        public void Decide_FollowsTheDropTable(
            int draggedChain, int draggedLevel, int targetChain, int targetLevel, int reach, DropOutcome expected)
        {
            DropOutcome outcome = MergeRules.Decide(
                new Item(draggedChain, draggedLevel), new Item(targetChain, targetLevel), ChainLength, reach);

            Assert.That(outcome, Is.EqualTo(expected));
        }
    }
}
