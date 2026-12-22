using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    /// The game's cave state: in a cave or not, and which one ("" = none, or
    /// a cave the game gives no number).
    public struct CaveState
    {
        public readonly bool InCave;
        public readonly string Cave;

        public CaveState(bool inCave, string cave)
        {
            InCave = inCave;
            Cave = inCave ? cave ?? "" : "";
        }

        public static CaveState Surface { get { return new CaveState(false, ""); } }

        public bool Same(CaveState other)
        {
            return InCave == other.InCave && string.Equals(Cave ?? "", other.Cave ?? "", StringComparison.Ordinal);
        }

        public string Describe()
        {
            if (!InCave) return "surface";
            return string.IsNullOrEmpty(Cave) ? "in a cave" : "in " + Cave;
        }
    }

    // ------------------------------------------------------------------
    // What the world around a replay should be at a time (T-0975), read
    // from the run's event track (`e|` lines). Pure: tested in
    // ReplayWorldTests.
    //
    // The recorded time of a cave entry is the moment the game's current
    // cave changes (the Take press at a door); the game's own lighting
    // switch follows ~2.5 s later, on the entry animation. The replay
    // switches at the event's time, which is close enough.
    // ------------------------------------------------------------------
    public static class ReplayWorld
    {
        /// A captured-areas line that says the lab was loaded: what
        /// EndgameLoader.EnsureLoaded takes (Data/CapturedAreas reads it).
        public const string LabAreas = "| scenes: " + CapturedAreas.StreamingScene;

        /// The cave state at time `t`: `start` (the world's at time 0) moved
        /// on by every cave-enter / cave-exit up to then. An entry into a
        /// cave the label does not name changes nothing.
        public static CaveState CaveAt(IList<RunEvent> events, float t, CaveState start)
        {
            CaveState state = start;
            if (events == null) return state;
            for (int i = 0; i < events.Count; i++)   // time order
            {
                RunEvent e = events[i];
                if (e.T > t) break;
                if (e.Kind == EventNames.CaveExit) state = CaveState.Surface;
                else if (e.Kind == EventNames.CaveEnter)
                {
                    string id = EventNames.CaveIdOf(e.Detail);
                    if (id != null) state = new CaveState(true, id);
                }
            }
            return state;
        }

        /// The run has entered the endgame by time `t`: the lab is needed.
        public static bool LabNeededBy(IList<RunEvent> events, float t)
        {
            if (events == null) return false;
            for (int i = 0; i < events.Count; i++)
            {
                RunEvent e = events[i];
                if (e.T > t) break;
                if (e.Kind == RunAudit.Endgame && e.Detail == BusEvents.EndgameEnteredText) return true;
            }
            return false;
        }
    }
}
