using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class SearchRankTests
    {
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
