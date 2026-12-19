namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The lines of a framed box and of a split frame (author, 2026-12-19).
    //
    // A frame is four lines. Drawn full length each, the top and bottom
    // lines and the two sides share the four corner pixels, and a
    // see-through colour (a key cap's edge) is laid twice there: brighter
    // dots at the corners (T-0962). So the sides run between the top and
    // bottom lines, never over them.
    //
    // A frame split in two columns has one hairline midway in the gap
    // between them (T-0963), on every such frame.
    // ------------------------------------------------------------------
    public static class BoxLines
    {
        /// The side lines of a frame at `y`, `height` high, its lines `line` thick: where a side
        /// starts and how long it is, clear of the top and bottom lines. False when the frame is
        /// so low that the top and bottom lines are all of it (no side is drawn).
        public static bool Sides(float y, float height, float line, out float top, out float length)
        {
            top = y + line;
            length = height - line * 2f;
            return length > 0f;
        }

        /// The x of the hairline between two columns: midway in the `gap` after a left column `leftW` wide.
        public static float RuleX(float leftW, float gap) { return leftW + gap * 0.5f; }

        /// A hairline from `top` to `bottom` is drawn only when it has a length.
        public static bool RuleShows(float top, float bottom) { return bottom > top; }
    }
}
