namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // A mode's compact key list (docs/ux.md check 42; T-0582, T-0586):
    // key cap + one or two words per item, left to right, wrapping to a new
    // line when the next item would cross the width. Pure: the caller
    // measures each item's width; Core/KeyList draws.
    // ------------------------------------------------------------------
    public static class KeyListLayout
    {
        /// Places `count` items of `widths` in rows of `maxW`; writes each
        /// item's x and row into `xs` / `rows`. Returns the number of rows
        /// (0 for no items). An item wider than the width gets a row of its own.
        public static int Place(float[] widths, int count, float maxW, float gap, float[] xs, int[] rows)
        {
            if (count <= 0) return 0;
            float x = 0f;
            int row = 0;
            for (int i = 0; i < count; i++)
            {
                float w = widths[i];
                if (x > 0f && x + w > maxW) { row++; x = 0f; }
                xs[i] = x;
                rows[i] = row;
                x += w + gap;
            }
            return row + 1;
        }
    }
}
