using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class ModeEscTests
    {
        [Fact]
        public void EscIsTheModesWhileOnAndJustAfterItEnds()
        {
            Assert.True(ModeEsc.Hides(true, -100, 50));
            // the mode's own Update ended it earlier in this frame, or the frame before
            Assert.True(ModeEsc.Hides(false, 50, 50));
            Assert.True(ModeEsc.Hides(false, 49, 51));
            // long after: the game's Esc opens the pause menu as always
            Assert.False(ModeEsc.Hides(false, 40, 50));
            Assert.False(ModeEsc.Hides(false, -100, 50));
        }
    }
}
