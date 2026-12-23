using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class NavBatchRuleTests
    {
        [Fact]
        public void ARemovalJoinsABatchStillWaiting()
        {
            Assert.True(NavBatchRule.Waiting(12, 12, 0f, 7f));
            Assert.True(NavBatchRule.Waiting(12, 12, 6.9f, 7f));
        }

        [Fact]
        public void ABatchOfTheWorldBeforeALoadNeverRuns()
        {
            Assert.False(NavBatchRule.Waiting(12, -340, 1f, 7f));
        }

        [Fact]
        public void ABatchPastItsWaitIsOver()
        {
            Assert.False(NavBatchRule.Waiting(12, 12, 7.5f, 7f));
        }
    }
}
