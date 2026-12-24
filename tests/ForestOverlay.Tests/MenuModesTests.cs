using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0579..T-0586: the window's modes - key names, key lists, panel
    // placement, the search menu's tags and help lines, the corner snaps.
    public class MenuModesTests
    {
        [Theory]
        [InlineData("KeypadMultiply", "Keypad *")]
        [InlineData("LeftBracket", "[")]
        [InlineData("RightBracket", "]")]
        [InlineData("Alpha1", "1")]
        [InlineData("Keypad7", "Keypad 7")]
        [InlineData("F11", "F11")]
        [InlineData("PageUp", "Page Up")]
        [InlineData("Return", "Enter")]
        [InlineData("Escape", "Esc")]
        [InlineData("Mouse0", "Left mouse")]
        [InlineData("Mouse3", "Mouse 4")]
        [InlineData("LeftControl", "Left Ctrl")]
        [InlineData("BackQuote", "`")]
        [InlineData("None", "(unbound)")]
        public void KeysReadAsARunnerSaysThem(string code, string name)
        {
            Assert.Equal(name, KeyNames.Runner(code));
        }

        [Fact]
        public void KeyListWrapsAtTheWidth()
        {
            float[] w = { 50f, 50f, 50f, 200f };
            float[] xs = new float[4];
            int[] rows = new int[4];
            Assert.Equal(0, KeyListLayout.Place(w, 0, 100f, 10f, xs, rows));
            int n = KeyListLayout.Place(w, 4, 120f, 10f, xs, rows);
            Assert.Equal(3, n);
            Assert.Equal(new[] { 0, 0, 1, 2 }, rows);
            Assert.Equal(0f, xs[0]); Assert.Equal(60f, xs[1]); Assert.Equal(0f, xs[2]); Assert.Equal(0f, xs[3]);
            Assert.Equal(1, KeyListLayout.Place(w, 4, 1000f, 10f, xs, rows));
        }

        [Fact]
        public void ANewPanelHidesNoOpenOne()
        {
            float x, y;
            float[] launcher = { 24f, 70f, 250f, 400f };
            PanelPlace.Find(launcher, 1, 282f, 70f, 430f, 420f, 1920f, 1080f, out x, out y);
            Assert.Equal(282f, x); Assert.Equal(70f, y);
            // One open there: the next goes beside it, clear of both.
            float[] open = { 24f, 70f, 250f, 400f, 282f, 70f, 430f, 420f };
            PanelPlace.Find(open, 2, 282f, 70f, 430f, 420f, 1920f, 1080f, out x, out y);
            Assert.Equal(0f, PanelPlace.Overlap(open, 2, x, y, 430f, 420f));
            Assert.Equal(70f, y);
            // A narrow screen: below it instead, on screen.
            PanelPlace.Find(open, 2, 282f, 70f, 430f, 420f, 900f, 1080f, out x, out y);
            Assert.Equal(0f, PanelPlace.Overlap(open, 2, x, y, 430f, 420f));
            Assert.True(x + 430f <= 900f && y + 420f <= 1080f);
        }

        // The checker's case (T-0580 revise): the launcher dragged right at
        // 1.4x on 1920x1080 (1371 x 771 units), its right edge at 1300.
        [Fact]
        public void ALauncherAtTheRightSendsPanelsLeft()
        {
            float sw = 1920f / 1.4f, sh = 1080f / 1.4f;
            float[] open = new float[12];
            open[0] = 1050f; open[1] = 70f; open[2] = 250f; open[3] = 400f;
            float x, y;
            PanelPlace.Find(open, 1, 1308f, 70f, 430f, 420f, sw, sh, out x, out y);
            Assert.Equal(0f, PanelPlace.Overlap(open, 1, x, y, 430f, 420f));
            Assert.True(x >= 0f && x + 430f <= sw && y + 420f <= sh);
            open[4] = x; open[5] = y; open[6] = 430f; open[7] = 420f;
            PanelPlace.Find(open, 2, 1308f, 70f, 430f, 420f, sw, sh, out x, out y);
            Assert.Equal(0f, PanelPlace.Overlap(open, 2, x, y, 430f, 420f));
            Assert.True(x >= 0f && x + 430f <= sw && y + 420f <= sh);
        }

        // No free place: on screen, and covering the open one less than fully.
        [Fact]
        public void NoFreePlaceStillShowsTheOpenPanel()
        {
            float[] open = { 0f, 0f, 430f, 420f };
            float x, y;
            PanelPlace.Find(open, 1, 0f, 0f, 430f, 420f, 720f, 500f, out x, out y);
            Assert.True(x >= 0f && x + 430f <= 720f && y + 420f <= 500f);
            Assert.True(PanelPlace.Overlap(open, 1, x, y, 430f, 420f) < 430f * 420f);
        }

        [Fact]
        public void SearchRowsSayWhatEnterDoes()
        {
            Assert.Equal("TAB", SearchLabels.Tag(SearchLabels.KindTab));
            Assert.Equal("KEY", SearchLabels.Tag(SearchLabels.KindKey));
            Assert.Equal("HUD", SearchLabels.Tag(SearchLabels.KindHud));
            Assert.Equal("SETTING", SearchLabels.Tag(SearchLabels.KindSetting));
            Assert.Equal("ACTION", SearchLabels.Tag(SearchLabels.KindAction));
            for (int k = 0; k <= SearchLabels.KindHelp; k++) Assert.NotEqual("", SearchLabels.TagMeaning(k));
        }

        [Fact]
        public void EveryCommandHasAHelpLine()
        {
            // T-0582 checker: keys and tabs had a blank line; a bracket key read "[[]".
            Assert.Equal("Abort practice run - [", SearchLabels.KeyRow("Abort practice run (the practice file)", "["));
            Assert.Equal("Toggle freecam", SearchLabels.KeyRow("Toggle freecam", ""));
            Assert.Equal("Its key: [ (or Enter here).", SearchLabels.KeyLine("["));
            Assert.NotEqual("", SearchLabels.KeyLine(""));
            Assert.Equal("Opens the Runs tab.", SearchLabels.TabLine("Runs"));
            // A setting row always opens its tab (Act): the help says only that.
            Assert.Equal("opens the tab where it is set", SearchLabels.TagMeaning(SearchLabels.KindSetting));
        }

        [Fact]
        public void HelpLinesAreOneShortSentence()
        {
            Assert.Equal("", SearchLabels.OneLine(null, 40));
            Assert.Equal("Shows the speed.", SearchLabels.OneLine("Shows the speed. In units per second.", 90));
            string cut = SearchLabels.OneLine("A very long description that goes on and on without a full stop anywhere at all", 30);
            Assert.True(cut.Length <= 30);
            Assert.EndsWith("..", cut);
            Assert.Equal("Two lines here", SearchLabels.OneLine("Two\nlines here", 90).Replace("  ", " "));
        }

        [Fact]
        public void TheColumnsCornerIsKnown()
        {
            Assert.Equal(1, HudSnap.CornerAt(8f, 8f, float.NaN, float.NaN, 200f, 1920f, 8f));
            Assert.Equal(2, HudSnap.CornerAt(1920f - 200f - 8f, 8f, float.NaN, float.NaN, 200f, 1920f, 8f));
            Assert.Equal(0, HudSnap.CornerAt(400f, 8f, float.NaN, float.NaN, 200f, 1920f, 8f));
            Assert.Equal(0, HudSnap.CornerAt(8f, 300f, float.NaN, float.NaN, 200f, 1920f, 8f));
            Assert.Equal(0, HudSnap.CornerAt(12f, 8f, float.NaN, float.NaN, 200f, 1920f, 8f));
        }

        // The default place (10, 10), on screens of another size and shape than it was made at (T-1971).
        [Theory]
        [InlineData(1920, 1080, 1366, 768)]
        [InlineData(1920, 1080, 2560, 1440)]
        [InlineData(2560, 1664, 1366, 768)]
        [InlineData(1920, 1080, 1440, 1080)]
        [InlineData(1920, 1080, 3440, 1440)]
        [InlineData(1920, 1080, 5120, 1440)]
        [InlineData(1440, 1080, 3440, 1440)]
        [InlineData(1350, 1080, 1920, 1080)]
        [InlineData(1366, 768, 1920, 1080, false)]
        public void TheDefaultPlaceIsTopLeftOnAnyScreen(int rw, int rh, int sw, int sh, bool follow = true)
        {
            UiScale u = new UiScale { SizesFollow = follow };
            u.SetReference(rw, rh);
            u.Update(sw, sh);
            Assert.Equal(1, HudSnap.CornerAt(u.PosX(10f), u.PosY(10f), 10f, 10f, 200f, u.VW, 8f));
        }
    }
}
