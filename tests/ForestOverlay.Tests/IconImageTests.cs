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

        // What the eye calls crisp, read from the pixels drawn (Core/Icons draws them one to one at a whole
        // position), at the menu's scale for 1080p, 1440p, 2560x1664 and 4K: a solid stroke in one piece (no
        // seam), and every pixel as lit as the part of it the shape covers (no blur): measured against the same
        // shape eight times larger with hard edges. Averaged over the edge: sharp is 0.06 at most, the same
        // picture half a pixel off (as the old strips were) 0.15 at least.
        [Theory]
        [InlineData(1080)]
        [InlineData(1440)]
        [InlineData(1664)]
        [InlineData(2160)]
        public void EveryIconIsCrispAtEveryScreenHeight(int screenH)
        {
            float k = MenuFrame.Scale(screenH);
            foreach (IconKind kind in System.Enum.GetValues(typeof(IconKind)))
                foreach (float units in new[] { 8f, 10f, 12f })   // the sides the menu draws them at
                {
                    int n = IconImage.PixelSide(units, k, 6);
                    Assert.InRange(n, units * k - 0.51f, units * k + 0.51f);
                    byte[] a = IconImage.Alpha(kind, n);
                    string at = kind + " " + n + " px";
                    Assert.True(Pieces(a, n) == 1, at + ": in " + Pieces(a, n) + " pieces");
                    float off = Off(kind, n, a);
                    Assert.True(off < 0.08f, at + ": off by " + off);
                    Assert.True(Off(kind, n, HalfAPixelRight(a, n)) > 0.12f, at + ": half a pixel off goes unseen");
                }
        }

        // The pieces the more than half lit pixels make (corners count as touching).
        private static int Pieces(byte[] a, int n)
        {
            bool[] seen = new bool[n * n];
            int pieces = 0;
            System.Collections.Generic.Stack<int> todo = new System.Collections.Generic.Stack<int>();
            for (int i = 0; i < a.Length; i++)
            {
                if (seen[i] || a[i] < 128) continue;
                pieces++;
                seen[i] = true;
                todo.Push(i);
                while (todo.Count > 0)
                {
                    int p = todo.Pop();
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int x = p % n + dx, y = p / n + dy;
                            if (x < 0 || y < 0 || x >= n || y >= n || seen[y * n + x] || a[y * n + x] < 128) continue;
                            seen[y * n + x] = true;
                            todo.Push(y * n + x);
                        }
                }
            }
            return pieces;
        }

        // How far the pixels are from what the shape covers of them: the average over the edge's pixels.
        private static float Off(IconKind kind, int n, byte[] a)
        {
            float sum = 0f;
            int edge = 0;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float is_ = a[y * n + x] / 255f, should = Covered(kind, n, x, y);
                    if (is_ == should && (is_ <= 0f || is_ >= 1f)) continue;
                    sum += System.Math.Abs(is_ - should);
                    edge++;
                }
            return sum / edge;
        }

        private static byte[] HalfAPixelRight(byte[] a, int n)
        {
            byte[] b = new byte[a.Length];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++) b[y * n + x] = (byte)((a[y * n + x] + (x > 0 ? a[y * n + x - 1] : 0)) / 2);
            return b;
        }

        // The share of a pixel the hard-edged shape covers.
        private static float Covered(IconKind kind, int n, int x, int y)
        {
            int lit = 0;
            for (int j = 0; j < 8; j++)
                for (int i = 0; i < 8; i++)
                    if (IconImage.Coverage(kind, n * 8, x * 8 + i, y * 8 + j) >= 0.5f) lit++;
            return lit / 64f;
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
