using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class TakenSpansTests
    {
        [Fact]
        public void GoneOnlyAtCapturesBetweenTheTakingAndThePuttingBack()
        {
            TakenSpans s = new TakenSpans();
            Assert.False(s.Covers(5));
            s.Add(10, 20);
            Assert.False(s.Covers(9));    // captured before it was taken
            Assert.True(s.Covers(10));    // the last number at the capture is the taking's
            Assert.True(s.Covers(19));
            Assert.False(s.Covers(20));   // captured after it was put back
        }

        [Fact]
        public void EveryTimeItWasTakenCounts()
        {
            TakenSpans s = new TakenSpans();
            s.Add(10, 20);
            s.Add(30, 40);
            Assert.True(s.Covers(15));
            Assert.False(s.Covers(25));
            Assert.True(s.Covers(35));
            Assert.False(s.Covers(-1));   // no mark
        }

        [Fact]
        public void InstanceIdsFallSoTheirMarksRise()
        {
            Assert.True(TakenSpans.OfInstanceId(-200) > TakenSpans.OfInstanceId(-100));
            Assert.Equal(-1, TakenSpans.OfInstanceId(0));                  // another world's file
            Assert.Equal(-1, TakenSpans.OfInstanceId(SpawnMark.Unknown));  // no mark
        }
    }
}
