using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class FuzzyFindTests
    {
        // T-0958 (PR 88 round 3): the matcher is greedy from the left, so a settings row's words
        // lead with its label; behind "settings ..." the g / n / h of "settings", "SENDS", "THE"
        // are taken first and the row never matched.
        [Theory]
        [InlineData("god", "God mode: off", "settings GAME PLAYER")]
        [InlineData("no bl", "No blood on the screen: off", "settings GAME PLAYER")]
        [InlineData("hold ba", "Hold back runs: off", "settings GENERAL SENDS TO THE WEBSITE")]
        public void ASettingsRowMatchesWhenItsLabelLeadsTheWords(string query, string label, string place)
        {
            Assert.Equal(-1, FuzzyFind.Score(query, place + " " + label));
            Assert.True(FuzzyFind.Score(query, label + " " + place + " " + label) >= 0);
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
