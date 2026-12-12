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
            TitleLine.Spot s = TitleLine.Place(1751f, 1890f, 1064f, 1076f, 190f, 15f, 3f, 12);
            Assert.False(s.Above);
            Assert.Equal(1751f - 36f - 190f, s.X);
            Assert.True(s.X + 190f <= 1751f - 36f);                       // a gap of three font sizes, no overlap
            float baseLine = 1076f - TitleLine.BuildBase * 12f;           // the game's base line
            Assert.InRange(s.Y + 15f - 3f, baseLine - 0.5f, baseLine + 0.5f);   // ours, on a whole pixel
        }

        [Fact]
        public void ABiggerFontStillSharesTheBaseLine()
        {
            // 1024x768: the build line is 8.4 px tall, ours 11 px.
            TitleLine.Spot s = TitleLine.Place(775.6f, 873f, 756.7f, 765.1f, 175f, 14f, 3f, 11);
            Assert.False(s.Above);
            Assert.True(s.X + 175f <= 775.6f - 33f + 1f);
            float baseLine = 765.1f - TitleLine.BuildBase * 8.4f;
            Assert.InRange(s.Y + 14f - 3f, baseLine - 0.5f, baseLine + 0.5f);
            Assert.True(s.Y + 14f <= 768f);                               // on screen
        }

        [Fact]
        public void NoRoomToTheLeftGoesAboveNotOver()
        {
            TitleLine.Spot s = TitleLine.Place(150f, 250f, 228f, 236f, 175f, 14f, 3f, 11);
            Assert.True(s.Above);
            Assert.True(s.Y + 14f <= 228f);                               // clear of the build line
            Assert.Equal(75f, s.X);                                       // ends where the build line ends
            TitleLine.Spot edge = TitleLine.Place(100f, 160f, 228f, 236f, 175f, 14f, 3f, 11);
            Assert.Equal(TitleLine.Margin, edge.X);                       // never off the left edge
        }
    }
}
