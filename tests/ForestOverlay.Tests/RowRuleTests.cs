using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0900: no rule above a frame's first row, none under a band, a rule over every other row
    public class RowRuleTests
    {
        private const float NoBand = float.NaN;

        [Fact]
        public void TheFramesFirstRowHasNoRule()
        {
            Assert.True(RowRule.None(0f, 0f, 0f, NoBand, NoBand));          // Views WORLD, REPLAY
            Assert.True(RowRule.None(-120f, 0f, -120f, NoBand, NoBand));    // Deaths, drawn at -offset
        }

        [Fact]
        public void LaterRowsKeepTheirRule()
        {
            Assert.False(RowRule.None(36f, 0f, 0f, NoBand, NoBand));
            Assert.False(RowRule.None(-84f, 0f, -120f, NoBand, NoBand));
        }

        [Fact]
        public void NoFrameDrawingMeansEveryRowHasItsRule()
        {
            Assert.False(RowRule.None(0f, 0f, float.NaN, NoBand, NoBand));
        }

        [Fact]
        public void TheRowUnderABandHasNoRuleButItsNeighbourColumnDoes()
        {
            Assert.True(RowRule.None(49f, 0f, 0f, 0f, 49f));
            Assert.False(RowRule.None(49f, 536f, 0f, 0f, 49f));
        }
    }
}
