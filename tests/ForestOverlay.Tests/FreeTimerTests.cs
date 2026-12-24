using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class FreeTimerTests
    {
        [Fact]
        public void ShowHideKeyStartsStopsThenHides()
        {
            var t = new FreeTimer();
            Assert.Equal(FreeTimer.State.Hidden, t.Now);
            t.Cycle();
            Assert.True(t.Running);
            t.Tick(1.5f);
            t.Cycle();
            Assert.Equal(FreeTimer.State.Stopped, t.Now);
            t.Tick(3f);
            Assert.Equal(1.5f, t.Elapsed);
            t.Cycle();
            Assert.False(t.Shown);
            Assert.Equal(0f, t.Elapsed);
            t.Cycle();
            Assert.True(t.Running);
            Assert.Equal(0f, t.Elapsed);
        }

        [Fact]
        public void StartStopResumesWhereItStopped()
        {
            var t = new FreeTimer();
            t.StartStop(); t.Tick(2f); t.StartStop(); t.Tick(5f); t.StartStop(); t.Tick(1f);
            Assert.True(t.Running);
            Assert.Equal(3f, t.Elapsed);
        }

        [Fact]
        public void SplitsOnlyWhileRunningAndUndo()
        {
            var t = new FreeTimer();
            Assert.False(t.Split());
            t.Cycle(); t.Tick(1f);
            Assert.True(t.Split());
            t.Tick(2f);
            Assert.True(t.Split());
            Assert.Equal(2, t.SplitCount);
            Assert.Equal(3f, t.SplitAt(1));
            Assert.Equal(2f, t.SegmentAt(1));
            Assert.Equal(1f, t.SegmentAt(0));
            int rev = t.Revision;
            Assert.True(t.UndoSplit());
            Assert.Equal(1, t.SplitCount);
            Assert.True(t.Revision > rev);
            t.Cycle();   // stopped
            Assert.False(t.Split());
        }

        [Fact]
        public void KeepsTheLatestSplitsAndNumbersThem()
        {
            var t = new FreeTimer();
            t.Cycle();
            for (int i = 0; i < FreeTimer.MaxSplits + 2; i++) { t.Tick(1f); t.Split(); }
            Assert.Equal(FreeTimer.MaxSplits, t.SplitCount);
            Assert.Equal(3, t.FirstNumber);
            Assert.Equal(3f, t.SplitAt(0));
            Assert.True(float.IsNaN(t.SegmentAt(0)));
            Assert.Equal(1f, t.SegmentAt(1));
            t.Reset();
            Assert.Equal(1, t.FirstNumber);
            Assert.Equal(0, t.SplitCount);
            Assert.False(t.Shown);
        }

        [Fact]
        public void NegativeTimeIsIgnored()
        {
            var t = new FreeTimer();
            t.Cycle(); t.Tick(-1f);
            Assert.Equal(0f, t.Elapsed);
        }

        /// A clock left on for two hours is not off by the rounding of each frame.
        [Theory]
        [InlineData(60)]
        [InlineData(144)]
        [InlineData(240)]
        public void KeepsTimeOverHours(int fps)
        {
            var t = new FreeTimer();
            t.Cycle();
            for (int i = 0; i < 7200 * fps; i++) t.Tick(1f / fps);
            Assert.InRange(t.Elapsed, 7199.99f, 7200.01f);
        }
    }
}
