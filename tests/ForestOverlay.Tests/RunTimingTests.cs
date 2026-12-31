using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class RunTimingTests
    {
        [Fact]
        public void RunStartArmsWhateverPracticeModeSays()
        {
            Assert.Equal(ArmSource.RunMode, RunTiming.Source(false, true));
            Assert.Equal(ArmSource.RunMode, RunTiming.Source(true, true));
        }

        [Fact]
        public void OtherPlacementsFollowPracticeMode()
        {
            Assert.Equal(ArmSource.Practice, RunTiming.Source(true, false));
            Assert.Equal(ArmSource.None, RunTiming.Source(false, false));
        }

        [Fact]
        public void RunModeRunIsTimedOnlyWhileRunModeIsOn()
        {
            Assert.True(RunTiming.TimingOn(false, ArmSource.RunMode, true));
            Assert.False(RunTiming.TimingOn(false, ArmSource.RunMode, false));
            Assert.False(RunTiming.TimingOn(false, ArmSource.None, true));
            Assert.False(RunTiming.TimingOn(false, ArmSource.Practice, true));   // practice mode since off
            Assert.True(RunTiming.TimingOn(true, ArmSource.None, false));
        }

        [Fact]
        public void AnAbortedOfficialRunIsNotArmedAgain_PracticeAndAnUnstartedOneAre()
        {
            // T-0536: an official run's clock starts by the category's rule
            // only - armed again mid-game, a key press would restart it
            // (first-input) or nothing could ever start it (control).
            // The second argument: the clock ran at any time since the run
            // was placed - not "is running now" (a second abort, or one after
            // the finish, is refused like the first).
            Assert.True(RunTiming.AbortEndsAttempt(AbortOutcome.Ended));
            Assert.True(RunTiming.AbortEndsAttempt(AbortOutcome.Over));
            Assert.False(RunTiming.AbortEndsAttempt(AbortOutcome.Rearm));
            Assert.False(RunTiming.RearmAfterAbort(true, true));
            Assert.True(RunTiming.RearmAfterAbort(true, false));    // not started yet: its start is still ahead
            Assert.True(RunTiming.RearmAfterAbort(false, true));    // practice: the spot is armed again, as before
            Assert.True(RunTiming.RearmAfterAbort(false, false));
        }

        [Fact]
        public void AfterAbort_EndedOnlyWhenAClockWasRunning()
        {
            // T-0647: a finished (or already aborted) official run is "over", not "aborted".
            Assert.Equal(AbortOutcome.Rearm, RunTiming.AfterAbort(true, true));
            Assert.Equal(AbortOutcome.Rearm, RunTiming.AfterAbort(true, false));
            Assert.Equal(AbortOutcome.Ended, RunTiming.AfterAbort(false, true));
            Assert.Equal(AbortOutcome.Over, RunTiming.AfterAbort(false, false));
        }

        // I-1703: a run spot's next run is no new game.
        [Fact]
        public void AfterAnAbortTheNextRunIsNamedByWhatTheCategoryStartsWith()
        {
            string game = OwnRunData.SegmentId("any");
            Assert.Equal("the next run starts a new game", RunTiming.NextRunNotice(game));
            Assert.Equal("Run aborted. The next run starts with a new game.", RunTiming.OverStatus(true, game));
            Assert.Equal("The run is over. The next run starts with a new game.", RunTiming.OverStatus(false, game));
            foreach (string spot in new[] { "a1b2c3", "", null })
            {
                Assert.Equal("the next run starts at the spot again", RunTiming.NextRunNotice(spot));
                Assert.Equal("Run aborted. The next run starts at the spot again.", RunTiming.OverStatus(true, spot));
                Assert.Equal("The run is over. The next run starts at the spot again.", RunTiming.OverStatus(false, spot));
            }
        }

        [Fact]
        public void RunModeEndDropsOnlyARunModeRunWithPracticeModeOff()
        {
            Assert.True(RunTiming.DropOnRunModeEnd(false, ArmSource.RunMode));
            Assert.False(RunTiming.DropOnRunModeEnd(true, ArmSource.RunMode));
            Assert.False(RunTiming.DropOnRunModeEnd(false, ArmSource.Practice));
            Assert.False(RunTiming.DropOnRunModeEnd(false, ArmSource.None));
        }
    }
}
