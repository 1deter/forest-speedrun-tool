namespace ForestOverlay.Data
{
    /// The free timer (T-0749, author 2026-12-13): a manual timer for
    /// untimed play, for quick timings without a spot. The show / hide key
    /// steps it hidden -> running from 0 -> stopped -> hidden; its own keys
    /// (start / stop, reset, split, undo split) act on it directly. A timed
    /// run or spot hides it (the run's own timer has the key then).
    /// Real time: the caller adds unscaled seconds, so the game's own
    /// slow-downs do not slow it.
    public sealed class FreeTimer
    {
        public enum State { Hidden, Running, Stopped }

        /// The splits kept, the most recent ones (the oldest drops first).
        public const int MaxSplits = 8;

        public State Now { get; private set; }
        public float Elapsed { get { return (float)_elapsed; } }
        public int SplitCount { get; private set; }
        /// Grows on every change of the splits, so a view rebuilds its text only then.
        public int Revision { get; private set; }
        /// The number the first kept split had (1 until splits dropped off).
        public int FirstNumber { get; private set; }

        /// Summed as a double: a float rounds every frame's time, and past half
        /// an hour that alone puts the clock seconds to minutes off.
        private double _elapsed;
        private readonly float[] _splits = new float[MaxSplits];

        public FreeTimer() { FirstNumber = 1; }

        public bool Shown { get { return Now != State.Hidden; } }
        public bool Running { get { return Now == State.Running; } }

        public void Tick(float seconds)
        {
            if (Now == State.Running && seconds > 0f) _elapsed += seconds;
        }

        /// The show / hide key: hidden -> running from 0 -> stopped -> hidden.
        public void Cycle()
        {
            if (Now == State.Hidden) StartFresh();
            else if (Now == State.Running) Now = State.Stopped;
            else Reset();
        }

        /// Start / stop: a stopped timer goes on from where it stopped.
        public void StartStop()
        {
            if (Now == State.Hidden) StartFresh();
            else Now = Now == State.Running ? State.Stopped : State.Running;
        }

        /// Cleared and hidden.
        public void Reset()
        {
            Now = State.Hidden;
            _elapsed = 0;
            if (SplitCount > 0 || FirstNumber != 1) Revision++;
            SplitCount = 0;
            FirstNumber = 1;
        }

        /// A split at the time now; only while it runs. False when nothing was split.
        public bool Split()
        {
            if (Now != State.Running) return false;
            if (SplitCount < MaxSplits) _splits[SplitCount++] = Elapsed;
            else
            {
                for (int i = 1; i < MaxSplits; i++) _splits[i - 1] = _splits[i];
                _splits[MaxSplits - 1] = Elapsed;
                FirstNumber++;
            }
            Revision++;
            return true;
        }

        /// The last split taken back. False when there was none.
        public bool UndoSplit()
        {
            if (SplitCount == 0) return false;
            SplitCount--;
            Revision++;
            return true;
        }

        /// Split i's time from the start (0 = the oldest kept).
        public float SplitAt(int i) { return _splits[i]; }

        /// Split i's segment: from the split before it (or the start).
        public float SegmentAt(int i) { return i == 0 && FirstNumber == 1 ? _splits[0] : i == 0 ? float.NaN : _splits[i] - _splits[i - 1]; }

        private void StartFresh()
        {
            Reset();
            Now = State.Running;
        }
    }
}
