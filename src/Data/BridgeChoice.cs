namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Which file registers the test bridge (T-0693; Dev build only). The
    // run file's Dev build carries the bridge so an official run can be
    // driven with it alone; the practice file's Dev build carries the same
    // bridge with the practice commands added (Modules/PracticeBridgeModule),
    // and then that one is registered instead - never two.
    // ------------------------------------------------------------------
    public static class BridgeChoice
    {
        public static bool RunFileRegistersBridge(bool practiceFileBringsBridge)
        {
            // A loaded Release practice file brings none: the run file's own then runs.
            return !practiceFileBringsBridge;
        }
    }
}
