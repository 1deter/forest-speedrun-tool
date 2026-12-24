namespace ForestOverlay.Data
{
    /// Two asset sweeps asked for a moment apart, done by the later one
    /// (T-2090): while another is still queued the first waits for it, and is
    /// owed until a sweep starts. The other may never come (cancelled, its
    /// object gone): then the owed one is due. Pure: the caller says what is
    /// queued.
    public sealed class SweepTurn
    {
        public bool Owed { get; private set; }

        /// A sweep's turn has come. True = leave it out, another follows.
        public bool Waits(bool anotherQueued)
        {
            if (anotherQueued) Owed = true;
            return anotherQueued;
        }

        /// A sweep started or was merged into one whose walk is still ahead.
        public void Swept() { Owed = false; }

        /// Asked every frame: true once, when an owed sweep must run by itself.
        public bool Due(bool anyQueued)
        {
            if (!Owed || anyQueued) return false;
            Owed = false;
            return true;
        }
    }
}
