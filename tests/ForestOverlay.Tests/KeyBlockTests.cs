using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0746: the keyboard grid, the block with its mouse column, the key list.
    public class KeyBlockTests
    {
        private static KeyBlock Block(bool mouse, params string[] keys) { return KeyBlock.Build(keys, mouse); }

        private static BlockCell Cell(KeyBlock b, string key)
        {
            for (int i = 0; i < b.Cells.Count; i++) if (b.Cells[i].Key == key) return b.Cells[i];
            return null;
        }

        [Fact]
        public void TheWordsSitBelowTheRemoveMark()
        {
            // T-0847 (tester, Size 50 with action names): no mark: today's bands
            float ly, lh, ny, nh;
            KeyBlock.LabelBands(10f, 50f, 0f, true, out ly, out lh, out ny, out nh);
            Assert.Equal(10f, ly, 3); Assert.Equal(31f, lh, 3); Assert.Equal(37.5f, ny, 3); Assert.Equal(20f, nh, 3);
            // a 6 px mark on a 22 px tile: both lines below it
            KeyBlock.LabelBands(0f, 22f, 6f, true, out ly, out lh, out ny, out nh);
            Assert.Equal(6f, ly, 3); Assert.Equal(16f * 0.62f, lh, 3); Assert.Equal(6f + 16f * 0.55f, ny, 3);
            Assert.True(ny + nh <= 22f);
            // no names: the label takes the rest; a mark never takes more than half
            KeyBlock.LabelBands(0f, 22f, 6f, false, out ly, out lh, out ny, out nh);
            Assert.Equal(16f, lh, 3); Assert.Equal(0f, nh, 3);
            KeyBlock.LabelBands(0f, 20f, 15f, false, out ly, out lh, out ny, out nh);
            Assert.Equal(10f, ly, 3);
        }

        [Fact]
        public void TheRemoveMarkSitsOnTheTilesTopRightCorner()
        {
            // T-0841: about a third of the short side, never under the minimum, never past the tile;
            // T-0847: inside the tile sideways, raised into the gap above it (never past half its side)
            float cx, cy, side;
            KeyBlock.CrossRect(100f, 50f, 60f, 60f, 10f, 4f, out cx, out cy, out side);
            Assert.Equal(21f, side, 3);
            Assert.Equal(160f - 21f, cx, 3);
            Assert.Equal(46f, cy, 3);
            KeyBlock.CrossRect(0f, 0f, 22f, 22f, 10f, 2f, out cx, out cy, out side);
            Assert.Equal(10f, side, 3);   // Size 50's 22 px tile: the minimum, 8 px of it on the tile
            Assert.Equal(12f, cx, 3);
            Assert.Equal(-2f, cy, 3);
            KeyBlock.CrossRect(0f, 0f, 8f, 8f, 10f, 9f, out cx, out cy, out side);
            Assert.Equal(8f, side, 3);    // never larger than the tile
            Assert.Equal(0f, cx, 3);
            Assert.Equal(-4f, cy, 3);     // the lift held to half the side
        }

        [Fact]
        public void DefaultKeysAsksOnlyWhenItWouldChangeSomething()
        {
            string[] def = { "W", "A" };
            Assert.False(InputKeyList.DiffersFrom(new[] { "A", "W" }, def, true));
            Assert.True(InputKeyList.DiffersFrom(new[] { "A", "W" }, def, false));   // it turns the mouse on
            Assert.True(InputKeyList.DiffersFrom(new[] { "A" }, def, true));
            Assert.True(InputKeyList.DiffersFrom(new[] { "A", "E" }, def, true));
        }

        [Fact]
        public void AKeyWithNoPlaceIsNamedAsARunnerSaysIt()
        {
            Assert.Equal("Keypad + cannot be shown: the block has the main keys, the arrows and the mouse.", InputKeyList.CannotShow("KeypadPlus"));
        }

        [Fact]
        public void AnOffOverlaysPageStillReadsItsKeys()
        {
            // T-0837: the Show tick left the page, so an off overlay's page must still list and add keys
            Assert.True(InputKeyList.PageNeedsKeys(false, false, true));
            Assert.False(InputKeyList.PageNeedsKeys(false, false, false));   // off, page closed: nothing
            Assert.False(InputKeyList.PageNeedsKeys(true, false, true));     // on: the normal Tick does it
            Assert.False(InputKeyList.PageNeedsKeys(false, true, true));     // a replay asks: the normal Tick
        }

        [Fact]
        public void Grid_RowsStartWhereAKeyboardsDo()
        {
            KeySpot q, a, z, shift, space;
            Assert.True(KeyboardGrid.Find("Q", out q));
            Assert.True(KeyboardGrid.Find("A", out a));
            Assert.True(KeyboardGrid.Find("Z", out z));
            Assert.True(KeyboardGrid.Find("LeftShift", out shift));
            Assert.True(KeyboardGrid.Find("Space", out space));
            Assert.Equal(1.5f, q.X);
            Assert.Equal(1.75f, a.X);
            Assert.Equal(2.25f, z.X);
            Assert.Equal(0f, shift.X);
            Assert.Equal(2.25f, shift.W);
            Assert.Equal(1, q.Row);
            Assert.Equal(2, a.Row);
            Assert.Equal(3, z.Row);
            Assert.Equal(3, shift.Row);
            Assert.Equal(4, space.Row);
            KeySpot w, s, d, c;
            KeyboardGrid.Find("W", out w); KeyboardGrid.Find("S", out s); KeyboardGrid.Find("D", out d); KeyboardGrid.Find("C", out c);
            Assert.Equal(2.5f, w.X);
            Assert.Equal(2.75f, s.X);
            Assert.Equal(3.75f, d.X);
            Assert.Equal(4.25f, c.X);
        }

        [Fact]
        public void Grid_NoTwoKeysOverlapInARow()
        {
            string[] all = { "BackQuote","Alpha1","Alpha2","Alpha3","Alpha4","Alpha5","Alpha6","Alpha7","Alpha8","Alpha9","Alpha0","Minus","Equals","Backspace",
                "Tab","Q","W","E","R","T","Y","U","I","O","P","LeftBracket","RightBracket","Backslash",
                "CapsLock","A","S","D","F","G","H","J","K","L","Semicolon","Quote","Return",
                "LeftShift","Z","X","C","V","B","N","M","Comma","Period","Slash","RightShift",
                "LeftControl","LeftAlt","Space","RightAlt","RightControl","UpArrow","LeftArrow","DownArrow","RightArrow" };
            Assert.Equal(all.Length, KeyboardGrid.Count);
            for (int i = 0; i < all.Length; i++)
                for (int j = i + 1; j < all.Length; j++)
                {
                    KeySpot a, b;
                    Assert.True(KeyboardGrid.Find(all[i], out a), all[i]);
                    Assert.True(KeyboardGrid.Find(all[j], out b), all[j]);
                    if (a.Row != b.Row) continue;
                    Assert.True(a.X + a.W <= b.X + 0.001f || b.X + b.W <= a.X + 0.001f, a.Key + " / " + b.Key);
                }
        }

        [Fact]
        public void Block_NormalisesToTheKeysPresent()
        {
            KeyBlock b = Block(false, "W", "A", "S", "D", "LeftShift", "Space");
            Assert.Equal(0f, Cell(b, "LeftShift").X);     // Shift's column is the block's left
            Assert.Equal(2.5f, Cell(b, "W").X);
            Assert.Equal(0f, Cell(b, "W").Y);              // the number row is gone
            Assert.Equal(1f, Cell(b, "A").Y);
            Assert.Equal(2f, Cell(b, "LeftShift").Y);
            Assert.Equal(3f, Cell(b, "Space").Y);
            Assert.Equal(6f, b.Width);                     // Space ends at 6
            Assert.Equal(4f, b.Height);
        }

        [Fact]
        public void Block_DropsEmptyColumnsAtTheLeft()
        {
            KeyBlock b = Block(false, "G", "H");
            Assert.Equal(0f, Cell(b, "G").X);
            Assert.Equal(1f, Cell(b, "H").X);
            Assert.Equal(2f, b.Width);
            Assert.Equal(1f, b.Height);
        }

        [Fact]
        public void Block_MouseIsThreeSquaresFlushAgainstTheKeys()
        {
            KeyBlock b = Block(true, "Q", "W", "E", "A", "S", "D", "LeftShift", "C", "Space");
            BlockCell m1 = Cell(b, "Mouse0"), m3 = Cell(b, "Mouse2"), m2 = Cell(b, "Mouse1");
            Assert.NotNull(m1); Assert.NotNull(m3); Assert.NotNull(m2);
            Assert.True(m1.Mouse);
            Assert.Equal(1f, m1.W); Assert.Equal(1f, m1.H);
            Assert.Equal(m1.X, m3.X); Assert.Equal(m1.X, m2.X);
            Assert.Equal(0f, m1.Y); Assert.Equal(1f, m3.Y); Assert.Equal(2f, m2.Y);
            // Q row ends at E (3.5 + 1), the A row at D, the shift row at C (4.25 + 1): flush to the widest of the three.
            Assert.Equal(5.25f, m1.X);
            Assert.Equal(6.25f, b.Width);
            Assert.Equal(4f, b.Height);
            for (int i = 0; i < b.Cells.Count; i++)
            {
                BlockCell k = b.Cells[i];
                if (k.Mouse || k.Y >= 3f) continue;
                Assert.True(k.X + k.W <= m1.X + 0.001f, k.Key);
            }
        }

        [Fact]
        public void Block_MouseAloneAndShortRows()
        {
            KeyBlock only = Block(true);
            Assert.Equal(3, only.Cells.Count);
            Assert.Equal(1f, only.Width);
            Assert.Equal(3f, only.Height);
            KeyBlock one = Block(true, "Space");
            Assert.Equal(3f, one.Height);               // the mouse is taller than one row
            Assert.Equal(3.5f, Cell(one, "Mouse0").X);  // nothing in its rows: after all the keys
            Assert.Equal(0f, Block(false).Width);
            Assert.True(Block(false).IsEmpty);
        }

        [Fact]
        public void Block_UnknownAndRepeatedKeysAreSkipped()
        {
            KeyBlock b = Block(false, "W", "W", "Joystick1Button0", "Mouse3", "F13");
            Assert.Single(b.Cells);
        }

        [Fact]
        public void CellRect_GapSitsBetweenKeysOnly()
        {
            KeyBlock b = Block(false, "W", "E");
            float x, y, w, h;
            KeyBlock.CellRect(Cell(b, "E"), 48f, 4f, out x, out y, out w, out h);
            Assert.Equal(48f, x);
            Assert.Equal(44f, w);
            Assert.Equal(44f, h);
            Assert.Equal(92f, b.PixelWidth(48f, 4f));
        }

        [Fact]
        public void Origin_BottomCentreAndSizeFromEdges()
        {
            float x, y;
            KeyBlock.DefaultOrigin(1920f, 1080f, 300f, 200f, out x, out y);
            Assert.Equal(810f, x);
            Assert.Equal(1080f - 200f - 32.4f, y, 1);
            Assert.Equal(96f, KeyBlock.PitchFromEdges(48f, 300f, 200f, 1, 300f, 0f));      // right edge pulled out by a width: twice
            Assert.Equal(24f, KeyBlock.PitchFromEdges(48f, 300f, 200f, 4, 600f, 0f));      // left edge pushed far in: clamped
            Assert.Equal(72f, KeyBlock.PitchFromEdges(48f, 300f, 200f, 2, 0f, 100f));      // bottom edge: 1.5 times
            Assert.Equal(72f, KeyBlock.PitchFromEdges(48f, 300f, 200f, 8, 0f, -100f));     // top edge up
            Assert.Equal(72f, KeyBlock.PitchFromEdges(48f, 300f, 200f, 3, 150f, 10f));     // a corner follows the larger change
            Assert.Equal(48f, KeyBlock.PitchFromEdges(48f, 300f, 200f, 1, 0f, 0f));
        }

        [Fact]
        public void List_ParseFormatAddRemove()
        {
            List<string> l = InputKeyList.Parse("W, A ,W,F13,Space");
            Assert.Equal(new[] { "W", "A", "Space" }, l.ToArray());
            Assert.Equal("W,A,Space", InputKeyList.Format(l));
            Assert.Equal(0, InputKeyList.Add(l, "G"));
            Assert.Equal(1, InputKeyList.Add(l, "G"));
            Assert.Equal(2, InputKeyList.Add(l, "Mouse3"));
            Assert.Equal(2, InputKeyList.Add(l, "Escape"));
            Assert.True(InputKeyList.Remove(l, "A"));
            Assert.False(InputKeyList.Remove(l, "A"));
            Assert.Equal("W,Space,G", InputKeyList.Format(l));
            Assert.Equal("-", InputKeyList.Format(new List<string>()));
            Assert.Empty(InputKeyList.Parse("-"));
            Assert.True(InputKeyList.IsUnset(""));
            Assert.True(InputKeyList.IsUnset(null));
            Assert.False(InputKeyList.IsUnset("-"));
        }

        [Fact]
        public void List_AddedKeyLandsAtItsKeyboardPlace()
        {
            List<string> l = InputKeyList.Parse("W,A,S,D");
            InputKeyList.Add(l, "G");
            KeyBlock b = KeyBlock.Build(l, false);
            Assert.Equal(4f, Cell(b, "G").X, 3);   // G sits at 5.75; the block starts at A's 1.75
            Assert.Equal(0.75f, Cell(b, "W").X, 3);   // W at 2.5 - 1.75
            Assert.Equal(1f, Cell(b, "G").Y);
        }

        [Fact]
        public void List_CapsAtMaxKeys()
        {
            List<string> l = new List<string>();
            for (int i = 0; i < InputKeyList.MaxKeys; i++) l.Add("k" + i);
            Assert.Equal(3, InputKeyList.Add(l, "W"));
        }

        [Fact]
        public void OldLayout_KeysMoveIntoTheList()
        {
            InputLayout old = InputLayout.Parse("W,88,780,1,1;A,40,828,1,1;LeftShift,40,876,1,0;C,300,800,1,1;C,360,800,1,1,Batch;Mouse,360,828,1,1;Mouse0,100,100,1,1;Joystick1Button0,5,5,1,1");
            Assert.Equal(new[] { "W", "A", "LeftShift", "C" }, InputKeyList.FromLayout(old).ToArray());
            Assert.True(InputKeyList.LayoutHadMouse(old));
            float x, y;
            Assert.True(InputKeyList.LayoutOrigin(old, out x, out y));
            Assert.Equal(40f, x);
            Assert.Equal(100f, y);
        }

        [Fact]
        public void OldLayout_NothingToTake()
        {
            InputLayout none = InputLayout.Parse("");
            Assert.Empty(InputKeyList.FromLayout(none));
            Assert.False(InputKeyList.LayoutHadMouse(none));
            float x, y;
            Assert.False(InputKeyList.LayoutOrigin(none, out x, out y));
            Assert.False(InputKeyList.LayoutHadMouse(InputLayout.Parse("Mouse0,1,1,1,0")));   // hidden M1 is not "on"
        }

        [Fact]
        public void Defaults_FromTheGamesBindingsOrTheUsualKeys()
        {
            InputActionTable t = new InputActionTable();
            int vert = t.AddAction("Vertical", 6), horiz = t.AddAction("Horizontal", 6), jump = t.AddAction("Jump", 6);
            int run = t.AddAction("Run", 6), crouch = t.AddAction("Crouch", 6), take = t.AddAction("Take", 2);
            t.AddBinding("W", vert, 1); t.AddBinding("S", vert, -1);
            t.AddBinding("D", horiz, 1); t.AddBinding("A", horiz, -1);
            t.AddBinding("Space", jump, 1); t.AddBinding("LeftShift", run, 1);
            t.AddBinding("C", crouch, 1); t.AddBinding("Mouse0", crouch, 1);
            t.AddBinding("E", take, 1);
            List<string> d = InputKeyList.Defaults(t);
            Assert.Equal(new[] { "W", "S", "D", "A", "Space", "LeftShift", "C" }, d.ToArray());
            Assert.Equal(InputKeyList.Fallback, InputKeyList.Defaults(null).ToArray());
            Assert.Equal(InputKeyList.Fallback, InputKeyList.Defaults(new InputActionTable()).ToArray());
        }

        [Fact]
        public void Labels_AreShortCapitals()
        {
            Assert.Equal("SHIFT", KeyboardGrid.LabelFor("LeftShift"));
            Assert.Equal("1", KeyboardGrid.LabelFor("Alpha1"));
            Assert.Equal("W", KeyboardGrid.LabelFor("W"));
            Assert.Equal("M3", KeyboardGrid.LabelFor("Mouse2"));
            Assert.Equal("ENTER", KeyboardGrid.LabelFor("Return"));
        }

        [Fact]
        public void OpacityFadesOnlyTheKeysNotPressed()
        {
            // T-1106: a pressed key's text reads on its colour whatever the Opacity row says
            Assert.Equal(0.8f, KeyBlock.Alpha(false, 0.8f));
            Assert.Equal(1f, KeyBlock.Alpha(true, 0.8f));
            Assert.Equal(1f, KeyBlock.Alpha(true, 0.1f));
        }

        [Fact]
        public void In_a_replay_the_block_is_lifted_only_when_it_reaches_the_bars_room()
        {
            Assert.Equal(300f, KeyBlock.LiftedY(300f, 200f, 1080f, 120f));   // clear already: its own place
            Assert.Equal(760f, KeyBlock.LiftedY(850f, 200f, 1080f, 120f));   // ends 120 above the bottom edge
            Assert.Equal(760f, KeyBlock.LiftedY(760f, 200f, 1080f, 120f));
        }
    }
}
