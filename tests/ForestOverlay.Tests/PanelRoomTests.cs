using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The held 100% list stays clear of the timer at the top right (T-0752 F5).
    public class PanelRoomTests
    {
        [Fact]
        public void AnElementInTheRightHalf_BoundsThePanel()
        {
            float left = PanelRoom.Fold(-1f, 1366f, 1170f, 190f, 180f);   // run 45's splits panel
            Assert.Equal(1170f, left);
        }

        [Fact]
        public void LeftHalfHiddenOrEmpty_AreIgnored_TheLeftMostRightElementWins()
        {
            float left = -1f;
            left = PanelRoom.Fold(left, 1920f, 100f, 300f, 200f);   // left half
            left = PanelRoom.Fold(left, 1920f, 1500f, 0f, 0f);      // never drawn
            Assert.Equal(-1f, left);
            left = PanelRoom.Fold(left, 1920f, 1500f, 400f, 300f);
            left = PanelRoom.Fold(left, 1920f, 1200f, 300f, 100f);
            Assert.Equal(1200f, left);
        }
    }
}
