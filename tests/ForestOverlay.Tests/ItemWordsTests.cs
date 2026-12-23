using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class ItemWordsTests
    {
        [Theory]
        [InlineData(null, "Load a game first.")]
        [InlineData("item database not found yet", "Load a game first.")]
        [InlineData("database held 0 entries, none usable", "Load a game first.")]
        [InlineData("item type has no _id/_name", "The game's item list cannot be read.")]
        public void NoItemListIsSaidWithoutTheReadersStatus(string status, string said)
        {
            Assert.Equal(said, ItemWords.NoList(status));
        }

        [Fact]
        public void CodeNamesBecomeRunnerWords()
        {
            Assert.Equal("Survival book", ItemWords.Say("SurvivalBook"));
            Assert.Equal("Walkie talkie", ItemWords.Say("WalkyTalky"));
        }

        // T-0863 (mock T-0712-lists add): the 100% list's words, then the tool's.
        [Fact]
        public void NamesRunnersCallOtherwiseComeFromTheTable()
        {
            Assert.Equal("Modern axe", ItemWords.Say("AxeModern"));
            Assert.Equal("Plane axe", ItemWords.Say("Axe Plane"));
            Assert.Equal("Modern bow", ItemWords.Say("RecurveBow"));
            Assert.Equal("Crossbow", ItemWords.Say("BowCross"));
            Assert.Equal("Flashlight", ItemWords.Say("PlasticTorch"));
            Assert.Equal("Modern bow flashlight", ItemWords.Say("PlasticTorch_ModernBow"));
            Assert.Equal("Megan's school photo", ItemWords.Say("PolaroidMegan"));
            Assert.Equal("Gun part 3", ItemWords.Say("FlintLock part 3"));
            Assert.Equal("Quiver", ItemWords.Say("Quiver "));
            Assert.Equal("Raccoon head", ItemWords.Say("AnimalHead_Racoon"));
            Assert.Equal("Boar head", ItemWords.Say("AnimalHead_Boar"));
            Assert.Equal("Modern axe", ItemWords.Say("axemodern"));   // case ignored
        }

        [Fact]
        public void OtherCodeNamesSplitIntoWordsInSentenceCase()
        {
            Assert.Equal("Air canister", ItemWords.Say("AirCanister"));
            Assert.Equal("Camcorder", ItemWords.Say("Camcorder"));
            Assert.Equal("Bible page 1", ItemWords.Say("BiblePage1"));
            Assert.Equal("Mushroom liberty cap", ItemWords.Say("MushroomLibertyCap"));
            Assert.Equal("Bone", ItemWords.Say("bone"));
            Assert.Equal("Artifact key", ItemWords.Say("artifactKey"));
            Assert.Equal("Map piece 1", ItemWords.Say("MapPiece_1"));
            Assert.Equal("Small rock", ItemWords.Say("Small Rock"));
        }

        [Fact]
        public void OtherNamesAreUnchanged()
        {
            Assert.Equal("Axe", ItemWords.Say("Axe"));
            Assert.Equal("", ItemWords.Say(null));
        }
    }
}
