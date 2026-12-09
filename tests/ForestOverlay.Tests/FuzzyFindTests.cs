using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class FuzzyFindTests
    {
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
