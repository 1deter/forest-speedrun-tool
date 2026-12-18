using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0783: the in-world modes' key row - the caps as the mock writes them
    // (Data/ModeKeyText) and the evenly spaced, wrapping row (Data/KeyRowLayout).
    public class ModeKeyRowTests
    {
        [Theory]
        [InlineData("Left mouse", "CLICK")]
        [InlineData("Right mouse", "RIGHT CLICK")]
        [InlineData("Tab", "TAB")]
        [InlineData("Shift + Tab", "SHIFT + TAB")]
        [InlineData("Left Shift", "SHIFT")]
        [InlineData("Left Ctrl", "CTRL")]
        [InlineData("Backspace", "BACKSPACE")]
        [InlineData("Left", "\u2190")]
        [InlineData("Up", "\u2191")]
        [InlineData("Ctrl + Right", "CTRL + \u2192")]
        [InlineData("", "-")]
        [InlineData(null, "-")]
        public void ACapIsTheBoundKeyInTheMocksWords(string name, string cap)
        {
            Assert.Equal(cap, ModeKeyText.Cap(name));
        }

        [Fact]
        public void TwoBindsShareOneCapAndAHeldKeyIsNamedOnce()
        {
            Assert.Equal("\u2190 \u2192", ModeKeyText.Pair("Left", "Right"));
            Assert.Equal("SHIFT + \u2190 \u2192", ModeKeyText.Pair("Shift + Left", "Shift + Right"));
            Assert.Equal(", .", ModeKeyText.Pair(",", "."));
            Assert.Equal("\u2191 \u2193", ModeKeyText.Pair("Up", "Down"));
            Assert.Equal("SHIFT + \u2190 CTRL + \u2192", ModeKeyText.Pair("Shift + Left", "Ctrl + Right"));
            Assert.Equal("\u2190", ModeKeyText.Pair("Left", ""));
            Assert.Equal("\u2192", ModeKeyText.Pair(null, "Right"));
            Assert.Equal("-", ModeKeyText.Pair("", null));
        }

        [Fact]
        public void TheFlyCapAndTheDetails()
        {
            Assert.Equal("W A S D", ModeKeyText.Fly("W", "A", "S", "D"));
            Assert.Equal("W - S D", ModeKeyText.Fly("W", "", "S", "D"));
            Assert.Equal("-", ModeKeyText.Fly("", "", null, ""));
            Assert.Equal("1 M", ModeKeyText.Grid(1f));
            Assert.Equal("0.5 M", ModeKeyText.Grid(0.5f));
            Assert.Equal("OFF", ModeKeyText.Grid(0f));
            Assert.Equal("15\u00b0", ModeKeyText.Turn(15f));
            Assert.Equal("1\u00d7", ModeKeyText.Speed(1f));
            Assert.Equal("0.25\u00d7", ModeKeyText.Speed(0.25f));
        }

        [Fact]
        public void ItemsAreTheSameGapApartFromTheLeft()
        {
            float[] w = { 100f, 50f, 80f };
            float[] x = new float[3];
            int[] row = new int[3];
            int rows = KeyRowLayout.Place(w, null, 3, 40f, 1880f, 1f, x, row);
            Assert.Equal(1, rows);
            Assert.Equal(40f, x[0]);
            Assert.Equal(40f + 100f + 24f, x[1]);
            Assert.Equal(40f + 100f + 24f + 50f + 24f, x[2]);
            Assert.Equal(new[] { 0, 0, 0 }, row);
        }

        [Fact]
        public void AHiddenItemLeavesNoGap()
        {
            float[] w = { 100f, 50f, 80f };
            float[] x = new float[3];
            int[] row = new int[3];
            KeyRowLayout.Place(w, new[] { true, false, true }, 3, 0f, 1000f, 1f, x, row);
            Assert.Equal(-1, row[1]);
            Assert.Equal(124f, x[2]);
        }

        [Fact]
        public void ARowWiderThanTheScreenWrapsAbove()
        {
            float[] w = { 300f, 300f, 300f };
            float[] x = new float[3];
            int[] row = new int[3];
            int rows = KeyRowLayout.Place(w, null, 3, 0f, 700f, 1f, x, row);
            Assert.Equal(2, rows);
            Assert.Equal(new[] { 0, 0, 1 }, row);
            Assert.Equal(0f, x[2]);
            // the last row's bottom is 28 px above the edge; the first sits a row and a gap higher
            Assert.Equal(1080f - 28f - 26f, KeyRowLayout.RowTop(1, 2, 1080f, 28f, 1f));
            Assert.Equal(1080f - 28f - 26f - 34f, KeyRowLayout.RowTop(0, 2, 1080f, 28f, 1f));
            Assert.Equal(60f, KeyRowLayout.Height(2, 1f));
            Assert.Equal(0, KeyRowLayout.Place(w, new[] { false, false, false }, 3, 0f, 700f, 1f, x, row));
        }

        [Fact]
        public void ARowJustTooWideSqueezesItsGapBeforeItWraps()
        {
            // T-0902: the zone editor's eleven items are 1640 px of words and caps plus ten 24 px gaps = 1880,
            // 40 px over what the 1920 p stage leaves after the left margin
            float[] w = { 100f, 100f, 100f, 100f, 100f, 100f, 100f, 100f, 100f, 100f, 640f };
            float[] x = new float[11];
            int[] row = new int[11];
            int rows = KeyRowLayout.Place(w, null, 11, 40f, 1880f, 1f, x, row);
            Assert.Equal(1, rows);
            float gap = (1840f - 1640f) / 10f;
            Assert.Equal(40f + 100f + gap, x[1], 3);
            Assert.True(gap < 24f && gap >= KeyRowLayout.MinItemGap);
            Assert.Equal(1880f, x[10] + w[10], 2);
        }

        [Fact]
        public void AGapThatWouldSqueezeTooFarWrapsAtTheFullGap()
        {
            float[] w = { 300f, 300f, 300f };
            float[] x = new float[3];
            int[] row = new int[3];
            // 900 of items in 910: the squeezed gap would be 5, under the 12 floor
            Assert.Equal(2, KeyRowLayout.Place(w, null, 3, 0f, 910f, 1f, x, row));
            Assert.Equal(324f, x[1]);
        }

        [Fact]
        public void ScaleHoldsToTheStageWidthOnANarrowScreen()
        {
            Assert.Equal(1f, KeyRowLayout.Scale(1080f, 1920f));
            Assert.Equal(1f, KeyRowLayout.Scale(1080f, 2560f));   // wider than 16:9: the height's scale
            Assert.Equal(2560f / 1920f, KeyRowLayout.Scale(1664f, 2560f), 4);   // 16:10: the width's
            Assert.Equal(1280f / 1920f, KeyRowLayout.Scale(1024f, 1280f), 4);   // 5:4
        }

        [Fact]
        public void ItemWidthAndScale()
        {
            Assert.Equal(60f + 10f + 40f + 10f + 20f, KeyRowLayout.ItemWidth(60f, 40f, 20f, 1f));
            Assert.Equal(60f + 10f + 40f, KeyRowLayout.ItemWidth(60f, 40f, 0f, 1f));
            Assert.Equal(2f, KeyRowLayout.Scale(2160f));
        }
    }
}
