using System;
using System.Globalization;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The zone editor's words (T-0521; T-0783, mock docs/mocks/T-0712-modes.html
    // z0 / z2): the title names the zone being drawn (CHECKPOINT 2, beside its
    // spot's name), the label at the crosshair what the next click does, and
    // the key row at the bottom one word per key (Core/KeyRow; the caps are
    // the bound keys, Data/ModeKeyText). Every click PLACEs (author,
    // 2026-12-16, round 3). The short names below are Views' freecam line's
    // (FlyList). Pure and tested; the module only draws them.
    // ------------------------------------------------------------------
    public static class ZoneEditorLegend
    {
        /// The key row's items after ESC DONE, in the mock's order; FLY's three after.
        public const int ItemPlace = 0, ItemUndo = 1, ItemTurn = 2, ItemNext = 3, ItemPrev = 4, ItemGrid = 5, ItemRemove = 6,
                         ItemFly = 7, ItemUpDown = 8, ItemFast = 9, Items = 10;

        public static readonly string[] Words =
            { "PLACE", "UNDO", "TURN", "NEXT ZONE", "PREVIOUS", "GRID", "REMOVE", "FLY", "DOWN / UP", "FAST" };

        /// The turn's cap: the mouse wheel (not a bind - a wheel is no key).
        public const string ScrollCap = "SCROLL";

        /// TURN's cap: the wheel, then the turn binds that also turn it (T-0803: R / Shift + R
        /// turned the zone and the row named only SCROLL): "SCROLL / R / SHIFT + R", each key apart so
        /// none reads as a chord with the next; none bound, SCROLL.
        public static string TurnCap(string right, string left)
        {
            if (string.IsNullOrEmpty(right) && string.IsNullOrEmpty(left)) return ScrollCap;
            string s = ScrollCap;
            if (!string.IsNullOrEmpty(right)) s += " / " + ModeKeyText.Cap(right);
            if (!string.IsNullOrEmpty(left)) s += " / " + ModeKeyText.Cap(left);
            return s;
        }

        /// The title's word for a target: "CHECKPOINT 2", "START", "END".
        public static string Title(int target, int checkpoints)
        {
            return TargetName(target, checkpoints).ToUpperInvariant();
        }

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

        /// The label at the crosshair: what the next click does (mock z0 / z2).
        public static string ClickAction(int clicks)
        {
            return clicks <= 0 ? "FIRST CORNER" : clicks == 1 ? "OPPOSITE CORNER" : "HEIGHT";
        }

        /// Names a target: -1 start, 0..n-1 a checkpoint, n a new checkpoint, n + 1 the end.
        public static string TargetName(int target, int checkpoints)
        {
            if (target == -1) return "Start";
            if (target == checkpoints + 1) return "End";
            if (target == checkpoints) return "New checkpoint " + (checkpoints + 1);
            return "Checkpoint " + (target + 1);
        }
    }
}
