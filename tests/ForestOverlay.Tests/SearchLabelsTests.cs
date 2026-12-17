using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class SearchLabelsTests
    {
        [Fact]
        public void CamelCaseIsSplit()
        {
            Assert.Equal("Show Total Speed", SearchLabels.SplitCamel("ShowTotalSpeed"));
            Assert.Equal("Text Size", SearchLabels.SplitCamel("TextSize"));
            Assert.Equal("", SearchLabels.SplitCamel(null));
        }

        [Fact]
        public void ParenthesesGoWithTheirText()
        {
            Assert.Equal("Restart the selected spot", SearchLabels.StripParentheses("Restart the selected spot (restores its start state)"));
            Assert.Equal("Save spot here", SearchLabels.StripParentheses("Save spot here"));
        }

        [Fact]
        public void LegacyAndBookkeepingSettingsAreHidden()
        {
            Assert.True(SearchLabels.IsHidden("Site", "SendAttempts", "Replaced by Site.SendRunAttempts."));
            Assert.True(SearchLabels.IsHidden("Runs", "RunLineCheckpointsMoved", "Set once the old default moved; leave it."));
            Assert.True(SearchLabels.IsHidden("Site", "Token", "Given by the website."));
            Assert.True(SearchLabels.IsHidden("Site", "AskedToSend", "x"));
            Assert.False(SearchLabels.IsHidden("Site", "SendRuns", "Upload each finished timed run."));
            Assert.False(SearchLabels.IsHidden("HUD", "Compact", null));
        }

        [Fact]
        public void SettingsCutFromTheUiAreHiddenFromTheSearch()
        {
            // T-0782: the stored value is kept; nothing offers it
            Assert.True(SearchLabels.IsHidden("HUD", "ShowTitle", "Show the title."));
            Assert.True(SearchLabels.IsHidden("Splits", "ColumnTimeSave", "Splits column: Possible time save."));
            Assert.True(SearchLabels.IsHidden("Runs", "ReplayValues", "The replay bar's values."));
            Assert.False(SearchLabels.IsHidden("Splits", "ColumnLrt", "Splits column: LRT."));
            Assert.False(SearchLabels.IsHidden("HUD", "ShowSpeed", null));
            Assert.True(SearchLabels.IsHidden("Map", "EverySegmentsZones", "Map tab: draw every timed segment's zones."));   // no Map tab in 1.0
        }

        [Fact]
        public void ASettingOpensItsOwnTab()
        {
            Assert.Equal("Runs", SearchLabels.TabFor("Site"));
            Assert.Equal("Runs", SearchLabels.TabFor("Runs"));
            Assert.Equal("Settings", SearchLabels.TabFor("Network"));
        }
    }
}
