namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The allocation tracker (Game/AllocationTracker) is in the Dev build
    // only (T-0472, ForestOverlay.csproj DevSources). Shipped code that
    // reads its exact counts when it counts - the Perf line, the module
    // measurement, a restore's garbage line - reads them here: the Dev
    // build forwards, a release build has no tracker and never counts.
    // ------------------------------------------------------------------
    public static class AllocSeam
    {
        /// Whether the tracker counts now (never in a release build).
        public static bool Counting
        {
#if DEV
            get { return AllocationTracker.Counting; }
#else
            get { return false; }
#endif
        }

        /// The main thread's bytes since the tracker started this stretch.
        public static long MainBytes
        {
#if DEV
            get { return AllocationTracker.MainBytes; }
#else
            get { return 0; }
#endif
        }

        /// The main thread's bytes since the tracker was first installed.
        public static long MainBytesEver
        {
#if DEV
            get { return AllocationTracker.MainBytesEver; }
#else
            get { return 0; }
#endif
        }
    }
}
