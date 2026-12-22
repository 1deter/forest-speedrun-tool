using System;

namespace ForestOverlay.Data
{
    /// One row of a dropdown: an option (with an optional grey mark such as
    /// "SUGGESTED") or a group header ("FROM THE BOARD") that cannot be picked.
    public sealed class DropdownItem
    {
        public string Text = "";
        public string Mark = "";
        public bool Header;
        /// A picture drawn in place of the text (the ghost tint list: the game's swatch material, T-0710); null for none.
        public object Art;

        public static DropdownItem Option(string text) { return new DropdownItem { Text = text }; }
        public static DropdownItem Option(string text, string mark) { return new DropdownItem { Text = text, Mark = mark ?? "" }; }
        public static DropdownItem Group(string text) { return new DropdownItem { Text = text, Header = true }; }
    }

    // ------------------------------------------------------------------
    // The pure part of Core/Dropdown (T-0545 slice 2, the mock's boxed
    // dropdowns): how wide the box and the menu are, where the menu opens,
    // which row a click hit. Window units; the widths come in from the
    // caller's measuring (WinPx.CalcSize), so none of this needs Unity.
    // ------------------------------------------------------------------
    public static class DropdownMath
    {
        /// Whether a press closes an open list and is used up doing it (T-1013): anywhere but its
        /// rows, its own row and the controls beside it that take their press with the list open.
        public static bool PressCloses(bool onList, bool onRow, bool beside)
        {
            return !onList && !onRow && !beside;
        }

        /// A press on a control beside the open list (Beside) closes the list but is left to that
        /// control: an open list takes the keys (TakeKeys), so a name field the press opens would
        /// get none of the typing (T-1138, PC check 2026-12-22: RENAME with the list open).
        public static bool PressBesideCloses(bool onList, bool onRow, bool beside)
        {
            return beside && !onList && !onRow;
        }

        public const float RowH = 24f;       // an option row (the box is as high)
        public const float HeaderH = 22f;    // a group header row
        public const float PadX = 12f;       // inside the box and the rows
        public const float Gap = 10f;        // between an option's text and its mark
        public const float CaretW = 24f;     // the caret's room at the box's right

        public static float RowHeight(DropdownItem it) { return it.Header ? HeaderH : RowH; }

        /// An option's width: its text, then its mark (0 = none) after a gap.
        public static float ItemWidth(float textW, float markW)
        {
            return textW + (markW > 0f ? Gap + markW : 0f);
        }

        /// The box: as wide as its longest option (headers are not options),
        /// so it neither pads short values nor jumps when the pick changes.
        public static float BoxWidth(DropdownItem[] items, float[] textW, float[] markW)
        {
            float w = 0f;
            for (int i = 0; i < items.Length; i++)
                if (!items[i].Header) w = Math.Max(w, ItemWidth(textW[i], markW[i]));
            return w + PadX + CaretW;   // the left pad, the text, the caret's room
        }

        /// The menu: at least the box's width, wide enough for every row, headers too.
        public static float MenuWidth(DropdownItem[] items, float[] textW, float[] markW, float boxW)
        {
            float w = boxW;
            for (int i = 0; i < items.Length; i++)
                w = Math.Max(w, ItemWidth(textW[i], items[i].Header ? 0f : markW[i]) + PadX * 2f);
            return w;
        }

        public static float MenuHeight(DropdownItem[] items)
        {
            float h = 0f;
            for (int i = 0; i < items.Length; i++) h += RowHeight(items[i]);
            return h + 2f;   // the border
        }

        /// The menu's top: under the box, or over it when it does not fit
        /// below and does fit above; else as low as the view allows.
        public static float MenuTop(float boxTop, float boxH, float menuH, float viewTop, float viewBottom)
        {
            float below = boxTop + boxH - 1f;
            if (below + menuH <= viewBottom) return below;
            float above = boxTop - menuH + 1f;
            if (above >= viewTop) return above;
            return Math.Max(viewTop, viewBottom - menuH);
        }

        /// The option row under (x, y), -1 when the point is outside the
        /// menu or on a group header.
        public static int HitRow(DropdownItem[] items, float menuLeft, float menuTop, float menuW, float x, float y)
        {
            float top = menuTop + 1f;
            if (x < menuLeft || x >= menuLeft + menuW || y < top) return -1;
            for (int i = 0; i < items.Length; i++)
            {
                float h = RowHeight(items[i]);
                if (y < top + h) return items[i].Header ? -1 : i;
                top += h;
            }
            return -1;
        }

        /// The top of row `index` inside the menu (from the menu's own top).
        public static float RowTop(DropdownItem[] items, int index)
        {
            float top = 1f;
            for (int i = 0; i < index && i < items.Length; i++) top += RowHeight(items[i]);
            return top;
        }

        // --- the open list drawn OVER its box (T-0622, the okayed mock) ---------
        // One panel: the pick on top where the box was, the other choices under
        // it, the pick not repeated; a group heading with nothing left under it goes.

