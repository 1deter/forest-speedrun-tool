using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The room for an in-world mode's title (T-0783, forest-ux I-0219): the
    // title sits centred at the top, on the tool title's line, so it may
    // grow only until it keeps `margin` from both screen edges and `gap`
    // from the tool title (FOREST OVERLAY) when that is on the same line;
    // the detail (the spot's name) is cut with "..." to what is left after
    // the word. Pure, tested; Core/ModeHud and Core/ModeTitleDetail use it.
    // ------------------------------------------------------------------
    public static class ModeTitleFit
    {
        /// The widest centred title: clear of both edges and of a block (`bl`..`br`) on its
        /// line when `block`. A block across the centre is not avoided (nothing would fit).
        public static float Room(float screenW, float margin, bool block, float bl, float br, float gap)
        {
            float c = screenW * 0.5f;
            float half = c - margin;
            if (block)
            {
                if (br <= c) half = Math.Min(half, c - br - gap);
                else if (bl >= c) half = Math.Min(half, bl - c - gap);
            }
            return Math.Max(0f, 2f * half);
        }

        /// The room left for the detail after the word and the gap between them.
        public static float DetailRoom(float room, float wordW, float gap)
        {
            return Math.Max(0f, room - wordW - gap);
        }
    }
}
