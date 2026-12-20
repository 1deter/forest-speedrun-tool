using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // Hotkeys while the overlay's window is open (author, 2026-12-13: T typed in a filter line restarted the checkpoint).
    public class HotkeyGateTests
    {
        private const int T = 116, Slash = 47, Space = 32, Return = 13, Backspace = 8, Keypad5 = 261, F2 = 283, F7 = 288, Mouse3 = 326, LeftBracket = 91;

        [Fact]
        public void WithTheWindowClosedEveryKeyFires()
        {
            Assert.True(HotkeyGate.Allows("run.restartCheckpoint", false, false, true));
            Assert.True(HotkeyGate.Allows("run.abort", false, false, false));
        }

        [Fact]
        public void TypingInABoxOutsideTheWindowHoldsTheKeysThatType()
        {
            // the live session's reply box: the window is closed, a letter typed there fires nothing
            Assert.False(HotkeyGate.Allows("run.restartCheckpoint", false, true, true));
            Assert.True(HotkeyGate.Allows("run.manualSplit", false, true, false));   // an F-key still works
        }

        [Fact]
        public void WithTheWindowOpenOnlyTheWindowsOwnKeysFire()
        {
            Assert.False(HotkeyGate.Allows("run.restartCheckpoint", true, false, true));
            Assert.True(HotkeyGate.Allows("practice.goToSpot", true, false, false));    // F7 restarts and closes the window (T-0986)
            Assert.False(HotkeyGate.Allows("practice.goToSpot", true, true, true));     // not when bound to a letter while typing
            Assert.False(HotkeyGate.Allows("run.manualSplit", true, false, false));
            Assert.False(HotkeyGate.Allows("timer.free.startStop", true, false, false));
            Assert.True(HotkeyGate.Allows("panel.main", true, false, false));         // F2 closes it
            Assert.True(HotkeyGate.Allows("tab.runs", true, false, false));
            Assert.True(HotkeyGate.Allows("ui.toggleAll", true, false, false));
            Assert.True(HotkeyGate.Allows("qa.mark", true, false, false));
            Assert.True(HotkeyGate.Allows("dump.write", true, false, false));
        }

        [Fact]
        public void WhileTypingNoKeyThatTypesFires()
        {
            Assert.False(HotkeyGate.Allows("panel.search", true, true, true));   // "/" goes into the box
            Assert.False(HotkeyGate.Allows("tab.runs", true, true, true));       // a tab key bound to a letter
            Assert.True(HotkeyGate.Allows("panel.main", true, true, false));     // F2 still closes the window
        }

        [Fact]
        public void TheKeysThatTypeText()
        {
            Assert.True(HotkeyGate.TypesText(T));
            Assert.True(HotkeyGate.TypesText(Slash));
            Assert.True(HotkeyGate.TypesText(Space));
            Assert.True(HotkeyGate.TypesText(Return));
            Assert.True(HotkeyGate.TypesText(Backspace));
            Assert.True(HotkeyGate.TypesText(Keypad5));
            Assert.True(HotkeyGate.TypesText(LeftBracket));
            Assert.False(HotkeyGate.TypesText(F2));
            Assert.False(HotkeyGate.TypesText(F7));
            Assert.False(HotkeyGate.TypesText(Mouse3));
            Assert.False(HotkeyGate.TypesText(0));
        }

        [Fact]
        public void UnknownOrEmptyIdsDoNotFireWhileOpen()
        {
            Assert.False(HotkeyGate.WorksWhileOpen(null));
            Assert.False(HotkeyGate.WorksWhileOpen(""));
            Assert.False(HotkeyGate.WorksWhileOpen("tas.stop"));
            Assert.False(HotkeyGate.WorksWhileOpen("panelmain"));
        }
    }
}
