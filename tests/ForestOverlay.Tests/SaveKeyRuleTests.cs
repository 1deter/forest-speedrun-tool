using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0940: the Practice tab reads its save key while shown.
    public class SaveKeyRuleTests
    {
        [Fact]
        public void InPlayTheBoundKeyMakesASpot()
        {
            Assert.True(SaveKeyRule.TabReads(true, true, true, false, false));
        }

        [Fact]
        public void NotAtTheTitleScreen()
        {
            Assert.False(SaveKeyRule.TabReads(false, true, true, false, false));
        }

        [Fact]
        public void NotOnAnotherKeyOrARelease()
        {
            Assert.False(SaveKeyRule.TabReads(true, true, false, false, false));
            Assert.False(SaveKeyRule.TabReads(true, false, true, false, false));
        }

        [Fact]
        public void NotWhileTypingOrUnderAConfirmBox()
        {
            Assert.False(SaveKeyRule.TabReads(true, true, true, true, false));
            Assert.False(SaveKeyRule.TabReads(true, true, true, false, true));
        }

        [Fact]
        public void TheGateStillHoldsTheKeyWithTheWindowOpen()
        {
            // so the tab's read is the only one: no double fire
            Assert.False(HotkeyGate.Allows("practice.saveSpot", true, false, false));
            Assert.True(HotkeyGate.Allows("practice.saveSpot", false, false, false));
        }
    }
}
