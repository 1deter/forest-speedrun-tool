using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class FuzzyFindTests
    {
        // T-0958 (PR 88 round 3): a settings row is matched on its words then its label; the
        // matcher tries every place the first letter appears, so the g / n / h of "settings",
        // "SENDS", "THE" no longer hide the row, and the page words still find it.
        [Theory]
        [InlineData("god", "God mode: off", "GAME", "PLAYER")]
        [InlineData("no bl", "No blood on the screen: off", "GAME", "PLAYER")]
        [InlineData("hold ba", "Hold back runs: off", "GENERAL", "SENDS TO THE WEBSITE")]
        [InlineData("game", "God mode: off", "GAME", "PLAYER")]
        [InlineData("settings", "No blood on the screen: off", "GAME", "PLAYER")]
        [InlineData("settings", "Size, cm", "PAINT", "BRUSH")]
        public void ASettingsRowIsFoundByItsLabelAndItsPage(string query, string label, string page, string group)
        {
            Assert.True(FuzzyFind.Score(query, SearchLabels.SettingWords(page, group) + " " + label) >= 0);
        }

        [Fact]
        public void TheBestStartWins()
        {
            // the first g gives no match at all, the word start later does
            Assert.Equal(-1, FuzzyFind.Score("god", "settinGs") );
            Assert.True(FuzzyFind.Score("god", "settings God") >= 0);
            // a later prefix-like start scores better than an earlier spread one
            Assert.True(FuzzyFind.Score("mode", "m o d e mode") < FuzzyFind.Score("mode", "m o d e"));
        }

        [Fact]
        public void LettersInOrderMatchAndOthersDoNot()
        {
            Assert.True(FuzzyFind.Score("hud", "Edit HUD") >= 0);
            Assert.Equal(-1, FuzzyFind.Score("duh", "Edit HUD"));
            Assert.Equal(0, FuzzyFind.Score("", "anything"));
        }

        [Fact]
        public void APrefixBeatsAWordStartBeatsSpreadLetters()
        {
            int prefix = FuzzyFind.Score("hud", "HUD size");
            int word = FuzzyFind.Score("hud", "Edit HUD");
            int spread = FuzzyFind.Score("hud", "Show hidden unit data");
            Assert.True(prefix < word);
            Assert.True(word < spread);
        }
    
        [Fact]
        public void ScatteredHitsWithBigGapsDoNotMatch()
        {
            Assert.Equal(-1, FuzzyFind.Score("hud", "SITE URL: HTTPS://FOREST.DETER.CLOUD"));
            Assert.True(FuzzyFind.Score("hud", "HUD Show Title") >= 0);
            Assert.True(FuzzyFind.Score("hud", "HUD Show Title") < FuzzyFind.Score("hud", "Show hidden unit data"));
        }
}
}
