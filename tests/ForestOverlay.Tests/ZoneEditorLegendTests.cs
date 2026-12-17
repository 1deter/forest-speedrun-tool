using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The zone editor's legend words (T-0521).
    public class ZoneEditorLegendTests
    {
        [Fact]
        public void TurnCapNamesTheWheelAndTheTurnBinds()
        {
            // T-0803: R / Shift + R turn the zone too, so the row names them beside SCROLL
            Assert.Equal("SCROLL / R / SHIFT + R", ZoneEditorLegend.TurnCap("R", "Left Shift + R"));
            Assert.Equal("SCROLL / R", ZoneEditorLegend.TurnCap("R", null));
            Assert.Equal("SCROLL", ZoneEditorLegend.TurnCap(null, ""));   // both unbound: the wheel alone
        }

        [Fact]
        public void TheKeyRowHasAWordPerItem()
        {
            Assert.Equal(ZoneEditorLegend.Items, ZoneEditorLegend.Words.Length);
            Assert.Equal("PLACE", ZoneEditorLegend.Words[ZoneEditorLegend.ItemPlace]);
            Assert.Equal("UNDO", ZoneEditorLegend.Words[ZoneEditorLegend.ItemUndo]);
            Assert.Equal("NEXT ZONE", ZoneEditorLegend.Words[ZoneEditorLegend.ItemNext]);
            Assert.Equal("PREVIOUS", ZoneEditorLegend.Words[ZoneEditorLegend.ItemPrev]);
            Assert.Equal("REMOVE", ZoneEditorLegend.Words[ZoneEditorLegend.ItemRemove]);
            Assert.Equal("FLY", ZoneEditorLegend.Words[ZoneEditorLegend.ItemFly]);
        }

        [Fact]
        public void TheCrosshairLabelSaysWhatTheNextClickDoes()
        {
            Assert.Equal("FIRST CORNER", ZoneEditorLegend.ClickAction(0));
            Assert.Equal("OPPOSITE CORNER", ZoneEditorLegend.ClickAction(1));
            Assert.Equal("HEIGHT", ZoneEditorLegend.ClickAction(2));
        }

        [Fact]
        public void TargetsAreNamedInOrder()
        {
            Assert.Equal("Start", ZoneEditorLegend.TargetName(-1, 2));
            Assert.Equal("Checkpoint 1", ZoneEditorLegend.TargetName(0, 2));
            Assert.Equal("New checkpoint 3", ZoneEditorLegend.TargetName(2, 2));
            Assert.Equal("End", ZoneEditorLegend.TargetName(3, 2));
            Assert.Equal("CHECKPOINT 2", ZoneEditorLegend.Title(1, 2));
            Assert.Equal("START", ZoneEditorLegend.Title(-1, 0));
        }

        [Fact]
        public void ViewsFreecamLineNamesTheBoundKeys()
        {
            Assert.Equal("LMB", ZoneEditorLegend.CapText("Left mouse"));
            Assert.Equal("Del", ZoneEditorLegend.CapText("Delete"));
            Assert.Equal("-", ZoneEditorLegend.CapText(""));
            Assert.Equal("WASD", ZoneEditorLegend.FlyCap("W", "A", "S", "D"));
            Assert.Equal("Up Left Down Right", ZoneEditorLegend.FlyCap("Up", "Left", "Down", "Right"));
            Assert.Equal("W - S D", ZoneEditorLegend.FlyCap("W", "", "S", "D"));
            Assert.Equal("-", ZoneEditorLegend.FlyCap("", "", null, ""));
        }
    }
}
