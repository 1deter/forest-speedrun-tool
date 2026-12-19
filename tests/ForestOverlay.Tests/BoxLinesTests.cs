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
