using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0583: the practice file's Runs tab repeats no line.
    public class RunsTabLinesTests
    {
        [Fact]
        public void OnlyAStatusThatSaysSomethingNewShows()
        {
            Assert.False(RunsTabLines.ShowStatus(RunsTabLines.IdleStatus, false));
            Assert.False(RunsTabLines.ShowStatus("", true));
            Assert.False(RunsTabLines.ShowStatus("running", true));
            Assert.False(RunsTabLines.ShowStatus("armed: c6 drop", true));
            Assert.True(RunsTabLines.ShowStatus("times cleared from view (files kept)", true));
            Assert.True(RunsTabLines.ShowStatus("finished from checkpoint 2: 1:02.3 (practice - not a PB)", true));
            Assert.True(RunsTabLines.ShowStatus("aborted", false));
        }
    }
}
