using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class SearchRankTests
    {
        // T-1570: two presses leave the search; one press never does both.
        [Theory]
        [InlineData(false, false, true, PauseBackStep.LeaveTextBox)]
        [InlineData(false, false, false, PauseBackStep.CloseOverlay)]
        [InlineData(false, true, false, PauseBackStep.Pass)]
        [InlineData(true, false, false, PauseBackStep.Pass)]
        [InlineData(true, false, true, PauseBackStep.Pass)]
        public void EscLeavesTheBoxThenTheSearch(bool pausePath, bool spent, bool boxFocused, PauseBackStep does)
        {
            Assert.Equal(does, SearchRank.Esc(pausePath, spent, boxFocused));
        }

        [Fact]
        public void WheelMovesTheViewAndPullsTheSelectionIn()
        {
            int first = 0, sel = 0;
            SearchRank.Scroll(ref first, ref sel, 3, 10, 50);
            Assert.Equal(3, first); Assert.Equal(3, sel);          // selection pulled to the top row
            SearchRank.Scroll(ref first, ref sel, 100, 10, 50);
            Assert.Equal(40, first); Assert.Equal(40, sel);        // clamped to the last page
            sel = 49;
            SearchRank.Scroll(ref first, ref sel, -3, 10, 50);
            Assert.Equal(37, first); Assert.Equal(46, sel);        // pulled to the bottom row
            first = 0; sel = 2;
            SearchRank.Scroll(ref first, ref sel, 3, 10, 8);       // fits: nothing scrolls
            Assert.Equal(0, first); Assert.Equal(2, sel);
        }

        [Fact]
        public void OneRowGoesToTheMoreLineOnlyWhenTheListOverflows()
        {
            Assert.Equal(22, SearchRank.MatchRows(22, 22));
            Assert.Equal(21, SearchRank.MatchRows(22, 23));
            Assert.Equal(1, SearchRank.MatchRows(1, 5));
        }

        [Fact]
        public void BestMatchFirstAndNonMatchesLeftOut()
        {
            string[] labels = { "SHOW HIDDEN UNIT DATA", "EDIT HUD", "HUD SIZE", "SPLITS" };
            List<int> r = new List<int>();
            SearchRank.Rank(labels, "hud", r, 10);
            Assert.Equal(new[] { 2, 1, 0 }, r.ToArray());
        }

        [Fact]
        public void LimitAndEmptyQuery()
        {
            string[] labels = { "A", "B", "C" };
            List<int> r = new List<int>();
            SearchRank.Rank(labels, "", r, 2);
            Assert.Equal(new[] { 0, 1 }, r.ToArray());
        }

        [Fact]
        public void SelectionStaysInside()
        {
            Assert.Equal(0, SearchRank.Move(0, -1, 3));
            Assert.Equal(2, SearchRank.Move(2, 1, 3));
            Assert.Equal(1, SearchRank.Move(0, 1, 3));
            Assert.Equal(0, SearchRank.Move(5, 1, 0));
        }

        [Fact]
        public void ListFollowsTheSelection()
        {
            Assert.Equal(0, SearchRank.FirstRow(0, 5, 22, 10));
            Assert.Equal(3, SearchRank.FirstRow(0, 24, 22, 33 - 8));   // 25 matches: selection 24 is the last
            Assert.Equal(3, SearchRank.FirstRow(0, 24, 22, 25));
            Assert.Equal(2, SearchRank.FirstRow(5, 2, 22, 40));
            Assert.Equal(5, SearchRank.FirstRow(5, 10, 22, 40));
        }

        [Fact]
        public void SlashIgnoresAStaleBoxWhenTheWindowIsClosed()
        {
            Assert.True(SearchRank.SlashOpens(false, false, true));
            Assert.False(SearchRank.SlashOpens(false, true, true));
            Assert.False(SearchRank.SlashOpens(true, true, false));
            Assert.True(SearchRank.SlashOpens(false, true, false));
        }

        [Fact]
        public void ModesCycle()
        {
            Assert.Equal(UiMode.Panels, UiModes.Next(UiMode.Window));
            Assert.Equal(UiMode.Search, UiModes.Next(UiMode.Panels));
            Assert.Equal(UiMode.Window, UiModes.Next(UiMode.Search));
        }
    }
}
