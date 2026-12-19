using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0962: a frame's corners are drawn once. T-0963: the hairline between two columns.
    public class BoxLinesTests
    {
        [Theory]
        [InlineData(10f, 18f, 1f)]
        [InlineData(0f, 464f, 0.74f)]
        [InlineData(-5f, 3f, 1f)]
        public void TheSidesRunBetweenTheTopAndBottomLinesAndNeverOverThem(float y, float height, float line)
        {
            float top, length;
            Assert.True(BoxLines.Sides(y, height, line, out top, out length));
            // the top line is y .. y + line, the bottom line y + height - line .. y + height
            Assert.Equal(y + line, top, 4);
            Assert.Equal(y + height - line, top + length, 4);
        }

        [Fact]
        public void TopBottomAndSidesTogetherCoverEachEdgePixelExactlyOnce()
        {
            // an 8 x 6 frame of 1 px lines, counted pixel by pixel
            const int W = 8, H = 6;
            var hits = new int[W, H];
            for (int x = 0; x < W; x++) { hits[x, 0]++; hits[x, H - 1]++; }
            float top, length;
            Assert.True(BoxLines.Sides(0f, H, 1f, out top, out length));
            for (int yy = (int)top; yy < (int)(top + length); yy++) { hits[0, yy]++; hits[W - 1, yy]++; }
            for (int x = 0; x < W; x++)
                for (int yy = 0; yy < H; yy++)
                {
                    bool edge = x == 0 || yy == 0 || x == W - 1 || yy == H - 1;
                    Assert.Equal(edge ? 1 : 0, hits[x, yy]);
                }
        }

        // The frame as WinPx.Frame draws it: edges and line thickness in whole screen pixels,
        // counted the way the screen fills them (a pixel is lit when its centre is covered).
        private static void Cover(int[,] hits, float x, float y, float w, float h, int ox, int oy)
        {
            for (int i = 0; i < hits.GetLength(0); i++)
                for (int j = 0; j < hits.GetLength(1); j++)
                {
                    float cx = i - ox + 0.5f, cy = j - oy + 0.5f;
                    if (cx >= x && cx < x + w && cy >= y && cy < y + h) hits[i, j]++;
                }
        }

        [Theory]
        [InlineData(1f)]         // 768p and outside the window
        [InlineData(1.25f)]
        [InlineData(1.40625f)]   // 1080p
        [InlineData(1.875f)]     // 1440p
        [InlineData(2.8125f)]    // 2160p
        public void AtEveryWindowScaleAFrameLightsEachEdgePixelOnceAndLeavesNoHole(float k)
        {
            float[] heights = { 18f, 19f, 21f, 22.5f, 27f, 32.5f };
            float[] lines = { 1f, 1f / k };   // the hand-drawn frames' unit line, the kit's one-pixel line
            for (int step = 0; step < 120; step++)
                foreach (float hgt in heights)
                    foreach (float line in lines)
                    {
                        // outside the window (k 1) nothing is rounded: whole units there, as the HUD lays out
                        bool whole = k == 1f;
                        if (whole && hgt != (int)hgt) continue;
                        float ux = step * (whole ? 1f : 1.5f), uy = step * (whole ? 1f : 0.5f), uw = whole ? 40f : 40.5f;
                        float x0 = BoxLines.Edge(ux, k), y0 = BoxLines.Edge(uy, k);
                        float x1 = BoxLines.Edge(ux + uw, k), y1 = BoxLines.Edge(uy + hgt, k);
                        float p = BoxLines.LinePx(line, k);
                        int ox = 4 - (int)x0, oy = 4 - (int)y0;
                        int w = (int)(x1 - x0), h = (int)(y1 - y0);
                        var hits = new int[w + 8, h + 8];
                        Cover(hits, x0, y0, x1 - x0, p, ox, oy);
                        Cover(hits, x0, y1 - p, x1 - x0, p, ox, oy);
                        float top, sides;
                        Assert.True(BoxLines.Sides(y0, y1 - y0, p, out top, out sides));
                        Cover(hits, x0, top, p, sides, ox, oy);
                        Cover(hits, x1 - p, top, p, sides, ox, oy);
                        int t = (int)p;
                        for (int i = 0; i < w + 8; i++)
                            for (int j = 0; j < h + 8; j++)
                            {
                                int fx = i - 4, fy = j - 4;
                                bool inside = fx >= 0 && fy >= 0 && fx < w && fy < h;
                                bool edge = inside && (fx < t || fy < t || fx >= w - t || fy >= h - t);
                                Assert.True(hits[i, j] == (edge ? 1 : 0),
                                    "k " + k + " step " + step + " h " + hgt + " line " + line + ": pixel " + fx + "," + fy + " drawn " + hits[i, j] + " times");
                            }
                    }
        }

        [Theory]
        [InlineData(1f, 1.40625f, 1f)]      // 1.4 px: one whole pixel
        [InlineData(1f, 1.875f, 2f)]
        [InlineData(0.2f, 1.40625f, 1f)]    // never under one pixel
        [InlineData(1f, 1f, 1f)]
        [InlineData(0.5f, 1f, 0.5f)]        // outside the window: as given
        public void AFrameLineIsAWholeNumberOfPixelsInTheWindow(float units, float k, float px)
        {
            Assert.Equal(px, BoxLines.LinePx(units, k));
        }

        [Fact]
        public void AnEdgeLandsWhereTheNextRectStarts()
        {
            const float K = 1.40625f;
            for (int i = 0; i < 400; i++)
                Assert.Equal(UiScale.WindowPx(i * 0.5f, K), BoxLines.Edge(i * 0.5f, K));
            Assert.Equal(10.3f, BoxLines.Edge(10.3f, 1f));
        }

        [Theory]
        [InlineData(2f, 1f)]
        [InlineData(1f, 1f)]
        [InlineData(0f, 1f)]
        public void AFrameThatIsAllTopAndBottomLineHasNoSides(float height, float line)
        {
            float top, length;
            Assert.False(BoxLines.Sides(0f, height, line, out top, out length));
        }

        [Fact]
        public void TheRuleSitsMidwayInTheGapAfterTheLeftColumn()
        {
            Assert.Equal(105f, BoxLines.RuleX(100f, 10f));
            Assert.Equal(MenuFrame.ColW + MenuFrame.ColGap * 0.5f, BoxLines.RuleX(MenuFrame.ColW, MenuFrame.ColGap));
        }

        [Fact]
        public void ARuleWithNoLengthIsNotDrawn()
        {
            Assert.True(BoxLines.RuleShows(0f, 0.5f));
            Assert.False(BoxLines.RuleShows(10f, 10f));
            Assert.False(BoxLines.RuleShows(10f, 4f));
        }
    }
}
