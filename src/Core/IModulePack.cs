namespace ForestOverlay.Core
{
    /// Where the practice file's modules go in the run file's module order
    /// (Plugin.BuildModules), so every hook runs in the order it did when
    /// both were one file (T-0474).
    public enum PackSlot
    {
        AfterCollectibles,  // debug views, practice, savestates, the inventory tools
        AfterRunResults,    // practice runs (after RunTimerModule, its listener)
        AfterDeathReload,   // Settings > DEATHS's practice half, QA and bridge (Dev), community
        AfterRunMode,       // TAS (Dev), map, paint, the Developer tab (Dev)
        AfterGameControls,  // the zone editor, the live link (Dev)
    }

    /// The practice file's entry (ForestOverlay.Practice.Pack): registers
    /// its modules at each slot through host.Register(kind, ...).
    public interface IModulePack
    {
        void Register(ModuleHost host, PackSlot slot);

        /// True when this build of the practice file registers the test bridge
        /// (its Dev build): the run file then leaves its own out (T-0693).
        bool BringsBridge { get; }
    }
}
