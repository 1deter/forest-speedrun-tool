using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The in-world modes' key row (T-0783; mock docs/mocks/T-0712-modes.html
    // .kl, author 2026-12-16: "key row items evenly spaced, no group gaps"):
    // one row at the bottom left, each item a cap, its word and an optional
    // grey detail ("GRID 1 M"), the items the same gap apart. A row wider
    // than the screen squeezes its gaps, then shrinks - the row alone, the
    // rest of the mode keeps its size (author, 2026-12-23, T-0923) - down to
    // the smallest text that reads; when that is still too wide it wraps at its
    // full size, so nothing runs off the right edge. Sizes at the 1080 p reference, times
    // the screen's scale. Pure, tested; Core/KeyRow draws it.
    // ------------------------------------------------------------------
    public static class KeyRowLayout
    {
        /// The mock's sizes at 1080 p: the row's left edge, the gap between
        /// items, between a cap and its word, the row's height, the gap
        /// between wrapped rows, the bottom edge's distance.
        public const float Left = 40f, ItemGap = 24f, InnerGap = 10f, RowH = 26f, RowGap = 8f, Bottom = 28f;

        /// The least the gap between items squeezes to before the row wraps (T-0902): the zone
        /// editor's row is 1880 px at 1080 p, wider than the mock's own margins.
        public const float MinItemGap = 12f;

        /// The screen's scale from the 1080 p reference.
        public static float Scale(float screenH) { return Math.Max(0.5f, screenH / 1080f); }

        /// The words' size at 1080 p, and the caps' (the mock's).
        public const int WordPx = 15, CapPx = 14;

        /// A text's size in whole pixels at a scale, never under `min`.
        public static int TextPx(int px, float s, int min) { return Math.Max(min, (int)Math.Round(px * s)); }

        /// Whether the shown items fit on one row with their gaps squeezed.
        public static bool OneRow(float[] widths, bool[] shown, int count, float room, float s)
        {
            float sum = 0f;
            int n = 0;
            for (int i = 0; i < count; i++)
                if (shown == null || shown[i]) { sum += widths[i]; n++; }
            return n <= 1 || sum + (n - 1) * MinItemGap * s <= room + 0.01f;
        }

        /// The row's next smaller scale: its words one whole pixel smaller. The same scale back when
        /// the text is at `min` already: it can shrink no further.
        public static float Smaller(float s, int min)
        {
            int px = TextPx(WordPx, s, min) - 1;
            return px < min ? s : Math.Min(s, px / (float)WordPx);
        }

        /// One item's width: the cap, the word, the detail (0 when none), the inner gaps between.
        public static float ItemWidth(float cap, float word, float detail, float s)
        {
            float w = cap;
            if (word > 0f) w += InnerGap * s + word;
            if (detail > 0f) w += InnerGap * s + detail;
            return w;
        }

        /// Lays the shown items out from `left` to `right` (pixels): `x[i]` the
        /// item's left, `row[i]` its row (0 the first, drawn on top). Returns the
        /// rows used (0 when nothing shows). Hidden items get row -1.
        public static int Place(float[] widths, bool[] shown, int count, float left, float right, float s, float[] x, int[] row)
        {
            float gap = ItemGap * s;
            // One row when the items fit with the gap squeezed (T-0902); wider than that, wrap.
            float sum = 0f;
            int shownCount = 0;
            for (int i = 0; i < count; i++)
                if (shown == null || shown[i]) { sum += widths[i]; shownCount++; }
            if (shownCount > 1 && sum + (shownCount - 1) * gap > right - left)
            {
                float squeezed = (right - left - sum) / (shownCount - 1);
                if (squeezed >= MinItemGap * s - 0.01f) gap = squeezed;
            }
            float at = left;
            int r = 0;
            bool any = false, rowHas = false;
            for (int i = 0; i < count; i++)
            {
                if (shown != null && !shown[i]) { row[i] = -1; x[i] = 0f; continue; }
                float w = widths[i];
                if (rowHas && at + w > right + 0.01f) { r++; at = left; rowHas = false; }
                x[i] = at;
                row[i] = r;
                at += w + gap;
                rowHas = true;
                any = true;
            }
            return any ? r + 1 : 0;
        }

        /// The top of row `r` of `rows`, the last row's bottom `bottom` px above the screen's bottom edge.
        public static float RowTop(int r, int rows, float screenH, float bottom, float s)
        {
            float rowH = RowH * s, gap = RowGap * s;
            float lastTop = screenH - bottom - rowH;
            return lastTop - (rows - 1 - r) * (rowH + gap);
        }

        /// The height of `rows` rows.
        public static float Height(int rows, float s)
        {
            return rows <= 0 ? 0f : rows * RowH * s + (rows - 1) * RowGap * s;
        }
    }
}
