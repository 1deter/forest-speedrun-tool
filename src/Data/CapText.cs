namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The text inside a key cap, centred top to bottom (T-0969).
    //
    // IMGUI's middle anchor puts the game's Montserrat about a tenth of the
    // font size lower than the mocks' browser does: the author's screenshots
    // (2026-12-19, a small window) show cap text 1 px below the cap's
    // centre at 11-12 px text, in both cap kinds (the menus' MenuRows.KeyCap
    // and the in-world modes' ModeHud.DrawCap). Inside a frame that pixel
    // shows, so a cap's text is drawn this much higher, and the words on
    // the cap's line (ESC's BACK, a mode key's word) by the same amount as
    // the cap's text, so they stay on one line. Other text is left as it
    // is: no frame there to be off centre against.
    // ------------------------------------------------------------------
    public static class CapText
    {
        /// The share of the font size IMGUI draws the text low by.
        public const float LowBy = 0.1f;

        /// How many whole screen pixels a cap's text at `fontPx` is lifted: 1 at 1080p's
        /// 11-14 px, 2 from 15 px, 3 from 25 px (4K). 0 for no font.
        public static float LiftPx(int fontPx)
        {
            if (fontPx <= 0) return 0f;
            return (float)System.Math.Floor(fontPx * LowBy + 0.5f);
        }
    }
}
