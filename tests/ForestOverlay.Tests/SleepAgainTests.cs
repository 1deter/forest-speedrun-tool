using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // Captured sleepers a noise wakes while they are placed (T-2279).
    // ------------------------------------------------------------------
    public class SleepAgainTests
    {
        [Theory]
        [InlineData("sleeping", "setSleeping", false)]
        [InlineData("randomWait", "setSleeping", true)]
        [InlineData("walkToNoiseSource", "setSleeping", true)]
        [InlineData("heardPlayerNoise 3", "setSleeping", true)]
        [InlineData("stop2", "setSleeping", true)]
        [InlineData("gotHit", "setSleeping", false)]       // a hit wakes it
        [InlineData("wakeUp2", "setSleeping", false)]      // so does the game
        [InlineData("disabled", "base", false)]            // just spawned, or on its way back
        [InlineData("disabled", "wait", false)]
        [InlineData("", "chooseMood", false)]
        [InlineData("", "searching", true)]
        [InlineData("disabled", "aggressive", true)]
        [InlineData("sleeping", "searching", true)]        // asleep by name only
        [InlineData("runToCave", "gotoCave", false)]       // on its way
        [InlineData(null, null, false)]
        public void WhoWoke(string sleep, string brain, bool want)
        {
            Assert.Equal(want, SleepAgain.Woke(sleep, brain));
        }

        [Theory]
        [InlineData(0f, false, true)]
        [InlineData(1.3f, false, false)]
        [InlineData(1.3f, true, true)]
        [InlineData(3f, true, false)]
        [InlineData(-5f, true, false)]
        public void HowLong(float since, bool wait, bool want)
        {
            Assert.Equal(want, SleepAgain.Fresh(since, wait));
        }

        [Fact]
        public void AHitAndTheGamesOwnWakingAreMeant()
        {
            Assert.True(SleepAgain.Meant("gotHit"));
            Assert.True(SleepAgain.Meant("wakeUp2"));
            Assert.False(SleepAgain.Meant("stop2"));
            Assert.False(SleepAgain.Meant(null));
        }

        [Fact]
        public void OneThatWokeIsLaidDownAnew()
        {
            SleepPoseHold h = new SleepPoseHold();
            h.Step(true, false);
            for (int i = 0; i < SleepPoseHold.Enough; i++) h.Step(true, true);
            Assert.True(h.Held);
            h.Again();
            Assert.False(h.Done);
            Assert.False(h.Step(false, false));
            Assert.True(h.Step(true, true));   // given once more whatever the body shows
        }
    }
}
