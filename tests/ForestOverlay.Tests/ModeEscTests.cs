using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class ModeEscTests
    {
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
