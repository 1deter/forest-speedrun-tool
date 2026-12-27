namespace ForestOverlay.Data
{
    /// Whether a crate broken now stood whole at a capture (Game/CrateKeeper). Pure.
    public static class CrateRule
    {
        /// `mark`: the capture's (Data/TakenSpans), -1 for one of another world or an older file: a crate is not in the
        /// save, so every world is loaded with it whole. `gone`: its earlier breaks that a restore undid, or null.
        public static bool WholeAt(int mark, int broke, TakenSpans gone)
        {
            if (mark < 0 || broke < 0) return true;
            return mark < broke && (gone == null || !gone.Covers(mark));
        }
    }
}
