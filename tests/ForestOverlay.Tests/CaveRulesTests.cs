using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class CaveRulesTests
    {
        [Theory]
        [InlineData(95f, 95f, true)]      // on the ground
        [InlineData(95f, 140f, true)]     // in the air above it
        [InlineData(95f, 90f, true)]      // a cave mouth a few metres under it
        [InlineData(95f, 80f, false)]     // a cave
        [InlineData(0f, 60f, false)]      // in the sinkhole, above the terrain's lowest
        [InlineData(0f, -3f, false)]      // just below it
        [InlineData(0f, -190f, false)]    // deep in it
        [InlineData(1.5f, 2f, true)]      // a low beach
        public void OnlyASurfacePlaceOutsideTheSinkholeNeedsSolidGround(float terrain, float y, bool solid)
        {
            Assert.Equal(solid, CaveRules.NeedsSolidGround(terrain, y, false));
        }

        [Fact]
        public void ACaveStartsDeeperFromTheSurfaceThanFromACave()
        {
            Assert.False(CaveRules.InCave(95f, 90f, false));
            Assert.True(CaveRules.InCave(95f, 90f, true));
            Assert.True(CaveRules.InCave(95f, 88f, false));
            Assert.False(CaveRules.InCave(95f, 93f, true));
        }

        [Fact]
        public void GroundIsNeverAskedForWhereTheCaveStateIsOn()
        {
            for (float terrain = 0f; terrain <= 200f; terrain += 5f)
                for (float y = -300f; y <= 250f; y += 2.5f)
                    foreach (bool inCaves in new[] { false, true })
                        Assert.False(CaveRules.NeedsSolidGround(terrain, y, inCaves) && CaveRules.InCave(terrain, y, inCaves));
        }
    }
}
