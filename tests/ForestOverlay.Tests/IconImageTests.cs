using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The small icons rasterised at device-pixel size (T-0593).
    public class IconImageTests
    {
        [Theory]
        [InlineData(IconKind.Cross, 12)]
        [InlineData(IconKind.Cross, 18)]
        [InlineData(IconKind.ArrowUpRight, 10)]
        [InlineData(IconKind.ArrowUpRight, 16)]
        [InlineData(IconKind.ChevronDown, 12)]
        [InlineData(IconKind.Ring, 11)]
        [InlineData(IconKind.Dot, 11)]
        public void EveryShapeHasFullPartialAndEmptyPixels(IconKind kind, int size)
        {
            byte[] a = IconImage.Alpha(kind, size);
            Assert.Equal(size * size, a.Length);
            Assert.Contains(a, b => b == 255);
            Assert.Contains(a, b => b > 20 && b < 235);
            Assert.Contains(a, b => b == 0);
        }

        [Fact]
        public void TheCrossIsSymmetricInBothDiagonalsAndCentred()
        {
            const int n = 14;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float c = IconImage.Coverage(IconKind.Cross, n, x, y);
                    Assert.Equal(c, IconImage.Coverage(IconKind.Cross, n, n - 1 - x, y), 3);
                    Assert.Equal(c, IconImage.Coverage(IconKind.Cross, n, x, n - 1 - y), 3);
                    Assert.Equal(c, IconImage.Coverage(IconKind.Cross, n, y, x), 3);
                }
            Assert.Equal(0f, IconImage.Coverage(IconKind.Cross, n, 0, 6), 3);   // the corners and edges are clear
            Assert.Equal(0f, IconImage.Coverage(IconKind.Cross, n, -1, 3), 3);
        }

        [Fact]
        public void TheArrowPointsUpAndRight()
        {
            const int n = 16;
            // the head sits at the top right, the tail at the bottom left, the opposite corners are clear
            Assert.True(IconImage.Coverage(IconKind.ArrowUpRight, n, 12, 3) > 0.9f);
            Assert.True(IconImage.Coverage(IconKind.ArrowUpRight, n, 3, 12) > 0.5f);
            Assert.Equal(0f, IconImage.Coverage(IconKind.ArrowUpRight, n, 1, 1), 3);
            Assert.Equal(0f, IconImage.Coverage(IconKind.ArrowUpRight, n, 14, 14), 3);
        }

        [Fact]
        public void ThePixelSideIsWholeAndNeverBelowTheMinimum()
        {
            Assert.Equal(12, IconImage.PixelSide(12f, 1f, 6));
            Assert.Equal(23, IconImage.PixelSide(12f, 1.9f, 6));
            Assert.Equal(48, IconImage.PixelSide(12f, 4f, 6));
            Assert.Equal(6, IconImage.PixelSide(2f, 1f, 6));
        }
    }
}
