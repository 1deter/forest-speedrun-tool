using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The one anti-aliased chevron (T-0699): its coverage per pixel.
    public class ChevronImageTests
    {
        [Fact]
        public void TheStrokeIsSolidOnItsLineAndEmptyAwayFromIt()
        {
            // the down chevron's bottom point is at (0.5, 0.68): 64 px -> pixel (32, 43)
            Assert.Equal(1f, ChevronImage.Coverage(64, 32, 43, ChevronDir.Down), 3);
            Assert.Equal(0f, ChevronImage.Coverage(64, 32, 2, ChevronDir.Down), 3);
            Assert.Equal(0f, ChevronImage.Coverage(64, 2, 62, ChevronDir.Down), 3);
            Assert.Equal(0f, ChevronImage.Coverage(64, -1, 0, ChevronDir.Down), 3);
        }

        [Fact]
        public void TheEdgeIsAntiAliasedNotAStep()
        {
            bool partial = false;
            for (int y = 0; y < 64; y++)
            {
                float c = ChevronImage.Coverage(64, 32, y, ChevronDir.Down);
                Assert.InRange(c, 0f, 1f);
                if (c > 0.05f && c < 0.95f) partial = true;
            }
            Assert.True(partial);
        }

        [Fact]
        public void TheDirectionsAreTurnsOfTheSameShape()
        {
            for (int y = 0; y < 32; y += 3)
                for (int x = 0; x < 32; x += 3)
                {
                    float down = ChevronImage.Coverage(64, x, y, ChevronDir.Down);
                    Assert.Equal(down, ChevronImage.Coverage(64, x, 63 - y, ChevronDir.Up), 4);
                    Assert.Equal(down, ChevronImage.Coverage(64, y, x, ChevronDir.Right), 4);
                    Assert.Equal(down, ChevronImage.Coverage(64, 63 - y, x, ChevronDir.Left), 4);
                }
        }

        [Fact]
        public void TheDrawnSideIsAWholePixelCountInRange()
        {
            Assert.Equal(10f, ChevronImage.Side(10f));
            Assert.Equal(22f, ChevronImage.Side(200f));
            Assert.Equal(Math_Round(40f * 0.45f), ChevronImage.Side(40f));
            Assert.Equal(64 * 64, ChevronImage.Alpha(64, ChevronDir.Down).Length);
        }

        private static float Math_Round(float v) { return (float)System.Math.Round(v); }
    }
}
