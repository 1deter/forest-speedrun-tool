using System;
using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // Where a grey word's hint goes (T-2643, I-1613): Practice's grey TIMES and Edit HUD's grey DELETE at
    // 1024x768, 1920x1080, 2560x1440 and 2560x1664 cover no row. The widths are Montserrat's advances
    // (@fontsource/montserrat 5, latin 400 for the hint's 13-unit text, 600 for the bold capitals), taken
    // 6 % wider than measured, and a line 17 units high (the font's 15.8 and Unity's rounding), so the
    // game's own measure has room to differ.
    public class GreyHintTests
    {
        private const float Wider = 1.06f, LineH = 17f, Space = 3.41f;

        private static readonly Dictionary<string, float> Words = new Dictionary<string, float>
        {
            {"-", 5.0f}, {">", 7.5f}, {"EDIT", 30.8f}, {"GENERAL", 64.4f}, {"Not", 24.0f}, {"Settings", 53.9f}, {"TIMED", 43.2f},
            {"The", 24.1f}, {"Timing", 45.9f}, {"is", 9.8f}, {"kept", 29.7f}, {"last", 22.8f}, {"off", 17.0f}, {"on", 16.9f},
            {"profile", 41.4f}, {"tick", 23.9f}, {"timed", 39.2f},
        };

        private const string Untimed = "Not timed - tick TIMED on EDIT", TimingOff = "Timing is off - Settings > GENERAL", LastProfile = "The last profile is kept";

        private static float TextW(string s)
        {
            string[] ws = s.Split(' ');
            float w = 0f;
            for (int i = 0; i < ws.Length; i++) w += Words[ws[i]] + (i > 0 ? Space : 0f);
            return w * Wider;
        }

        // greedy word wrap, as IMGUI wraps
        private static int Lines(string s, float textW)
        {
            string[] ws = s.Split(' ');
            int lines = 1;
            float cur = -1f;
            for (int i = 0; i < ws.Length; i++)
            {
                float ww = Words[ws[i]] * Wider;
                if (cur < 0f) cur = ww;
                else if (cur + Space * Wider + ww <= textW) cur += Space * Wider + ww;
                else { lines++; cur = ww; }
            }
            return lines;
        }

        // the box UiKit draws: its width (GreyHint.Width), its height at that width, its top
        private static void Box(string tip, float fromX, float toX, float lineTop, float lineBottom, float bandTop, float bandBottom,
                                out float w, out float h, out float top)
        {
            Assert.True(toX - fromX >= GreyHint.MinFree, "free " + (toX - fromX));
            float oneLine = TextW(tip) + 2f * GreyHint.PadX + GreyHint.Slack;
            w = GreyHint.Width(oneLine, toX - fromX);
            h = Lines(tip, w - 2f * GreyHint.PadX) * LineH + 2f * GreyHint.PadY;
            top = GreyHint.Top(lineTop, lineBottom, h, bandTop, bandBottom);
        }

        public static IEnumerable<object[]> Sizes()
        {
            yield return new object[] { 1024, 768 };
            yield return new object[] { 1920, 1080 };
            yield return new object[] { 2560, 1440 };
            yield return new object[] { 2560, 1664 };
        }

        [Theory]
        [MemberData(nameof(Sizes))]
        public void GreyTimesHintCoversNoRow(int sw, int sh)
        {
            // the Practice tab: the menu's units, its 72-unit edges, the pane's first frame
            float tabW = MenuFrame.ContentWidth(MenuFrame.Width(sw, sh));
            float paneW, fw, ex;
            PracticeLayout.Frames(tabW, PracticeLayout.PaneX, PracticeLayout.PaneMaxW, PracticeLayout.FrameGap, out paneW, out fw, out ex);
            // after TIMES and EDIT (16-unit bold capitals) on the page words' line
            float fromX = PracticeLayout.PaneX + (50.8f + 38.7f) * Wider + 2f * PracticeLayout.PageGap, toX = ex - PracticeLayout.FrameGap;
            float lineTop = PracticeLayout.PageDown, lineBottom = lineTop + PracticeLayout.PageH;
            float bandTop = PracticeLayout.NameRowH, bandBottom = PracticeLayout.TablesDown;   // under the name, over the Name row
            foreach (string tip in new[] { Untimed, TimingOff })
            {
                float w, h, top;
                Box(tip, fromX, toX, lineTop, lineBottom, bandTop, bandBottom, out w, out h, out top);
                Assert.True(fromX + w <= toX + 0.01f, sw + "x" + sh + " " + tip + ": past the frame");
                Assert.True(GreyHint.Over(top, h, bandTop, bandBottom) == 0f, sw + "x" + sh + " " + tip + ": " + h + " high in " + (bandBottom - bandTop));
                Assert.True(top <= lineBottom && top + h >= lineTop, "on its own line");
            }
        }

        [Fact]
        public void TimesHintIsOneLineAt1080AndWrapsWhereTheFrameIsNarrow()
        {
            float paneW, fw, ex;
            PracticeLayout.Frames(MenuFrame.ContentWidth(MenuFrame.Width(1920, 1080)), PracticeLayout.PaneX, PracticeLayout.PaneMaxW, PracticeLayout.FrameGap, out paneW, out fw, out ex);
            float free = ex - PracticeLayout.FrameGap - PracticeLayout.PaneX - (50.8f + 38.7f) * Wider - 2f * PracticeLayout.PageGap;
            Assert.True(TextW(Untimed) + 2f * GreyHint.PadX + GreyHint.Slack <= free);   // as T-2636 looked in game
            PracticeLayout.Frames(MenuFrame.ContentWidth(MenuFrame.Width(2560, 1664)), PracticeLayout.PaneX, PracticeLayout.PaneMaxW, PracticeLayout.FrameGap, out paneW, out fw, out ex);
            free = ex - PracticeLayout.FrameGap - PracticeLayout.PaneX - (50.8f + 38.7f) * Wider - 2f * PracticeLayout.PageGap;
            Assert.True(TextW(Untimed) + 2f * GreyHint.PadX + GreyHint.Slack > free);   // the tester's 2560x1664: no room for one line
            Assert.Equal(free, GreyHint.Width(500f, free));
        }

        [Theory]
        [MemberData(nameof(Sizes))]
        public void GreyDeleteHintCoversNoRow(int sw, int sh)
        {
            // Edit HUD's list is the same width in its units at every size (UiScale.WindowFactor: height / 768);
            // the screen only has to hold it
            float unitsW = sw * 768f / sh;
            float listW = Math.Min(EditHudLayout.ListW, unitsW - 2f * EditHudLayout.MarginX);
            float w = listW - 2f * EditHudLayout.PadX;
            // the actions wrap as Act wraps them: DELETE (and SURE? when RESET is armed) is last
            foreach (float reset in new[] { 36.3f, 37.4f })
            {
                float[] acts = { 28.9f, 66.0f, 50.4f, reset, 44.4f };
                float x = 0f, y = 0f, dx = 0f, dy = 0f;
                for (int i = 0; i < acts.Length; i++)
                {
                    float tw = acts[i] * Wider;
                    if (x > 0f && x + tw > w) { x = 0f; y += EditHudLayout.ActH; }
                    dx = x; dy = y;
                    x += tw + EditHudLayout.ActGap;
                }
                float fromX = dx + 44.4f * Wider + EditHudLayout.ActGap;
                float bandTop = dy - EditHudLayout.ActsBelow, bandBottom = dy + EditHudLayout.ActH + EditHudLayout.ActsBelow;
                float bw, h, top;
                Box(LastProfile, fromX, w, dy, dy + EditHudLayout.ActH, bandTop, bandBottom, out bw, out h, out top);
                Assert.Equal(1, Lines(LastProfile, bw - 2f * GreyHint.PadX));
                Assert.True(fromX + bw <= w + 0.01f, "past the list");
                Assert.True(GreyHint.Over(top, h, bandTop, bandBottom) == 0f, sw + "x" + sh + ": " + h + " high in " + (bandBottom - bandTop));
                // the row of words above ends its text well over the band: the capitals are centred in their 22-unit line
                if (dy > 0f) Assert.True(bandTop >= dy - (EditHudLayout.ActH - EditHudLayout.ActSize) * 0.5f);
            }
        }

        [Fact]
        public void TopCentresOnTheLineAndStaysInTheBand()
        {
            Assert.Equal(10f, GreyHint.Top(20f, 40f, 40f, 0f, 100f));    // centred
            Assert.Equal(60f, GreyHint.Top(80f, 100f, 40f, 0f, 100f));   // pushed up off the band's bottom
            Assert.Equal(5f, GreyHint.Top(0f, 10f, 40f, 5f, 100f));      // down off its top
            Assert.Equal(5f, GreyHint.Top(20f, 40f, 60f, 5f, 50f));      // taller than the band: from its top
            Assert.Equal(15f, GreyHint.Over(5f, 60f, 5f, 50f));
            Assert.Equal(0f, GreyHint.Over(10f, 40f, 0f, 100f));
            Assert.Equal(120f, GreyHint.Width(120f, 200f));
            Assert.Equal(90f, GreyHint.Width(120f, 90f));
        }
    }
}
