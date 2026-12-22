using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0512: the dropdown's filter line (docs/mocks/T-0512.html rev 2, decisions.md *Filter dropdowns*).
    public class DropdownFilterTests
    {
        private static DropdownItem[] Opts(params string[] texts)
        {
            DropdownItem[] items = new DropdownItem[texts.Length];
            for (int i = 0; i < texts.Length; i++)
                items[i] = texts[i].StartsWith("#") ? DropdownItem.Group(texts[i].Substring(1)) : DropdownItem.Option(texts[i]);
            return items;
        }

        [Fact]
        public void OnlyListsOverSixChoicesHaveAFilterLine()
        {
            Assert.False(DropdownFilter.HasFilter(Opts("a", "b", "c", "d", "e", "f")));
            Assert.False(DropdownFilter.HasFilter(Opts("#G", "a", "b", "c", "#H", "d", "e", "f")));   // headings do not count
            Assert.True(DropdownFilter.HasFilter(Opts("a", "b", "c", "d", "e", "f", "g")));
            Assert.False(DropdownFilter.HasFilter(null));
        }

        [Fact]
        public void LettersInOrderAnywhereMatchCaseAndSpacesIgnored()
        {
            string q = DropdownFilter.Letters("H lC");
            Assert.Equal("hlc", q);
            Assert.NotEqual(DropdownFilter.NoMatch, DropdownFilter.Score("HELL CAVE", q, null));
            Assert.NotEqual(DropdownFilter.NoMatch, DropdownFilter.Score("CAVE 8 - SINKHOLE CAVE", q, null));
            Assert.Equal(DropdownFilter.NoMatch, DropdownFilter.Score("CAVE 1 - DEAD CAVE", q, null));
            // in order only
            Assert.Equal(DropdownFilter.NoMatch, DropdownFilter.Score("CLH", "hlc", null));
            // "raft" finds GOT ON A RAFT and CRAFTED: BOW alike (anywhere, not word starts only)
            Assert.NotEqual(DropdownFilter.NoMatch, DropdownFilter.Score("GOT ON A RAFT", "raft", null));
            Assert.NotEqual(DropdownFilter.NoMatch, DropdownFilter.Score("CRAFTED: BOW", "raft", null));
            Assert.Equal(0, DropdownFilter.Score("ANYTHING", "", null));
        }

        [Fact]
        public void AWordStartBeatsLettersInsideAWord()
        {
            int start = DropdownFilter.Score("GOT ON A RAFT", "raft", null);
            int inside = DropdownFilter.Score("CRAFTED: BOW", "raft", null);
            Assert.True(start > inside);
            // the okayed mock's weights: word starts count most, so "put" ranks
            // PICKED UP TIMMY (three word starts) over FIRST INPUT (inside a word)
            Assert.True(DropdownFilter.Score("PICKED UP TIMMY", "put", null) > DropdownFilter.Score("FIRST INPUT", "put", null));
        }

        [Fact]
        public void TheBestAlignmentIsWhereTheLettersAreLit()
        {
            int[] pos = new int[3];
            // "sc": the S of SNOW and the C of CAVE (word starts), not the S/C inside other words
            int[] two = new int[2];
            DropdownFilter.Score("SNOW CAVE", "sc", two);
            Assert.Equal(new[] { 0, 5 }, two);
            DropdownFilter.Score("CAVE 8 - SINKHOLE CAVE", "hlc", pos);
            Assert.Equal('H', "CAVE 8 - SINKHOLE CAVE"[pos[0]]);
            Assert.Equal('L', "CAVE 8 - SINKHOLE CAVE"[pos[1]]);
            Assert.Equal(18, pos[2]);   // the C of the last CAVE
        }

        [Fact]
        public void DigitsAfterLettersStartAWord()
        {
            Assert.True(DropdownFilter.IsWordStart("CAVE10", 4));
            Assert.False(DropdownFilter.IsWordStart("CAVE10", 5));
            Assert.True(DropdownFilter.IsWordStart("A-B", 2));
            Assert.True(DropdownFilter.IsWordStart("AB", 0));
        }

        [Fact]
        public void TypedRowsAreFlatBestFirstWithoutThePickOrHeadings()
        {
            DropdownItem[] items = Opts("#ENDGAME", "PICKED UP TIMMY", "#STARTS", "FIRST INPUT",
                                        "#CLOTHING", "PUT ON ANY CLOTHING", "PUT ON: TRACKSUIT");
            int[] rows = new int[items.Length], scores = new int[items.Length];
            int n = DropdownFilter.Rows(items, 6, "put", rows, scores);   // the pick (TRACKSUIT) is not listed
            Assert.Equal(3, n);
            Assert.Equal(1, rows[0]);   // PICKED UP TIMMY: three word starts
            Assert.Equal(5, rows[1]);   // PUT ON ANY CLOTHING: the letters together at a word start
            Assert.Equal(3, rows[2]);   // FIRST INPUT: inside a word
        }

        [Fact]
        public void TiesKeepTheListsOrder()
        {
            DropdownItem[] items = Opts("CAVE 2", "CAVE 1", "CAVE 3");
            int[] rows = new int[3], scores = new int[3];
            int n = DropdownFilter.Rows(items, -1, "cave", rows, scores);
            Assert.Equal(3, n);
            Assert.Equal(new[] { 0, 1, 2 }, rows);
        }

        [Fact]
        public void NoLettersListsAsTheOpenListDoes()
        {
            DropdownItem[] items = Opts("#A", "a1", "#B", "b1", "b2");
            int[] rows = new int[5], scores = new int[5];
            int n = DropdownFilter.Rows(items, 1, "", rows, scores);   // A's only option is the pick: its heading goes
            Assert.Equal(3, n);
            Assert.Equal(new[] { 2, 3, 4 }, new[] { rows[0], rows[1], rows[2] });
        }

        [Fact]
        public void NoMatchGivesNoRows()
        {
            DropdownItem[] items = Opts("a", "b");
            int[] rows = new int[2], scores = new int[2];
            Assert.Equal(0, DropdownFilter.Rows(items, -1, "zz", rows, scores));
        }

        [Fact]
        public void AnOptionsGroupIsTheHeadingAboveIt()
        {
            DropdownItem[] items = Opts("x", "#A", "a1", "#B", "b1");
            Assert.Equal("", DropdownFilter.GroupOf(items, 0));
            Assert.Equal("A", DropdownFilter.GroupOf(items, 2));
            Assert.Equal("B", DropdownFilter.GroupOf(items, 4));
        }

        [Fact]
        public void ArrowsSkipHeadingsAndStopAtTheEnds()
        {
            DropdownItem[] items = Opts("#A", "a1", "#B", "b1");
            int[] rows = { 0, 1, 2, 3 };
            Assert.Equal(1, DropdownFilter.FirstChoice(items, rows, 4));
            Assert.Equal(3, DropdownFilter.Step(items, rows, 4, 1, 1));
            Assert.Equal(3, DropdownFilter.Step(items, rows, 4, 3, 1));
            Assert.Equal(1, DropdownFilter.Step(items, rows, 4, 3, -1));
            Assert.Equal(1, DropdownFilter.Step(items, rows, 4, 1, -1));
            Assert.Equal(-1, DropdownFilter.Step(items, rows, 0, 0, 1));
        }

        [Fact]
        public void RevealKeepsTheLitRowInView()
        {
            Assert.Equal(0, DropdownFilter.Reveal(0, 3, 10, 20));
            Assert.Equal(3, DropdownFilter.Reveal(0, 12, 10, 20));
            Assert.Equal(2, DropdownFilter.Reveal(5, 2, 10, 20));
            Assert.Equal(10, DropdownFilter.Reveal(15, 19, 10, 20));
        }

        [Fact]
        public void LitWrapsNeighbouringLettersInOneTag()
        {
            Assert.Equal("<color=#ff0>PU</color>T ON <color=#ff0>T</color>", DropdownFilter.Lit("PUT ON T", new[] { 0, 1, 7 }, 3, "#ff0"));
            Assert.Equal("ABC", DropdownFilter.Lit("ABC", new int[0], 0, "#ff0"));
        }

        [Fact]
        public void ACutLitRowKeepsItsMarkupUpToTheCut()
        {
            string lit = DropdownFilter.Lit("PUT ON THE HAT", new[] { 0, 1, 7, 8 }, 4, "#ff0");
            // the cut lands inside a lit run: the colour is closed before the dots
            Assert.Equal("<color=#ff0>PU</color>T ON <color=#ff0>T</color>...", DropdownFilter.CutLit(lit, 8));
            // after a lit run: its close tag is not repeated
            Assert.Equal("<color=#ff0>PU</color>T...", DropdownFilter.CutLit(lit, 3));
            // right at the end of a lit run
            Assert.Equal("<color=#ff0>PU</color>...", DropdownFilter.CutLit(lit, 2));
            Assert.Equal("ABC...", DropdownFilter.CutLit("ABCDEF", 3));
            Assert.Equal("", DropdownFilter.CutLit("", 3));
        }

        [Fact]
        public void TypingTakesPrintableCharactersUpToTheCap()
        {
            Assert.Equal("a", DropdownFilter.Type("", 'a'));
            Assert.Equal("", DropdownFilter.Type("", ' '));        // a leading space is nothing
            Assert.Equal("a ", DropdownFilter.Type("a", ' '));
            Assert.Equal("a", DropdownFilter.Type("a", '\b'));
            Assert.Equal("a", DropdownFilter.Type("a", '\0'));
            Assert.Equal(new string('x', DropdownFilter.MaxQuery), DropdownFilter.Type(new string('x', DropdownFilter.MaxQuery), 'y'));
            Assert.Equal("a", DropdownFilter.Back("ab"));
            Assert.Equal("", DropdownFilter.Back(""));
        }

        // T-0863: the item lists' tight match - letters together, spaces in the text skipped.
        [Fact]
        public void TogetherNeedsTheLettersOneAfterAnother()
        {
            Assert.True(DropdownFilter.Together("MODERN AXE", "mod"));
            Assert.True(DropdownFilter.Together("MODERN AXE", "rnax"));
            Assert.False(DropdownFilter.Together("MARIGOLD", "mod"));
            Assert.False(DropdownFilter.Together("CAMCORDER", "mod"));
            Assert.True(DropdownFilter.Together("ANY", ""));
            Assert.False(DropdownFilter.Together("", "a"));
        }
    }
}
