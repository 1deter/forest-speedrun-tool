using System;
using System.Globalization;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The zone editor's on-screen legend (T-0521): one row per action - a
    // key cap and one or two words - and one status line (what the next
    // box becomes, the grid). The words live here, pure and tested; the
    // module only draws them. Done (Enter, a bind) and Esc both leave with
    // the zones kept (every box is saved as it is placed). The turn row shows
    // both directions on one cap ("Shift + R / R", T-0776); next and previous
    // zone are two rows, Tab and Shift + Tab (T-0778, author 2026-12-16).
    // ------------------------------------------------------------------
    public static class ZoneEditorLegend
    {
        /// The rows, top to bottom. The first (the mouse button) changes
        /// with the step: <see cref="ClickAction"/>.
        public static readonly string[] Keys = { "LMB", "Shift + R / R", "G", "Tab", "Shift + Tab", "Backspace", "Del", "WASD", "Enter" };
        public static readonly string[] Actions = { "", "Turn grid", "Grid size", "Next zone", "Previous", "Undo click", "Delete zone", "Fly", "Done" };

        /// The WASD row: FLY's four move keys (T-0776).
        public const int FlyRow = 7;

        /// A bind's name on its cap (T-0776: the caps show the bound keys):
        /// the short names the legend always had for the mouse and Delete;
        /// "-" when unbound.
        public static string CapText(string name)
        {
            if (string.IsNullOrEmpty(name)) return "-";
            switch (name)
            {
                case "Left mouse": return "LMB";
                case "Right mouse": return "RMB";
                case "Middle mouse": return "MMB";
                case "Delete": return "Del";
            }
            return name;
        }

        /// A row with two directions on one cap: "Shift + Tab / Tab" (back, then on);
        /// an unbound side reads "-", both unbound one "-".
        public static string PairCap(string back, string on)
        {
            string a = CapText(back), b = CapText(on);
            if (a == "-" && b == "-") return "-";
            return a + " / " + b;
        }

        /// The fly row's cap from FLY's forward, left, back and right keys: one
        /// letter each run together ("WASD"), else the names apart ("W - S D"
        /// with one unbound); none bound, one "-".
        public static string FlyCap(string forward, string left, string back, string right)
        {
            string f = CapText(forward), l = CapText(left), b = CapText(back), r = CapText(right);
            int unbound = (f == "-" ? 1 : 0) + (l == "-" ? 1 : 0) + (b == "-" ? 1 : 0) + (r == "-" ? 1 : 0);
            if (unbound == 4) return "-";
            if (unbound == 0 && f.Length == 1 && l.Length == 1 && b.Length == 1 && r.Length == 1) return f + l + b + r;
            return f + " " + l + " " + b + " " + r;
        }

        /// Views' freecam key list (T-0776 review, I-0179): "Freecam keys: WASD move, Q / E down / up,
        /// Left Shift fast, Left Ctrl slow" - a list, not a sentence. A part with no key bound is left
        /// out (an unbound key beside a bound one reads "-"); none bound at all: "Freecam keys: unbound".
        public static string FlyList(string forward, string left, string back, string right,
                                     string down, string up, string fast, string slow)
        {
            string s = "";
            if (Any(forward, left, back, right)) s = Part(s, FlyCap(forward, left, back, right) + " move");
            if (Any(down, up, null, null)) s = Part(s, CapText(down) + " / " + CapText(up) + " down / up");
            if (Any(fast, null, null, null)) s = Part(s, fast + " fast");
            if (Any(slow, null, null, null)) s = Part(s, slow + " slow");
            return "Freecam keys: " + (s.Length == 0 ? "unbound" : s);
        }

        private static bool Any(string a, string b, string c, string d)
        {
            return !string.IsNullOrEmpty(a) || !string.IsNullOrEmpty(b) || !string.IsNullOrEmpty(c) || !string.IsNullOrEmpty(d);
        }

        private static string Part(string s, string part) { return s.Length == 0 ? part : s + ", " + part; }

        /// What the left click does after <paramref name="clicks"/> clicks.
        public static string ClickAction(int clicks)
        {
            return clicks <= 0 ? "Place corner" : clicks == 1 ? "Opposite corner" : "Set height";
        }

        /// Names a target: -1 start, 0..n-1 a checkpoint, n a new checkpoint, n + 1 the end.
        public static string TargetName(int target, int checkpoints)
        {
            if (target == -1) return "Start";
            if (target == checkpoints + 1) return "End";
            if (target == checkpoints) return "New checkpoint " + (checkpoints + 1);
            return "Checkpoint " + (target + 1);
        }

        public static string GridName(float size)
        {
            return size <= 0f ? "off" : size.ToString("0.#", CultureInfo.InvariantCulture) + " m";
        }

        /// The one status line: "Start  |  Grid 1 m  |  Turn 15 deg".
        public static string Status(int target, int checkpoints, float grid, float yaw)
        {
            return TargetName(target, checkpoints) + "  |  Grid " + GridName(grid) + "  |  Turn " +
                   Math.Round(yaw).ToString(CultureInfo.InvariantCulture) + " deg";
        }
    }
}
