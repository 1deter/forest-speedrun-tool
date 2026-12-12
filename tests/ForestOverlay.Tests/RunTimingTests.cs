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
        public void RunModeEndDropsOnlyARunModeRunWithPracticeModeOff()
        {
            Assert.True(RunTiming.DropOnRunModeEnd(false, ArmSource.RunMode));
            Assert.False(RunTiming.DropOnRunModeEnd(true, ArmSource.RunMode));
            Assert.False(RunTiming.DropOnRunModeEnd(false, ArmSource.Practice));
            Assert.False(RunTiming.DropOnRunModeEnd(false, ArmSource.None));
        }
    }
}
