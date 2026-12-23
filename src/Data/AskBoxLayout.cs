namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The one-time question's box (T-0748; mock docs/mocks/T-0712-settings.html
    // FIRST START, `.dlg`, measured with Playwright at 1920x1080 in Montserrat,
    // T-0904): 760 px wide, centred, its top edge at 500 px, a 1 px #333 frame
    // on #0b0b0b with no title bar, padding 28 32 24, the h4 line 29 px, 18 px
    // under it the rows of 44 px, the foot 26 px under the last row and 22 px
    // high. In window units (1 unit = 1.40625 px at 1080p, EditHudLayout.Unit1080).
    // ------------------------------------------------------------------
    public static class AskBoxLayout
    {
        private const float U = EditHudLayout.Unit1080;

        public const float Width = 760f / U, TopFraction = 500f / 1080f;
        /// The frame (1 px) and padding above the title line (28 px), the title line, the gap under it, a row.
        public const float TitleTop = 29f / U, TitleH = 29f / U, TitleGap = 18f / U, RowH = 44f / U;
        /// The pad at the sides, the foot's gap above it, its height, and the frame and padding under it (1 + 24 px).
        public const float PadX = 32f / U, FootGap = 26f / U, FootH = 22f / U, Bottom = 25f / U;

        /// The least left between the box and the screen's edge.
        public const float EdgeGap = 8f;

        /// Where the title's SINGLE PLAYER / MULTIPLAYER end, with 24 px of room, at 1080 p. The game
        /// places its menu from the left by the screen's height (one unit = height / 912, docs/game-notes.md),
        /// so at 16:9 the centred box (left at 580) clears it and at 16:10 (484) it does not (T-0938).
        private const float TitleMenuEnd = 509f + 24f;

        /// The same in window units on a screen `screenH` units high.
        public static float TitleMenuRight(float screenH) { return screenH * TitleMenuEnd / 1080f; }

        public static float Height(int rows)
        {
            return TitleTop + TitleH + TitleGap + rows * RowH + FootGap + FootH + Bottom;
        }

        /// The box's top in window units on a screen `screenH` units high, kept on the screen.
        public static float Top(float screenH, float height)
        {
            float y = screenH * TopFraction;
            float max = screenH - height - 8f;
            return y > max ? (max < 0f ? 0f : max) : y;
        }
    }
}
