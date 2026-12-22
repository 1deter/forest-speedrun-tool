using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class StaggerPlanTests
    {
        [Fact]
        public void NothingUnderWay()
        {
            Assert.False(StaggerPlan.Landing(false, false, StaggerPlan.Look));
            Assert.False(StaggerPlan.Landing(false, false, 0f));
        }

        [Theory]
        [InlineData(true, true, 0.55f)]    // just landed
        [InlineData(false, false, 0.55f)]  // the arms fading in, the look still slow
        [InlineData(true, false, 5f)]
        [InlineData(false, true, 5f)]
        public void EveryPartOfAHardLanding(bool jumpLand, bool pending, float look)
        {
            Assert.True(StaggerPlan.Landing(jumpLand, pending, look));
        }
    }
}
