using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0752: a tracked item as an Edit HUD value.
    public class ItemValuesTests
    {
        [Fact]
        public void ZeroIsShownUnlessItHides()
        {
            Assert.Equal("0", ItemValues.Text(0, false));
            Assert.Equal("7", ItemValues.Text(7, false));
            Assert.Null(ItemValues.Text(0, true));
            Assert.Equal("1", ItemValues.Text(1, true));
            Assert.Equal("0", ItemValues.Text(-3, false));
        }

        [Fact]
        public void TheLineHasTheRunnersTextAround()
        {
            Assert.Equal("Rope 7", ItemValues.Line("Rope ", 7, false, ""));
            Assert.Equal("Arrows 0", ItemValues.Line("Arrows ", 0, false, ""));
            Assert.Equal("Rope 7 left", ItemValues.Line("Rope ", 7, false, " left"));
            Assert.Equal("7", ItemValues.Line("", 7, false, ""));
            Assert.Null(ItemValues.Line("Rope ", 0, true, ""));
        }

        [Fact]
        public void TheSlotTextRoundTrips()
        {
            string name; bool hide;
            ItemValues.Parse(ItemValues.Format("Rope", false), out name, out hide);
            Assert.Equal("Rope", name); Assert.False(hide);
            ItemValues.Parse(ItemValues.Format("Rope", true), out name, out hide);
            Assert.Equal("Rope", name); Assert.True(hide);
            ItemValues.Parse("", out name, out hide);
            Assert.Equal("", name); Assert.False(hide);
            ItemValues.Parse("|0", out name, out hide);
            Assert.Equal("", name); Assert.False(hide);
            Assert.Equal("", ItemValues.Format("", true));
        }

        [Fact]
        public void SlotsHaveTheirOwnKeysAndAreFoundByName()
        {
            Assert.Equal("ShowItem1", ItemValues.ShowKey(0));
            Assert.Equal("Item12", ItemValues.Label(11));
            Assert.Equal("ItemValue3", ItemValues.NameKey(2));
            Assert.True(ItemValues.IsSlotKey("ShowItem4"));
            Assert.True(ItemValues.IsSlotKey("ItemValue12"));
            Assert.False(ItemValues.IsSlotKey("ShowItems"));
            Assert.False(ItemValues.IsSlotKey(null));

            List<string> names = new List<string> { "Rope", "", "Cloth" };
            Assert.Equal(1, ItemValues.FreeSlot(names));
            Assert.Equal(2, ItemValues.SlotOf(names, "cloth"));
            Assert.Equal(-1, ItemValues.SlotOf(names, "Stick"));
            List<string> full = new List<string>();
            for (int i = 0; i < ItemValues.MaxSlots; i++) full.Add("x" + i);
            Assert.Equal(-1, ItemValues.FreeSlot(full));
            Assert.Equal(0, ItemValues.FreeSlot(new List<string>()));
        }

        [Fact]
        public void TheDefaultTextBeforeIsTheName()
        {
            Assert.Equal("Rope ", ItemValues.DefaultBefore("Rope"));
        }

        [Fact]
        public void ALayoutForgetsARemovedItem()
        {
            HudLayout l = new HudLayout();
            Assert.True(l.SetText("ShowItem1", "Rope ", ""));
            Assert.True(l.Detach("ShowItem1", 5f, 5f).Free);
            Assert.True(l.Remove("ShowItem1"));
            Assert.Null(l.Find("ShowItem1"));
            Assert.False(l.Remove("ShowItem1"));
        }

        [Fact]
        public void TheSlotLinesFollowLogsAndAreNotListedAsValues()
        {
            int logs = HudLines.IndexOfKey("ShowLogs");
            Assert.Equal(logs + 1, HudLines.ItemFirst);
            for (int s = 0; s < ItemValues.MaxSlots; s++)
            {
                int i = HudLines.ItemFirst + s;
                Assert.True(HudLines.IsItemSlot(i));
                Assert.Equal(ItemValues.ShowKey(s), HudLines.All[i].ConfigKey);
                Assert.False(HudLines.Offered(i, true));
            }
            Assert.False(HudLines.IsItemSlot(logs));
            Assert.False(HudLines.IsItemSlot(HudLines.ItemFirst + ItemValues.MaxSlots));
        }
    }
}
