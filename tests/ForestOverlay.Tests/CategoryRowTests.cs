using System;
using ForestOverlay.Data;
using Xunit;
using Xunit.Abstractions;

namespace ForestOverlay.Tests
{
    // The Runs tab's category row beside START RUN (T-0622, I-0041; docs/mocks/T-0622-categories.html rev 3, D).
    public class CategoryRowTests
    {
        static readonly string[] Main = { "Any% (No Explosive Glitch)", "Any%", "Co-op Any%", "Any% Glitchless", "Coop Glitchless any%", "VR%", "100%" };
        static readonly string[] All = { "Any% (No Explosive Glitch)", "Any%", "Co-op Any%", "Any% Glitchless", "Coop Glitchless any%", "VR%", "100%", "Bathrobe%", "Shark%", "Inbounds%" };
        const float StartW = 150f;                      // START RUN's box (text + 60)
        static float Avail(float screenW, float screenH) { return MenuFrame.ContentWidth(MenuFrame.Width((int)screenW, (int)screenH)) - StartW - CategoryRowLayout.StartGap; }

        // a stand-in for the measured text: upper case, 0.62 of the size per letter, +2 as the tab does
        static float[][] Widths(string[] names)
        {
            float[][] w = new float[CategoryRowLayout.Sizes.Length][];
            for (int s = 0; s < w.Length; s++)
            {
                w[s] = new float[names.Length];
                for (int i = 0; i < names.Length; i++) w[s][i] = names[i].Length * CategoryRowLayout.Sizes[s] * 0.62f + 2f;
            }
            return w;
        }

        readonly ITestOutputHelper _o;
        public CategoryRowTests(ITestOutputHelper o) { _o = o; }

        static void Invariants(CategoryRowLayout l, int n, int tab = 19)
        {
            for (int i = 0; i < n; i++)
            {
                Assert.True(l.X[i] >= 0f);
                Assert.True(l.X[i] + l.W[i] <= l.Avail + 0.001f, "a click area reaches START RUN");
                if (i > 0 && l.Line[i] == l.Line[i - 1]) Assert.True(l.X[i] >= l.X[i - 1] + l.W[i - 1] + CategoryRowLayout.Gaps[l.Step] - 0.001f);
                if (i > 0) Assert.True(l.Line[i] == l.Line[i - 1] || l.Line[i] == l.Line[i - 1] + 1);
            }
            // even gaps: tabs -> first line (TextTop above the text), line to line, last band -> dropdown row
            float underlineBottom = CategoryRowLayout.TextTop + CategoryRowLayout.TextH + 2f;
            for (int k = 1; k < l.Lines; k++)
                Assert.Equal(CategoryRowLayout.TextTop, l.LineTop(k) + CategoryRowLayout.TextTop - (l.LineTop(k - 1) + underlineBottom), 3);
            // the visible gaps, measured in absolute units from the tab text's ink and the lines' cap height
            float tabBottom = MenuFrame.TabCentre + 0.7f * tab / 2f;
            float firstTop = MenuFrame.ContentTop + 21f - 0.7f * l.Size / 2f;
            float lastBottom = MenuFrame.ContentTop + l.LastTextBottom;
            float boxesTop = MenuFrame.ContentTop + CategoryRowLayout.DropdownTop(l.Lines, tab, l.Size);
            Assert.Equal(firstTop - tabBottom, boxesTop - lastBottom, 3);     // even: above = below
            Assert.Equal(firstTop - tabBottom, CategoryRowLayout.GapAbove(tab, l.Size), 3);
            Assert.True(boxesTop > MenuFrame.ContentTop + l.LineTop(l.Lines - 1) + CategoryRowLayout.BandH);   // clear of START RUN's band
            Gap = firstTop - tabBottom;
        }
        static float Gap;

        [Fact]
        public void ThreeCategoriesChangeNothing()
        {
            string[] three = { "Any%", "Co-op Any%", "100%" };
            foreach (float[] s in new[] { new[] { 1920f, 1080f }, new[] { 1024f, 768f } })
            {
                CategoryRowLayout l = CategoryRowLayout.Compute(Widths(three), 3, Avail(s[0], s[1]));
                Assert.Equal(0, l.Step); Assert.False(l.Wrapped); Assert.Equal(1, l.Lines); Assert.Equal(0f, l.Extra);
                Assert.Equal(0f, l.Extra);
                foreach (int tab in new[] { 30, 19 }) Invariants(l, 3, tab);
            }
        }

        [Fact]
        public void SpeedrunComCategories()
        {
            foreach (string[] set in new[] { Main, All })
                foreach (float[] s in new[] { new[] { 1920f, 1080f }, new[] { 1024f, 768f } })
                {
                    float avail = Avail(s[0], s[1]);
                    CategoryRowLayout l = CategoryRowLayout.Compute(Widths(set), set.Length, avail);
                    foreach (int tab in new[] { 30, 19 }) Invariants(l, set.Length, tab);
                    float dd = CategoryRowLayout.DropdownTop(l.Lines, 19, l.Size);
                    _o.WriteLine(set.Length + " cats at " + s[0] + "x" + s[1] + ": size " + l.Size + (l.Wrapped ? " wrapped" : "") + ", " + l.Lines
                        + " line(s), tab size 19: gap above " + Gap + ", gap below " + (CategoryRowLayout.DropdownTop(l.Lines, 19, l.Size) - l.LastTextBottom) + ", dropdown row at " + dd);
                    if (l.Wrapped) Assert.Equal(18, l.Size);
                }
        }

        [Fact]
        public void StepsDownThenWraps()
        {
            // 7 full-game ones on 16:9: fit at 16, not 18
            CategoryRowLayout a = CategoryRowLayout.Compute(Widths(Main), 7, Avail(1920, 1080));
            Assert.False(a.Wrapped); Assert.Equal(16, a.Size); Assert.Equal(1, a.Lines);
            // all 10 on 4:3: not even 14 -> back to 18 and wrapped
            CategoryRowLayout b = CategoryRowLayout.Compute(Widths(All), 10, Avail(1024, 768));
            Assert.True(b.Wrapped); Assert.Equal(18, b.Size); Assert.True(b.Lines >= 2);
            // lines never start under START RUN: the first line has the same room as the others
            Assert.Equal(0f, b.X[0]);
        }

        [Fact]
        public void ANameWiderThanTheRowIsCut()
        {
            float[][] w = Widths(new[] { "Any%", "X" });
            for (int s = 0; s < w.Length; s++) w[s][0] = 2000f;
            CategoryRowLayout l = CategoryRowLayout.Compute(w, 2, 700f);
            Assert.True(l.Wrapped); Assert.True(l.Cut[0]); Assert.False(l.Cut[1]);
            Assert.Equal(700f, l.W[0], 3); Assert.Equal(1, l.Line[1]);
            Invariants(l, 2);
        }
    }
}
