using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The 100% tab's long own list walked notch by notch, through the code that places its lines (T-2852, I-1717).
    public class HundredRowsTests
    {
        private sealed class Fake : IHundredMeter
        {
            public float Width(string text, HundredFont font, int px)
            {
                return text.Length * px * (font == HundredFont.Item ? 0.55f : 0.62f);
            }
        }

        private struct Drawn { public HundredLine L; public HundredBlockView B; public float X, Y, H; public bool Band; }

        // What a frame drew. Ground takes away what it covers, as on the screen.
        private sealed class Page : IHundredRows
        {
            public readonly List<Drawn> Lines = new List<Drawn>();
            public readonly Dictionary<HundredLine, Drawn> By = new Dictionary<HundredLine, Drawn>();
            public readonly List<Drawn> Heads = new List<Drawn>();
            public void Head(HundredBlockView blk, float x, float y, float w, float u)
            {
                Heads.Add(new Drawn { B = blk, X = x, Y = y, H = HundredLayout.TabHeadPx * u });
            }
            public void Line(HundredLine l, HundredBlockView blk, float x, float y, float w, float m, float u, float lead)
            {
                bool band = l.Kind == HundredLineKind.Group;
                Drawn d = new Drawn { L = l, B = blk, X = x, Y = y + lead, H = (band ? HundredLayout.TabBandPx : HundredLayout.TabItemPx) * u, Band = band };
                Assert.False(By.ContainsKey(l), l.Text + " drawn twice");
                Lines.Add(d);
                By.Add(l, d);
            }
            public void Ground(float x, float y, float w, float h)
            {
                Assert.False(Lines.Exists(d => d.X == x && d.Y < y + h - 0.6f && d.Y + d.H > y + 0.6f), "a line under a stuck band's ground");
            }
        }

        private static List<HundredBlock> Own(int blocks, int groups, int[] rows, bool stacked)
        {
            List<HundredBlock> all = new List<HundredBlock>();
            int n = 0;
            for (int b = 0; b < blocks; b++)
            {
                HundredBlock blk = new HundredBlock { Name = "BLOCK " + b, StackBelow = stacked && b % 2 == 1 };
                for (int g = 0; g < groups; g++)
                {
                    HundredGroup gr = new HundredGroup { Name = "Group " + n };
                    for (int i = 0; i < rows[n % rows.Length]; i++) gr.Items.Add(new HundredItem { Name = "G" + n + " R" + i, Found = i % 3 == 0 });
                    blk.Groups.Add(gr);
                    n++;
                }
                all.Add(blk);
            }
            return all;
        }

        public static IEnumerable<object[]> Lists()
        {
            foreach (float[] s in new[] { new[] { 1246f, 738f, 0.7111f }, new[] { 1728f, 770f, 1f }, new[] { 1728f, 770f, 1.3333f }, new[] { 1246f, 500f, 1f } })
            {
                yield return new object[] { 1, 45, new[] { 14 }, false, s[0], s[1], s[2] };   // the tester's
                yield return new object[] { 6, 25, new[] { 14 }, false, s[0], s[1], s[2] };
                yield return new object[] { 6, 25, new[] { 14 }, true, s[0], s[1], s[2] };
                yield return new object[] { 7, 20, new[] { 17, 1, 9, 2, 26, 5, 3, 0 }, false, s[0], s[1], s[2] };
                yield return new object[] { 6, 20, new[] { 17, 1, 9, 2, 26, 5, 3 }, true, s[0], s[1], s[2] };
                yield return new object[] { 5, 9, new[] { 40, 3, 60 }, false, s[0], s[1], s[2] };
            }
        }

        private static void Frame(HundredView v, float m, float view, BlockScroll s, Page to)
        {
            to.Lines.Clear();
            to.Heads.Clear();
            to.By.Clear();
            s.BeginRecord();
            HundredRows.Lines(v, 0f, -s.Offset, m, s, to);
            HundredRows.Stuck(v, m, s, to);
            s.Commit(HundredLayout.TabNeed(v) * v.Scale * m, view, 0f);
        }

        [Theory]
        [MemberData(nameof(Lists))]
        public void EveryNotchShowsEachRowUnderItsGroupsBand(int blocks, int groups, int[] rows, bool stacked, float w, float h, float m)
        {
            List<HundredBlock> own = Own(blocks, groups, rows, stacked);
            HundredPlan plan = HundredLayout.MakePlan(own, w, HundredLayout.TabRoom(h), new Fake());
            HundredView v = HundredLayout.Fit(own, HundredMode.All, plan, new Fake(), false);
            BlockScroll s = new BlockScroll { LiftLoneRows = true };
            Page p = new Page();
            // the made-up letters are narrower than the game's: a list that fits gets a lower room, so that it scrolls
            float view = System.Math.Min(h, HundredLayout.TabNeed(v) * v.Scale * 0.6f) * m;
            Frame(v, m, view, s, p);
            Frame(v, m, view, s, p);
            Assert.True(s.Scrolls, "the list fits");
            HashSet<HundredLine> seen = new HashSet<HundredLine>();
            for (int notch = 0; notch <= s.MaxFirst; notch++)
            {
                s.First = notch;
                Frame(v, m, view, s, p);
                string at = "notch " + notch + " of " + s.MaxFirst;
                foreach (HundredBlockView blk in v.Blocks)
                    for (int c = 0; c < blk.Cols.Count; c++)
                    {
                        List<HundredLine> col = blk.Cols[c];
                        HundredLine group = null;
                        Drawn above = new Drawn();
                        bool any = false;
                        for (int i = 0; i < col.Count; i++)
                        {
                            if (col[i].Kind == HundredLineKind.Group) group = col[i];
                            Drawn d0, g0;
                            if (!p.By.TryGetValue(col[i], out d0)) continue;
                            seen.Add(col[i]);
                            Assert.True(d0.Y >= -0.6f && d0.Y + d0.H <= s.ClipH + 0.6f, at + ": " + col[i].Text + " cut");
                            if (any) Assert.True(d0.Y >= above.Y + above.H - 0.6f, at + ": " + col[i].Text + " over " + above.L.Text);
                            if (!d0.Band && group != null)
                                Assert.True(p.By.TryGetValue(group, out g0) && g0.Y < d0.Y, at + ": " + col[i].Text + " without " + group.Text);
                            // a band at the top has a row of its group under it
                            if (d0.Band && d0.Y < 0.6f && s.Offset > 0f && i + 1 < col.Count)
                            {
                                int e = i + 1;
                                while (e < col.Count && col[e].Kind != HundredLineKind.Group && !p.By.ContainsKey(col[e])) e++;
                                Assert.True(e < col.Count && col[e].Kind != HundredLineKind.Group, at + ": " + col[i].Text + " with no row");
                            }
                            foreach (Drawn t in p.Heads)
                                if (t.X <= d0.X + 0.6f && t.X + t.B.W * m > d0.X + 0.6f)
                                    Assert.True(d0.Y + d0.H <= t.Y + 0.6f || d0.Y >= t.Y + t.H - 7f * m, at + ": " + col[i].Text + " over a block's title");
                            above = d0;
                            any = true;
                        }
                    }
            }
            foreach (HundredBlockView blk in v.Blocks)
                foreach (List<HundredLine> col in blk.Cols)
                    foreach (HundredLine l in col) Assert.True(seen.Contains(l), l.Text + " is never shown");
        }
    }
}
