namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Where a grey word's hint goes (I-1613, T-2643): the one rule for a word that cannot act and says
    // why on hover (Practice's grey TIMES, Edit HUD's grey DELETE). The hint stands in the free space
    // after the last word of the word's own line, from `fromX` to `toX`; one line where it fits, else
    // wrapped to that width. It is centred on the line and kept inside the free band over and under
    // it (`bandTop` to `bandBottom`: what the rows above and below leave), so it covers no row. A hint
    // taller than the band starts at the band's top and covers the least of the row under it.
    // Pure: the kit measures the text, this places the box (UiKit.HintBeside / DrawTip).
    // ------------------------------------------------------------------
    public static class GreyHint
    {
        /// Less free width than this and the hint is placed as any hint (under the pointer): a column
        /// of one or two words a line reads worse than a box over the next row.
        public const float MinFree = 80f;
        /// A hint box's text size, its room beside and over the text, and the slack a one-line width keeps (UiKit's tips).
        public const int TextSize = 13;
        public const float PadX = 10f, PadY = 6f, Slack = 6f;

        /// The box's width: its one line where that fits in the free width, else the free width (wrapped).
        public static float Width(float oneLineW, float freeW)
        {
            return oneLineW <= freeW ? oneLineW : freeW;
        }

        /// The box's top: centred on the line, inside the band; from the band's top when it is taller.
        public static float Top(float lineTop, float lineBottom, float h, float bandTop, float bandBottom)
        {
            float y = (lineTop + lineBottom - h) * 0.5f;
            if (y + h > bandBottom) y = bandBottom - h;
            if (y < bandTop) y = bandTop;
            return y;
        }

        /// How much of the box stands outside the band (0 = it covers no row).
        public static float Over(float top, float h, float bandTop, float bandBottom)
        {
            float over = 0f;
            if (top < bandTop) over += bandTop - top;
            if (top + h > bandBottom) over += top + h - bandBottom;
            return over;
        }
    }
}
