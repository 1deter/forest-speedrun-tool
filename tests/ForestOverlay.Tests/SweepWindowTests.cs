using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The restore's sweep window (Data/SweepWindow, T-0504).
    public class SweepWindowTests
    {
        [Fact]
        public void ClosedBlocksNothing()
        {
            SweepWindow w = new SweepWindow();
            Assert.False(w.Blocks(1, 0f));
            Assert.Equal(0, w.Blocked);
        }

        [Fact]
        public void PreQueuedPassesNewIdIsBlockedAndCounted()
        {
            SweepWindow w = new SweepWindow();
            w.Open(new[] { 7 }, 100f);
            Assert.False(w.Blocks(7, 100.5f));
            Assert.True(w.Blocks(8, 100.5f));
            Assert.True(w.Blocks(8, 101f));
            Assert.Equal(2, w.Blocked);
            Assert.True(w.WasPreQueued(7));
            Assert.False(w.WasPreQueued(8));
        }

        [Theory]
        [InlineData(true, true, true)]
        [InlineData(true, false, false)]
        [InlineData(false, true, false)]
        public void OnlyACaveEntrysSweepIsSkippedAndOnlySwitchedOn(bool on, bool inCaves, bool skips)
        {
            Assert.Equal(skips, SweepWindow.SkipsEntry(on, inCaves));
        }

        [Fact]
        public void PassesAfterClose()
        {
            SweepWindow w = new SweepWindow();
            w.Open(null, 0f);
            Assert.True(w.Blocks(1, 1f));
            w.Close();
            Assert.False(w.Blocks(1, 2f));
            Assert.Equal(1, w.Blocked);   // kept for the report
        }

        [Fact]
        public void PassesAfterTenSeconds()
        {
            SweepWindow w = new SweepWindow();
            w.Open(null, 50f);
            Assert.True(w.Blocks(1, 59.9f));
            Assert.False(w.Blocks(1, 60f));
        }

        [Fact]
        public void OpenTwiceResets()
        {
            SweepWindow w = new SweepWindow();
            w.Open(new[] { 1 }, 0f);
            Assert.True(w.Blocks(2, 1f));
            w.Open(new[] { 2 }, 5f);
            Assert.Equal(0, w.Blocked);
            Assert.True(w.Blocks(1, 6f));
            Assert.False(w.Blocks(2, 6f));
        }
    }
}
