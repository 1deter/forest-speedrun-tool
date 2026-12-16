namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Room for a panel drawn from the left of the HUD (the held 100%
    // missing list, T-0752 F5, run 45: the splits panel at the top right
    // covered its PASSENGERS block at 1366 and 1024). An element on screen
    // that starts in the right half bounds the panel's right edge. Pure.
    // ------------------------------------------------------------------
    public static class PanelRoom
    {
        /// Folds one element (x, w, h in HUD units) into `left`, the left
        /// edge to stay clear of (-1: none yet). Returns the new value.
        public static float Fold(float left, float hudWidth, float x, float w, float h)
        {
            if (w <= 0f || h <= 0f || x < hudWidth * 0.5f) return left;
            return left < 0f || x < left ? x : left;
        }
    }
}
