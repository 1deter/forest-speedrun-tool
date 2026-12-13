using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class RunLineRulesTests
    {
        [Fact]
        public void AValidRunPrintsNoRunModeLineAFlaggedOneKeepsIt()   // T-0601
        {
            Assert.Null(HudLines.RunLineShown(1, "Any%", "1", new System.Collections.Generic.List<string>(), 0, 44));
            Assert.Null(HudLines.RunLineShown(1, "Any%", "1", null, 0, 44));
            string line = HudLines.RunLineShown(1, "Any%", "1", new System.Collections.Generic.List<string> { "the test bridge is on" }, 0, 44);
            Assert.Contains("NOT VALID", line);
        }

        [Fact]
        public void ValidRunHudShowsNoPracticeNameAndDoesNotWarn()   // T-0601
        {
            var p = new ForestOverlay.Core.PracticeState();
            p.Mark("Forced logs");
            p.SetRunText("", false);   // what RunMode.Rebuild passes for a valid run
            Assert.Equal("", p.Label.text);
            Assert.False(p.Warn);
            p.SetRunText(HudLines.RunLineShown(1, "Any%", "1", new System.Collections.Generic.List<string> { "x" }, 0, 44) ?? "", true);
            Assert.True(p.Warn);
            Assert.Contains("NOT VALID", p.Label.text);
        }

        [Fact]
        public void RunLinesOffNeverShows()
        {
            for (int m = 0; m < 8; m++)
                Assert.False(RunLineRules.ShowOwn(false, (m & 1) != 0, (m & 2) != 0, (m & 4) != 0));
        }

        [Fact]
        public void LiveRunHidesOwnLineByDefault()
        {
            Assert.False(RunLineRules.ShowOwn(true, false, false, true));
        }

        [Fact]
        public void SettingShowsItLive()
        {
            Assert.True(RunLineRules.ShowOwn(true, true, false, true));
        }

        [Fact]
        public void ReplayCameraShowsItWhileRunning()
        {
            Assert.True(RunLineRules.ShowOwn(true, false, true, true));
            Assert.True(RunLineRules.ShowOwn(true, false, true, false));
        }

        [Fact]
        public void NotRunningShows()
        {
            Assert.True(RunLineRules.ShowOwn(true, false, false, false));
            Assert.True(RunLineRules.ShowOwn(true, true, false, false));
        }
    }
}
