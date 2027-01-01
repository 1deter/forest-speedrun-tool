using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The one anti-aliased chevron (T-0701): its coverage per pixel.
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
        public void TheDrawnSideIsAWholePixelCountThatFollowsTheRow()
        {
            Assert.Equal(10f, ChevronImage.Side(10f));
            Assert.Equal(90f, ChevronImage.Side(200f));
            Assert.Equal(Math_Round(40f * 0.45f), ChevronImage.Side(40f));
            Assert.Equal(64 * 64, ChevronImage.Alpha(64, ChevronDir.Down).Length);
        }

        [Fact]
        public void AtTwelvePixelsTheEdgesArePartialTheCoreIsFullAndItIsSymmetric()
        {
            int full = 0, partial = 0, empty = 0;
            for (int y = 0; y < 12; y++)
                for (int x = 0; x < 12; x++)
                {
                    float c = ChevronImage.Coverage(12, x, y, ChevronDir.Down);
                    Assert.Equal(c, ChevronImage.Coverage(12, 11 - x, y, ChevronDir.Down), 4);   // left-right mirror
                    if (c >= 0.999f) full++; else if (c <= 0.001f) empty++; else partial++;
                }
            Assert.True(full >= 3, "core pixels full: " + full);
            Assert.True(partial >= 8, "edge pixels partial: " + partial);
            Assert.True(empty > 60, "most of the square is clear: " + empty);
            // the same shape at 12 px and the bytes drawn: partial alpha exists, nothing but 0..255
            byte[] a = ChevronImage.Alpha(12, ChevronDir.Down);
            Assert.Contains(a, b => b > 20 && b < 235);
        }

        [Fact]
        public void EverySmallSizeKeepsItsAntiAliasing()
        {
            for (int size = 10; size <= 24; size += 2)
            {
                byte[] a = ChevronImage.Alpha(size, ChevronDir.Right);
                Assert.Contains(a, b => b == 255);
                Assert.Contains(a, b => b > 20 && b < 235);
            }
        }

        // The game's option rows are 38.5 units high, the menu's 24 to 32.5 (Core/Dropdown.ChevronSide: 0.7 of the
        // row): a chevron is the same share of its row at 1080p, 1440p, 2560x1664 and 4K, to the pixel.
        [Theory]
        [InlineData(24f)]
        [InlineData(27f)]
        [InlineData(32.5f)]
        [InlineData(38.5f)]
        public void TheChevronKeepsItsShareOfTheRowUpToFourK(float row)
        {
            float want = row * 0.7f * 0.45f;
            foreach (int h in new[] { 1080, 1440, 1664, 2160 })
            {
                float k = MenuFrame.Scale(h);
                Assert.InRange(ChevronImage.Side(row * k * 0.7f), want * k - 0.51f, want * k + 0.51f);
            }
        }

        private static float Math_Round(float v) { return (float)System.Math.Round(v); }
    }
}
