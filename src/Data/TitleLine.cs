using System;

namespace ForestOverlay.Data
{
    // The overlay's version line on the title screen (T-0604, author
    // 2026-12-12): the one piece of the overlay left there, beside the
    // game's build number ("BUILD ID: 20229486", bottom right). It is a
    // copy of the game's own caption label, so the game's menu draws it
    // exactly as it draws its build number (Game/TitleBuildLabel makes and
    // keeps the copy; Core/TitleLineView drives it). Here: the text and
    // where the copy's sides go, in the menu's units.
    public static class TitleLine
    {
        /// Between the version line and "BUILD ID:", in font sizes (the
        /// game leaves 1.8 between "BUILD ID:" and its number).
        public const float GapEm = 3f;

        /// The copy's width in the menu's units: the text sits at its right
        /// side and the label shrinks a text that does not fit, so this is
        /// far more than the line needs (144 units for "FOREST OVERLAY V0.24.456", game-notes;
        /// with the longest two-key bind named in front about 480 by the same units a letter, T-1053).
        public const int Room = 640;

        /// The same form as the fullscreen menu's title, in the title
        /// screen's capitals.
        public static string Text(string version)
        {
            return Watermark.Word + " V" + version;
        }

        /// The version line with the overlay key named once in front of it
        /// (T-1018, author's QA 2026-12-19: the title had no sign of the
        /// overlay): "F2 TO OPEN OVERLAY - FOREST OVERLAY V0.24.n". An
        /// unbound or unknown key is left out.
        public static string Text(string version, string key)
        {
            if (string.IsNullOrEmpty(key) || key == "(unbound)") return Text(version);
            return key.ToUpperInvariant() + " TO OPEN OVERLAY - " + Text(version);
        }

        /// A label's two side anchors: units from the screen's right edge
        /// (negative = to its left).
        public struct Sides
        {
            public int Left, Right;
        }

        /// The version line's sides for a caption whose right side is at
        /// captionRight and whose text is captionTextWidth wide (it ends at
        /// that side): the line ends the gap before the caption's text.
        public static Sides Beside(int captionRight, float captionTextWidth, int fontSize)
        {
            Sides s = new Sides();
            s.Right = captionRight - (int)Math.Round(captionTextWidth + GapEm * fontSize);
            s.Left = s.Right - Room;
            return s;
        }
    }
}
