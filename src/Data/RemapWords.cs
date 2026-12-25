using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The words Settings > KEY REMAPS lists the game's actions by (T-1007,
    // author QA 2026-12-19 #19: "LEFT (HORIZONTAL -)" read as noise, and he
    // could not find use / interact). The game's own action names and axis
    // sides are confirmed in docs/game-notes.md (*Keys with two actions*:
    // W / S Vertical + / -, D / A Horizontal + / -; Take is E, the use /
    // pick-up key). An action with no row here keeps the game's descriptive
    // name. Searching also finds the words a runner would type for it.
    // Which actions are left out: the menu and chat categories (the action
    // category ids in game-notes) and the survival book's chapter turns,
    // none of them a key a runner plays with. Pure, tested.
    // ------------------------------------------------------------------
    public static class RemapWords
    {
        // name, side ("+", "-" or "" for a button), the row's words, extra search words
        private static readonly string[][] Table =
        {
            new[] { "Horizontal", "+", "Move right", "strafe d" },
            new[] { "Horizontal", "-", "Move left", "strafe a" },
            new[] { "Vertical", "+", "Move forward", "walk w" },
            new[] { "Vertical", "-", "Move back", "walk backward s" },
            new[] { "Take", "", "Take / use", "interact pick up use e" },
            // the game names these by their raw names (FIRE1, ALTFIRE, MOUSE_X +, tester 2026-12-25, I-1557): Fire1 is the
            // attack, a held AltFire blocks (game-notes *Light vs heavy attack*), Mouse X / Y turn the view
            new[] { "Fire1", "", "Attack", "fire1 hit swing" },
            new[] { "AltFire", "", "Block / alt fire", "altfire" },
            new[] { "Mouse X", "+", "Look right", "mouse x turn" },
            new[] { "Mouse X", "-", "Look left", "mouse x turn" },
            new[] { "Mouse Y", "+", "Look up", "mouse y" },
            new[] { "Mouse Y", "-", "Look down", "mouse y" },
        };

        // Actions the game's Default mouse map binds (docs/game-notes.md *Keys with two actions*: left =
        // Equip + Fire1, right = Combine + AltFire, X / Y = Mouse X / Mouse Y), by the game's action name: the
        // words a runner types to find an action that is on the mouse (T-1025). The wheel is bound only in
        // the Menu map, so no listed action has "wheel" by default. Searched only: a row's words come from Table.
        private static readonly string[][] MouseTable =
        {
            new[] { "Fire1", "mouse click left button attack" },
            new[] { "Equip", "mouse click left button" },
            new[] { "AltFire", "mouse click right button block" },
            new[] { "Combine", "mouse click right button" },
            new[] { "Mouse X", "mouse look turn camera" },
            new[] { "Mouse Y", "mouse look turn camera" },
        };

        /// What a runner may press for an action: shown on the waiting line (T-1025).
        public const string WaitingText = "PRESS A KEY, MOUSE BUTTON OR WHEEL";

        /// The action categories a runner never remaps: menus and chat (docs/game-notes.md).
        public static readonly int[] HiddenCategories = { 1, 7 };

        /// True when the action is left out of the list.
        public static bool Hidden(int category, string label)
        {
            if (Array.IndexOf(HiddenCategories, category) >= 0) return true;
            return label != null && label.IndexOf("chapter", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// The row's words for action `name` (an axis: its side), else the game's `label`.
        public static string Row(string name, bool axis, bool negative, string label)
        {
            string[] r = Find(name, axis, negative);
            if (r != null) return r[2];
            return string.IsNullOrEmpty(label) ? (name ?? "") : label;
        }

        /// What the letters typed in the list search: the row's words, the game's name and label,
        /// and the extra words (lower case).
        public static string Search(string name, bool axis, bool negative, string label)
        {
            string[] r = Find(name, axis, negative);
            string s = Row(name, axis, negative, label) + " " + (name ?? "") + " " + (label ?? "");
            if (r != null) s += " " + r[3];
            for (int i = 0; name != null && i < MouseTable.Length; i++)
                if (string.Equals(MouseTable[i][0], name, StringComparison.Ordinal)) s += " " + MouseTable[i][1];
            return s.ToLowerInvariant();
        }

        private static string[] Find(string name, bool axis, bool negative)
        {
            if (name == null) return null;
            string side = axis ? (negative ? "-" : "+") : "";
            for (int i = 0; i < Table.Length; i++)
                if (string.Equals(Table[i][0], name, StringComparison.Ordinal) && Table[i][1] == side) return Table[i];
            return null;
        }
    }
}
