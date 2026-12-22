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
                        // the box's own fill, as WinPx.Px sends it: corner rounded, size only multiplied
                        float x0 = BoxLines.Edge(ux, k), y0 = BoxLines.Edge(uy, k);
                        int ox = 4 - (int)x0, oy = 4 - (int)y0;
                        var fill = new int[(int)(uw * k) + 10, (int)(hgt * k) + 10];
                        Cover(fill, x0, y0, uw * k, hgt * k, ox, oy);
                        // the frame, from the code that draws it
                        var rects = new float[16];
                        int n = BoxLines.Frame(ux, uy, uw, hgt, line, k, rects);
                        Assert.Equal(4, n);
                        var hits = new int[fill.GetLength(0), fill.GetLength(1)];
                        for (int r = 0; r < n; r++) Cover(hits, rects[r * 4], rects[r * 4 + 1], rects[r * 4 + 2], rects[r * 4 + 3], ox, oy);
                        int t = (int)BoxLines.LinePx(line, k);
                        int w = hits.GetLength(0), h = hits.GetLength(1);
                        for (int a = 0; a < w; a++)
                            for (int b = 0; b < h; b++)
                            {
                                // the fill's outline, `t` pixels deep: lit, with an unlit pixel within t of it on some side
                                bool lit = fill[a, b] == 1;
                                bool edge = lit && (a < t || b < t || a + t >= w || b + t >= h
                                    || fill[a - t, b] == 0 || fill[a + t, b] == 0 || fill[a, b - t] == 0 || fill[a, b + t] == 0);
                                Assert.True(hits[a, b] == (edge ? 1 : 0),
                                    "k " + k + " step " + step + " h " + hgt + " line " + line + ": pixel " + (a - 4) + "," + (b - 4) + " drawn " + hits[a, b] + " times, fill " + fill[a, b]);
                            }
                    }
        }

        // The HUD draws through a scaling matrix (k 1 in WinPx): a key cap on the finish screen
        // lost its top edge (author's picture, 2026-12-22). Every edge pixel of the box's fill is
        // lit once by the frame, nothing else, at HUD scales under and over one and sub-pixel
        // places, the cap's own size (18 high) and others.
        [Theory]
        [InlineData(0.7f)]
        [InlineData(0.9f)]
        [InlineData(1f)]
        [InlineData(1.2f)]
        [InlineData(1.40625f)]   // 1080p, HUD scale 1
        [InlineData(1.875f)]
        public void UnderTheHudsMatrixAFrameLightsEveryEdgePixelOnce(float f)
        {
            float[] heights = { 18f, 19.5f, 24f, 31.25f };
            float[] offsets = { 0f, 0.3f, 0.5f, 0.77f };
            var rects = new float[16];
            for (int step = 0; step < 60; step++)
                foreach (float hgt in heights)
                    foreach (float off in offsets)
                    {
                        float ux = 3f + step * 0.37f, uy = 5f + step * 0.61f, uw = 30.4f;
                        // the fill as the matrix puts it on the screen
                        float fx = ux * f + off, fy = uy * f + off, fw = (ux + uw) * f + off - fx, fh = (uy + hgt) * f + off - fy;
                        int ox = 4 - (int)fx, oy = 4 - (int)fy;
                        var fill = new int[(int)fw + 10, (int)fh + 10];
                        Cover(fill, fx, fy, fw, fh, ox, oy);
                        int n = BoxLines.FrameScaled(ux, uy, uw, hgt, 1f, f, off, f, off, rects);
                        Assert.Equal(4, n);
                        var hits = new int[fill.GetLength(0), fill.GetLength(1)];
                        for (int r = 0; r < n; r++)
                            Cover(hits, rects[r * 4] * f + off, rects[r * 4 + 1] * f + off, rects[r * 4 + 2] * f, rects[r * 4 + 3] * f, ox, oy);
                        int t = (int)System.Math.Max(1.0, System.Math.Floor(f + 0.5));
                        int w = hits.GetLength(0), h = hits.GetLength(1);
                        for (int a = 0; a < w; a++)
                            for (int b = 0; b < h; b++)
                            {
                                bool lit = fill[a, b] == 1;
                                bool edge = lit && (a < t || b < t || a + t >= w || b + t >= h
                                    || fill[a - t, b] == 0 || fill[a + t, b] == 0 || fill[a, b - t] == 0 || fill[a, b + t] == 0);
                                Assert.True(hits[a, b] == (edge ? 1 : 0),
                                    "f " + f + " step " + step + " h " + hgt + " off " + off + ": pixel " + (a - 4) + "," + (b - 4) + " drawn " + hits[a, b] + " times, fill " + fill[a, b]);
                            }
                    }
        }

        // A one-unit rule under the HUD's matrix (T-1290): always at least one pixel, the pixels a
        // fill lights when it lights any, and the pixel its middle is in when it lights none.
        [Theory]
        [InlineData(10.2f, 10.95f, 10f, 1f)]    // 0.75 px between two centres: lit none, its middle's pixel
        [InlineData(10.6f, 11.35f, 10f, 1f)]    // past 10.5, short of 11.5: its middle 10.975
        [InlineData(10.4f, 11.15f, 10f, 1f)]    // covers the centre 10.5
        [InlineData(10f, 11.2f, 10f, 1f)]
        [InlineData(10.5f, 12.5f, 10f, 2f)]
        [InlineData(3.3f, 20.7f, 3f, 18f)]
        public void ASpanOnTheScreenLightsItsPixelsAndNeverNone(float a, float b, float first, float count)
        {
            float n;
            float s0 = BoxLines.SpanPx(a, b, out n);
            Assert.Equal(first, s0);
            Assert.Equal(count, n);
        }

        [Fact]
        public void EveryOneUnitRuleUnderAHudScaleLightsOnePixelRow()
        {
            foreach (float f in new[] { 0.6f, 0.675f, 0.75f, 0.8f, 0.9f, 0.99f, 1.2f, 1.459f })
                for (int i = 0; i < 400; i++)
                {
                    float y = 3f + i * 0.173f, off = (i % 7) * 0.13f;
                    float n;
                    BoxLines.SpanPx(y * f + off, (y + 1f) * f + off, out n);
                    Assert.True(n >= 1f && n <= System.Math.Ceiling(f), "f " + f + " i " + i + ": " + n);
                }
        }

        // The HUD draws the lines as screen pixels with no matrix (a rect under one unit lost a side in
        // game between scales 1 and 1.5): every value whole, the same pixels FrameScaled maps to.
        [Theory]
        [InlineData(0.75f)]
        [InlineData(1.2f)]
        [InlineData(1.25f)]
        [InlineData(1.40625f)]
        [InlineData(1.459f)]
        public void TheHudsLinesInPixelsAreWholeAndTheSameAsThroughTheMatrix(float f)
        {
            var px = new float[16];
            var units = new float[16];
            for (int step = 0; step < 60; step++)
                foreach (float off in new[] { 0f, 0.3f, 0.77f })
                {
                    float ux = 3f + step * 0.37f, uy = 5f + step * 0.61f;
                    int n = BoxLines.FramePixels(ux, uy, 30.4f, 19.5f, 1f, f, off, f, off, px);
                    Assert.Equal(4, n);
                    Assert.Equal(n, BoxLines.FrameScaled(ux, uy, 30.4f, 19.5f, 1f, f, off, f, off, units));
                    for (int i = 0; i < n * 4; i++)
                    {
                        Assert.Equal(System.Math.Round(px[i]), px[i]);
                        float back = (i % 4) < 2 ? units[i] * f + off : units[i] * f;
                        Assert.True(System.Math.Abs(back - px[i]) < 0.001f, "f " + f + " step " + step + ": " + back + " vs " + px[i]);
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

        [Theory]
        [InlineData(18f, 1.40625f, 25f)]    // 25.3 px
        [InlineData(40.5f, 1.40625f, 57f)]  // 56.95 px
        [InlineData(4f, 1.875f, 7f)]        // 7.5 px: the pixel whose centre is the far end is not lit
        [InlineData(22.5f, 1f, 22.5f)]
        public void LitIsThePixelsAFillOfThatLengthLights(float units, float k, float px)
        {
            Assert.Equal(px, BoxLines.Lit(units, k));
        }

        [Fact]
        public void AFrameTooSmallForItsLinesDrawsLess()
        {
            var r = new float[16];
            Assert.Equal(0, BoxLines.Frame(0f, 0f, 10f, 0.2f, 1f, 1.40625f, r));
            Assert.Equal(1, BoxLines.Frame(0f, 0f, 10f, 1f, 1f, 1.40625f, r));   // one line high
            Assert.Equal(2, BoxLines.Frame(0f, 0f, 10f, 1.5f, 1f, 1.40625f, r)); // two lines, no sides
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

        // T-0993: at 1.875 a key edge at 7.5 px and one at 22.5 px must both go up, and every
        // border is the same number of pixels on all four sides of every cap.
        [Theory]
        [InlineData(4f, 1.875f, 8f)]
        [InlineData(12f, 1.875f, 23f)]
        [InlineData(0f, 1f, 0f)]
        public void TiesGoUp(float units, float f, float px)
        {
            Assert.Equal(px, BoxLines.SnapPx(units, f));
        }

        [Fact]
        public void EveryCapHasOneBorderWidthOnAllSides()
        {
            float[] b = new float[8];
            for (int col = 0; col < 8; col++)
                for (int row = 0; row < 4; row++)
                {
                    float x = 6f + col * 52f, y = 6f + row * 52f;
                    float line = BoxLines.Cap(x, y, 48f, 48f, 1.5f, 1.875f, b);
                    Assert.Equal(3f, line);
                    Assert.Equal(line, b[4] - b[0]);
                    Assert.Equal(line, b[5] - b[1]);
                    Assert.Equal(line, b[2] - b[6]);
                    Assert.Equal(line, b[3] - b[7]);
                }
        }

        [Fact]
        public void ABorderIsAtLeastOnePixel()
        {
            float[] b = new float[8];
            Assert.Equal(1f, BoxLines.Cap(0f, 0f, 20f, 20f, 0.1f, 1f, b));
        }
    }
}
