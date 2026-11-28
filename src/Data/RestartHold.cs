namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The hold after a practice restart (T-0497, author 2026-11-28): the
    // run clock stands and the player is held in place until the runner's
    // first gameplay input, so a segmented run's time does not count the
    // wait between the restore and the first move.
    //
    //   Idle -> Begin -> Waiting -> input / death / left / no reader -> Idle
    //
    // Pure state; the module feeds it each frame. A hold must always end:
    // with no input reader it never starts, a death or leaving the segment
    // ends it, and nothing but a real input releases it otherwise (a pause
    // menu or the window open shows a cursor: the reader says "no input").
    //
    // The clock: ClockDt gives 0 for every frame of the hold INCLUDING the
    // frame of the input, so the clock resumes from exactly the restored
    // time (a checkpoint's) or zero (the start) and counts from the next
    // frame on.
    // ------------------------------------------------------------------
    public sealed class RestartHold
    {
        public enum EndReason { None, Input, Died, Left, NoReader, Cancelled }

        /// The placement causes that are restarts (PracticeModule.Restart,
        /// the auto-restart); a Go and a plain arming are not.
        public static bool IsRestartCause(string cause)
        {
            return cause == "start-state restore" || cause == "F7 restart" ||
                   cause == "keep loaded restart" || cause == "auto-restart";
        }

        private bool _waiting;
        private bool _releasedThisFrame;

        /// Why the last hold ended (None until one has).
        public EndReason LastEnd { get; private set; }

        /// True while the player is held and the clock stands.
        public bool Holding { get { return _waiting; } }

        /// Starts a hold. Refused (false, nothing held) when the input
        /// reader is not available - a hold nobody can release.
        public bool Begin(bool readerAvailable)
        {
            _releasedThisFrame = false;
            if (!readerAvailable) { _waiting = false; LastEnd = EndReason.NoReader; return false; }
            _waiting = true;
            LastEnd = EndReason.None;
            return true;
        }

        /// Once a frame. Returns true on the frame the hold ends.
        public bool Update(bool inputNow, bool died, bool left, bool readerAvailable)
        {
            _releasedThisFrame = false;
            if (!_waiting) return false;
            EndReason why = EndReason.None;
            if (left) why = EndReason.Left;
            else if (died) why = EndReason.Died;
            else if (!readerAvailable) why = EndReason.NoReader;
            else if (inputNow) why = EndReason.Input;
            if (why == EndReason.None) return false;
            End(why);
            return true;
        }

        /// A new restart, a mode change: drop the hold without a reason to log.
        public void Cancel()
        {
            _releasedThisFrame = false;
            if (_waiting) End(EndReason.Cancelled);
        }

        private void End(EndReason why)
        {
            _waiting = false;
            _releasedThisFrame = true;
            LastEnd = why;
        }

        /// The frame's delta time for the run clock: 0 while held and on
        /// the frame the hold ended.
        public float ClockDt(float dt)
        {
            return _waiting || _releasedThisFrame ? 0f : dt;
        }
    }
}
