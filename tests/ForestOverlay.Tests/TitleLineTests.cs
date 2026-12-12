using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The build line's edges below are the game's, read over the bridge
    // (docs/game-notes.md *The title screen's build number*).
    public class TitleLineTests
    {
        [Fact]
        public void TextIsTheMenuTitleForm()
        {
            Assert.Equal("FOREST OVERLAY V0.24.456", TitleLine.Text("0.24.456"));
        }

        [Theory]
        [InlineData(11.84f, 12)]   // 1920x1080: 10 units
        [InlineData(8.42f, 11)]    // 1024x768: the game's line is 8 px, ours stays readable
        [InlineData(23.7f, 24)]    // 3840x2160
        public void FontFollowsTheBuildLineButStaysReadable(float buildHeight, int px)
        {
            Assert.Equal(px, TitleLine.FontPx(buildHeight));
        }

        [Fact]
        public void SitsLeftOfTheBuildLineOnItsBaseLine()
        {
            // 1920x1080: "BUILD ID:" starts at 1751, the number ends at 1890; the text box 1064..1076.
            // 1920x1080 (bridge): the build line's text box is (1750.69, 1064.48) 138.83 x 11.84; ours 169 x 15 at 12 px.
            TitleLine.Spot s = TitleLine.Place(1750.69f, 1889.52f, 1064.48f, 1076.32f, 169f, 15f, 12);
            Assert.False(s.Above);
            Assert.Equal(1545f, s.X);
            Assert.True(s.X + 169f <= 1750.69f - 36f);                    // a gap of three font sizes, no overlap
            Assert.Equal(1063f, s.Y);                                     // capitals on rows 1066-1074, as the game's (screenshot)
            float baseLine = 1076.32f - TitleLine.BuildBase * 11.84f;     // the game's base line
            Assert.InRange(s.Y + 12f, baseLine - 0.5f, baseLine + 0.5f);  // ours, on a whole pixel
        }

        [Fact]
        public void ABiggerFontStillSharesTheBaseLine()
        {
            // 1024x768: the build line is 8.4 px tall, ours 11 px.
            // 1024x768 (bridge): the build line (902.68, 756.97) 99.40 x 8.42; ours 154 x 14 at 11 px.
            TitleLine.Spot s = TitleLine.Place(902.68f, 1002.08f, 756.97f, 765.39f, 154f, 14f, 11);
            Assert.False(s.Above);
            Assert.Equal(715f, s.X);
            Assert.True(s.X + 154f <= 902.68f - 33f);
            float baseLine = 765.39f - TitleLine.BuildBase * 8.42f;
            Assert.InRange(s.Y + 11f, baseLine - 0.5f, baseLine + 0.5f);
            Assert.True(s.Y + 14f <= 768f);                               // on screen
        }

        [Fact]
        public void NoRoomToTheLeftGoesAboveNotOver()
        {
            TitleLine.Spot s = TitleLine.Place(150f, 250f, 228f, 236f, 175f, 14f, 11);
            Assert.True(s.Above);
            Assert.True(s.Y + 14f <= 228f);                               // clear of the build line
            Assert.Equal(75f, s.X);                                       // ends where the build line ends
            TitleLine.Spot edge = TitleLine.Place(100f, 160f, 228f, 236f, 175f, 14f, 11);
            Assert.Equal(TitleLine.Margin, edge.X);                       // never off the left edge
        }
    }
}
