using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class LineHeldKeysTests
    {
        [Fact]
        public void AHeldEnterIsOnePressAndAnswersNothingAfterTheLineClosed()
        {
            LineHeldKeys k = new LineHeldKeys();
            k.Poll(true, false);
            Assert.False(k.Swallows(true, false));   // pressed with no line open: not ours
            Assert.True(k.Enter());
            k.Poll(true, false);
            Assert.False(k.Enter());                 // its repeat, the line still open
            Assert.True(k.Swallows(true, false));    // its repeat, the line closed
            Assert.False(k.Swallows(false, true));
            Assert.False(k.Swallows(false, false));
            k.Poll(false, false);                    // let go
            Assert.False(k.Swallows(true, false));   // the next one is the box's
            Assert.True(k.Enter());
        }

        [Fact]
        public void TheReleaseOfAClickTheLineTookIsNobodys()
        {
            LineHeldKeys k = new LineHeldKeys();
            Assert.False(k.MouseRelease());
            k.MousePress(true);
            Assert.True(k.MouseRelease());
            Assert.False(k.MouseRelease());
            k.MousePress(true);      // its release never came (outside the game's window)
            k.MousePress(false);
            Assert.False(k.MouseRelease());
        }

        [Fact]
        public void AHeldEscTheSame()
        {
            LineHeldKeys k = new LineHeldKeys();
            Assert.True(k.Esc());
            k.Poll(false, true);
            Assert.False(k.Esc());
            Assert.True(k.Swallows(false, true));
            Assert.False(k.Swallows(true, false));
            k.Poll(false, false);
            Assert.False(k.Swallows(false, true));
        }
    }
}
