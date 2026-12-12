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
        public void ScoreFollowsTheMocksFuzzy()
        {
            Assert.Equal(DropdownMath.NoMatch, DropdownMath.Score("zq", "Cave exit"));
            Assert.Equal(0f, DropdownMath.Score("", "x"));
            Assert.Equal(DropdownMath.Score("C E", "Cave exit"), DropdownMath.Score("ce", "Cave exit"));
            // a word start (+3) beats a letter inside a word
            Assert.True(DropdownMath.Score("raft", "BUILT: RAFT") > DropdownMath.Score("raft", "CRAFTED: BOW"));
            Assert.Equal(13f, DropdownMath.Score("raft", "raft"), 3);   // 4 for the word start, then 3 a letter
        }

        [Fact]
        public void FilterIsFlatBestFirstAndSkipsHeadings()
        {
            var items = Events();
            int[] rows = new int[items.Length];
            int n = DropdownMath.FilterRows(items, "cave", rows, -1);
            Assert.Equal(2, n);
            Assert.Equal(new[] { 2, 1 }, new[] { rows[0], rows[1] });   // "Cave exit" starts with it
            n = DropdownMath.FilterRows(items, "vlc", rows, -1);   // letters spread out: "Reach the volcano"
            Assert.Equal(1, n);
            Assert.Equal(4, rows[0]);
            Assert.Equal(0, DropdownMath.FilterRows(items, "zzz", rows, -1));
        }

        [Fact]
        public void TheGroupAndTheGreySideWordsDoNotMatch()
        {
            var items = new[] { DropdownItem.Group("Endgame"), DropdownItem.Option("Reach the volcano", "1:23.4") };
            int[] rows = new int[items.Length];
            Assert.Equal("Endgame", DropdownMath.GroupOf(items, 1));
            Assert.Equal(0, DropdownMath.FilterRows(items, "endgame", rows, -1));
            Assert.Equal(0, DropdownMath.FilterRows(items, "123", rows, -1));
        }

        [Fact]
        public void ThePickIsNotListedAgain()
        {
            var items = MockList();
            int[] rows = new int[items.Length];
            int n = DropdownMath.FilterRows(items, "cave", rows, 1);   // HELL CAVE is the pick
            for (int i = 0; i < n; i++) Assert.NotEqual(1, rows[i]);
            Assert.Equal(2, n);
        }

        [Fact]
        public void OnlyLongListsHaveAFilterLine()
        {
            var items = Events();
            Assert.False(DropdownMath.Filterable(new[] { items[1], items[2] }));
            Assert.True(DropdownMath.Filterable(new[] { items[1], items[2], items[4], items[5], items[6], items[7], DropdownItem.Option("x") }));
        }

        [Fact]
        public void ShortLabelKeepsCaveNamesAndCutsNotes()
        {
            Assert.Equal("Entered Cave 8 - Sinkhole cave", DropdownMath.ShortLabel("Entered Cave 8 - Sinkhole cave"));
            Assert.Equal("Left Underwater cave 1", DropdownMath.ShortLabel("Left Underwater cave 1 (Blueprint cave)"));
            Assert.Equal("First input", DropdownMath.ShortLabel("First input - any key, button or movement"));
            Assert.Equal("Hold-to-interact pressed", DropdownMath.ShortLabel("Hold-to-interact pressed (the autosplitter's plane meal start)"));
            Assert.Equal("Got on: raft", DropdownMath.ShortLabel("Got on: raft"));
            Assert.Null(DropdownMath.ShortLabel(null));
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
            int n = DropdownMath.FilterRows(items, q, rows, -1);
            string[] r = new string[n];
            for (int i = 0; i < n; i++) r[i] = items[rows[i]].Text;
            return r;
        }

        [Fact]
        public void TheMocksExamplesHlcAndRaftInOrder()
        {
            var items = MockList();
            Assert.Equal(new[] { "HELL CAVE", "CAVE 8 - SINKHOLE CAVE" }, Shown(items, "HLC"));

            // word starts weigh more: the RAFT words first, the CRAFTED lines after, in list order
            Assert.Equal(new[] { "BUILT: RAFT", "GOT ON A RAFT", "CRAFTED: BOW", "CRAFTED: MOLOTOV", "CRAFTED: ARMOR" }, Shown(items, "RAFT"));
            Assert.Equal(new[] { "CAVE 8 - SINKHOLE CAVE" }, Shown(items, "SINK"));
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
