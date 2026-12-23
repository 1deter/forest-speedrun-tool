namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The Practice tab's start strip (Modules/PracticeModule, T-0256): one
    // line saying what the selected spot's Restart does, or how its run
    // stands. A timed segment starts from there in two clicks (select,
    // Restart) - a runner's Restart on one turns practice mode on
    // (author, 2026-10-10; decisions.md *Plugin: One journey, one place*).
    // Only what helps is said (author, 2026-10-10, T-0272: no clutter): a
    // plain spot shows its name alone, plus "Restart: teleport only" when it
    // has no start state (author, 2026-11-30); a greyed or refused Restart
    // says why.
    // ------------------------------------------------------------------
    public static class StartStrip
    {
        /// What the strip says for the selected spot. `name` null = nothing
        /// selected. `hasStartState`: the spot has any start state - without
        /// one a plain spot's Restart only teleports. `state` is the run's state
        /// for this spot (Idle when the armed run is another spot's).
        /// `busy`: a savestate action is running (Restart greyed);
        /// `restartLocked`: run mode locks Restart. A spot whose start is a
        /// game save or a new game is said like any other: the practice
        /// tool never starts a run (author, 2026-12-03, T-0544).
        public static string Text(string name, bool hasSpawn, bool timed,
                                  bool hasStartState, bool practiceOn, RunRecorder.RunState state,
                                  bool busy, bool restartLocked)
        {
            if (name == null) return "Select a spot in the list, then Restart.";
            string quoted = "'" + name + "'";
            if (!hasSpawn) return quoted + " has no spawn point.";
            // A run in progress first.
            if (state == RunRecorder.RunState.Running) return quoted + ": running.";
            if (state == RunRecorder.RunState.Armed) return quoted + ": armed - the timer starts at its start.";
            if (busy) return quoted + ": a savestate action is still running.";
            if (restartLocked) return quoted + ": run mode locks Restart.";
            if (!timed) return hasStartState ? quoted : quoted + " - Restart: teleport only.";
            return practiceOn
                ? quoted + ": idle - Restart to arm."
                : quoted + ": idle - Restart turns practice mode on and arms it.";
        }

        /// True when the strip's line is worth drawing: a reason Restart cannot do its job (no spawn
        /// point, a savestate action still running, run mode's lock). The ordinary states (idle, armed,
        /// running, teleport only) are the bottom line's and the HUD's to say, not a note on the page
        /// (the T-0712 practice mock draws none, T-0884).
        public static bool IsReason(string name, bool hasSpawn, RunRecorder.RunState state, bool busy, bool restartLocked)
        {
            if (name == null) return false;
            if (!hasSpawn) return true;
            if (state == RunRecorder.RunState.Running || state == RunRecorder.RunState.Armed) return false;
            return busy || restartLocked;
        }

        /// What F7 and the Runs tab's Restart act on (author, 2026-10-10):
        /// the selection when it changed since the last placement was asked
        /// for (one made while its load runs counts, T-1564), else the
        /// current spot (a death's revive and the auto-restart place without selecting).
        /// Ids, not objects: a Reload rebuilds the entries under the same ids.
        public static bool FollowsSelection(string selectedId, bool selectedHasSpawn, string selectedIdAtPlace)
        {
            return selectedId != null && selectedHasSpawn && selectedId != selectedIdAtPlace;
        }
    }
}
