using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class TakenSpansTests
    {
        // T-2634: a thing taken, put back and taken again over several captures. Each load is told what
        // PickupKeeper tells it: when it was hidden last, and the spans a restore closed.
        [Fact]
        public void Whether_it_was_there_at_the_capture_whatever_the_order_of_the_loads()
        {
            const int a = 10, b = 30;
            Assert.True(TakenSpans.TakenSince(null, 20, a));    // taken at 20
            Assert.False(TakenSpans.TakenSince(null, 20, b));

            TakenSpans s = new TakenSpans();
            s.Add(20, 40);                                      // load A at 40: there again
            // Load B takes it again at 50; B once more, then A.
            Assert.False(TakenSpans.TakenSince(s, 50, b));
            Assert.True(TakenSpans.TakenSince(s, 50, a));
            // Taken by hand at 45 instead, then B, then A.
            Assert.False(TakenSpans.TakenSince(s, 45, b));
            Assert.True(TakenSpans.TakenSince(s, 45, a));
            // Capture D at 45 with it there, load B at 50, then D.
            Assert.True(TakenSpans.TakenSince(s, 50, 45));

            Assert.False(TakenSpans.TakenSince(null, 20, -1));  // another world's file
        }

        // T-2263: the game's own mushroom takes the place of the one a load put back, with its past.
        [Fact]
        public void One_that_stands_in_was_gone_when_either_was()
        {
            TakenSpans first = new TakenSpans(), own = new TakenSpans();
            first.Add(10, 20);
            own.Add(30, 40);
            first.Join(own);
            Assert.True(first.Covers(15));
            Assert.False(first.Covers(25));
            Assert.True(first.Covers(35));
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
