using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // Borderless windowed (T-0587): the style bits, the game's display row, the module's next step.
    public class DisplayModesTests
    {
        // Unity 5.6's windowed style: WS_OVERLAPPED | WS_CAPTION | WS_SYSMENU | WS_MINIMIZEBOX + WS_VISIBLE / WS_CLIPSIBLINGS.
        private const uint UnityWindowed = 0x10000000 | 0x04000000 | 0x00C00000 | 0x00080000 | 0x00020000;

        [Fact]
        public void BorderlessTakesTheFrameOffAndKeepsTheRest()
        {
            uint b = DisplayModes.Borderless(UnityWindowed);
            Assert.False(DisplayModes.HasFrame(b));
            Assert.Equal(0x10000000u | 0x04000000u, b);
            Assert.True(DisplayModes.HasFrame(UnityWindowed));
            Assert.True(DisplayModes.HasFrame(0x00040000));   // a sizing border alone is a frame
        }

        [Fact]
        public void RestoredPutsBackTheSavedStyleOrUnitysDefault()
        {
            uint b = DisplayModes.Borderless(UnityWindowed);
            Assert.Equal(UnityWindowed, DisplayModes.Restored(b, UnityWindowed));
            Assert.Equal(UnityWindowed, DisplayModes.Restored(b, 0));
            Assert.Equal(UnityWindowed, DisplayModes.Restored(b, b));   // a saved borderless style is no help
        }

        [Fact]
        public void TheRowReadsLikeTheGameWithTheThirdItemBorderless()
        {
            Assert.Equal(DisplayMode.Fullscreen, DisplayModes.FromIndex(0));
            Assert.Equal(DisplayMode.Windowed, DisplayModes.FromIndex(1));
            Assert.Equal(DisplayMode.Borderless, DisplayModes.FromIndex(2));
            Assert.Equal(DisplayMode.Windowed, DisplayModes.FromIndex(-1));
        }

        [Fact]
        public void TheThirdItemIsCasedLikeTheRow()
        {
            Assert.Equal("BORDERLESS WINDOWED", DisplayModes.BorderlessItem("FULLSCREEN", "WINDOWED"));
            Assert.Equal("borderless windowed", DisplayModes.BorderlessItem("fullscreen", "windowed"));
            Assert.Equal("Borderless Windowed", DisplayModes.BorderlessItem("Fullscreen", "Windowed"));
            Assert.Equal("Borderless Windowed", DisplayModes.BorderlessItem("", null));
        }

        [Fact]
        public void NothingHappensUnlessBorderlessIsChosenAndSettled()
        {
            Assert.Equal(DisplayStep.None, DisplayModes.Next(false, true, false, true, true, false, false));
            Assert.Equal(DisplayStep.None, DisplayModes.Next(true, true, true, false, true, false, false));
            Assert.Equal(DisplayStep.None, DisplayModes.Next(true, false, false, true, false, true, false));
        }

        [Fact]
        public void FullscreenIsLeftFirstAndAComebackEndsBorderless()
        {
            Assert.Equal(DisplayStep.LeaveFullscreen, DisplayModes.Next(true, true, false, false, false, false, false));
            Assert.Equal(DisplayStep.GiveUp, DisplayModes.Next(true, true, false, true, false, false, false));
        }

        [Fact]
        public void AltEnterTwiceIsBorderlessAgain()
        {
            // the module's own order (Modules/DisplayModeModule): in force, Alt+Enter, Alt+Enter again
            Assert.Equal(DisplayStep.GiveUp, DisplayModes.Next(true, true, false, true, false, false, false));
            Assert.False(DisplayModes.ComesBack(true, true, false, false));    // still full screen
            Assert.True(DisplayModes.ComesBack(true, false, false, true));     // the plain window with its title bar
            Assert.Equal(DisplayStep.Apply, DisplayModes.Next(true, false, false, true, true, false, false));
            Assert.Equal(DisplayStep.GiveUp, DisplayModes.Next(true, true, false, true, false, false, false));   // and once more
        }

        [Fact]
        public void BorderlessComesBackOnlyFromAltEnter()
        {
            Assert.False(DisplayModes.ComesBack(false, false, false, true));   // Windowed or Fullscreen was picked, or it never was on
            Assert.False(DisplayModes.ComesBack(true, false, true, true));     // minimised
            Assert.False(DisplayModes.ComesBack(true, false, false, false));   // full screen left by Alt+Tab: no frame
        }

        [Fact]
        public void AFrameBackOrAWindowOffItsMonitorIsAppliedAgain()
        {
            Assert.Equal(DisplayStep.Apply, DisplayModes.Next(true, false, false, false, true, false, false));
            Assert.Equal(DisplayStep.Apply, DisplayModes.Next(true, false, false, true, true, true, false));
            Assert.Equal(DisplayStep.Apply, DisplayModes.Next(true, false, false, true, false, false, false));
        }

        [Fact]
        public void AMinimisedWindowIsLeftAlone()
        {
            Assert.Equal(DisplayStep.None, DisplayModes.Next(true, false, false, true, true, false, true));
        }

        [Fact]
        public void ReapplyingStopsAfterAFewInARow()
        {
            Assert.True(DisplayModes.ApplyAgain(0));
            Assert.True(DisplayModes.ApplyAgain(DisplayModes.MaxApplies - 1));
            Assert.False(DisplayModes.ApplyAgain(DisplayModes.MaxApplies));
        }
    }
}
