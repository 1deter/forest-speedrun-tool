using System;
using System.Collections.Generic;
using UnityEngine;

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

        /// Where a first death captures the runner (IL: PlayerStats.KillPlayer).
        public const string CaptureCave = "cave02";
        private const float CaptureJump = 30f;      // metres between two samples: no runner moves so far
        private const float CaptureWithin = 120f;   // seconds from the death to waking up

        /// The track of a run whose first death captured the runner, with the cave entry that
        /// runs from before T-2297 do not have: then the first cave event is the walk out, and the
        /// run was shown as if it had begun in that cave. The capture is told by the jump after a
        /// death, that ends under the ground (`underGround`) or in the cave the runner next leaves.
        /// `events` itself when there is nothing to add.
        public static IList<RunEvent> WithCapture(IList<RunEvent> events, IList<RunSample> samples, Predicate<Vector3> underGround)
        {
            if (events == null || samples == null) return events;
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].Kind != RunAudit.Death) continue;
                float died = events[i].T;
                int next = i + 1;
                while (next < events.Count && events[next].Kind != EventNames.CaveEnter && events[next].Kind != EventNames.CaveExit && events[next].Kind != RunAudit.Death) next++;
                float until = next < events.Count ? Math.Min(events[next].T, died + CaptureWithin) : died + CaptureWithin;
                int at = JumpBetween(samples, died, until);
                if (at < 0) continue;
                RunEvent then = next < events.Count ? events[next] : new RunEvent();
                bool leaves = then.Kind == EventNames.CaveExit;
                bool here = leaves ? EventNames.CaveIdOf(then.Detail) == CaptureCave
                                   : then.Kind != EventNames.CaveEnter && underGround != null && underGround(samples[at].P);
                if (!here) continue;
                RunEvent e = new RunEvent();
                e.T = samples[at].T;
                e.P = samples[at].P;
                e.Kind = EventNames.CaveEnter;
                e.Detail = EventNames.CaveLabels[Array.IndexOf(EventNames.Caves, CaptureCave)];
                List<RunEvent> all = new List<RunEvent>(events);
                int to = i + 1;
                while (to < all.Count && all[to].T <= e.T && to < next) to++;
                all.Insert(to, e);
                return all;   // the game captures once; the next death is a real one
            }
            return events;
        }

        // The first sample after a jump, from `from` to `to`; -1 for none. One before `from` may be its other side.
        private static int JumpBetween(IList<RunSample> samples, float from, float to)
        {
            for (int i = 1; i < samples.Count && samples[i].T <= to; i++)
                if (samples[i].T >= from && (samples[i].P - samples[i - 1].P).sqrMagnitude > CaptureJump * CaptureJump) return i;
            return -1;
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
