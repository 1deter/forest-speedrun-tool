using System.Collections.Generic;

namespace ForestOverlay.Data
{
    /// What draws the 100% tab's lines (the module; a test).
    public interface IHundredRows
    {
        void Head(HundredBlockView blk, float x, float y, float w, float u);
        /// `lead`: the ground above a group's band inside its line; 0 for a band stuck at the top.
        void Line(HundredLine l, HundredBlockView blk, float x, float y, float w, float m, float u, float lead);
        /// A stuck band's ground, down to the next row.
        void Ground(float x, float y, float w, float h);
    }

    /// Which lines of the 100% tab stand where, whole or scrolled (T-0775, T-2852): apart from the drawing,
    /// so that a test can walk a long list notch by notch. No allocation.
    public static class HundredRows
    {
        /// Every line, `oy` the content's top (0 or minus the scroll's offset). `scroll` null: the list has the
        /// room; else its rows are recorded (between BeginRecord and Commit) and only whole, uncovered ones drawn.
        public static void Lines(HundredView v, float ox, float oy, float m, BlockScroll scroll, IHundredRows to)
        {
            float u = m * v.Scale, py = HundredLayout.TabRowPx * u;   // the tab's pitch: an item row 19 mock px (T-0892)
            for (int b = 0; b < v.Blocks.Count; b++)
            {
                HundredBlockView blk = v.Blocks[b];
                float bx = ox + blk.X * m, bw = blk.W * m, by = oy + HundredLayout.TabBlockTop(v, b) * u;
                float headH = HundredLayout.TabHeadPx * u;
                if (scroll != null) scroll.Row(by - oy);
                if (scroll == null || scroll.Shows(by, headH)) to.Head(blk, bx, by, bw, u);
                float top = by + headH, subW = blk.SubW * m;
                for (int c = 0; c < blk.Cols.Count; c++)
                {
                    float cx = bx + c * (subW + HundredLayout.ColGap * m), ly = top;
                    List<HundredLine> lines = blk.Cols[c];
                    // a column that starts on a group's band has no gap above it (the mock's first group)
                    if (lines.Count > 0 && lines[0].Kind == HundredLineKind.Group) ly -= HundredLayout.TabGroupLead * u;
                    float shift = 0f;   // a column lifted for its group's last row (a stacked block at the same x is not)
                    if (scroll != null)
                    {
                        int s = scroll.Stuck(cx);
                        if (s >= 0 && IsOf(scroll.BandTag(s), b, c)) shift = scroll.Shift(cx);
                    }
                    int band = -1;
                    float last = 0f;
                    for (int i = 0; i < lines.Count; i++)
                    {
                        float lh = lines[i].Cost * py, lead = lines[i].Kind == HundredLineKind.Group ? HundredLayout.TabGroupLead * u : 0f;
                        if (scroll != null)
                        {
                            if (lines[i].Kind == HundredLineKind.Group)
                            {
                                if (band >= 0) scroll.EndBand(band, ly - oy, last);
                                // the band's own top, under its gap: the place it sticks at is where it is drawn (no jump, T-0910)
                                band = scroll.Band(cx, subW, ly + lead - oy, lh - lead, (b << 20) | (c << 12) | (i & 0xfff));
                            }
                            else scroll.Row(ly - oy);
                        }
                        if (scroll == null || (scroll.Shows(ly + shift, lh, lead) && !scroll.Covered(cx, ly + shift, lh)))
                            to.Line(lines[i], blk, cx, ly + shift, subW, m, u, lead);
                        ly += lh;
                        last = lh - lead;
                    }
                    if (band >= 0) scroll.EndBand(band, ly - oy, last);
                }
            }
        }

        /// The group bands stuck at the top of their columns, over the lines.
        public static void Stuck(HundredView v, float m, BlockScroll scroll, IHundredRows to)
        {
            float u = m * v.Scale;
            for (int b = 0; b < v.Blocks.Count; b++)
            {
                HundredBlockView blk = v.Blocks[b];
                float bx = blk.X * m, subW = blk.SubW * m;
                for (int c = 0; c < blk.Cols.Count; c++)
                {
                    float cx = bx + c * (subW + HundredLayout.ColGap * m);
                    int s = scroll.Stuck(cx);
                    if (s < 0) continue;
                    int tag = scroll.BandTag(s), i = tag & 0xfff;
                    if (!IsOf(tag, b, c) || i >= blk.Cols[c].Count) continue;
                    float y = scroll.StuckY(s);
                    to.Ground(cx, y, subW, scroll.Cover(s));   // the band and the ground down to the next row (T-0887)
                    to.Line(blk.Cols[c][i], blk, cx, y, subW, m, u, 0f);
                }
            }
        }

        private static bool IsOf(int tag, int block, int col)
        {
            return (tag >> 20) == block && ((tag >> 12) & 0xff) == col;
        }
    }
}
