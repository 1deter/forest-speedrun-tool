using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The search menu's rows (T-0767): what MainWindowModule.Modes kept in
    // five parallel lists, with the same label, match text and help line.
    public class SearchIndexTests
    {
        [Fact]
        public void ARowKeepsItsPartsAndTheMenusMatchText()
        {
            SearchIndex ix = new SearchIndex();
            object target = new object();
            ix.Add("Open Runs", "Open Runs", SearchLabels.KindTab, target, "The runs tab.");
            Assert.Equal(1, ix.Count);
            Assert.Equal("OPEN RUNS", ix[0].Label);
            Assert.Equal("Open Runs Open Runs", ix[0].Match);   // words, a space, the label: as the menu built it
            Assert.Equal(SearchLabels.KindTab, ix[0].Kind);
            Assert.Same(target, ix[0].Target);
            Assert.Equal("The runs tab.", ix[0].Help);
            Assert.Equal(new[] { "Open Runs Open Runs" }, ix.MatchTexts);
        }

        [Fact]
        public void HelpIsOneLineAndNullsAreSafe()
        {
            SearchIndex ix = new SearchIndex();
            ix.Add(null, null, SearchLabels.KindSetting, null, "First line.\nSecond line that is not shown.");
            Assert.Equal("", ix[0].Label);
            Assert.Equal(SearchLabels.OneLine("First line.\nSecond line that is not shown.", SearchIndex.HelpWidth), ix[0].Help);
            Assert.DoesNotContain("\n", ix[0].Help);
        }

        [Fact]
        public void RankingRunsOverTheMatchTextsInOrder()
        {
            SearchIndex ix = new SearchIndex();
            ix.Add("Open Practice", "Open Practice", SearchLabels.KindTab, 0, "");
            ix.Add("Edit HUD", "edit hud layout move values", SearchLabels.KindAction, null, "");
            ix.Add("Open Runs", "Open Runs", SearchLabels.KindTab, 1, "");
            System.Collections.Generic.List<int> result = new System.Collections.Generic.List<int>();
            SearchRank.Rank(ix.MatchTexts, "runs", result, ix.Count);
            Assert.Equal(new[] { 2 }, result.ToArray());
            SearchRank.Rank(ix.MatchTexts, "", result, ix.Count);
            Assert.Equal(new[] { 0, 1, 2 }, result.ToArray());
        }

        [Fact]
        public void ClearEmptiesRowsAndMatchTexts()
        {
            SearchIndex ix = new SearchIndex();
            ix.Add("A", "a", SearchLabels.KindKey, null, "");
            ix.Clear();
            Assert.Equal(0, ix.Count);
            Assert.Empty(ix.MatchTexts);
        }
    }
}
