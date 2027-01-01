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
        [InlineData("sleeping", "setSleeping", SleepAgain.Step.None)]
        [InlineData("randomWait", "setSleeping", SleepAgain.Step.Disable)]
        [InlineData("walkToNoiseSource", "setSleeping", SleepAgain.Step.Disable)]
        [InlineData("heardPlayerNoise 3", "setSleeping", SleepAgain.Step.Disable)]
        [InlineData("stop2", "setSleeping", SleepAgain.Step.Disable)]
        [InlineData("gotHit", "setSleeping", SleepAgain.Step.None)]      // a hit wakes it
        [InlineData("wakeUp2", "setSleeping", SleepAgain.Step.None)]     // so does the game
        [InlineData("disabled", "base", SleepAgain.Step.None)]           // just spawned
        [InlineData("", "chooseMood", SleepAgain.Step.None)]
        [InlineData("", "searching", SleepAgain.Step.Order)]
        [InlineData("disabled", "aggressive", SleepAgain.Step.Order)]
        [InlineData("runToCave", "gotoCave", SleepAgain.Step.None)]      // on its way
        [InlineData(null, null, SleepAgain.Step.None)]
        public void WhatIsDone(string sleep, string brain, SleepAgain.Step want)
        {
            Assert.Equal(want, SleepAgain.Next(sleep, brain, false, false));
        }

        [Fact]
        public void OffByUsIsSwitchedOnAgainAndAnOrderIsGivenOnce()
        {
            Assert.Equal(SleepAgain.Step.Activate, SleepAgain.Next("disabled", "setSleeping", true, false));
            Assert.Equal(SleepAgain.Step.None, SleepAgain.Next("disabled", "searching", false, true));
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
