using System;
using ForestOverlay.Data;

namespace ForestOverlay.Core
{
    // The practice run's timer as run mode sees it (T-0466): run mode reads
    // it and listens to it through this, never through PracticeRunModule.
    public interface IRunTimer
    {
        /// The running timer in ms, -1 when none.
        long TimerMs();

        /// Every ms of load the timer ever counted.
        long TimedLoadMs();

        /// Run mode's own start (T-0539, a new game in the run file): arms
        /// `s` for run mode - the clock primed now, started by its start
        /// trigger - whatever practice mode says. False when `s` is not timed.
        bool ArmRunStart(Segment s, string cause);

        /// The Runs tab's picked category changed: a comparison from the
        /// board of another category ends (back to Best, with a note).
        void CategoryChanged(string categoryId);

        /// Called when a split is reached: the row and the time in seconds.
        Action<int, float> SplitReached { get; set; }

        /// Called when the timed run finishes. A callback, not an event,
        /// because the results panel needs the RunModeOutcome back (null =
        /// no attempt was open). Run mode is the only listener of this and
        /// of SplitReached.
        Func<Segment, float, RunModeOutcome> Finished { get; set; }
    }
}
