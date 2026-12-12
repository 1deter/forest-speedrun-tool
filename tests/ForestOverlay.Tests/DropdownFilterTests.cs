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

        private static DropdownItem[] MockList()
        {
            return new[]
            {
                DropdownItem.Option("CAVE 8 - SINKHOLE CAVE"), DropdownItem.Option("HELL CAVE"), DropdownItem.Option("SNOW CAVE"),
                DropdownItem.Option("GOT ON A RAFT"), DropdownItem.Option("BUILT: RAFT"),
                DropdownItem.Option("CRAFTED: BOW"), DropdownItem.Option("CRAFTED: MOLOTOV"), DropdownItem.Option("CRAFTED: ARMOR"),
                DropdownItem.Option("GRABBED A ROPE"),
            };
        }

        private static string[] Shown(DropdownItem[] items, string q)
        {
            int[] rows = new int[items.Length];
            int n = DropdownMath.FilterRows(items, q, rows);
            string[] r = new string[n];
            for (int i = 0; i < n; i++) r[i] = items[rows[i]].Text;
            return r;
        }

        [Fact]
        public void TheMocksExamplesHlcAndRaft()
        {
            var items = MockList();
            string[] hlc = Shown(items, "HLC");
            Assert.Equal(2, hlc.Length);
            Assert.Contains("HELL CAVE", hlc);
            Assert.Contains("CAVE 8 - SINKHOLE CAVE", hlc);

            string[] raft = Shown(items, "RAFT");
            Assert.Contains("GOT ON A RAFT", raft);
            Assert.Contains("BUILT: RAFT", raft);
            Assert.Contains("CRAFTED: BOW", raft);
            Assert.Contains("CRAFTED: MOLOTOV", raft);
            Assert.Contains("CRAFTED: ARMOR", raft);
            Assert.DoesNotContain("GRABBED A ROPE", raft);
            // "CRAFTED" holds the letters together too, so it is no looser a match than "GOT ON A RAFT"
            Assert.Equal(5, raft.Length);
        }

        [Fact]
        public void MatchPositionsAreTheLitLetters()
        {
            int[] pos = new int[40];
            Assert.Equal(4, DropdownMath.MatchPositions("raft", "GOT ON A RAFT", pos));
            Assert.Equal(new[] { 9, 10, 11, 12 }, new[] { pos[0], pos[1], pos[2], pos[3] });
            Assert.Equal(3, DropdownMath.MatchPositions("h l c", "HELL CAVE", pos));
            Assert.Equal(new[] { 0, 2, 5 }, new[] { pos[0], pos[1], pos[2] });
            Assert.Equal(0, DropdownMath.MatchPositions("zq", "HELL CAVE", pos));
            Assert.Equal(0, DropdownMath.MatchPositions("", "HELL CAVE", pos));
        }
    }
}
