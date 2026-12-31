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
        /// trigger - whatever practice mode says. `startNow` (a category
        /// whose clock starts at control, T-0536): the clock runs from this
        /// call. False when `s` is not timed.
        bool ArmRunStart(Segment s, string cause, bool startNow);

        /// A reload on death (the save's, or a spot's) ends the open timed
        /// attempt: kept as an unfinished one, the spot armed again
        /// (T-0558, author 2026-12-12). Also an official attempt's death,
        /// reset or title screen (T-1561), whose clock is not armed again.
        /// False when no attempt was running.
        bool EndAttemptForReload(string cause);

        /// The Runs tab's picked category changed: a comparison from the
        /// board of another category ends (back to Best, with a note).
        void CategoryChanged(string categoryId);

        /// An official run's mark (T-0644, Data/RunMarks) goes into the
        /// attempt the recorder is keeping, for its .run file.
        void RecordMark(RunMark mark);

        /// Called in the finishing frame while the clock still runs, before the
        /// attempt is saved: run mode takes that frame's events (the end
        /// event's mark) with the running timer (T-0644).
        Action BeforeFinish { get; set; }

        /// Asked first of all in the finishing frame: the seconds the run
        /// really ended at when that was before now (co-op's n/n), NaN = now.
        Func<float> EndTime { get; set; }

        /// Called when a split is reached: the row and the time in seconds.
        Action<int, float> SplitReached { get; set; }

        /// Called when the runner's abort ended an official run for good
        /// (RunTiming.AbortEndsAttempt, T-0694): the open attempt ends with
        /// it, as a finish ends it, so the next new game can start.
        Action<string> Aborted { get; set; }

        /// Called when the timed run finishes. A callback, not an event,
        /// because the results panel needs the RunModeOutcome back (null =
        /// no attempt was open). Run mode is the only listener of this and
        /// of SplitReached.
        Func<Segment, float, RunModeOutcome> Finished { get; set; }
    }
}
