using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class PauseEndGraceTests
    {
        [Fact]
        public void AnEndIsActedOnOnlyAfterTheMenuStaysOffAFewFrames()
        {
            PauseEndGrace g = new PauseEndGrace();
            g.Screen(1920, 1080, 0f);
            Assert.False(g.Settled(100, 50f));
            Assert.False(g.Settled(100 + PauseEndGrace.MinFrames - 1, 50.1f));
            Assert.True(g.Settled(100 + PauseEndGrace.MinFrames, 50.2f));
        }

        [Fact]
        public void AResolutionChangeHoldsTheEndAndAMenuThatComesBackClosesNothing()
        {
            PauseEndGrace g = new PauseEndGrace();
            g.Screen(1920, 1080, 10f);
            g.Screen(1024, 768, 20f);   // the size changed
            Assert.False(g.Settled(1, 20.1f));
            Assert.False(g.Settled(50, 21.5f));          // frames past, still inside the wait
            Assert.True(g.ResizedWithin(21.5f, 0f));
            Assert.True(g.On());                          // the menu came back: it was waiting
            Assert.False(g.On());                         // and only once
            Assert.False(g.Settled(60, 21.6f));           // a new off starts a new count
            Assert.True(g.Settled(70, 22.1f));            // 2 s after the change: acted on
            Assert.False(g.ResizedWithin(23.5f, 1f));
        }

        [Fact]
        public void TheFirstSizeIsNotAChange()
        {
            PauseEndGrace g = new PauseEndGrace();
            g.Screen(1024, 768, 0.5f);
            Assert.False(g.ResizedWithin(0.6f, 0f));
            Assert.False(g.Settled(1, 1f));
            Assert.True(g.Settled(11, 1.2f));
        }
    }
}
