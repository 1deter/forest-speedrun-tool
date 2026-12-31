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

    /// What the runner's abort key did (RunTiming.AfterAbort, T-0647).
    public enum AbortOutcome
    {
        Rearm,   // practice, or an official run not started yet: armed again
        Ended,   // an official run's running clock stopped: the timed run is over
        Over     // an official run with nothing running (finished, or aborted before)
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

        /// After the runner's abort ([) - and before any arming: may the
        /// spot be armed (again)? Practice's always - the next crossing of
        /// its start is a new attempt. An official run whose clock has run
        /// never (T-0536): its clock starts by the category's rule only, at
        /// control or on the first input after it, and that moment is behind
        /// it - armed again, the next key press would start a clock mid-game
        /// (first-input), or nothing could start it at all (control: F12
        /// never starts an official run). `clockRan`: the clock started at
        /// any time since the run was placed (RunTimer.ClockRan) - not "is
        /// running now", so a second abort, or one after the finish, is
        /// refused like the first. The timed run is over; the next starts
        /// with a new game, a run spot's at the spot again. One that has not started yet stays armed: its
        /// start is still ahead.
        public static bool RearmAfterAbort(bool official, bool clockRan)
        {
            return !(official && clockRan);
        }

        /// What the runner's abort did (RunTimer.AbortByRunner, T-0647):
        /// armed again when it may be (`rearm`, RearmAfterAbort); else an
        /// official run's clock that was running stopped (Ended), or there
        /// was nothing to stop - the run had finished or was aborted before
        /// (Over), so the runner is not told a run was aborted.
        public static AbortOutcome AfterAbort(bool rearm, bool wasRunning)
        {
            if (rearm) return AbortOutcome.Rearm;
            return wasRunning ? AbortOutcome.Ended : AbortOutcome.Over;
        }

        /// What the notice and the timer's Status say the next official run does (T-2209, I-1703): a new-game
        /// category's starts a new game; a run spot's starts at the spot again (its F7: RESTARTS THE RUN).
        public static string NextRunNotice(string segmentId)
        {
            return OwnRunData.IsNewGame(segmentId) ? "the next run starts a new game" : "the next run starts at the spot again";
        }

        /// `aborted`: a running clock was stopped; else there was no run to abort.
        public static string OverStatus(bool aborted, string segmentId)
        {
            return (aborted ? "Run aborted. " : "The run is over. ") +
                   (OwnRunData.IsNewGame(segmentId) ? "The next run starts with a new game." : "The next run starts at the spot again.");
        }

        /// Does the abort end the open run mode attempt (T-0694, author
        /// 2026-12-12: an official abort ends the timed run until the next
        /// new game)? Yes whenever it was not armed again (Ended, Over).
        public static bool AbortEndsAttempt(AbortOutcome outcome)
        {
            return outcome != AbortOutcome.Rearm;
        }

        /// Run mode has ended under a run mode run: dropped unless practice
        /// mode is on (the practice file loaded; then it is practice's from here).
        public static bool DropOnRunModeEnd(bool practiceOn, ArmSource source)
        {
            return source == ArmSource.RunMode && !practiceOn;
        }
    }
}
