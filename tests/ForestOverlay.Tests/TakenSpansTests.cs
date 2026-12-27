using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class TakenSpansTests
    {
        // T-2634: a restore that takes a thing again hides it now; it went long before.
        [Fact]
        public void One_taken_again_by_a_restore_went_when_it_was_taken()
        {
            const int a = 10, taken = 20, b = 30, loadA = 40;
            Assert.True(TakenSpans.Since(taken, a));
            TakenSpans s = new TakenSpans();
            s.Add(taken, loadA);
            int went = s.GoneFrom(b);                      // load B: taken again
            Assert.Equal(taken, went);
            Assert.False(TakenSpans.Since(went, b));       // load B once more: gone at it
            Assert.True(TakenSpans.Since(went, a));        // load A: comes back
            Assert.Equal(-1, s.GoneFrom(a));
            Assert.False(TakenSpans.Since(-1, a));         // a restore's own spare
            Assert.False(TakenSpans.Since(taken, -1));     // another world's file
        }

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
