using System;
using System.Globalization;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The words of the in-world modes' key row (T-0783; docs/ui-pass.md *For
    // the builders*, mock docs/mocks/T-0712-modes.html): a key cap in
    // capitals and its word. A cap names the bound key (T-0776) as the mock
    // writes it: the mouse buttons CLICK / RIGHT CLICK, the sided modifiers
    // without their side (SHIFT, CTRL), the arrows as arrows. Two binds on one
    // cap ("<- ->", "SHIFT + <- ->") share a held key's name once. Pure, tested;
    // Core/KeyRow draws them.
    // ------------------------------------------------------------------
    public static class ModeKeyText
    {
        /// An unbound key's cap.
        public const string Unbound = "-";

        /// ESC and its word, the first item of every mode's row.
        public const string EscCap = "ESC", DoneWord = "DONE";

        private const string Joiner = " + ";

        /// A bind's runner name ("Left mouse", "Shift + Tab", "Left") as its cap.
        public static string Cap(string name)
        {
            if (string.IsNullOrEmpty(name)) return Unbound;
            string held, key;
            if (Split(name, out held, out key)) return One(held) + Joiner + One(key);
            return One(name);
        }

        /// Two binds on one cap, back then on ("<- ->", ", ."); when both carry
        /// the same held key it is named once ("SHIFT + <- ->"). One unbound:
        /// the other alone; none: "-".
        public static string Pair(string a, string b)
        {
            bool hasA = !string.IsNullOrEmpty(a), hasB = !string.IsNullOrEmpty(b);
            if (!hasA && !hasB) return Unbound;
            if (!hasB) return Cap(a);
            if (!hasA) return Cap(b);
            string ha, ka, hb, kb;
            bool pa = Split(a, out ha, out ka), pb = Split(b, out hb, out kb);
            if (pa && pb && string.Equals(One(ha), One(hb), StringComparison.Ordinal))
                return One(ha) + Joiner + One(ka) + " " + One(kb);
            return Cap(a) + " " + Cap(b);
        }

        /// The fly row's cap from FLY's forward, left, back and right keys: "W A S D".
        public static string Fly(string forward, string left, string back, string right)
        {
            if (string.IsNullOrEmpty(forward) && string.IsNullOrEmpty(left) && string.IsNullOrEmpty(back) && string.IsNullOrEmpty(right))
                return Unbound;
            return Cap(forward) + " " + Cap(left) + " " + Cap(back) + " " + Cap(right);
        }

        /// The grid's size beside GRID: "1 M", "0.5 M", "OFF".
        public static string Grid(float size)
        {
            return size <= 0f ? "OFF" : size.ToString("0.#", CultureInfo.InvariantCulture) + " M";
        }

        /// The grid's turn beside TURN: "15°".
        public static string Turn(float yaw)
        {
            return Math.Round(yaw).ToString(CultureInfo.InvariantCulture) + "\u00b0";
        }

        /// The replay's speed: "1×", "0.25×".
        public static string Speed(float speed)
        {
            return speed.ToString("0.##", CultureInfo.InvariantCulture) + "\u00d7";
        }

        // "Shift + Tab" -> Shift, Tab; false for a single key.
        private static bool Split(string name, out string held, out string key)
        {
            int at = name.IndexOf(Joiner, StringComparison.Ordinal);
            if (at <= 0 || at + Joiner.Length >= name.Length) { held = key = null; return false; }
            held = name.Substring(0, at);
            key = name.Substring(at + Joiner.Length);
            return true;
        }

        // One key's runner name (Data/KeyNames) as the mock writes it.
        private static string One(string name)
        {
            switch (name)
            {
                case "Left mouse": return "CLICK";
                case "Right mouse": return "RIGHT CLICK";
                case "Middle mouse": return "MIDDLE CLICK";
                case "Left Shift": case "Right Shift": return "SHIFT";
                case "Left Ctrl": case "Right Ctrl": return "CTRL";
                case "Left Alt": case "Right Alt": return "ALT";
                case "Left": return "\u2190";
                case "Right": return "\u2192";
                case "Up": return "\u2191";
                case "Down": return "\u2193";
            }
            return name.ToUpperInvariant();
        }
    }
}
