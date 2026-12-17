namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Which logical processors the game keeps when a runner limits it to
    // fewer cores (T-0797; decisions.md *Answers 2026-12-17*): the first
    // `want` physical cores the process may use, one logical processor of
    // each (the lowest), so no two threads share a core's SMT siblings.
    // Measured on a 7800X3D (game-notes *Fewer cores, faster frames*):
    // 0x55 (4 cores, no siblings) 381-389 fps against 264-294 at 0xFFFF;
    // 0xFF (4 cores with their siblings) was slower than no limit.
    // Pure: tested. Core/ProcessCores reads the cores and applies it.
    // ------------------------------------------------------------------
    public static class CoreMask
    {
        public const int Cores = 4;

        /// The mask to set, or 0 when limiting would take nothing away:
        /// `cores` is each physical core's logical-processor mask (Windows'
        /// RelationProcessorCore entries, in order), `allowed` the
        /// process's mask now. Fewer than want + 1 usable cores -> 0.
        public static ulong Pick(ulong[] cores, ulong allowed, int want)
        {
            if (cores == null || want <= 0) return 0;
            ulong mask = 0;
            int taken = 0, usable = 0;
            for (int i = 0; i < cores.Length; i++)
            {
                ulong c = cores[i] & allowed;
                if (c == 0) continue;
                usable++;
                if (taken < want) { mask |= c & (~c + 1); taken++; }   // the lowest set bit
            }
            return usable > want ? mask : 0;
        }

        /// The number of physical cores the process may use.
        public static int Usable(ulong[] cores, ulong allowed)
        {
            if (cores == null) return 0;
            int n = 0;
            for (int i = 0; i < cores.Length; i++) if ((cores[i] & allowed) != 0) n++;
            return n;
        }
    }
}
