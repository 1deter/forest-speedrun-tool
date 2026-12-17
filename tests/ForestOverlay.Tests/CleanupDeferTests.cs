using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0794: inside a save load the forced clean-ups are held back to one
    // of each kind at the flush point; everything else is the game's own.
    public class CleanupDeferTests
    {
        [Fact]
        public void OutsideASaveLoadEveryCallRuns()
        {
            CleanupDefer d = new CleanupDefer();
            Assert.True(d.OnCall(false, false, false));
            Assert.True(d.OnCall(true, false, true));
            Assert.Equal(0, d.HeldGc + d.HeldSweep);
        }

        [Fact]
        public void EveryGcInTheLoadIsHeldAndOneRunsAtTheFlush()
        {
            CleanupDefer d = new CleanupDefer();
            Assert.False(d.OnCall(false, true, false));
            Assert.False(d.OnCall(false, true, false));
            Assert.False(d.OnCall(false, true, false));
            bool gc, sweep;
            d.Flush(out gc, out sweep);
            Assert.True(gc);
            Assert.False(sweep);
            Assert.Equal(3, d.HeldGc);
        }

        [Fact]
        public void TheFirstSweepRunsLaterOnesWaitForTheFlush()
        {
            CleanupDefer d = new CleanupDefer();
            Assert.True(d.OnCall(true, true, false));
            Assert.False(d.OnCall(true, true, true));
            bool gc, sweep;
            d.Flush(out gc, out sweep);
            Assert.True(sweep);
            Assert.False(gc);
        }

        [Fact]
        public void NothingHeldNothingRunsAtTheFlush()
        {
            CleanupDefer d = new CleanupDefer();
            Assert.True(d.OnCall(true, true, false));
            bool gc, sweep;
            d.Flush(out gc, out sweep);
            Assert.False(gc);
            Assert.False(sweep);
        }

        [Fact]
        public void AfterTheFlushCallsRunAndASecondFlushRunsNothing()
        {
            CleanupDefer d = new CleanupDefer();
            d.OnCall(false, true, false);
            bool gc, sweep;
            d.Flush(out gc, out sweep);
            Assert.True(d.OnCall(false, true, true));
            Assert.True(d.OnCall(true, true, true));
            d.Flush(out gc, out sweep);
            Assert.False(gc);
            Assert.False(sweep);
        }

        [Fact]
        public void ResetStartsTheNextLoadFresh()
        {
            CleanupDefer d = new CleanupDefer();
            d.OnCall(false, true, false);
            bool gc, sweep;
            d.Flush(out gc, out sweep);
            d.Reset();
            Assert.False(d.Flushed);
            Assert.False(d.OnCall(false, true, false));
            Assert.Equal(1, d.HeldGc);
        }
    }
}
