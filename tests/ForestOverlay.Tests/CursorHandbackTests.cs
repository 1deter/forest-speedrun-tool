using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The mouse after a flown view ends (T-1285).
    public class CursorHandbackTests
    {
        [Theory]
        [InlineData(true, true, false, false, MouseHandback.Wait)]     // still flying at the title: locked, it steers
        [InlineData(true, false, true, true, MouseHandback.Wait)]
        [InlineData(false, true, false, false, MouseHandback.Free)]    // the author's case: the title's buttons need it
        [InlineData(false, true, false, true, MouseHandback.Free)]
        [InlineData(false, false, true, true, MouseHandback.Free)]     // the pause menu, the inventory, the book
        [InlineData(false, false, false, true, MouseHandback.Leave)]   // in play it stays the game's, locked
        [InlineData(false, false, false, false, MouseHandback.Wait)]   // a load or a quit: decided where it ends
        public void TheMouseGoesToWhoeverNeedsIt(bool flying, bool title, bool menu, bool play, MouseHandback want)
        {
            Assert.Equal(want, CursorHandback.Next(flying, title, menu, play));
        }

        [Fact]
        public void AQuitWithTheViewStillFlownFreesItAtTheTitle()
        {
            Assert.Equal(MouseHandback.Wait, CursorHandback.Next(true, false, false, true));
            Assert.Equal(MouseHandback.Wait, CursorHandback.Next(false, false, false, false));
            Assert.Equal(MouseHandback.Free, CursorHandback.Next(false, true, false, false));
        }
    }
}
