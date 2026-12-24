using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // Which of two asset sweeps runs (Data/SweepTurn, T-2090).
    public class SweepTurnTests
    {
        [Fact]
        public void AloneItRunsAndNothingIsOwed()
        {
            SweepTurn t = new SweepTurn();
            Assert.False(t.Waits(false));
            Assert.False(t.Due(false));
        }

        [Fact]
        public void TheFirstWaitsAndTheSecondDoesBoth()
        {
            SweepTurn t = new SweepTurn();
            Assert.True(t.Waits(true));
            Assert.False(t.Due(true));    // the second is still queued
            Assert.False(t.Waits(false)); // its turn
            t.Swept();
            Assert.False(t.Due(false));
        }

        [Fact]
        public void WhenTheSecondNeverComesTheFirstRunsOnce()
        {
            SweepTurn t = new SweepTurn();
            Assert.True(t.Waits(true));
            Assert.True(t.Due(false));
            Assert.False(t.Due(false));
        }

        [Fact]
        public void AnyOtherSweepPaysWhatIsOwed()
        {
            SweepTurn t = new SweepTurn();
            t.Waits(true);
            t.Swept();
            Assert.False(t.Due(false));
        }
    }
}
