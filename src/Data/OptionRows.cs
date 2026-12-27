using System.Collections.Generic;
using System.Globalization;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The pure part of the game's option menus as dropdowns (T-0588,
    // docs/mocks/T-0588.html rev 6): which setting flips on one click, the
    // list's rows, which row a point is on. Game/OptionMenus reads the
    // game; this answers.
    // ------------------------------------------------------------------
    public static class OptionRows
    {
        /// The width a list row's value may take, right-aligned before its chevron: the game's old box
        /// (`boxRoom`), or the row's right half when that is wider - the box was sized for the game's
        /// small text, and a long value in the overlay's size (QUARTER RESOLUTION) was cut to "..."
        /// with the row's middle empty (T-0879). `reserve` is the chevron and its gap.
        public static float ValueRoom(float boxRoom, float rowWidth, float reserve)
        {
            float half = rowWidth * 0.5f - reserve;
            float room = boxRoom > half ? boxRoom : half;
            return room > 0f ? room : 0f;
        }

        /// Whether a game text label under an option row is the row's value text, switched off
        /// while the overlay draws the row (T-0879): every label but the row's own name ("Label",
        /// a direct child). The value label is not named alike on every page (bridge, T-0879):
        /// Display / Graphics rows hold Popup List/PopupLABEL_SWITCH, Controls / Gameplay rows
        /// (Crouch mode, Language, the ON / OFF rows) hold Popup List/PopupLabel instead, which the
        /// old by-name lookup left on (HOLD drawn under ours). `path` is the label's path under the row.
        public static bool IsValueText(string path) { return !string.IsNullOrEmpty(path) && path != "Label"; }

        /// Whether the game's option menu, drawn in the overlay's form, carries the tool's title
        /// (and the HUD's title line stands down): the menu is up and the overlay's own window is
        /// not over it (that window has its title). T-0801.
        public static bool MenuOwnsTitle(bool menuOpen, bool overlayWindow) { return menuOpen && !overlayWindow; }

        /// A setting with two choices flips on one click; more open a list.
        public static bool IsFlip(int count) { return count == 2; }

        /// The other choice of a two-choice setting; a value not in the list goes to the first.
        public static int Flipped(int index, int count)
        {
            if (count < 1) return -1;
            if (index < 0 || index >= count) return 0;
            return count == 2 ? 1 - index : index;
        }

        /// The game's choices as the dropdown's rows, in the game's own order, named for the row
        /// (DisplayText); the game's strings and indexes are not touched.
        public static DropdownItem[] Items(string rowName, IList<string> choices)
        {
            return Items(rowName, choices, null);
        }

        /// The list's items; `art` (by index, may be shorter or null) gives a choice a picture in place of
        /// its text (the ghost tint list: the game's flat tilted cube drawn by us in the tint colour, T-0710 / T-0722; TINT n without one).
        public static DropdownItem[] Items(string rowName, IList<string> choices, object[] art)
        {
            if (choices == null) return new DropdownItem[0];
            DropdownItem[] items = new DropdownItem[choices.Count];
            for (int i = 0; i < items.Length; i++)
            {
                bool sw = art != null && i < art.Length && art[i] != null;
                items[i] = DropdownItem.Option(sw ? "" : DisplayText(rowName, i, choices[i]));
                if (sw) items[i].Art = art[i];
            }
            return items;
        }

        /// A colour (0-1 channels, clamped) as 0xRRGGBB.
        public static int Rgb(float r, float g, float b)
        {
            return (Byte(r) << 16) | (Byte(g) << 8) | Byte(b);
        }

        private static int Byte(float v)
        {
            if (!(v > 0f)) return 0;   // NaN too
            if (v >= 1f) return 255;
            return (int)System.Math.Round(v * 255f);
        }

        /// How much the ghost tint swatch's _TintColor is raised: the game's shader draws it about ten
        /// times darker than the setting's colour (game-notes, T-0710); the author wants the game's own
        /// image, just clearer.
        public const float SwatchBoost = 3f;

        /// One colour channel of the swatch raised by SwatchBoost (0 and below stay 0; NaN reads 0).
        public static float Boost(float v)
        {
            return v > 0f ? v * SwatchBoost : 0f;
        }

        /// What the row's choice `index` (the game's text `item`) is called on screen. WINDOW MODE:
        /// the display row maps by index (0 fullscreen, 1 windowed, 2 the added borderless; its own
        /// items read ON / OFF). GHOST BUILDING TINT: its items are 0-3, shown as TINT 1-4 (the
        /// colours are not known to the plugin, T-0701). Every other row: the game's text.
        public static string DisplayText(string rowName, int index, string item)
        {
            if (IsDisplayRow(rowName))
            {
                if (index == 0) return "FULLSCREEN";
                if (index == 1) return "WINDOWED";
                if (index == 2) return "BORDERLESS";
            }
            else if (IsTintRow(rowName) && index >= 0) return "TINT " + (index + 1);
            return item ?? "";
        }

        /// The display mode row (object "Option - Fullscreen").
        public static bool IsDisplayRow(string rowName)
        {
            return string.Equals(Name(rowName), "Fullscreen", System.StringComparison.OrdinalIgnoreCase);
        }

        /// The ghost building tint row (object "Option - Ghost Tint").
        public static bool IsTintRow(string rowName)
        {
            return string.Equals(Name(rowName), "Ghost Tint", System.StringComparison.OrdinalIgnoreCase);
        }

        /// The row's name label as we show it, null to leave the game's: the display row is
        /// WINDOW MODE (it offers three modes, not ON / OFF).
        public static string Title(string rowName)
        {
            return IsDisplayRow(rowName) ? "WINDOW MODE" : null;
        }

        /// A row that shows a colour swatch under its value: our box is not drawn over it
        /// (the object's swatch children, or the tint row by name).
        public static bool IsSwatchRow(string rowName, bool hasSwatchChild)
        {
            return hasSwatchChild || IsTintRow(rowName);
        }

        /// A swatch's colour as a run's recording keeps it (T-2030): both cubes have it, `a` is the second one's opacity.
        /// A channel can be over 1 (Boost).
        public static string SwatchText(float r, float g, float b, float a)
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            return "swatch " + r.ToString("0.##", inv) + " " + g.ToString("0.##", inv) + " " + b.ToString("0.##", inv) + " " + a.ToString("0.##", inv);
        }

        /// The four numbers of SwatchText; null for any other text.
        public static float[] SwatchColour(string text)
        {
            if (text == null || !text.StartsWith("swatch ", System.StringComparison.Ordinal)) return null;
            string[] p = text.Split(' ');
            if (p.Length != 5) return null;
            float[] c = new float[4];
            for (int i = 0; i < 4; i++)
                if (!float.TryParse(p[i + 1], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out c[i])) return null;
            return c;
        }

        /// The choice drawn first (at the left) of a two-choice row, read in the game's arrow order:
        /// where the right arrow steps to index 0 (Previous), index 1 is at the left (ON, OFF rows read
        /// OFF ON); else index 0 (T-0780).
        public static int FirstWord(bool rightGoesPrevious) { return rightGoesPrevious ? 1 : 0; }

        /// Whether the row's box shows a caret: a two-choice row is a button, it flips on a click.
        public static bool HasCaret(int count) { return count > 2; }

        /// The row whose box holds (px, py), -1 for none; boxes are x / y / w / h, rows not
        /// shown are skipped. The first match wins.
        public static int RowAt(float[] x, float[] y, float[] w, float[] h, bool[] shown, int n, float px, float py)
        {
            for (int i = 0; i < n; i++)
                if (shown[i] && px >= x[i] && px < x[i] + w[i] && py >= y[i] && py < y[i] + h[i]) return i;
            return -1;
        }

        /// Whether the game's Esc / Back is ours (hidden from the game): a list is open, a slider's number is
        /// typed (T-1038), this frame's Esc was already taken, or our Esc key event closed a list or a typing
        /// in the last 2 frames (the game reads the same Esc a frame later).
        public static bool EscOurs(bool listOpen, bool typing, bool takenThisFrame, int closedFrame, int nowFrame)
        {
            return listOpen || typing || takenThisFrame || Fresh(closedFrame, nowFrame, 2);
        }

        /// True when the module has drawn within `lapse` frames: only then may it hold a press or a list.
        public static bool Fresh(int stampFrame, int nowFrame, int lapse)
        {
            return nowFrame - stampFrame >= 0 && nowFrame - stampFrame <= lapse;
        }

        /// The game's own title of a renamed row: the first text read that is not ours, kept for good
        /// (a later read may be our own name, which Uninstall must never put back).
        public static string GameTitle(string captured, string read, string ours)
        {
            if (captured != null) return captured;
            if (read == null || string.Equals(read, ours)) return null;
            return read;
        }

        /// Whether the game's choices are still the ones the list was opened with (a language change replaces them).
        public static bool SameChoices(IList<string> now, string[] was)
        {
            if (now == null || was == null || now.Count != was.Length) return false;
            for (int i = 0; i < was.Length; i++) if (!string.Equals(now[i], was[i])) return false;
            return true;
        }

        /// A row's name for the log: "Option - Vsync" -> "Vsync".
        public static string Name(string objectName)
        {
            if (string.IsNullOrEmpty(objectName)) return "?";
            const string Prefix = "Option - ";
            return objectName.StartsWith(Prefix) ? objectName.Substring(Prefix.Length) : objectName;
        }

        /// An open list's black, grown to cover whole the page rows it lies over (I-1612): a row it covers in
        /// part (its words cut in half under the list's edge) is covered to its own edge. `top`, `bottom`: the
        /// black so far; called once per page row, other than the list's own.
        public static void CoverWhole(float rowTop, float rowBottom, float listTop, float listBottom, ref float top, ref float bottom)
        {
            if (rowTop >= listBottom || rowBottom <= listTop) return;   // not under the list
            if (rowTop < top) top = rowTop;
            if (rowBottom > bottom) bottom = rowBottom;
        }
    }
}
