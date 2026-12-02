namespace ForestOverlay.Data
{
    // The two log levels the pure data files use. The plugin passes a
    // Core/BepLog around its ManualLogSource; the data project itself has no
    // BepInEx reference (T-0477).
    public interface IDataLog
    {
        void LogInfo(object message);
        void LogWarning(object message);
    }
}
