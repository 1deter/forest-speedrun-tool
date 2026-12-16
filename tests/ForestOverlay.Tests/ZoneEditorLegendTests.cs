using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The zone editor's legend words (T-0521).
    public class ZoneEditorLegendTests
    {
        [Fact]
        public void EveryKeyHasAnActionExceptTheClickRow()
        {
            Assert.Equal(ZoneEditorLegend.Keys.Length, ZoneEditorLegend.Actions.Length);
            for (int i = 1; i < ZoneEditorLegend.Keys.Length; i++)
            {
                Assert.False(string.IsNullOrEmpty(ZoneEditorLegend.Keys[i]));
                Assert.False(string.IsNullOrEmpty(ZoneEditorLegend.Actions[i]));
            }
        }

        [Fact]
        public void TheClickRowFollowsTheStep()
        {
            Assert.Equal("Place corner", ZoneEditorLegend.ClickAction(0));
            Assert.Equal("Opposite corner", ZoneEditorLegend.ClickAction(1));
            Assert.Equal("Set height", ZoneEditorLegend.ClickAction(2));
        }

        [Fact]
        public void TargetsAreNamedForTheirSlot()
        {
            Assert.Equal("Start", ZoneEditorLegend.TargetName(-1, 2));
            Assert.Equal("Checkpoint 1", ZoneEditorLegend.TargetName(0, 2));
            Assert.Equal("New checkpoint 3", ZoneEditorLegend.TargetName(2, 2));
            Assert.Equal("End", ZoneEditorLegend.TargetName(3, 2));
        }

        [Fact]
        public void CapsShowTheBoundKeyInTheLegendsShortWords()
        {
            Assert.Equal("LMB", ZoneEditorLegend.CapText("Left mouse"));
            Assert.Equal("Del", ZoneEditorLegend.CapText("Delete"));
            Assert.Equal("Shift + Tab", ZoneEditorLegend.CapText("Shift + Tab"));
            Assert.Equal("-", ZoneEditorLegend.CapText(""));
            Assert.Equal("WASD", ZoneEditorLegend.Keys[ZoneEditorLegend.FlyRow]);
            Assert.Equal("WASD", ZoneEditorLegend.FlyCap("W", "A", "S", "D"));
            Assert.Equal("ESDF", ZoneEditorLegend.FlyCap("E", "S", "D", "F"));
            Assert.Equal("Up Left Down Right", ZoneEditorLegend.FlyCap("Up", "Left", "Down", "Right"));
            Assert.Equal("W - S D", ZoneEditorLegend.FlyCap("W", "", "S", "D"));
            Assert.Equal("-", ZoneEditorLegend.FlyCap("", "", null, ""));
        }

        [Fact]
        public void PairRowsShowBothDirectionsOnOneCap()
        {
            // Turn left / right and previous / next zone (T-0776 review): both keys on the legend.
            Assert.Equal("Shift + Tab / Tab", ZoneEditorLegend.PairCap("Shift + Tab", "Tab"));
            Assert.Equal("Q / E", ZoneEditorLegend.PairCap("Q", "E"));
            Assert.Equal("- / Tab", ZoneEditorLegend.PairCap("", "Tab"));
            Assert.Equal("-", ZoneEditorLegend.PairCap("", ""));
            Assert.Equal("Shift + R / R", ZoneEditorLegend.Keys[1]);
            Assert.Equal("Enter", ZoneEditorLegend.Keys[ZoneEditorLegend.Keys.Length - 1]);
        }

        [Fact]
        public void NextAndPreviousZoneAreTwoRows()
        {
            // T-0778 (author, 2026-12-16): TAB NEXT ZONE and SHIFT + TAB PREVIOUS, one entry each.
            Assert.Equal("Tab", ZoneEditorLegend.Keys[3]);
            Assert.Equal("Next zone", ZoneEditorLegend.Actions[3]);
            Assert.Equal("Shift + Tab", ZoneEditorLegend.Keys[4]);
            Assert.Equal("Previous", ZoneEditorLegend.Actions[4]);
            Assert.Equal("Fly", ZoneEditorLegend.Actions[ZoneEditorLegend.FlyRow]);
        }

        [Fact]
        public void StatusShowsTargetGridAndTurn()
        {
            Assert.Equal("Start  |  Grid 0.5 m  |  Turn 15 deg", ZoneEditorLegend.Status(-1, 0, 0.5f, 15f));
            Assert.Equal("End  |  Grid off  |  Turn 0 deg", ZoneEditorLegend.Status(1, 0, 0f, 0f));
        }
    }
}
