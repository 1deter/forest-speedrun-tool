namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Who times a timed spot (Modules/PracticeRunModule).
    //
    // Practice mode (the practice file loaded, T-0574: no switch) arms a run on every placement at a timed spot. A
    // run spot's Restart in run mode is a run (docs/run-mode.md): it arms
    // the spot's timer whatever practice mode says - a runner with the run
    // file alone still gets split times in the attempt log, the splits and the
    // results panel. That arming belongs to run mode: it never writes the
    // practice state, never turns on what practice mode gates besides
    // timing (run lines, auto-restart, the practice revive), and ends with
    // run mode - back to the runner's own practice state.
    // ------------------------------------------------------------------
    public enum ArmSource
    {
        None,
        Practice,   // practice mode (the practice file loaded)
        RunMode     // a run spot's run start
    }

    public static class RunTiming
    {
        /// Who arms a placement at a spot: a run spot's run start is run
        /// mode's, whatever practice mode says; otherwise practice mode's.
        public static ArmSource Source(bool practiceOn, bool runStart)
        {
            if (runStart) return ArmSource.RunMode;
            return practiceOn ? ArmSource.Practice : ArmSource.None;
        }

        /// The timer works (triggers, HUD, splits, results): practice mode on, or a
        /// run mode run still in run mode.
        public static bool TimingOn(bool practiceOn, ArmSource source, bool runModeActive)
        {
            return practiceOn || (source == ArmSource.RunMode && runModeActive);
        }

        /// An official run's timer: armed by run mode with the practice file
        /// not loaded (no official run while it is, T-0474 - there a run
        /// spot's run is practice's, and F12 drives it as before). Its clock
        /// starts and ends by the category's rule, never by hand (T-0536).
        public static bool Official(bool practiceOn, ArmSource source)
        {
            return source == ArmSource.RunMode && !practiceOn;
        }

        /// After the runner's abort ([): is the spot armed again? Practice's
        /// is - the next crossing of its start is a new attempt. An official
        /// run that was running is not (T-0536): its clock starts by the
        /// category's rule only, at control or on the first input after it,
        /// and that moment is behind it - armed again, the next key press
        /// would start a clock mid-game (first-input), or nothing could
        /// start it at all (control: F12 never starts an official run). The
        /// timed run is over; the next starts with a new game. One that had
        /// not started yet stays armed: its start is still ahead.
        public static bool RearmAfterAbort(bool official, bool wasRunning)
        {
            return !(official && wasRunning);
        }

        /// Run mode has ended under a run mode run: dropped unless practice
        /// mode is on (the practice file loaded; then it is practice's from here).
        public static bool DropOnRunModeEnd(bool practiceOn, ArmSource source)
        {
            return source == ArmSource.RunMode && !practiceOn;
        }
    }
}
