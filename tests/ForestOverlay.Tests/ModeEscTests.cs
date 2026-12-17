using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class ModeEscTests
    {
        [Fact]
        public void TheWindowClosesItselfOnEscWhileAModeIsOn()
        {
            Assert.True(ModeEsc.WindowClosesOnEsc(true, false, false));    // a replay: the game's Esc read closes nothing (T-0903)
            Assert.False(ModeEsc.WindowClosesOnEsc(false, false, false));  // no mode: the game's read does it, once
            Assert.False(ModeEsc.WindowClosesOnEsc(true, true, false));    // the pause menu's overlay has its own ladder
            Assert.False(ModeEsc.WindowClosesOnEsc(true, false, true));    // a focused box / an open list / Edit HUD's page goes first
        }

        [Fact]
        public void EscIsTheModesWhileOnAndJustAfterItEnds()
        {
            Assert.True(ModeEsc.Hides(false, true, -100, 50));
            // the mode's own Update ended it earlier in this frame, or the frame before
            Assert.True(ModeEsc.Hides(false, false, 50, 50));
            Assert.True(ModeEsc.Hides(false, false, 49, 51));
            // long after: the game's Esc opens the pause menu as always
            Assert.False(ModeEsc.Hides(false, false, 40, 50));
            Assert.False(ModeEsc.Hides(false, false, -100, 50));
        }

        [Fact]
        public void WithTheOverlayUpItsOwnEscLadderTakesThePress()
        {
            // a panel or the window over a mode: Esc closes the overlay one level, as before
            Assert.False(ModeEsc.Hides(true, true, 50, 50));
            Assert.False(ModeEsc.Hides(true, false, 50, 50));
        }
    }
}
