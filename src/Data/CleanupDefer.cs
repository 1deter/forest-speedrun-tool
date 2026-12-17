namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Which of a save load's forced clean-ups run (Game/LoadCleanups,
    // T-0794). The contract: skip all but the last of each kind. Inside a
    // save load, before the flush point (the start of the activation's
    // 0.5 s wait, the load's last stretch):
    //   - every forced GC.Collect is held back;
    //   - the first asset sweep runs (its AsyncOperation is what a held-back
    //     sweep hands its caller), later ones are held back.
    // At the flush point the held-back kinds run once each: one sweep and
    // one collection after all the load's earlier work, still inside the
    // load. After it (and outside a save load: a new game, a Quick load,
    // play) every call is the game's own. A load that ends with no flush
    // point (a game mode with no 0.5 s wait) flushes at its end. Pure:
    // tested.
    // ------------------------------------------------------------------
    public sealed class CleanupDefer
    {
        public bool Flushed { get; private set; }
        public bool PendingGc { get; private set; }
        public bool PendingSweep { get; private set; }
        public int HeldGc { get; private set; }
        public int HeldSweep { get; private set; }

        /// True: run the call now. haveSweep = a sweep already ran in this
        /// load (its operation can stand in for a held-back one).
        public bool OnCall(bool sweep, bool saveLoad, bool haveSweep)
        {
            if (!saveLoad || Flushed) return true;
            if (sweep)
            {
                if (!haveSweep) return true;
                PendingSweep = true;
                HeldSweep++;
                return false;
            }
            PendingGc = true;
            HeldGc++;
            return false;
        }

        /// The flush point: which held-back kinds to run now (once each).
        public void Flush(out bool gc, out bool sweep)
        {
            gc = !Flushed && PendingGc;
            sweep = !Flushed && PendingSweep;
            PendingGc = false;
            PendingSweep = false;
            Flushed = true;
        }

        public void Reset()
        {
            Flushed = false;
            PendingGc = false;
            PendingSweep = false;
            HeldGc = 0;
            HeldSweep = 0;
        }
    }
}
