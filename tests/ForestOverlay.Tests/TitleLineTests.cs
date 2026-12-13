using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The caption's numbers below are the game's, read over the bridge
    // (docs/game-notes.md *The title screen's build number*): right anchor
    // -95 units from the screen's right edge, "BUILD ID:" 48.15 units wide
    // at font size 10.
    public class TitleLineTests
    {
        [Fact]
        public void TextIsTheMenuTitleForm()
        {
            Assert.Equal("FOREST OVERLAY V0.24.456", TitleLine.Text("0.24.456"));
        }

        [Fact]
        public void EndsAGapBeforeTheCaptionsText()
        {
            TitleLine.Sides s = TitleLine.Beside(-95, 48.15f, 10);
            Assert.Equal(-173, s.Right);                       // as placed in game (bridge)
            float captionTextLeft = -95f - 48.15f;
            float gap = captionTextLeft - s.Right;
            Assert.InRange(gap, TitleLine.GapEm * 10f - 0.5f, TitleLine.GapEm * 10f + 0.5f);
        }

        [Fact]
        public void HasRoomSoTheLabelNeverShrinksTheText()
        {
            TitleLine.Sides s = TitleLine.Beside(-95, 48.15f, 10);
            Assert.Equal(TitleLine.Room, s.Right - s.Left);
            Assert.True(TitleLine.Room >= 2 * 205);            // "OVERLAY V0.24.456" printed 144.44 units wide; "FOREST " adds 7 of 17 characters (about 205)
        }

        [Theory]
        [InlineData(48.15f)]    // English
        [InlineData(80.4f)]     // a longer translated caption
        [InlineData(20f)]
        public void FollowsATranslatedCaption(float captionTextWidth)
        {
            TitleLine.Sides s = TitleLine.Beside(-95, captionTextWidth, 10);
            Assert.True(s.Right <= -95f - captionTextWidth - 29f);   // never over the caption's text
            Assert.True(s.Left < s.Right);
        }

        [Fact]
        public void TheGapGrowsWithTheFont()
        {
            int at10 = TitleLine.Beside(0, 0f, 10).Right, at20 = TitleLine.Beside(0, 0f, 20).Right;
            Assert.Equal(-30, at10);
            Assert.Equal(-60, at20);
        }
    }
}
