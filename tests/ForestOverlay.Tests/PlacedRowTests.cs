using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class PlacedRowTests
    {
        [Fact]
        public void The_heading_is_the_text_before_in_capitals()
        {
            Assert.Equal("DELTA", PlacedRow.Heading("Delta "));
            Assert.Equal("NEXT SPLIT", PlacedRow.Heading(" Next split "));
            Assert.Equal("", PlacedRow.Heading(""));
            Assert.Equal("", PlacedRow.Heading("   "));
            Assert.Equal("", PlacedRow.Heading(null));
        }

        [Fact]
        public void Run_values_are_the_timer_modules()
        {
            Assert.True(PlacedRow.IsRunValue(HudLines.All[HudLines.IndexOfKey("ShowRunDelta")]));
            Assert.True(PlacedRow.IsRunValue(HudLines.All[HudLines.IndexOfKey("ShowNextSplit")]));
            Assert.True(PlacedRow.IsRunValue(HudLines.All[HudLines.IndexOfKey("ShowLastTime")]));
            Assert.False(PlacedRow.IsRunValue(HudLines.All[HudLines.IndexOfKey("ShowSpeed")]));
            Assert.False(PlacedRow.IsRunValue(null));
        }

        [Fact]
        public void The_row_sits_150_above_the_bottom_at_1080()
        {
            Assert.Equal(1080f - 150f - 70f, PlacedRow.RowY(1080f, 70f));
            Assert.Equal(720f - 100f - 70f, PlacedRow.RowY(720f, 70f));
            Assert.Equal(0f, PlacedRow.RowY(100f, 200f));
        }

        [Fact]
        public void The_row_is_centred()
        {
            float[] one = PlacedRow.Lefts(1, 1920f, 150f, 64f);
            Assert.Equal(new[] { 885f }, one);
            float[] three = PlacedRow.Lefts(3, 1920f, 150f, 64f);
            Assert.Equal(new[] { 671f, 885f, 1099f }, three);
            Assert.Empty(PlacedRow.Lefts(0, 1920f, 150f, 64f));
            Assert.Equal(0f, PlacedRow.Lefts(20, 1920f, 150f, 64f)[0]);
        }

        [Fact]
        public void Next_is_the_comparisons_time_at_the_first_split_not_reached()
        {
            float n = float.NaN;
            Assert.Equal(182.0f, PlacedRow.NextCompare(new[] { 41.3f, n, n }, new[] { 42.5f, 182.0f, 408.5f }));
            Assert.True(float.IsNaN(PlacedRow.NextCompare(new[] { 41.3f, n, n }, new[] { 42.5f, n, 408.5f })));
            Assert.True(float.IsNaN(PlacedRow.NextCompare(new[] { 41.3f, 180f }, new[] { 42.5f, 182.0f })));
            Assert.True(float.IsNaN(PlacedRow.NextCompare(null, new[] { 1f })));
        }
    }
}
