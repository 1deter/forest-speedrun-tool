using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The 100% tab's layout (T-0752; docs/mocks/T-0712-lists.html, rev 10).
    // Pure: the module feeds it what it read and draws what it returns.
    //
    //   block   = one column of the tab (UNIQUES, STORY ITEMS, ...), with a
    //             count; a block too tall for the screen takes two or more
    //             columns, filled one after the other;
    //   group   = a band with its name and count inside a block;
    //   item    = a row, found (solid) or missing (grey); the passengers are
    //             a group of seats, six to a row.
    //
    // ALL shows everything with "n / t"; MISSING only what is left, groups
    // and blocks show the number left, complete ones vanish - but a block
    // keeps the column it has on ALL, so it stays where the runner looks.
    // A StackBelow block (the To Do List) goes under the block before it
    // in the same column(s).
    //
    // Heights are in tenths of an item row (Cost); `cap` is how many fit
    // under a block's heading. The text is built here once per refresh;
    // the tab only draws it.
    // ------------------------------------------------------------------
    public sealed class HundredItem
    {
        public string Name;
        public bool Found;
        /// Shown at the right ("1 / 2" for a thing held twice), else null.
        public string Count;
    }

    public sealed class HundredGroup
    {
        public string Name = "";
        public bool Seats;
        public readonly List<HundredItem> Items = new List<HundredItem>();
    }

    public sealed class HundredBlock
    {
        public string Name = "";
        public bool StackBelow;
        public readonly List<HundredGroup> Groups = new List<HundredGroup>();

        public HundredGroup Group(string name)
        {
            for (int i = 0; i < Groups.Count; i++)
                if (string.Equals(Groups[i].Name, name, StringComparison.Ordinal)) return Groups[i];
            HundredGroup g = new HundredGroup { Name = name };
            Groups.Add(g);
            return g;
        }
    }

    public enum HundredLineKind { Group, Item, Seats }

    public sealed class HundredLine
    {
        public HundredLineKind Kind;
        public string Text = "";
        /// A group's "3 / 10" or "7" (MISSING), an item's "1 / 2".
        public string Count;
        public bool Found;
        /// A group with nothing left (its count draws green).
        public bool Complete;
        public int Cost;
        /// Peek: a group nothing is found in yet, one line (Count = its items).
        public bool Shut;
        /// A seat row: up to SeatsPerRow names and whether each is found.
        public string[] Seats;
        public bool[] SeatFound;
        public int SeatCount;
        /// The text before it was cut to fit (Fit), else the same as Text.
        public string Full;
    }

    public sealed class HundredBlockView
    {
        public string Name = "";
        public string Count = "";
        public bool Complete;
        public int Col;
        public int Span = 1;
        public bool StackBelow;
        /// The lines of each of its columns (Span of them).
        public readonly List<List<HundredLine>> Cols = new List<List<HundredLine>>();
        /// The tallest column's lines, in Cost tenths.
        public int Cost;
        /// Where it starts (tenths below the top): under the block before it, or 0.
        public int Top;
        /// Index in the list given to Build (a plan's slots are by it).
        public int Index;
        /// Fit: where the block's slot starts and how wide it is, in mock
        /// pixels (1920x1080); SubW is each column's width; SeatStride the
        /// distance between two seats in a seat row.
        public float X, W, SubW, SeatStride;
        /// Fit: the heading's name, cut to fit beside its count.
        public string Title = "";
    }

    public sealed class HundredView
    {
        public readonly List<HundredBlockView> Blocks = new List<HundredBlockView>();
        public int Columns;
        public int Found, Total;
        public int Left { get { return Total - Found; } }
        /// Tenths: the tallest column with its heading(s), what the tab needs.
        public int Height;
        /// Fit: the item text size in mock pixels, the factor every height
        /// is drawn at (size / 13) and the width the slots use.
        public int Size = 13;
        public float Scale = 1f;
        public float Width;
    }

    /// What the list shows: everything, what is missing, or the held key's
    /// panel (Peek): MISSING, but a group nothing was found in yet is one line.
    public enum HundredMode { All, Missing, Peek }

    public static partial class HundredLayout
    {
        public const int ItemCost = 10;
        public const int GroupCost = 16;
        public const int BlockHeadCost = 22;
        public const int SeatsPerRow = 6;
        /// The game's Timmy drawings (items 208's pieces): the total shown.
        public const int TimmyDrawingsTotal = 8;

        /// The blocks of the shipped list, in the tab's order. Others come last.
        public static readonly string[] Shipped = { "UNIQUES", "STORY ITEMS", "INVENTORY STORY ITEMS" };

        // ---- from the list ---------------------------------------------

        /// The blocks of a collection list: the shipped ones in order, then
        /// `after` (the nature guide, passengers, to do list: any may be null
        /// or empty), then a runner's own blocks from other files.
        public static List<HundredBlock> Assemble(IList<CollectionEntry> entries, int[] drawingIds,
                                                  IList<HundredBlock> after)
        {
            List<HundredBlock> fromList = new List<HundredBlock>();
            for (int i = 0; entries != null && i < entries.Count; i++)
            {
                CollectionEntry e = entries[i];
                HundredBlock b = Find(fromList, e.Block);
                if (b == null) { b = new HundredBlock { Name = e.Block }; fromList.Add(b); }
                HundredGroup g = b.Group(e.Category);
                if (string.Equals(e.Category, "Timmy drawings", StringComparison.OrdinalIgnoreCase))
                {
                    // The game keeps the drawings as pieces inside one item.
                    if (g.Items.Count == 0) FillDrawings(g, drawingIds);
                    continue;
                }
                HundredItem it = new HundredItem { Name = e.Name, Found = e.Seen };
                if (e.Required > 1) it.Count = Math.Min(e.Held, e.Required) + " / " + e.Required;
                g.Items.Add(it);
            }

            List<HundredBlock> result = new List<HundredBlock>();
            for (int i = 0; i < Shipped.Length; i++)
            {
                HundredBlock b = Find(fromList, Shipped[i]);
                if (b != null) { result.Add(b); fromList.Remove(b); }
            }
            for (int i = 0; after != null && i < after.Count; i++)
                if (after[i] != null && HasItems(after[i])) result.Add(after[i]);
            result.AddRange(fromList);
            return result;
        }

        /// One row per drawing, TimmyDrawingsTotal in all: with BookWords.DrawingsNamed the eight names
        /// ("3 Cave barricade"), ticked by the found ids (an id outside the eight has no row); else the found
        /// ids as "Drawing N" (to eight) and the rest "Drawing ?", the names not being confirmed yet (T-0910).
        public static void FillDrawings(HundredGroup g, int[] found) { FillDrawings(g, found, BookWords.DrawingsNamed); }

        public static void FillDrawings(HundredGroup g, int[] found, bool named)
        {
            if (named)
            {
                for (int i = 0; i < BookWords.DrawingIds.Length; i++)
                    g.Items.Add(new HundredItem { Name = BookWords.Drawing(BookWords.DrawingIds[i], true), Found = Has(found, BookWords.DrawingIds[i]) });
                return;
            }
            int n = found == null ? 0 : Math.Min(found.Length, TimmyDrawingsTotal);
            for (int i = 0; i < n; i++) g.Items.Add(new HundredItem { Name = BookWords.Drawing(found[i], false), Found = true });
            for (int i = n; i < TimmyDrawingsTotal; i++) g.Items.Add(new HundredItem { Name = "Drawing ?", Found = false });
        }

        private static bool Has(int[] ids, int id) { return ids != null && Array.IndexOf(ids, id) >= 0; }

        private static HundredBlock Find(List<HundredBlock> l, string name)
        {
            for (int i = 0; i < l.Count; i++)
                if (string.Equals(l[i].Name, name, StringComparison.OrdinalIgnoreCase)) return l[i];
            return null;
        }

        private static bool HasItems(HundredBlock b)
        {
            for (int i = 0; i < b.Groups.Count; i++) if (b.Groups[i].Items.Count > 0) return true;
            return false;
        }

        // ---- the layout --------------------------------------------------

        /// `cap`: tenths of a row that fit under a block's heading.
        public static HundredView Build(IList<HundredBlock> blocks, bool missingOnly, int cap)
        {
            return Build(blocks, missingOnly ? HundredMode.Missing : HundredMode.All, cap);
        }

        public static void Tally(HundredBlock block, out int found, out int total)
        {
            found = 0; total = 0;
            for (int g = 0; g < block.Groups.Count; g++)
            {
                int f, t;
                Tally(block.Groups[g], out f, out t);
                found += f; total += t;
            }
        }

        public static void Tally(HundredGroup group, out int found, out int total)
        {
            found = 0; total = group.Items.Count;
            for (int i = 0; i < total; i++) if (group.Items[i].Found) found++;
        }

        /// The held key's panel: only blocks with something left, each in its
        /// ALL / MISSING place (a complete block leaves its slot empty), a
        /// group nothing was found in yet shut to one line (`cap` as for Build).
        public static HundredView BuildPeek(IList<HundredBlock> blocks, int cap)
        {
            return Build(blocks, HundredMode.Peek, cap);
        }

        public static HundredView Build(IList<HundredBlock> blocks, HundredMode mode, int cap)
        {
            return Build(blocks, mode, cap, null);
        }

        /// `spr`: seats per row for each block (null: SeatsPerRow).
        public static HundredView Build(IList<HundredBlock> blocks, HundredMode mode, int cap, int[] spr)
        {
            bool missingOnly = mode != HundredMode.All;
            HundredView view = new HundredView();
            if (cap < ItemCost * 3) cap = ItemCost * 3;
            int col = 0;
            // The block before this one on ALL (shown or not) and, when it is
            // shown now, its view: a stacked block sits under it.
            int lastCol = 0, lastSpan = 1, lastCostAll = 0;
            HundredBlockView prevShown = null;
            for (int b = 0; b < blocks.Count; b++)
            {
                HundredBlock block = blocks[b];
                int found = 0, total = 0;
                for (int g = 0; g < block.Groups.Count; g++)
                    for (int i = 0; i < block.Groups[g].Items.Count; i++)
                    {
                        total++;
                        if (block.Groups[g].Items[i].Found) found++;
                    }
                if (total == 0) continue;
                view.Found += found;
                view.Total += total;

                // The columns it takes follow ALL, so MISSING keeps the place.
                bool stacked = block.StackBelow && b > 0 && lastCostAll > 0;
                int bodyCap = cap - BlockHeadCost;
                if (stacked) bodyCap = Math.Max(ItemCost * 3, cap - lastCostAll - BlockHeadCost);
                List<List<HundredLine>> all = Split(Lines(block, HundredMode.All, SprOf(spr, b)), bodyCap, stacked ? lastSpan : int.MaxValue);
                int span = stacked ? lastSpan : all.Count;
                int myCol = stacked ? lastCol : col;
                int allCost = 0;
                for (int c = 0; c < all.Count; c++) allCost = Math.Max(allCost, Cost(all[c]));
                allCost += BlockHeadCost + (stacked ? lastCostAll : 0);
                if (!stacked) col += span;
                lastCol = myCol; lastSpan = span; lastCostAll = allCost;
                bool under = stacked && prevShown != null;
                HundredBlockView before = prevShown;
                prevShown = null;

                if (missingOnly && found == total) continue;

                HundredBlockView v = new HundredBlockView { Name = block.Name, Title = block.Name, StackBelow = under, Span = span, Col = myCol, Index = b };
                v.Complete = found == total;
                v.Count = missingOnly ? (total - found).ToString() : found + " / " + total;
                v.Cols.AddRange(missingOnly ? Split(Lines(block, mode, SprOf(spr, b)), bodyCap, span) : all);
                int tall = 0;
                for (int c = 0; c < v.Cols.Count; c++) tall = Math.Max(tall, Cost(v.Cols[c]));
                v.Top = under ? before.Cost + 8 : 0;
                v.Cost = v.Top + tall + BlockHeadCost;
                view.Blocks.Add(v);
                prevShown = v;
                view.Height = Math.Max(view.Height, v.Cost);
            }
            // Blocks vanished in MISSING leave their column empty: columns follow ALL.
            view.Columns = col;
            return view;
        }

        /// The block's visible lines: groups, items, seat rows.
        public static List<HundredLine> Lines(HundredBlock block, bool missingOnly)
        {
            return Lines(block, missingOnly ? HundredMode.Missing : HundredMode.All);
        }

        private static int SprOf(int[] spr, int b)
        {
            return spr != null && b < spr.Length && spr[b] > 0 ? Math.Min(spr[b], SeatsPerRow) : SeatsPerRow;
        }

        public static List<HundredLine> Lines(HundredBlock block, HundredMode mode)
        {
            return Lines(block, mode, SeatsPerRow);
        }

        public static List<HundredLine> Lines(HundredBlock block, HundredMode mode, int seatsPerRow)
        {
            bool missingOnly = mode != HundredMode.All;
            List<HundredLine> lines = new List<HundredLine>();
            for (int g = 0; g < block.Groups.Count; g++)
            {
                HundredGroup group = block.Groups[g];
                int found = 0;
                for (int i = 0; i < group.Items.Count; i++) if (group.Items[i].Found) found++;
                int total = group.Items.Count;
                if (total == 0) continue;
                if (missingOnly && found == total) continue;

                // Peek: a named group nothing is found in yet is one line;
                // it opens into its missing items at its first find.
                if (mode == HundredMode.Peek && found == 0 && group.Name.Length > 0)
                {
                    lines.Add(new HundredLine
                    {
                        Kind = HundredLineKind.Group, Text = group.Name.ToUpperInvariant(),
                        Count = total.ToString(), Shut = true, Cost = GroupCost,
                    });
                    continue;
                }

                if (group.Name.Length > 0)
                    lines.Add(new HundredLine
                    {
                        Kind = HundredLineKind.Group,
                        Text = group.Name.ToUpperInvariant(),
                        Count = missingOnly ? (total - found).ToString() : found + " / " + total,
                        Complete = found == total,
                        Cost = GroupCost,
                    });

                if (group.Seats)
                {
                    HundredLine row = null;
                    for (int i = 0; i < group.Items.Count; i++)
                    {
                        HundredItem it = group.Items[i];
                        if (missingOnly && it.Found) continue;
                        if (row == null || row.SeatCount == seatsPerRow)
                        {
                            row = new HundredLine
                            {
                                Kind = HundredLineKind.Seats, Cost = ItemCost,
                                Seats = new string[seatsPerRow], SeatFound = new bool[seatsPerRow],
                            };
                            lines.Add(row);
                        }
                        row.Seats[row.SeatCount] = it.Name.ToUpperInvariant();
                        row.SeatFound[row.SeatCount] = it.Found;
                        row.SeatCount++;
                    }
                    continue;
                }

                for (int i = 0; i < group.Items.Count; i++)
                {
                    HundredItem it = group.Items[i];
                    if (missingOnly && it.Found) continue;
                    lines.Add(new HundredLine
                    {
                        Kind = HundredLineKind.Item, Text = it.Name.ToUpperInvariant(),
                        Count = it.Count, Found = it.Found, Cost = ItemCost,
                    });
                }
            }
            return lines;
        }

        /// Fills columns one after the other; a group heading never ends a
        /// column (it moves down with its first row). A group never goes on
        /// into the next column without its heading (T-0934): one that fits a
        /// column and began lower down moves over whole; one that is taller
        /// than a column, or already starts its column, repeats its heading
        /// (the name alone, no count) at the top of the next. `maxCols` caps
        /// the columns: the last then runs on past `cap`.
        public static List<List<HundredLine>> Split(List<HundredLine> lines, int cap, int maxCols)
        {
            List<List<HundredLine>> cols = new List<List<HundredLine>>();
            List<HundredLine> cur = new List<HundredLine>();
            cols.Add(cur);
            int used = 0;
            HundredLine head = null;   // the group the lines now belong to
            int headAt = -1, headCost = 0;   // its place in `cur` (-1: in an earlier column) and its whole cost
            for (int i = 0; i < lines.Count; i++)
            {
                HundredLine l = lines[i];
                bool next = used > 0 && used + l.Cost > cap;
                if (!next && used > 0 && l.Kind == HundredLineKind.Group && i + 1 < lines.Count
                    && used + l.Cost + lines[i + 1].Cost > cap) next = true;
                if (l.Kind == HundredLineKind.Group)
                {
                    head = l;
                    headAt = -2;   // set below, once it is placed
                    headCost = l.Cost;
                    for (int j = i + 1; j < lines.Count && lines[j].Kind != HundredLineKind.Group; j++) headCost += lines[j].Cost;
                }
                if (next && cols.Count < maxCols)
                {
                    List<HundredLine> carry = null;
                    if (l.Kind != HundredLineKind.Group && head != null)
                    {
                        if (headAt > 0 && headCost <= cap)
                        {
                            carry = cur.GetRange(headAt, cur.Count - headAt);
                            cur.RemoveRange(headAt, cur.Count - headAt);
                        }
                        else
                            carry = new List<HundredLine>
                            {
                                new HundredLine { Kind = HundredLineKind.Group, Text = head.Text, Count = "", Complete = head.Complete, Cost = head.Cost },
                            };
                    }
                    cur = new List<HundredLine>();
                    cols.Add(cur);
                    used = 0;
                    if (carry != null)
                    {
                        for (int c = 0; c < carry.Count; c++) { cur.Add(carry[c]); used += carry[c].Cost; }
                        headAt = carry[0] == head ? 0 : -1;
                    }
                    else headAt = -1;
                }
                if (l.Kind == HundredLineKind.Group) headAt = cur.Count;
                cur.Add(l);
                used += l.Cost;
            }
            return cols;
        }

        public static int Cost(List<HundredLine> lines)
        {
            int n = 0;
            for (int i = 0; i < lines.Count; i++) n += lines[i].Cost;
            return n;
        }
    }
}