        /// How far an open list's text moves in so the lit band can hang `hang` left of it: a row at the page's
        /// edge (x under `hang`) has no room, so the band starts at the edge and the text sits `hang` in (T-1013).
        public static float TextShift(float rowX, float hang) { return Math.Max(0f, hang - rowX); }

        public const float BoxH = 32f;       // the box in the fullscreen menu

        /// The panel's top when it must stay inside the view: where it would start, moved up by
        /// what runs past the bottom (never above the view's top).
        public static float FitTop(float top, float h, float viewTop, float viewBottom)
        {
            float t = Math.Min(top, viewBottom - h - 4f);
            return Math.Max(t, viewTop + 4f);
        }

        /// The top of an in-place list that lies over the rows below its row (the game's option
        /// rows, T-0780; I-0207): under the row when it fits above viewBottom, else over the row
        /// (it opens upward) when that fits below viewTop, else as FitTop keeps it inside the view.
        public static float CoverTop(float rowTop, float rowH, float listH, float viewTop, float viewBottom)
        {
            return CoverTop(CoverSide(rowTop, rowH, listH, viewTop, viewBottom), rowTop, rowH, listH, viewTop, viewBottom);
        }

        /// Where an in-place list opens: under its row, over it (upward), or kept inside the view.
        public const int CoverBelow = 0, CoverAbove = 1, CoverFit = 2;

        /// The side CoverTop picks for a list `listH` tall. Read once when the list opens and kept
        /// while it is open (checker, T-0780): a list that opened upward and shrinks as letters are
        /// typed stays over its row instead of jumping under it.
        public static int CoverSide(float rowTop, float rowH, float listH, float viewTop, float viewBottom)
        {
            if (rowTop + rowH + listH <= viewBottom) return CoverBelow;
            if (rowTop - listH >= viewTop) return CoverAbove;
            return CoverFit;
        }

        /// The list's top on a kept `side`: under the row, or ending at the row's top; a list grown
        /// past the view on its side (letters taken back) is kept inside it as FitTop does.
        public static float CoverTop(int side, float rowTop, float rowH, float listH, float viewTop, float viewBottom)
        {
            float below = rowTop + rowH;
            if (side == CoverBelow && below + listH <= viewBottom) return below;
            float above = rowTop - listH;
            if (side == CoverAbove && above >= viewTop) return above;
            return FitTop(below, listH, viewTop, viewBottom);
        }

        /// The item indexes the open panel lists under the pick, in order.
        public static int OverRows(DropdownItem[] items, int selected, int[] rows)
        {
            int n = 0;
            for (int i = 0; i < items.Length && n < rows.Length; i++)
            {
                if (i == selected) continue;
                if (items[i].Header)
                {
                    int next = i + 1;
                    if (next == selected) next++;
                    if (next >= items.Length || items[next].Header) continue;
                }
                rows[n++] = i;
            }
            return n;
        }

        /// The panel's height: the pick's row, then the rows from `first` while they fit `maxH`.
        public static float OverHeight(DropdownItem[] items, int[] rows, int n, int first, int shown, float pickH, float rowH, float headerH)
        {
            float h = pickH + 2f;
            for (int k = first; k < first + shown && k < n; k++) h += items[rows[k]].Header ? headerH : rowH;
            return h;
        }

        /// How many rows (from `first`) fit under the pick inside `maxH`.
        public static int OverFit(DropdownItem[] items, int[] rows, int n, int first, float maxH, float pickH, float rowH, float headerH)
        {
            float h = pickH + 2f;
            int shown = 0;
            for (int k = first; k < n; k++)
            {
                float rh = items[rows[k]].Header ? headerH : rowH;
                if (h + rh > maxH && shown > 0) break;
                h += rh;
                shown++;
            }
            return shown;
        }

        /// What a click at (x, y) hit in the open panel: an item index (the
        /// option), -2 the pick's row (closes it), -1 a heading, a gap or outside.
        public static int HitOver(DropdownItem[] items, int[] rows, int n, int first, int shown, float left, float top, float width,
                                  float pickH, float rowH, float headerH, float x, float y)
        {
            if (x < left || x >= left + width || y < top) return -1;
            float t = top + 1f;
            if (y < t + pickH) return -2;
            t += pickH;
            for (int k = first; k < first + shown && k < n; k++)
            {
                float rh = items[rows[k]].Header ? headerH : rowH;
                if (y < t + rh) return items[rows[k]].Header ? -1 : rows[k];
                t += rh;
            }
            return -1;
        }

        /// The first option whose text is `text` (case-insensitive), -1 if none.
        public static int IndexOf(DropdownItem[] items, string text)
        {
            for (int i = 0; i < items.Length; i++)
                if (!items[i].Header && string.Equals(items[i].Text, text, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }
    }
}
