using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // An open list's lit band hangs left of its text; at the page's edge the text moves in (T-1013).
    public class DropdownTextShiftTests
    {
        [Fact]
        public void APressBesideAnOpenListIsLeftToTheControlThere()
        {
            Assert.True(DropdownMath.PressCloses(false, false, false));
            Assert.False(DropdownMath.PressCloses(false, false, true));   // Edit HUD's NEW under the profile list
            Assert.False(DropdownMath.PressCloses(true, false, false));
            Assert.False(DropdownMath.PressCloses(false, true, false));
        }

        [Fact]
        public void APressBesideClosesTheListSoTheFieldItOpensGetsTheKeys()
        {
            Assert.True(DropdownMath.PressBesideCloses(false, false, true));    // RENAME / NEW under the list
            Assert.False(DropdownMath.PressBesideCloses(false, false, false));  // outside: PressCloses' case
            Assert.False(DropdownMath.PressBesideCloses(true, false, true));    // a row of the list itself
            Assert.False(DropdownMath.PressBesideCloses(false, true, true));    // its own row
        }

        [Fact]
        public void RowAtTheEdgeMovesTheTextInByTheHang()
        {
            Assert.Equal(6f, DropdownMath.TextShift(0f, 6f));
            Assert.Equal(2f, DropdownMath.TextShift(4f, 6f));
        }

        [Fact]
        public void RowWithRoomMovesNothing()
        {
            Assert.Equal(0f, DropdownMath.TextShift(6f, 6f));
            Assert.Equal(0f, DropdownMath.TextShift(120f, 6f));
        }
    }
}
