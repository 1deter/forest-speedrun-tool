using System;

namespace ForestOverlay.Data
{
    // The overlay's version line on the title screen (T-0604, author
    // 2026-12-12): the one piece of the overlay left there, beside the
    // game's build number ("BUILD ID: 20229486", bottom right). Same font,
    // colour and size as the game's line, on its base line, a gap to its
    // left. Pure placement; Game/TitleBuildLabel reads where the build line
    // is, Core/TitleLineView draws.
    public static class TitleLine
    {
        /// The build line is 10 NGUI units: 12 px at 1080p, 8 px at 768p.
        /// The version line never goes under this, so it stays readable.
        public const int MinFontPx = 11;

        /// Between the version line and the build line, in font sizes (the
        /// game leaves 1.8 between "BUILD ID:" and its number).
        public const float GapEm = 3f;

        /// Kept clear of the screen's left edge.
        public const float Margin = 4f;

        /// Where the build line's base line is, above its text box's bottom,
        /// as a part of the box's height (NGUI centres the font's tallest
        /// glyph in the line; measured in game, docs/game-notes.md).
        public const float BuildBase = 0.2f;

        /// The same form as the fullscreen menu's title, in the title
        /// screen's capitals.
        public static string Text(string version)
        {
            return "FOREST OVERLAY V" + version;
        }

        /// The version line's font size for a build line this tall.
        public static int FontPx(float buildHeight)
        {
            return Math.Max(MinFontPx, (int)Math.Round(buildHeight));
        }

        public struct Spot
        {
            /// The text box's top left, on whole pixels.
            public float X, Y;
            /// No room to the left: the line sits above the build line.
            public bool Above;
        }

        /// Where a version line of textW x textH (its base line `descent`
        /// above the box's bottom) goes for a build line at these edges.
        public static Spot Place(float buildLeft, float buildRight, float buildTop, float buildBottom,
                                 float textW, float textH, float descent, int fontPx)
        {
            Spot s = new Spot();
            float x = (float)Math.Floor(buildLeft - GapEm * fontPx - textW);
            if (x >= Margin)
            {
                float baseLine = buildBottom - BuildBase * (buildBottom - buildTop);
                s.X = x;
                s.Y = (float)Math.Round(baseLine + descent - textH);
                return s;
            }
            // Too narrow for both on one line: above it, ending where it ends.
            s.Above = true;
            s.X = Math.Max(Margin, (float)Math.Floor(buildRight - textW));
            s.Y = (float)Math.Floor(buildTop - textH - 2f);
            return s;
        }
    }
}
