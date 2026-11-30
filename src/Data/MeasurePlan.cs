namespace ForestOverlay.Data
{
    /// What the host measures per module this frame (T-0460). The Diagnostics
    /// switch turns the timing and heap counting on; the allocation tracker,
    /// opt-in, needs the per-module path for its exact bytes whatever the switch.
    public static class MeasurePlan
    {
        public static bool PerModule(bool measureSwitch, bool trackerCounting)
        {
            return measureSwitch || trackerCounting;
        }

        /// Slow tick lines and the heap "most:" list belong to the switch alone.
        public static bool Reports(bool measureSwitch)
        {
            return measureSwitch;
        }
    }
}
