using System;

namespace ForestOverlay.Data
{
    // The HUD's top-left title line (T-0602; T-0709, author 2026-12-13):
    // "FOREST OVERLAY" and the version, a fixed look that no theme, palette
    // or HUD text size changes - the fullscreen menu's title pair (15 / 13
    // window units, so the same size in pixels as the menu's at every
    // resolution), drawn on whole screen pixels with a one-pixel-step black
    // ring, so the stroke is solid and the version reads. Pure; tested.
    public static class Watermark
    {
        /// What describes the tool says Forest Overlay; a short entry (the
        /// pause menu's, beside CONTINUE / OPTIONS) stays OVERLAY.
        public const string Word = "FOREST OVERLAY";

        /// After the version while the practice file is loaded (author,
        /// 2026-12-13, T-0739), at the word's size and colour.
        public const string Practice = "PRACTICE";

        /// The menu title's two sizes, in window units (MainWindowModule.Menu).
        public const int WordUnits = 15, VersionUnits = 13;

        /// The menu's gap between the two, in window units.
        public const int GapUnits = 12;

        /// The version's grey, opaque (the menu's is white at 45 %: over the
        /// game a see-through grey with a see-through ring went muddy).
        public const float VersionGrey = 0.78f;

        public static string Version(string version) { return "V" + version; }

        /// The word's font size in screen pixels: the menu title's at this
        /// screen height.
        public static int WordPx(int screenH)
        {
            return UiScale.WindowFontPx(WordUnits, UiScale.WindowFactor(screenH));
        }

        public static int VersionPx(int screenH)
        {
            return UiScale.WindowFontPx(VersionUnits, UiScale.WindowFactor(screenH));
        }

        public static int GapPx(int screenH)
        {
            return (int)Math.Round(GapUnits * UiScale.WindowFactor(screenH));
        }

        /// The ring's step in whole screen pixels: the game's Outline8 width
        /// (one NGUI unit, Screen.height / 720), rounded, never under 1. A
        /// fractional step blended into a smear (T-0522).
        public static int OutlinePx(int screenH)
        {
            int px = (int)Math.Floor(TextOutline.UnitPx(screenH) + 0.5f);
            return px < 1 ? 1 : px;
        }

        /// A position in screen pixels on a whole pixel.
        public static float Snap(float px) { return (float)Math.Floor(px + 0.5f); }
    }
}
