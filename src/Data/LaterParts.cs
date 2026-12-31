namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Work in parts that a finish puts off (T-2205: the ghost's figure set up
    // for its new comparison): when it may begin, and which part comes next.
    // All at once is the same parts in the same order. Pure.
    // ------------------------------------------------------------------
    public sealed class LaterParts
    {
        /// Seconds after the finish; the send of a run begins a second after it.
        public const float After = 1.5f;

        private int _next, _count;
        private float _from;

        /// Parts are left.
        public bool Left { get { return _next < _count; } }

        /// A finish: nothing before the wait is over, then a part a frame. Until Now().
        public bool Waits { get; private set; }

        public void Begin(int count) { _next = 0; _count = count; }
        public void Drop() { _next = _count = 0; }

        /// The next part's number. It counts as done whatever becomes of it: a part that fails is not tried for ever.
        public int Take() { return Left ? _next++ : -1; }

        /// The part just taken is not done: Take gives it once more.
        public void Again() { if (_next > 0) _next--; }

        public void Wait(float now) { Waits = true; _from = now + After; }
        public bool Due(float now) { return !Waits || now >= _from; }
        public void Now() { Waits = false; }
    }
}
