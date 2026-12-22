using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class ModeEscTests
    {
        [Fact]
        public void TheEscThatClosedTheOverlayDoesNotEndTheMode()
        {
            Assert.True(ModeEsc.EndsMode(true, -10, 50));    // in flight
            Assert.False(ModeEsc.EndsMode(true, 50, 50));    // the overlay closed in this frame
            Assert.False(ModeEsc.EndsMode(true, 49, 50));    // or as the last one ended
            Assert.True(ModeEsc.EndsMode(true, 48, 50));     // the next press
            Assert.False(ModeEsc.EndsMode(false, -10, 50));
        }

        [Fact]
        public void TheWindowTakesAnEscTheGameNeverRead()
        {
            // a replay on, a real press, no game read near: the window takes it (the F2 menu in a replay, T-0903; the window's look does not matter here)
            Assert.True(ModeEsc.WindowTakesEsc(true, true, -100, 50));
            Assert.True(ModeEsc.WindowTakesEsc(true, true, 40, 50));
            // the game read it this frame or the one before: its read closes the window, once
            Assert.False(ModeEsc.WindowTakesEsc(true, true, 50, 50));
            Assert.False(ModeEsc.WindowTakesEsc(true, true, 49, 50));
            // no mode on: the game's read is the one path as always
            Assert.False(ModeEsc.WindowTakesEsc(false, true, -100, 50));
            // a held key's repeat is not a press
            Assert.False(ModeEsc.WindowTakesEsc(true, false, -100, 50));
        }

        [Fact]
        public void InThePauseAnOpenLevelGoesBeforeTheWindowCloses()
        {
            // a replay on, the game never read it, a dropdown / box / page open: it steps out, the window stays
            Assert.Equal(PauseBackStep.LeaveTextBox, ModeEsc.WindowEscInPause(true, true, -100, 50, true));
            // no level: BACK closes the window
            Assert.Equal(PauseBackStep.CloseOverlay, ModeEsc.WindowEscInPause(true, true, -100, 50, false));
            // the game read it (its own ladder acts) or no mode: nothing here, level or not
            Assert.Equal(PauseBackStep.Pass, ModeEsc.WindowEscInPause(true, true, 50, 50, true));
            Assert.Equal(PauseBackStep.Pass, ModeEsc.WindowEscInPause(false, true, -100, 50, false));
        }

        [Fact]
        public void EscIsTheModesWhileOnAndJustAfterItEnds()
        {
            Assert.True(ModeEsc.Hides(false, false, true, -100, 50));
            // the mode's own Update ended it earlier in this frame, or the frame before
            Assert.True(ModeEsc.Hides(false, false, false, 50, 50));
            Assert.True(ModeEsc.Hides(false, false, false, 49, 51));
            // long after: the game's Esc opens the pause menu as always
            Assert.False(ModeEsc.Hides(false, false, false, 40, 50));
            Assert.False(ModeEsc.Hides(false, false, false, -100, 50));
        }

        [Fact]
        public void AtTheGamesPauseListEscIsTheGames()
        {
            // the overlay closed back to the pause list with noclip on: Esc closes the list, the mode stays
            Assert.False(ModeEsc.Hides(false, true, true, 50, 50));
            Assert.False(ModeEsc.EndsMode(true, 50, 50));
        }

        [Fact]
        public void WithTheOverlayUpItsOwnEscLadderTakesThePress()
        {
            // a panel or the window over a mode: Esc closes the overlay one level, as before
            Assert.False(ModeEsc.Hides(true, false, true, 50, 50));
            Assert.False(ModeEsc.Hides(true, false, false, 50, 50));
        }
    }
}
