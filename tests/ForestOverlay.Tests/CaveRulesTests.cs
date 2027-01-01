using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class CaveRulesTests
    {
        // T-2855: captured at y 95.05, left hanging in the ground at 91.67.
        [Fact]
        public void DroppedIsBelowThePlaceOnly()
        {
            UnityEngine.Vector3 at = new UnityEngine.Vector3(620f, 95.05f, -693f);
            Assert.True(CaveRules.Dropped(at, new UnityEngine.Vector3(620.3f, 91.67f, -693f)));
            Assert.False(CaveRules.Dropped(at, at - new UnityEngine.Vector3(0f, 0.2f, 0f)));
            Assert.False(CaveRules.Dropped(at, at + new UnityEngine.Vector3(0f, 3f, 0f)));
            Assert.False(CaveRules.Dropped(at, at + new UnityEngine.Vector3(5f, -3f, 0f)));
        }

        [Theory]
        [InlineData(95f, 650f, 95f, -693f, true)]     // on the ground
        [InlineData(95f, 650f, 140f, -693f, true)]    // in the air above it
        [InlineData(95f, 650f, 90f, -693f, true)]     // a cave mouth a few metres under it
        [InlineData(95f, 650f, 80f, -693f, false)]    // a cave
        [InlineData(0f, 120f, 90f, 20f, false)]       // in the sinkhole, above the terrain's lowest
        [InlineData(0f, 0f, -3f, 0f, false)]          // just below it
        [InlineData(0f, 161f, -190f, 52f, false)]     // deep in it
        [InlineData(95f, 60f, 95f, 200f, true)]       // on its rim
        [InlineData(0f, 367f, 41f, 1390f, true)]      // the yacht: the sea bed is at 0 too
        public void OnlyASurfacePlaceOutsideTheSinkholeNeedsSolidGround(float terrain, float x, float y, float z, bool solid)
        {
            Assert.Equal(solid, CaveRules.NeedsSolidGround(terrain, x, y, z, false));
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
                        Assert.False(CaveRules.NeedsSolidGround(terrain, 650f, y, -693f, inCaves) && CaveRules.InCave(terrain, y, inCaves));
        }
    }
}
