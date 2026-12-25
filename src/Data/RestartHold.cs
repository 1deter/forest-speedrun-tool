namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The hold after a practice restart (T-0497, author 2026-11-28; only
    // when the wait would count - Wanted, T-0570): the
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

        /// The last run's finish card goes as the wait begins (T-1355): it would lie over
        /// the spot he asked for. Not after the auto-restart, which comes on its own
        /// 1.2 s after the finish: there the card stays until the next clock starts.
        public static bool ClosesCard(string cause)
        {
            return IsRestartCause(cause) && cause != "auto-restart";
        }

        /// An input ends the hold only once the clock runs (T-1389): the reading that starts
        /// it does not see an input in a frame with a placement, nor before the frame after an
        /// arming, and a key let go right then would leave him free with no clock.
        /// `clockWaits`: the clock is armed and starts on the first input.
        public static bool InputEnds(bool input, bool clockWaits)
        {
            return input && !clockWaits;
        }

        /// Whether a restart holds (T-0570, author 2026-12-09): only when
        /// the clock is running already (`clockRunning`: a checkpoint
        /// restore resumes it) or the segment's start is the first-input
        /// event (alone or in a '|' list) - then the wait would count.
        /// A start zone you walk into, an item, a hotkey or any other
        /// event starts the clock itself: no hold, no notice.
        public static bool Wanted(bool clockRunning, Trigger start)
        {
            if (clockRunning) return true;
            return start.Kind == TriggerKind.Event &&
                   TriggerEvaluator.EventMatches(start.EventName, TriggerParser.FirstInput);
        }

        /// Whether an arming primes the first input, so that a key already
        /// down starts the clock (T-1346): a placement. An edit of a spot that
        /// waits needs none, it is still primed. Not where the runner is on the move and the clock was
        /// just stopped or is resumed: an abort with a key held would start
        /// the next attempt at once, and so would an edit made during a run,
        /// which re-arms when it finishes. There the next new press starts it.
        public static bool PrimesFirstInput(string cause)
        {
            return cause != "abort" && cause != "reload" && cause != "checkpoints edited" && cause != "segment edit" &&
                   cause != "checkpoint restore" && cause != "checkpoint restore failed";
        }

        /// Seconds of a cursor on screen with no window or pause menu of
        /// ours or the game's open, after which the hold gives up: the
        /// reader cannot see input then (Cursor.visible stays true under
        /// the lock), and a hold nobody can release would trap the runner.
        public const float BlindLimit = 2f;

        /// What a hold frame does to the game's time scale (T-1179: the world
        /// waits with the player). `still`: we hold it at 0 now.
        public enum World { Leave, Stop, Release }

        /// `restoring`: a restore is still placing things (its waits are game
        /// time, so time must run); `pauseMenu`: the menu writes its own 0 and
        /// 1; a scale that is neither ours nor 1 is someone else's (a
        /// cutscene's fast-forward) and is left.
        public static World WorldStep(bool wanted, bool restoring, bool pauseMenu, bool still, float scale)
        {
            if (!wanted) return still ? World.Release : World.Leave;
            if (restoring) return still ? World.Release : World.Leave;
            if (pauseMenu) return World.Leave;
            if (still) return scale != 0f ? World.Stop : World.Leave;
            return scale == 1f ? World.Stop : World.Leave;
        }

        /// Nothing may hurt a held player until the world stands (T-2513): enemies the restore placed
        /// beside him attack in that time. Not in the frame the hold ends, nor once nothing moves.
        public static bool KeepsHarmOff(bool holding, bool worldStill) { return holding && !worldStill; }

        /// What he reads now is not his own: a replay plays over the wait and the game heals him
        /// meanwhile (T-1363), or a restore has yet to set it.
        public static bool HealthNotHis(bool watching, bool restoring) { return watching || restoring; }

        /// The health a held runner keeps (T-1271): the highest seen since the restore gave him
        /// his own back; nothing is kept (-1) while the restore still runs, whose health it is to
        /// set. A reading at or under 0 is a hit that would have killed, never his own: not kept.
        public static float KeptHealth(float kept, float now, bool restoring)
        {
            if (restoring) return -1f;
            if (now <= 0f) return kept;
            return now > kept ? now : kept;
        }

        /// The scale to write when the world is let go, or -1 for none: under
        /// the pause menu the 0 is the menu's, and closing it writes 1.
        public static float ReleaseScale(bool pauseMenu, float scale)
        {
            return scale == 0f && !pauseMenu ? 1f : -1f;
        }

        private float _blind;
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
            _blind = 0f;
            if (!readerAvailable) { _waiting = false; LastEnd = EndReason.NoReader; return false; }
            _waiting = true;
            LastEnd = EndReason.None;
            return true;
        }

        /// Once a frame. Returns true on the frame the hold ends.
        public bool Update(bool inputNow, bool died, bool left, bool readerAvailable)
        {
            return Update(inputNow, died, left, readerAvailable, false, 0f);
        }

        /// `blind`: the reader cannot see input right now although nothing
        /// explains it (a cursor on screen, no window, no pause menu). More
        /// than BlindLimit seconds of that in a row ends the hold as NoReader.
        public bool Update(bool inputNow, bool died, bool left, bool readerAvailable, bool blind, float dt)
        {
            _releasedThisFrame = false;
            if (!_waiting) return false;
            _blind = blind ? _blind + dt : 0f;
            EndReason why = EndReason.None;
            if (left) why = EndReason.Left;
            else if (died) why = EndReason.Died;
            else if (!readerAvailable || _blind > BlindLimit) why = EndReason.NoReader;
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
        /// the frame the hold ended. The release frame is consumed here, not
        /// in Update: the module stops calling Update once the hold is over,
        /// so a flag only Update cleared stood the clock for good (T-0502).
        public float ClockDt(float dt)
        {
            if (_waiting) return 0f;
            if (_releasedThisFrame) { _releasedThisFrame = false; return 0f; }
            return dt;
        }
    }
}
