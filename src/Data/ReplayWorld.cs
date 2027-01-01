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
        private float _since;   // the run's time the cave state came on, or long ago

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

        /// The cave state at the run's time 0: `world` (its start state's, or StartOf) unless the run itself
        /// says otherwise: its clock can start in a cave the start state is outside of (T-2267).
        public static CaveState Began(Attempt run, CaveState world)
        {
            if (run == null || !run.BeganKnown) return world;
            CaveState own = new CaveState(run.BeganInCave, EventNames.CaveIdOf(run.BeganCave) ?? "");
            // Both in one: a number says more than none.
            return own.InCave && world.InCave && own.Cave.Length == 0 ? world : own;
        }

        /// Where a first death captures the runner: Cave 2, all seven of the game's places the same
        /// (game-notes *Deaths*; IL: PlayerStats.KillPlayer).
        public const string CaptureCave = "cave02";
        private static readonly Vector3 CapturePlace = new Vector3(-692.3f, 110.4f, 1110.9f);
        private const float CaptureNear = 40f;      // metres from it: the runner hangs some 15 off, and samples are apart
        private const float CaptureJump = 30f;      // metres between two samples: no runner moves so far
        private const float CaptureWithin = 120f;   // seconds from the death to waking up

        /// The track of a run whose first death captured the runner, with the cave entry that
        /// runs from before T-2297 do not have: then the first cave event is the walk out, and the
        /// run was shown as if it had begun in that cave. The capture is told by the jump to its
        /// place after a death. `events` itself when there is nothing to add, also for a run that began
        /// under the ground (`startsUnderGround`) with no cave event before the death: its cave is not
        /// known, and Cave 2 itself gives no entry.
        public static IList<RunEvent> WithCapture(IList<RunEvent> events, IList<RunSample> samples, bool startsUnderGround)
        {
            if (events == null || samples == null) return events;
            bool known = !startsUnderGround;
            for (int i = 0; i < events.Count; i++)
            {
                if (IsCave(events[i])) known = true;
                if (events[i].Kind != RunAudit.Death) continue;
                int next = i + 1;
                while (next < events.Count && !IsCave(events[next]) && events[next].Kind != RunAudit.Death) next++;
                float until = events[i].T + CaptureWithin;
                if (next < events.Count) until = Math.Min(until, events[next].T);
                int at = Captured(samples, events[i].T, until);
                if (at < 0) continue;
                // Recorded with it: in the same moment, the track has the entry.
                if (!known || (next < events.Count && events[next].Kind == EventNames.CaveEnter)) return events;
                RunEvent e = new RunEvent();
                e.T = samples[at].T;
                e.P = samples[at].P;
                e.Kind = EventNames.CaveEnter;
                e.Detail = EventNames.CaveLabels[Array.IndexOf(EventNames.Caves, CaptureCave)];
                List<RunEvent> all = new List<RunEvent>(events);
                int to = i + 1;
                while (to < next && all[to].T <= e.T) to++;
                all.Insert(to, e);
                return all;   // the game captures once; the next death is a real one
            }
            return events;
        }

        private static bool IsCave(RunEvent e) { return e.Kind == EventNames.CaveEnter || e.Kind == EventNames.CaveExit; }

        // The first sample after a jump to the place of the capture; -1 for none.
        private static int Captured(IList<RunSample> samples, float from, float to)
        {
            for (int i = 1; i < samples.Count && samples[i].T <= to; i++)
                if (samples[i].T >= from && (samples[i].P - samples[i - 1].P).sqrMagnitude > CaptureJump * CaptureJump &&
                    (samples[i].P - CapturePlace).sqrMagnitude < CaptureNear * CaptureNear) return i;
            return -1;
        }

        /// The caves have to follow the run: it goes into one or out of one.
        public static bool ChangesCave(IList<RunEvent> events)
        {
            for (int i = 0; events != null && i < events.Count; i++) if (IsCave(events[i])) return true;
            return false;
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

        /// Seconds a Full load holds the player at the start once the game is in. 1 s: the endgame's own trigger
        /// starts its load half a second in. A start left at once (WATCH cancelled while it loaded, their own
        /// game kept) that is not in the endgame (`lab`) is held only until the game has asked for its cannibal
        /// families and was refused (`asked`: 0.2 to 0.9 s in, once a load): the player stands there with empty
        /// hands until their game is back (T-2515). Asked later, that setup would send their own game's away.
        public static float StartHold(bool unwanted, bool lab, bool asked)
        {
            return unwanted && !lab && asked ? 0.3f : 1f;
        }

        /// What a Go, a Go to, noclip or a restart does first when the watcher's own game may have to come
        /// back from a replay (T-2511).
        public enum BeforeMove
        {
            GoOn,
            Wait,       // it is coming back now: this goes on after it
            GiveBack,   // the replay ends, their game is loaded, then this goes on
        }

        /// `giving`: it is being loaded back. `on`: a replay (or its wait for a cave) that kept a place in this
        /// game. `kept`: their game was captured and a start loaded over it. `loads`: the move is a restart that
        /// loads its own start, which replaces the player on purpose.
        public static BeforeMove MoveStep(bool giving, bool on, bool kept, bool loads)
        {
            if (giving) return BeforeMove.Wait;
            return on && kept && !loads ? BeforeMove.GiveBack : BeforeMove.GoOn;
        }

        /// WATCH captures the watcher's game before it loads the start: only while the game is still theirs.
        /// After one start is loaded (a replay that follows another) a capture would keep that start's.
        public static bool CapturesFirst(bool wanted, bool fromTitle, bool kept, bool startLoaded)
        {
            return wanted && !fromTitle && !kept && !startLoaded;
        }

        /// The run has entered the endgame by the time last asked for: the
        /// lab is needed.
        public bool LabNeeded { get { return _lab; } }

        /// The game's light fades to a cave's in its own time. A replay paused 1.5 s after a jump into one stood at
        /// 16 of 255 where the run was at 6; 5 s on it was at 6 as well (live, 2026-12-30).
        public const float FadeFor = 6f;
        private const float LongAgo = -1000f;
        private const float FadeSlack = 0.1f;   // frames: the replay's clock and the game's are read apart

        private bool _dark;     // the world's cave state is on
        private float _faded;   // seconds of game time it has had since, FadeFor at most

        /// Seconds of game time the cave's light has had to fade.
        public float Faded { get { return _faded; } }

        /// A replay begins, `inCave` or not. `had`: the seconds a cave's light had had in the world just before, 0 on
        /// the surface or at the title: put into a cave from there it still fades (T-2269).
        public void LightBegins(bool inCave, float had)
        {
            _dark = inCave && had > 0f;
            _faded = _dark ? Math.Min(FadeFor, had) : 0f;
        }

        /// Every frame after At, with the frame's game time: the light is behind where the run had it, by what
        /// the run itself had had since it went in. A replay that stands lets the game's time run on for it (T-2268), fast (T-2874).
        public bool LightBehind(float gameTime)
        {
            bool was = _dark;
            _dark = _cave.InCave;
            if (!_dark || !was) _faded = 0f;   // the switch's own frame counts for nothing
            else _faded = Math.Min(FadeFor, _faded + gameTime);
            return _dark && Math.Min(FadeFor, _at - _since) - _faded > FadeSlack;
        }

        /// Events read by the last call to At (the tests check the cursor).
        public int Read { get; private set; }

        /// The cave state at time `t`: `start` (the world's at time 0) moved
        /// on by every cave-enter / cave-exit up to then. An entry into a
        /// cave the label does not know changes nothing, one that says
        /// so (CaveNoNumber) does.
        public CaveState At(IList<RunEvent> events, float t, CaveState start)
        {
            if (!ReferenceEquals(events, _events) || t < _at || !start.Same(_start))
            {
                _events = events;
                _start = _cave = start;
                _lab = false;
                _next = 0;
                _since = LongAgo;
            }
            _at = t;
            Read = 0;
            if (events == null) return _cave;
            for (; _next < events.Count; _next++)   // time order
            {
                RunEvent e = events[_next];
                if (e.T > t) break;
                Read++;
                bool was = _cave.InCave;
                if (e.Kind == EventNames.CaveExit) _cave = CaveState.Surface;
                else if (e.Kind == EventNames.CaveEnter)
                {
                    string id = EventNames.CaveIdOf(e.Detail);
                    if (id != null || e.Detail == EventNames.CaveNoNumber) _cave = new CaveState(true, id ?? "");
                }
                else if (e.Kind == RunAudit.Endgame && e.Detail == BusEvents.EndgameEnteredText) _lab = true;
                if (_cave.InCave && !was) _since = e.T;
            }
            return _cave;
        }
    }
}
