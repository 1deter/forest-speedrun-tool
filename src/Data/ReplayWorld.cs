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

        /// The side of a cave door its walk began on: in through it = the surface, out = the cave.
        public static CaveState BeforeDoor(bool goingIn, string cave) { return new CaveState(!goingIn, cave); }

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

    /// What WATCH does first.
    public enum WatchStart
    {
        Restore,          // the spot's start first; from the title screen that loads the game
        AsItIs,           // no start to restore: play in the world as it is
        LoadAGameFirst,   // no start to restore and no world: refused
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
    public sealed class ReplayWorld
    {
        /// A captured-areas line that says the lab was loaded: what
        /// EndgameLoader.EnsureLoaded takes (Data/CapturedAreas reads it).
        public const string LabAreas = "| scenes: " + CapturedAreas.StreamingScene;

        // Where the last call left off, so a frame reads only the events
        // since: the scan starts over only for a seek back, another track
        // or another start.
        private IList<RunEvent> _events;
        private int _next;
        private float _at;
        private CaveState _start, _cave;
        private bool _lab;

        /// `canRestore`: the run's spot has a start state a replay can
        /// restore; `atTitle`: no world is loaded (T-0974).
        public static WatchStart StartFor(bool canRestore, bool atTitle)
        {
            if (canRestore) return WatchStart.Restore;
            return atTitle ? WatchStart.LoadAGameFirst : WatchStart.AsItIs;
        }

        /// The cave state a run began in, for a WATCH that has no start
        /// state to restore (tester-1, 2026-12-22: a cave run watched from
        /// the surface played under the open sky). `spotCave` the spot's
        /// cave ("" = surface or not known), `events` the run's track,
        /// `startsUnderGround` its first position lies under the terrain.
        /// The spot's cave first; else a run whose first cave event leaves
        /// a cave began in that one; else under the ground = in a cave the
        /// label does not name.
        public static CaveState StartOf(string spotCave, IList<RunEvent> events, bool startsUnderGround)
        {
            if (!string.IsNullOrEmpty(spotCave)) return new CaveState(true, spotCave);
            if (events != null)
            {
                for (int i = 0; i < events.Count; i++)
                {
                    RunEvent e = events[i];
                    if (e.Kind == EventNames.CaveExit) return new CaveState(true, EventNames.CaveIdOf(e.Detail) ?? "");
                    if (e.Kind == EventNames.CaveEnter) break;
                }
            }
            return startsUnderGround ? new CaveState(true, "") : CaveState.Surface;
        }

        /// The runner must be moved for a run that began in `start` while
        /// the world is `now`: another side of the ground, or another
        /// numbered cave. A start in a cave with no number fits any cave
        /// (a recording made inside a cave, with no spot: checker).
        public static bool MoveFor(CaveState start, CaveState now)
        {
            if (start.InCave != now.InCave) return true;
            return start.InCave && !string.IsNullOrEmpty(start.Cave) && !start.Same(now);
        }

        /// A restore begins while a WATCH's start is still loading: the WATCH is dropped when the
        /// restore is not its own (I-0379). `begun`: the restores begun now; `asked`: that count
        /// once the WATCH had asked for its own; `own`: it is asking right now.
        public static bool DropsLoad(bool loading, bool own, int begun, int asked)
        {
            return loading && !own && begun != asked;
        }

        /// The run has entered the endgame by the time last asked for: the
        /// lab is needed.
        public bool LabNeeded { get { return _lab; } }

        /// Events read by the last call to At (the tests check the cursor).
        public int Read { get; private set; }

        /// The cave state at time `t`: `start` (the world's at time 0) moved
        /// on by every cave-enter / cave-exit up to then. An entry into a
        /// cave the label does not name changes nothing.
        public CaveState At(IList<RunEvent> events, float t, CaveState start)
        {
            if (!ReferenceEquals(events, _events) || t < _at || !start.Same(_start))
            {
                _events = events;
                _start = _cave = start;
                _lab = false;
                _next = 0;
            }
            _at = t;
            Read = 0;
            if (events == null) return _cave;
            for (; _next < events.Count; _next++)   // time order
            {
                RunEvent e = events[_next];
                if (e.T > t) break;
                Read++;
                if (e.Kind == EventNames.CaveExit) _cave = CaveState.Surface;
                else if (e.Kind == EventNames.CaveEnter)
                {
                    string id = EventNames.CaveIdOf(e.Detail);
                    if (id != null) _cave = new CaveState(true, id);
                }
                else if (e.Kind == RunAudit.Endgame && e.Detail == BusEvents.EndgameEnteredText) _lab = true;
            }
            return _cave;
        }
    }
}
