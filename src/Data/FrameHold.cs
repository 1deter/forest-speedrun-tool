namespace ForestOverlay.Data
{
    /// Something held for as long as it is asked for every frame (DeathModule's
    /// no damage in noclip, a replay, a load and a held start). A frame stamp, not a flag: every way out,
    /// a fault in the module that asks included, lets it lapse. Any number of
    /// askers share one.
    public struct FrameHold
    {
        /// Frames a stamp still counts after: the asker may tick after the one that applies it.
        public const int Lapse = 2;

        private int _frame;
        private bool _asked;

        public void Ask(int frame) { _frame = frame; _asked = true; }

        public bool Held(int frame) { return _asked && frame - _frame <= Lapse; }
    }
}
