using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // When the game's own menus may read input again after an overlay window (T-0634).
    public class ClickShieldTests
    {
        [Fact]
        public void WithNoWindowTheGameReadsEveryClick()
        {
            ClickShield s = new ClickShield();
            Assert.False(s.Frame(false, false, false));
            Assert.False(s.Frame(false, true, false));    // a press on the game's own menu
            Assert.False(s.Frame(false, false, true));    // and its release
            Assert.False(s.Armed);
        }

        [Fact]
        public void AnOpenWindowShutsTheGameOutWhateverTheMouseDoes()
        {
            ClickShield s = new ClickShield();
            Assert.True(s.Frame(true, false, false));
            Assert.True(s.Frame(true, true, false));
            Assert.True(s.Frame(true, false, true));
            Assert.True(s.Armed);
        }

        [Fact]
        public void AClickThatClosesTheWindowIsNeverTheGames()
        {
            // BACK: pressed and released with the window open, closed a frame later.
            ClickShield s = new ClickShield();
            Assert.True(s.Frame(true, true, false));      // press
            Assert.True(s.Frame(true, false, true));      // release: the overlay's button fires
            Assert.False(s.Frame(false, false, false));   // closed, nothing held: the game reads again
            Assert.False(s.Armed);
        }

        [Fact]
        public void AWindowClosedOnTheReleaseFrameStaysShutForThatFrame()
        {
            ClickShield s = new ClickShield();
            Assert.True(s.Frame(true, true, false));
            Assert.True(s.Frame(false, false, true));     // closed in the frame the button went up
            Assert.False(s.Frame(false, false, false));
        }

        [Fact]
        public void AWindowClosedUnderAHeldButtonWaitsForTheRelease()
        {
            // Esc with the mouse button down: the release must not be the game's click.
            ClickShield s = new ClickShield();
            Assert.True(s.Frame(true, true, false));
            Assert.True(s.Frame(false, true, false));
            Assert.True(s.Frame(false, true, false));
            Assert.True(s.Frame(false, false, true));     // the release itself
            Assert.False(s.Frame(false, false, false));
            Assert.False(s.Frame(false, true, false));    // the next press is the game's
        }

        [Fact]
        public void ReopeningWhileItWaitsKeepsItShut()
        {
            ClickShield s = new ClickShield();
            Assert.True(s.Frame(true, true, false));
            Assert.True(s.Frame(false, true, false));
            Assert.True(s.Frame(true, true, false));
            Assert.True(s.Frame(true, false, true));
            Assert.False(s.Frame(false, false, false));
        }
    }
}
