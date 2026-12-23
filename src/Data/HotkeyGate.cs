using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Which hotkeys may fire while the overlay's window is open (author,
    // 2026-12-13: typing T in a dropdown's filter line restarted the
    // checkpoint; "keybinds don't work in the run menu ... probably not at
    // all"). Pure; Core/HotkeyMap asks it for every key press.
    //
    //   - window closed: every key, as before, unless text goes into a box
    //     (the live session's reply box);
    //   - window open: only the window's own keys (open / close it, search,
    //     open a tab, hide the overlay) and the two that only write a note
    //     or a file (QA mark, dump) - never a key that acts on the game or
    //     the run (restart, split, abort, savestates, timer, TAS, freecam),
    //     except F7 restart spot, which closes the window to the game
    //     (author QA 2026-12-19 #13, T-0986: "F7 restart doesn't close UI");
    //   - while text goes into a box or a dropdown's filter line: no key
    //     that types (a letter, digit, punctuation, space, the keypad,
    //     Enter, Backspace, Tab), so a window key bound to a letter does not
    //     fire either; an F-key or a mouse button still can.
    // ------------------------------------------------------------------
    public static class HotkeyGate
    {
        private static readonly string[] OpenPrefixes = { "panel.", "tab.", "ui." };
        private static readonly string[] OpenIds = { "qa.mark", "dump.write", "practice.goToSpot" };

        /// True when the binding `id` works while the overlay's window is open.
        public static bool WorksWhileOpen(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            for (int i = 0; i < OpenPrefixes.Length; i++)
                if (id.StartsWith(OpenPrefixes[i], StringComparison.Ordinal)) return true;
            for (int i = 0; i < OpenIds.Length; i++)
                if (string.Equals(id, OpenIds[i], StringComparison.Ordinal)) return true;
            return false;
        }

        /// May the binding `id` (on a key that types text when `typesText`) fire now?
        public static bool Allows(string id, bool windowOpen, bool typing, bool typesText)
        {
            if (typing && typesText) return false;
            return !windowOpen || WorksWhileOpen(id);
        }

        // The keys that restart a spot or start a run: off while a replay shows, whatever they are
        // bound to (author, 2026-12-22: who watches a replay does not want a run started). Esc leaves it first.
        // A runner's own command on a key may do either, so it waits too.
        private static readonly string[] RestartIds = { "practice.goToSpot", "run.restartCheckpoint", "run.startNewGame" };

        public static bool Restarts(string id)
        {
            if (id != null && id.StartsWith("cmd.", StringComparison.Ordinal)) return true;
            for (int i = 0; i < RestartIds.Length; i++)
                if (string.Equals(id, RestartIds[i], StringComparison.Ordinal)) return true;
            return false;
        }

        /// Unity's KeyCode values (as ints, so this stays pure) of the keys
        /// that put text into a box: Backspace 8, Tab 9, Return 13, Space and
        /// the printable ASCII range 32..126 (letters, digits, punctuation),
        /// the keypad 256..272.
        public static bool TypesText(int keyCode)
        {
            if (keyCode == 8 || keyCode == 9 || keyCode == 13) return true;
            if (keyCode >= 32 && keyCode <= 126) return true;
            return keyCode >= 256 && keyCode <= 272;
        }
    }
}
