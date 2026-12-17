using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The scroll of an in-place list (T-0775 for T-0774): 8 rows at most, whole rows,
    // the lit row kept in view, the group's header held in the first slot.
    public class ListWindowTests
    {
        // 0 header, 1-5 rows, 6 header, 7-14 rows: 15 rows.
        private static readonly bool[] Groups = { true, false, false, false, false, false, true, false, false, false, false, false, false, false, false };

        [Fact]
        public void AShortListShowsEveryRowAndDoesNotScroll()
        {
            ListWindow l = new ListWindow();
            Assert.Equal(5, ListWindow.Shown(5));
            Assert.False(ListWindow.Scrolls(8));
            Assert.False(l.Wheel(3f, 5));
            Assert.Equal(4, l.RowAt(4, 5, null));
            Assert.Equal(-1, l.RowAt(5, 5, null));
        }

        [Fact]
        public void TheWheelMovesOneRowAndStopsAtTheLastWholeRow()
        {
            ListWindow l = new ListWindow();
            Assert.True(l.Wheel(3f, 15));
            Assert.Equal(1, l.First);
            l.Wheel(300f, 15);
            Assert.Equal(15 - ListWindow.MaxRows, l.First);
            Assert.False(l.Wheel(3f, 15));
        }

        [Fact]
        public void TheGroupsHeaderHoldsTheFirstSlotWhileItsGroupIsInView()
        {
            ListWindow l = new ListWindow();
            l.First = 2;
            Assert.Equal(0, l.StuckHeader(15, Groups));
            Assert.Equal(0, l.RowAt(0, 15, Groups));
            Assert.Equal(3, l.RowAt(1, 15, Groups));
            l.First = 6;                                  // the next header is itself at the top
            Assert.Equal(-1, l.StuckHeader(15, Groups));
            Assert.Equal(6, l.RowAt(0, 15, Groups));
        }

        [Fact]
        public void RevealKeepsTheLitRowInViewAndNeverUnderTheHeader()
        {
            ListWindow l = new ListWindow();
            l.Reveal(12, 15, Groups);
            Assert.True(l.IsShown(12, 15, Groups));
            Assert.Equal(12, l.RowAt(ListWindow.MaxRows - 1, 15, Groups));
            l.Reveal(3, 15, Groups);
            Assert.True(l.IsShown(3, 15, Groups));
            l.Reveal(1, 15, Groups);
            Assert.True(l.IsShown(1, 15, Groups));
            Assert.Equal(0, l.First);
        }
    }
}
