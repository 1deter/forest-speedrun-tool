using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The state of the one confirm box (T-0762 stage 2; ui-pass.md "one
    // confirm box for every removal"): the question, what goes, the action
    // word and what runs on YES. Pure: Core/ConfirmBox draws it, any tab
    // owns one (Settings and Practice).
    // ------------------------------------------------------------------
    public sealed class ConfirmAsk
    {
        public bool Open { get; private set; }
        public string Title { get; private set; }
        public string What { get; private set; }
        /// The action's word in capitals (REPLACE, DELETE).
        public string Action { get; private set; }
        /// Bumped by every Ask: the drawing side rebuilds its texts when it changes.
        public int Version { get; private set; }
        private Action _yes;

        public ConfirmAsk() { Title = ""; What = ""; Action = ""; }

        /// Opens the box: `yes` runs on ENTER or a click on the action; nothing else changes anything.
        /// While one is open a second ask is refused (false, the open one stays).
        public bool Ask(string title, string what, string action, Action yes)
        {
            if (Open) return false;
            Title = title ?? "";
            What = what ?? "";
            Action = (action ?? "").ToUpperInvariant();
            _yes = yes;
            Open = true;
            Version++;
            return true;
        }

        /// ESC or BACK: closed, nothing runs. False when it was not open.
        public bool Back()
        {
            if (!Open) return false;
            Open = false;
            _yes = null;
            return true;
        }

        /// ENTER or the action: closed first, then `yes` runs once. False when it was not open.
        public bool Yes()
        {
            if (!Open) return false;
            Action yes = _yes;
            Open = false;
            _yes = null;
            if (yes != null) yes();
            return true;
        }
    }

    // ------------------------------------------------------------------
    // Unticking TIMED on a spot (T-0828): it clears the start, the end and
    // the checkpoints, so it asks whenever any of them is there. Pure.
    // ------------------------------------------------------------------
    public static class TimedTick
    {
        public static bool UntickAsks(bool startSet, bool endSet, int checkpoints)
        {
            return startSet || endSet || checkpoints > 0;
        }

        /// The box's second line: what goes (the times always stay).
        public static string Goes(bool startSet, bool endSet, int checkpoints)
        {
            if (checkpoints <= 0) return "Its start and end zones go. Its times stay.";
            return "Its start, its end and " + checkpoints + (checkpoints == 1 ? " checkpoint go." : " checkpoints go.") + " Its times stay.";
        }
    }
}
