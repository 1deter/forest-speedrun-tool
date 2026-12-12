using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0512: the dropdown's filter line - letters in order anywhere, best match first.
    public class DropdownFilterTests
    {
        private static DropdownItem[] Events()
        {
            return new[]
            {
                DropdownItem.Group("Caves"),
                DropdownItem.Option("Enter cave A"),
                DropdownItem.Option("Cave exit"),
                DropdownItem.Group("Endgame"),
                DropdownItem.Option("Reach the volcano"),
                DropdownItem.Option("Use the helicopter"),
                DropdownItem.Option("Pick up the axe"),
                DropdownItem.Option("Kill Megan"),
            };
        }

        [Fact]
        public void ScoreRanksPrefixThenRunThenSpread()
        {
            Assert.Equal(-1, DropdownMath.Score("zq", "Cave exit"));
            Assert.Equal(0, DropdownMath.Score("cav", "Cave exit"));
            Assert.True(DropdownMath.Score("exit", "Cave exit") < DropdownMath.Score("cxt", "Cave exit"));
            Assert.True(DropdownMath.Score("cxt", "Cave exit") >= 2000);
            Assert.Equal(0, DropdownMath.Score("", "x"));
            Assert.Equal(DropdownMath.Score("C E", "Cave exit"), DropdownMath.Score("ce", "Cave exit"));
        }

        [Fact]
        public void FilterIsFlatBestFirstAndSkipsHeadings()
        {
            var items = Events();
            int[] rows = new int[items.Length];
            int n = DropdownMath.FilterRows(items, "cave", rows);
            Assert.Equal(2, n);
            Assert.Equal(2, rows[0]);   // "Cave exit" starts with it
            Assert.Equal(1, rows[1]);
            n = DropdownMath.FilterRows(items, "vlc", rows);   // letters spread out: "Reach the volcano"
            Assert.Equal(1, n);
            Assert.Equal(4, rows[0]);
            Assert.Equal(0, DropdownMath.FilterRows(items, "zzz", rows));
        }

        [Fact]
        public void TheGroupShownAtTheRightMatchesToo()
        {
            var items = Events();
            int[] rows = new int[items.Length];
            Assert.Equal("Endgame", DropdownMath.GroupOf(items, 5));
            int n = DropdownMath.FilterRows(items, "endgame", rows);
            Assert.Equal(4, n);
        }

        [Fact]
        public void OnlyLongListsHaveAFilterLine()
        {
            var items = Events();
            Assert.False(DropdownMath.Filterable(new[] { items[1], items[2] }));
            Assert.True(DropdownMath.Filterable(new[] { items[1], items[2], items[4], items[5], items[6], items[7], DropdownItem.Option("x") }));
        }
    }
}
