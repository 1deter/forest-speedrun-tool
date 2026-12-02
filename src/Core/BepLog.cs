using BepInEx.Logging;
using ForestOverlay.Data;

namespace ForestOverlay.Core
{
    // Adapts BepInEx's log to the data files' IDataLog.
    public sealed class BepLog : IDataLog
    {
        private readonly ManualLogSource _log;

        public BepLog(ManualLogSource log) { _log = log; }

        public void LogInfo(object message) { _log.LogInfo(message); } // log: Collection list, Locations, Segments, Shipped data, Collection list failed, Could not append location, Could not count attempts, Could not count the attempt, Could not keep the checkpoint practice segment, Could not keep the unfinished attempt, Could not list attempts, Could not read attempts for export, Could not read checkpoint practice segments, Could not read unfinished attempts, Could not save attempt, Could not save segments, Location load failed, Segment load failed
        public void LogWarning(object message) { _log.LogWarning(message); } // log: Collection list, Locations, Segments, Shipped data, Collection list failed, Could not append location, Could not count attempts, Could not count the attempt, Could not keep the checkpoint practice segment, Could not keep the unfinished attempt, Could not list attempts, Could not read attempts for export, Could not read checkpoint practice segments, Could not read unfinished attempts, Could not save attempt, Could not save segments, Location load failed, Segment load failed
    }
}
