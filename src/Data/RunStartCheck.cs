namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // How an attempt started, in run mode's words (T-0414): the start state
    // a run spot really loaded against the one it names (F4), and a run
    // started by hand - not from a category spot, flagged when practice
    // came before it (author, 2026-10-21, D3).
    // ------------------------------------------------------------------
    public static class RunStartCheck
    {
        /// The flag text when the loaded start state is not the one the
        /// spot names; null when they match or the spot names none.
        /// `loaded` is the SHA-256, `loadedLegacy` the old FNV-1a (T-0414
        /// D4), read only for a spot that names one that way.
        public static string StartStateFlag(string loaded, string loadedLegacy, string named)
        {
            if (string.IsNullOrEmpty(named) || loaded == named) return null;
            bool legacy = Segment.IsLegacyStateHash(named);
            if (legacy && loadedLegacy == named) return null;
            string shown = legacy ? loadedLegacy : loaded;
            return "the run spot's start state is not the one the spot names (loaded " +
                   (string.IsNullOrEmpty(shown) ? "none" : shown) + ", the spot names " + named + ")";
        }
    }
}
