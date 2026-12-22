using System;
using System.Globalization;
using System.Text;
using BepInEx.Logging;
using ForestOverlay.Data;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // What the main thread asks of the memory while a run records, by part
    // of the recording (T-1238: on the PC collections came in the middle of
    // runs, and nobody could say whose garbage fills the heap). Dev build
    // only. One log line a run: when each collection came, the heap at both
    // ends, and with the allocation tracker counting (Debug views) the bytes
    // of each part; "the game and the rest" is everything outside the
    // recording: the overlay's other modules, and the recording's hooks in
    // the game's calls but for the sounds' (SoundWatch). Reads only.
    // ------------------------------------------------------------------
    public static class RunMemory
    {
        public const string Rest = "the game and the rest";   // as RunTimerModule.AskedByTheRest

        private static readonly StepBytes Parts = new StepBytes();
        private static readonly StringBuilder Collections = new StringBuilder();
        private static Attempt _run;
        private static bool _exact;
        private static int _gc, _count;
        private static float _from;
        private static long _heap, _collectedAt;

        /// Every frame, before the recording's own work: a run that began, a
        /// collection since the last frame, a run that is over.
        public static void Tick(Attempt run, float elapsed, ManualLogSource log)
        {
            if (!ReferenceEquals(run, _run))
            {
                End(log);
                if (run != null) Begin(run, elapsed);
                return;
            }
            if (run == null) return;
            Collected(elapsed);
            Mark(Rest);
        }

        private static void Collected(float at)
        {
            int gc = GC.CollectionCount(0);
            if (gc == _gc) return;
            Collections.Append(Collections.Length > 0 ? ", " : " at ").Append(at.ToString("0.0", CultureInfo.InvariantCulture)).Append(" s");
            if (Exact)
            {
                long now = AllocationTracker.MainBytesEver;
                Collections.Append(" (").Append(StepBytes.Mb(now - _collectedAt)).Append(_count == 0 ? " MB after the start)" : " MB after the last)");
                _collectedAt = now;
            }
            _count += gc - _gc;
            _gc = gc;
        }

        private static bool Exact { get { return _exact && AllocationTracker.Counting; } }

        private static void Begin(Attempt run, float elapsed)
        {
            _from = elapsed;
            _run = run;
            _exact = AllocationTracker.Counting;
            _gc = GC.CollectionCount(0);
            _count = 0;
            _heap = GC.GetTotalMemory(false);
            _collectedAt = AllocationTracker.MainBytesEver;
            Collections.Length = 0;
            Parts.Begin(_collectedAt);
        }

        /// What was asked for since the last mark was `part`'s.
        public static void Mark(string part)
        {
            if (_run != null && Exact) Parts.Mark(part, AllocationTracker.MainBytesEver);
        }

        /// The run is over (its finish is Game/FinishMemory's), or was left.
        public static void End(ManualLogSource log)
        {
            if (_run == null) return;
            Mark(Rest);
            Attempt run = _run;
            _run = null;
            // A run resumed from a checkpoint starts at that split's time.
            float over = run.Samples.Count > 0 ? run.Samples[run.Samples.Count - 1].T : _from;
            float seconds = over - _from;
            Collected(over);
            if (seconds < 1f) return;
            log.LogInfo("Run memory: " + seconds.ToString("0.0", CultureInfo.InvariantCulture) + " s, heap " + StepBytes.Mb(_heap) + " to " +
                        StepBytes.Mb(GC.GetTotalMemory(false)) + " of " + FinishMemory.HeapSize() + " MB, GC x" + _count + Collections +
                        (Exact ? "; " + (Parts.Total / 1024f / seconds).ToString("0", CultureInfo.InvariantCulture) + " KB/s, " + Parts.Describe() : "") + ".");
        }
    }
}
