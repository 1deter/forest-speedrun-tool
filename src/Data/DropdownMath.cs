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

        /// The first option whose text is `text` (case-insensitive), -1 if none.
        public static int IndexOf(DropdownItem[] items, string text)
        {
            for (int i = 0; i < items.Length; i++)
                if (!items[i].Header && string.Equals(items[i].Text, text, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }
    }
}
