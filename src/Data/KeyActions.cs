using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The command line's `do` (T-2192): what a key does, by its name. Which
    // binds it offers and what each is called there: a row of Settings >
    // KEYS is short because its group is over it ("Reset" under TIMER), a
    // typed name stands alone. Pure.
    // ------------------------------------------------------------------
    public static class KeyActions
    {
        // Held down, so a typed line can't be them; the finish screen's two scroll keys are the wheel's.
        private static readonly string[] Held = { "paint.paint", "paint.erase", "collectibles.peek", "live.click", "run.resultsUp", "run.resultsDown" };
        // A command of its own does it: restart, savespot, freecam, noclip, fullbright.
        private static readonly string[] HasCommand = { "practice.goToSpot", "practice.saveSpot", "debug.freecam", "debug.noclip", "debug.fullbright" };
        // The menu's keys (`open`), and the lines a runner put on a key.
        private static readonly string[] OtherPrefixes = { "tab.", "panel.", "cmd." };
        // They need the game's screen: an open menu goes first. A replay and a new game close it themselves, once nothing refused.
        private static readonly string[] Screen = { "run.restartCheckpoint", "live.reply" };

        private static readonly string[] Ids =
        {
            "run.startNewGame", "run.abort", "run.manualSplit", "run.cycleComparison", "run.showTimer", "run.restartCheckpoint", "run.replayCamera",
            "run.resultsWatch", "run.resultsSrc", "run.resultsWebsite", "run.resultsToggle",
            "timer.free.startStop", "timer.free.reset", "timer.free.split", "timer.free.undoSplit",
            "ui.toggleAll", "ui.toggleInfo", "paint.undo", "rec.toggle",
        };
        private static readonly string[] Names =
        {
            "restart run", "abort run", "manual split", "next comparison", "show or hide timer", "restart from checkpoint", "watch comparison run",
            "watch finished run", "send run to speedrun.com", "open run on website", "show or hide finish screen",
            "start or stop free timer", "reset free timer", "split free timer", "undo free timer split",
            "show or hide hud", "show or hide values", "undo paint", "start or stop recording",
        };

        /// `bound`: it has a key now (a cut key is there only then, as on Settings > KEYS).
        public static bool Offers(string id, bool bound)
        {
            if (string.IsNullOrEmpty(id) || KeyModes.IsMode(id) || In(Held, id) || In(HasCommand, id)) return false;
            for (int i = 0; i < OtherPrefixes.Length; i++) if (id.StartsWith(OtherPrefixes[i], StringComparison.Ordinal)) return false;
            return bound || !KeyPage.IsCut(id);
        }

        public static bool TakesScreen(string id) { return In(Screen, id); }

        /// A key with no name of its own here goes by its description, without what stands in brackets.
        public static string Name(string id, string description)
        {
            int at = Array.IndexOf(Ids, id);
            if (at >= 0) return Names[at];
            string d = description ?? "";
            int open = d.IndexOf('(');
            while (open >= 0)
            {
                int close = d.IndexOf(')', open);
                d = d.Substring(0, open).TrimEnd() + (close < 0 ? "" : d.Substring(close + 1));
                open = d.IndexOf('(');
            }
            return d.Trim().ToLowerInvariant();
        }

        // `rebind` takes every row of Settings > KEYS: these have no name in `do`.
        private static readonly string[] RowIds =
        {
            "practice.goToSpot", "practice.saveSpot", "debug.freecam", "debug.noclip", "debug.fullbright", "paint.paint", "paint.erase",
            "collectibles.peek", "run.resultsUp", "run.resultsDown", "panel.main", "panel.search",
        };
        private static readonly string[] RowNames =
        {
            "restart spot", "save spot", "freecam", "noclip", "fullbright", "paint", "erase paint",
            "show what is missing", "scroll finish screen up", "scroll finish screen down", "open forest overlay", "open command line",
        };

        /// A key's row by name (T-2196): `do`'s name where it has one, a mode's with the mode in front ("replay pause").
        public static string RowName(string id, string description)
        {
            int at = Array.IndexOf(RowIds, id);
            if (at >= 0) return RowNames[at];
            string mode = "";
            switch (KeyModes.Of(id))
            {
                case KeyModes.Zone: mode = "zone "; break;
                case KeyModes.Replay: mode = "replay "; break;
                case KeyModes.Fly:
                case KeyModes.View: mode = "fly "; break;   // one group on the page
            }
            return mode.Length > 0 ? mode + KeyPage.Label(id, description).ToLowerInvariant() : Name(id, description);
        }

        /// Settings > KEYS has a row for it. Not the lines on keys: those are bind's and unbind's.
        public static bool HasRow(string id, bool practice, bool bound)
        {
            int group = KeyPage.Of(id, practice, bound);
            return group != KeyPage.None && group != KeyPage.Commands;
        }

        private static bool In(string[] list, string id) { return Array.IndexOf(list, id) >= 0; }
    }
}
