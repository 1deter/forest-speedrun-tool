using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The 100% tab fitted to its width (T-0752, run 41 F2 / F3 / held panel).
    // Pure: a meter measures text, everything here is in "mock pixels" (the
    // 1920x1080 stage of docs/mocks/T-0712-lists.html: 13 px items, 12 px
    // group bands, 13 px bold block heads); the module scales them to the
    // screen and the window and measures with the real font.
    //
    //   plan  = ALL decides: the text size (13, then 12, 11 while the blocks
    //           do not fit the width), the columns each block takes at that
    //           size's row height, each block's slot (x, width) and the seats
    //           per row. MISSING and the held panel reuse the plan, so a
    //           block keeps its place;
    //   fit   = a view built with a plan: each block's content fills its slot
    //           (one wider column when MISSING needs fewer), names that do not
    //           fit are cut at a character with an ellipsis, never mid-glyph.
    // ------------------------------------------------------------------
    public enum HundredFont { Item, Group, Block, Seat }

    public interface IHundredMeter
    {
        /// The width in mock pixels of `text` at this font and size.
        float Width(string text, HundredFont font, int sizePx);
    }

    public sealed class HundredPlan
    {
        public int Size = HundredLayout.SizeMax;
        public int Cap;
        /// Per block (its index in the list): slot x / width on the full
        /// body (X, W), as narrow as the content needs (NatX, NatW), the
        /// columns ALL gives it and the seats per row.
        public float[] X, W, NatX, NatW;
        public int[] Span, Spr;
        /// The body width planned for, the width the natural slots take, and
        /// whether they fit it (false: the names are cut to fit).
        public float Width, NatTotal, NatExtent;
        public bool Fits;

        /// Whether this plan was made for `blocks` blocks: a plan made while the list was read in
        /// part has fewer slots, and Fit on more blocks ran off its arrays (T-0909).
        public bool Covers(int blocks)
        {
            return X != null && W != null && NatX != null && NatW != null && Span != null && Spr != null
                && X.Length == blocks && W.Length == blocks && NatX.Length == blocks && NatW.Length == blocks
                && Span.Length == blocks && Spr.Length == blocks;
        }
    }

    public static partial class HundredLayout
    {
        public const int SizeMax = 13, SizeMin = 11;
        public const float BlockGap = 30f, ColGap = 20f, RowPx = 2.1f, LinePad = 5f, CountGap = 8f, MinSub = 40f;
        public const string Ellipsis = "…";

        // The tab's own pitch (T-0892; mock T-0712-lists, the #body rules, measured with the mock's fonts at
        // 1920 x 1080): an item row 19 px (the held panel keeps its 21: RowPx), a group's band 22 px with 2 under
        // it and 7 after the group, a block's head 28 px (the title line 22 incl. its rule, 6 under). The lines'
        // Cost units stay the layout's; the tab draws a unit TabRowPx high (an item is exactly 19 px, a group's
        // 16 units 30.4 px = its 24 px head and the 7 px gap, drawn above its band), and its head 28 px.
        public const float TabRowPx = 1.9f, TabHeadPx = 28f, TabBandPx = 22f, TabItemPx = 19f, TabGroupHeadPx = 24f;
        /// A group's gap above its band in the tab: the line's cost less its head (6.4 px, the mock's 7).
        public const float TabGroupLead = GroupCost * TabRowPx - TabGroupHeadPx;
        /// What the block head's cost units over-count against the 28 px drawn.
        public const float TabHeadSave = BlockHeadCost * TabRowPx - TabHeadPx;

        /// The height MakePlan takes for the tab's room `hMock` (mock px): the plan counts RowPx units, the tab
        /// draws TabRowPx ones under a shorter head, so the cap is what the room holds at the tab's pitch.
        public static float TabRoom(float hMock)
        {
            return (hMock + TabHeadSave) / TabRowPx * RowPx;
        }

        /// Between a stacked block and the one above it, mock px from the last row's bottom: the 7 px a group
        /// leaves after it plus the 18 px block gap (mock T-0712-lists, T-0910).
        public const float TabStackGap = 25f;

        /// Block `index`'s top in the tab, mock px below the body's top: under the block before it
        /// (TabStackGap) when it is stacked, else 0.
        public static float TabBlockTop(HundredView v, int index)
        {
            HundredBlockView blk = v.Blocks[index];
            if (!blk.StackBelow || index == 0) return 0f;
            return TabBlockTop(v, index - 1) + TabBlockHeight(v.Blocks[index - 1]) + TabStackGap;
        }

        /// A block's height in the tab, mock px: the head and its tallest column, as drawn - a column that
        /// starts on a group's band has no gap above it (DrawBlocks), so its first line's 6.4 px is not counted.
        public static float TabBlockHeight(HundredBlockView blk)
        {
            float tall = 0f;
            for (int c = 0; c < blk.Cols.Count; c++)
            {
                List<HundredLine> lines = blk.Cols[c];
                int cost = 0;
                for (int i = 0; i < lines.Count; i++) cost += lines[i].Cost;
                float h = cost * TabRowPx;
                if (lines.Count > 0 && lines[0].Kind == HundredLineKind.Group) h -= TabGroupLead;
                if (h > tall) tall = h;
            }
            return TabHeadPx + tall;
        }

        /// What the tab needs below the body's top, mock px at scale 1 (the view's Scale and m go over it).
        public static float TabNeed(HundredView v)
        {
            float need = 0f;
            for (int b = 0; b < v.Blocks.Count; b++)
                need = Math.Max(need, TabBlockTop(v, b) + TabBlockHeight(v.Blocks[b]));
            return need;
        }

        /// The font's size in mock pixels at an item text size.
        public static int FontPx(HundredFont font, int size)
        {
            return font == HundredFont.Group ? size - 1 : size;
        }

        // ---- the plan --------------------------------------------------

        /// Sizes 13, 12, 11: the first whose blocks fit `width` as they are;
        /// the floor's otherwise. `heightPx`: the room under the heading row.
        public static HundredPlan MakePlan(IList<HundredBlock> blocks, float width, float heightPx, IHundredMeter m)
        {
            HundredPlan plan = null;
            for (int size = SizeMax; size >= SizeMin; size--)
            {
                plan = PlanAt(blocks, size, width, heightPx, m);
                if (plan.Fits) break;
            }
            return plan;
        }

        private static HundredPlan PlanAt(IList<HundredBlock> blocks, int size, float width, float heightPx, IHundredMeter m)
        {
            int n = blocks.Count;
            float sc = size / (float)SizeMax;
            int cap = (int)(heightPx / (RowPx * sc));
            if (cap < ItemCost * 3) cap = ItemCost * 3;
            int[] spr = new int[n];
            for (int i = 0; i < n; i++) spr[i] = SeatsPerRow;
            HundredPlan plan = null;
            // The seats per row follow the width, which follows the columns,
            // which follow the seat rows: a few rounds settle it.
            for (int round = 0; round < 4; round++)
            {
                plan = Lay(blocks, size, cap, spr, width, m);
                bool same = true;
                for (int i = 0; i < n; i++)
                {
                    int next = SeatsFor(blocks[i], plan, i, size, m);
                    if (next != spr[i]) same = false;
                    spr[i] = next;
                }
                if (same) break;
            }
            return plan;
        }

        private static int SeatsFor(HundredBlock block, HundredPlan plan, int index, int size, IHundredMeter m)
        {
            if (plan.W[index] <= 0f || !HasSeats(block)) return plan.Spr[index];
            int cols = plan.Span[index] < 1 ? 1 : plan.Span[index];
            float sub = (plan.W[index] - (cols - 1) * ColGap) / cols;
            float gap;
            return SeatGeometry(sub, WidestSeat(block, size, m), out gap);
        }

        private static bool HasSeats(HundredBlock b)
        {
            for (int g = 0; g < b.Groups.Count; g++) if (b.Groups[g].Seats && b.Groups[g].Items.Count > 0) return true;
            return false;
        }

        private static float WidestSeat(HundredBlock b, int size, IHundredMeter m)
        {
            float w = 0f;
            for (int g = 0; g < b.Groups.Count; g++)
            {
                if (!b.Groups[g].Seats) continue;
                for (int i = 0; i < b.Groups[g].Items.Count; i++)
                    w = Math.Max(w, m.Width(b.Groups[g].Items[i].Name.ToUpperInvariant(), HundredFont.Seat, FontPx(HundredFont.Seat, size)));
            }
            return w;
        }

        /// How many seats a row of this width holds (1 to 6): the widest
        /// label and a gap of 6, or 3 when that lets one more in.
        public static int SeatGeometry(float subW, float widest, out float gap)
        {
            float room = subW - 7f;
            int six = (int)Math.Floor((room + 6f) / (widest + 6f));
            int three = (int)Math.Floor((room + 3f) / (widest + 3f));
            gap = 6f;
            int n = six;
            if (three > six) { n = three; gap = 3f; }
            if (n > SeatsPerRow) n = SeatsPerRow;
            if (n < 1) n = 1;
            return n;
        }

        private static HundredPlan Lay(IList<HundredBlock> blocks, int size, int cap, int[] spr, float width, IHundredMeter m)
        {
            int n = blocks.Count;
            HundredView all = Build(blocks, HundredMode.All, cap, spr);
            HundredPlan plan = new HundredPlan
            {
                Size = size, Cap = cap, Width = width, Spr = (int[])spr.Clone(),
                X = new float[n], W = new float[n], NatX = new float[n], NatW = new float[n], Span = new int[n],
            };

            // One slot per column start: a stacked block shares its slot.
            int cols = all.Columns < 1 ? 1 : all.Columns;
            int[] span = new int[cols];
            float[] need = new float[cols];
            for (int b = 0; b < all.Blocks.Count; b++)
            {
                HundredBlockView v = all.Blocks[b];
                span[v.Col] = v.Span;
                plan.Span[v.Index] = v.Span;
                need[v.Col] = Math.Max(need[v.Col], NeedOf(v, blocks[v.Index], size, m));
            }

            int slots = 0, spans = 0;
            for (int c = 0; c < cols; c++) if (span[c] > 0) { slots++; spans += span[c]; }
            float gaps = BlockGap * (slots > 1 ? slots - 1 : 0);
            float natural = gaps;
            for (int c = 0; c < cols; c++) if (span[c] > 0) natural += span[c] * need[c] + (span[c] - 1) * ColGap;
            plan.NatTotal = natural;
            plan.Fits = natural <= width + 0.5f;

            float[] sub = new float[cols];   // each slot's column width, the full-body layout
            float[] subNat = new float[cols];
            for (int c = 0; c < cols; c++) subNat[c] = need[c];
            if (plan.Fits)
            {
                float extra = (width - natural) / (spans < 1 ? 1 : spans);
                for (int c = 0; c < cols; c++) sub[c] = need[c] + extra;
            }
            else
            {
                // Water-filling: the narrow blocks keep what they need, the
                // wide ones share what is left (each column of them alike).
                float avail = width - gaps;
                for (int c = 0; c < cols; c++) if (span[c] > 0) avail -= (span[c] - 1) * ColGap;
                bool[] fixedC = new bool[cols];
                int spanRem = spans;
                bool changed = true;
                while (changed && spanRem > 0)
                {
                    changed = false;
                    float level = avail / spanRem;
                    for (int c = 0; c < cols; c++)
                    {
                        if (span[c] == 0 || fixedC[c] || need[c] > level) continue;
                        fixedC[c] = true; avail -= span[c] * need[c]; spanRem -= span[c]; changed = true;
                    }
                }
                float rest = spanRem > 0 ? Math.Max(MinSub, avail / spanRem) : 0f;
                for (int c = 0; c < cols; c++) sub[c] = fixedC[c] ? need[c] : rest;
                for (int c = 0; c < cols; c++) subNat[c] = sub[c];
            }

            float x = 0f, nx = 0f;
            float[] slotX = new float[cols], slotW = new float[cols], slotNatX = new float[cols], slotNatW = new float[cols];
            for (int c = 0; c < cols; c++)
            {
                if (span[c] == 0) continue;
                slotX[c] = x; slotW[c] = span[c] * sub[c] + (span[c] - 1) * ColGap;
                slotNatX[c] = nx; slotNatW[c] = span[c] * subNat[c] + (span[c] - 1) * ColGap;
                x += slotW[c] + BlockGap; nx += slotNatW[c] + BlockGap;
            }
            plan.NatExtent = slots > 0 ? nx - BlockGap : 0f;
            for (int b = 0; b < all.Blocks.Count; b++)
            {
                HundredBlockView v = all.Blocks[b];
                plan.X[v.Index] = slotX[v.Col]; plan.W[v.Index] = slotW[v.Col];
                plan.NatX[v.Index] = slotNatX[v.Col]; plan.NatW[v.Index] = slotNatW[v.Col];
            }
            return plan;
        }

        /// What one column of the block needs on ALL to show every line whole.
        private static float NeedOf(HundredBlockView v, HundredBlock block, int size, IHundredMeter m)
        {
            int gp = FontPx(HundredFont.Group, size), ip = FontPx(HundredFont.Item, size);
            float need = 0f;
            for (int c = 0; c < v.Cols.Count; c++)
            {
                List<HundredLine> lines = v.Cols[c];
                for (int i = 0; i < lines.Count; i++)
                {
                    HundredLine l = lines[i];
                    float w;
                    switch (l.Kind)
                    {
                        case HundredLineKind.Group:
                            w = 2f * LinePad + m.Width(l.Text, HundredFont.Group, gp) + CountGap + m.Width(l.Count, HundredFont.Group, gp);
                            break;
                        case HundredLineKind.Seats:
                            {
                            // The widest real seat label ("22A", not "0A": checker, run 41 fix).
                            float sw = 0f;
                            for (int s = 0; s < l.SeatCount; s++) sw = Math.Max(sw, m.Width(l.Seats[s], HundredFont.Seat, FontPx(HundredFont.Seat, size)));
                            w = 7f + SeatsPerRow * sw + 5f * 6f;
                            }
                            break;
                        default:
                            w = 2f * LinePad + m.Width(l.Text, HundredFont.Item, ip);
                            if (l.Count != null) w += CountGap + m.Width(l.Count, HundredFont.Group, gp);
                            break;
                    }
                    if (w > need) need = w;
                }
            }
            // The heading spans the block's columns.
            float head = m.Width(block.Name, HundredFont.Block, FontPx(HundredFont.Block, size)) + 14f
                         + m.Width(v.Count, HundredFont.Block, FontPx(HundredFont.Block, size));
            float perCol = (head - (v.Span - 1) * ColGap) / v.Span;
            return Math.Max(need, perCol);
        }

        // ---- the view ---------------------------------------------------

        /// The blocks as `mode` shows them, laid out by `plan`. `natural`:
        /// the slots as narrow as the content needs (the held panel), else
        /// the full body width (the tab).
        public static HundredView Fit(IList<HundredBlock> blocks, HundredMode mode, HundredPlan plan, IHundredMeter m, bool natural)
        {
            HundredView view = Build(blocks, mode, plan.Cap, plan.Spr);
            view.Size = plan.Size;
            view.Scale = plan.Size / (float)SizeMax;
            int ip = FontPx(HundredFont.Item, plan.Size), gp = FontPx(HundredFont.Group, plan.Size);
            int bp = FontPx(HundredFont.Block, plan.Size), sp = FontPx(HundredFont.Seat, plan.Size);
            float right = 0f;
            for (int b = 0; b < view.Blocks.Count; b++)
            {
                HundredBlockView v = view.Blocks[b];
                v.X = natural ? plan.NatX[v.Index] : plan.X[v.Index];
                v.W = natural ? plan.NatW[v.Index] : plan.W[v.Index];
                right = Math.Max(right, v.X + v.W);
                int cols = v.Cols.Count < 1 ? 1 : v.Cols.Count;
                v.SubW = (v.W - (cols - 1) * ColGap) / cols;
                v.Title = Cut(v.Name, v.W - m.Width(v.Count, HundredFont.Block, bp) - 14f, HundredFont.Block, bp, m);

                float widest = HasSeats(blocks[v.Index]) ? WidestSeat(blocks[v.Index], plan.Size, m) : 0f;
                float gap = 6f;
                if (widest > 0f) SeatGeometry(v.SubW, widest, out gap);
                int perRow = plan.Spr[v.Index] < 1 ? SeatsPerRow : plan.Spr[v.Index];
                v.SeatStride = (v.SubW - 7f + gap) / perRow;

                for (int c = 0; c < v.Cols.Count; c++)
                {
                    List<HundredLine> lines = v.Cols[c];
                    for (int i = 0; i < lines.Count; i++)
                    {
                        HundredLine l = lines[i];
                        l.Full = l.Text;
                        switch (l.Kind)
                        {
                            case HundredLineKind.Group:
                                l.Text = Cut(l.Text, v.SubW - 2f * LinePad - CountGap - m.Width(l.Count, HundredFont.Group, gp), HundredFont.Group, gp, m);
                                break;
                            case HundredLineKind.Seats:
                                for (int s = 0; s < l.SeatCount; s++)
                                    l.Seats[s] = Cut(l.Seats[s], v.SeatStride - gap, HundredFont.Seat, sp, m);
                                break;
                            default:
                                float room = v.SubW - 2f * LinePad;
                                if (l.Count != null) room -= CountGap + m.Width(l.Count, HundredFont.Group, gp);
                                l.Text = Cut(l.Text, room, HundredFont.Item, ip, m);
                                break;
                        }
                    }
                }
            }
            view.Width = natural ? right : plan.Width;
            return view;
        }

        /// `text`, or its longest start that fits `maxW` with an ellipsis
        /// after it: cut between characters, never through one.
        public static string Cut(string text, float maxW, HundredFont font, int px, IHundredMeter m)
        {
            if (string.IsNullOrEmpty(text) || m.Width(text, font, px) <= maxW) return text;
            for (int n = text.Length - 1; n >= 1; n--)
            {
                if (char.IsHighSurrogate(text[n - 1])) continue;
                string t = text.Substring(0, n).TrimEnd() + Ellipsis;
                if (m.Width(t, font, px) <= maxW) return t;
            }
            return Ellipsis;
        }
    }
}
