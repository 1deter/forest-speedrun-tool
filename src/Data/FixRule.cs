namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Whether one of the performance fixes (Game/PerfPatches) is on.
    // practiceOnly: only while the practice file is loaded, so never in an
    // official run (T-0816). loadTime: it changes how long a load holds the
    // player, so the runner's *Load times as in official runs* switches it
    // off (T-2210). Pure: tested.
    // ------------------------------------------------------------------
    public static class FixRule
    {
        public static bool On(bool switchedOn, bool practiceOnly, bool practiceLoaded, bool loadTime, bool gameLoads)
        {
            if (!switchedOn) return false;
            if (practiceOnly && !practiceLoaded) return false;
            return !(loadTime && gameLoads);
        }
    }
}
