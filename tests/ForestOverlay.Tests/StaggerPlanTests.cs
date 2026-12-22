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

        [Fact]
        public void OnlyTheHitsOwnWalkSpeed()
        {
            Assert.True(StaggerPlan.Frozen(1.2f));
            Assert.False(StaggerPlan.Frozen(6.5f));
            Assert.False(StaggerPlan.Frozen(1f));   // charging an attack
            Assert.False(StaggerPlan.Frozen(0f));   // seated
        }

        [Theory]
        [InlineData("gotHit", true)]
        [InlineData("rehit", true)]
        [InlineData("gotHitFall", true)]
        [InlineData("startState", false)]
        [InlineData("death", false)]
        [InlineData(null, false)]
        public void HitStatesNotADeath(string state, bool hit)
        {
            Assert.Equal(hit, StaggerPlan.HitState(state));
        }

        [Fact]
        public void TheLayerIsLoweredOnlyOnceTheBlastsStateIsLeft()
        {
            int left = StaggerPlan.LowerFrames;
            for (int i = 0; i < 100; i++) left = StaggerPlan.LowerLeft(left, true);
            Assert.Equal(StaggerPlan.LowerFrames, left);
            for (int i = 0; i < StaggerPlan.LowerFrames; i++) left = StaggerPlan.LowerLeft(left, false);
            Assert.Equal(0, left);
            Assert.Equal(0, StaggerPlan.LowerLeft(left, false));
        }
    }
}
