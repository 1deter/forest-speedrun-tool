using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Every building near the runner, read into the run as it is drawn
    // (T-1588; Data/SceneSet has why and the lines). It only reads, and a
    // reading has a price that does not grow with the base: a share of the
    // renderers thirty times a second, those of a building where something
    // just moved first. A sweep round the runner finds the buildings, also
    // in shares: one column of the ground (Data/SweepTiles) or so many of
    // what it met a reading, as all 50 m at once, with the names, cost up to 0.99 ms
    // in one reading (T-2891).
    //
    // What a building is: an object of its own whose name says so. Live
    // lists of 125 of the game's 129 kinds (tasks/notes/pc-2026-12-23f-tester2):
    // a finished one has "built" in its name, a blueprint begins with
    // "Ghost_"; the few that don't are listed (OtherNames).
    //
    // LOD_GroupToggle and LOD_SimpleToggle switch renderers by the
    // runner's distance. That is not a change of the building: a renderer that
    // is off is believed only while its level is the one drawn, and once it has stayed off
    // for a second (OffWait): the switch comes late, and in a replay the wall was gone until it had come.
    //
    // A skull on a wall, a path's stones have no collider, so no sweep meets
    // them (tasks/notes/pc-2026-12-23h-tester2: exactly those were missing):
    // what stood before the run is known by the names of the scene's roots, some at
    // each reading of its first seconds, what was put up just now is among the last of them.
    // ------------------------------------------------------------------
    public static class SceneWatch
    {
        // Readings a tick (0.005 ms per 100 of them, live), of them for what moves now, and how many may be read for the first time.
        private const int ReadATick = 500, HotATick = 350, FirstATick = 100, NewATick = 100;
        private const float SweepEvery = 1.5f, SweepReach = 50f, Followed = 90f;
        // What stood this much nearer than the reach at the last whole sweep was met by it. A sweep lasts a second or more, a raft sails meanwhile.
        private const float SweepEdge = 8f;
        private const int SweepATick = 80, MaxSweep = 256, MaxThick = 4096, NamedATick = 50;   // of one column; of a smallest one
        private const int AsksATick = 1, AsksFirst = 3;      // columns a reading; in a run's first sweep and after a jump
        private const float Jump = 15f;           // the runner was this much elsewhere one reading ago
        private const float HotFor = 1.5f, ListEveryHot = 0.25f;
        private const int MaxBones = 60, MaxSpare = 10000;
        private const float PosTol = 0.004f, TurnDot = 0.999996f, SizeTol = 0.004f, BoneTol = 0.01f;
        private const float Snap = 1.5f;          // further than this between two readings is no movement
        public const float LevelEdge = 6f;       // the game's switch comes 5 m late (game-notes, LOD_GroupToggle)
        private const float MadeFor = 1f, SameSpot = 0.0025f;
        private const float WatchFor = 600f, WatchEvery = 0.2f;
        private const int MaxWatched = 32, WatchedAtOnce = 2;
        private const float StillFor = 0.5f;
        private const int NamesATick = 40, LastRoots = 60;
        private const float MadeReach = 15f;
        // Off since v0.24.519's gate (T-2608): nine slow readings while a raft is rowed for v0.24.518's one, the cause unknown, and this was the
        // one new thing asked of the game there. Runs that hold foam still show it.
        private const bool TakesFoam = false;
        private const int MaxLateFoam = 40;       // a raft's own is a handful; splashes that come and go must not fill the run
        private const int MaxTold = 500;          // of a group whose levels some script draws side by side
        private const float ToldEvery = 0.2f;

        private sealed class Group
        {
            public Transform At;
            public readonly SceneGroup Of = new SceneGroup();
            public int Id = -1;
            public int Asked = -1, Level;         // -1: just between two
            public int Drawn = -1, Told;          // the level its meshes were last seen drawn in; how often that was written
            public float ToldT, Distance;
            public NoneWait None;
        }

        private sealed class Thing
        {
            public Transform Root;
            public SceneThing Kept;
            public readonly List<One> Ones = new List<One>();
            public readonly Dictionary<int, Group> Groups = new Dictionary<int, Group>();   // by their script
            public Vector3 P, WayP;              // now; where its way last had it
            public Quaternion R, WayR;
            public Matrix4x4 ToLocal;
            public int Posed = -1, Listed = -1, At;   // Listed: how many renderers it had; -1: not all looked at yet
            public int Waiting;                  // of those it had when it was found, not read yet
            public float LostT = -1f, CameT;     // when the first of its meshes went just now; since when those are there that this list finds
            public float Hot, Sails, ListNext, StillT;   // until when its pieces, or only its place, are read at every reading
            public int Shift;                    // counts the times it stood otherwise than before
            public bool Moving, Known;           // Known: its first list is whole
            public bool Floats;                  // has foam round it that is taken
            public int LateFoam;                 // of it, what came after its first list
        }

        private sealed class One
        {
            public Renderer R;
            public GameObject Go;
            public Transform At;
            public MeshFilter Filter;
            public SkinnedMeshRenderer Skin;
            public ParticleSystem Foam;
            public Transform[] Bones;
            public HungBone[] LastBones;
            public Quaternion[] Turns;    // of its bones, with LastBones
            public Thing In;
            public Group Group;
            public int Level, Piece, Mesh, Material, Look, Keys, Moves, Mark, Shift;   // Moves: its keys since it last lay still
            public bool First, Still, Read;
            public bool Lent;            // the distance can switch off its whole object, not its renderer alone
            public bool Off;             // its object was off since it was last drawn
            public Matrix4x4 World;
            public Vector3 P, S, Size, Middle;   // the last two of its mesh
            public int Slant;             // drawn slanted: the order of its sides (Data/SkewedPlace); 0 = square
            public Turn Turn;
            public float ReadT, KeyT, CameT;
            public OffWait Wait;

            public void Clear()
            {
                R = null; Go = null; At = null; Filter = null; Skin = null; Foam = null; Bones = null; LastBones = null; Turns = null; In = null; Group = null;
                Piece = -1; Look = Never; Keys = Moves = 0; Mesh = 0; Material = 0; Level = 0; First = false; Still = false; Read = false; Lent = Off = false; Wait = new OffWait(); KeyT = 0f;
            }
        }

        // Where a building went: a load can put it up again, and the sweep would meet it seconds late.
        private struct Went { public Vector3 P; public float At; }
        private struct Made { public Vector3 P; public float T, Until; public Transform Root, Ghost; public int Looks, Mark; public bool Placed, Outlined; }

        private const int Never = -2, Hidden = -1;

        /// While a timed run records.
        public static bool Recording;

        private static ManualLogSource _log;
        private static PlayerRef _player;
        private static bool _said, _failed;
        private static Type _toggle, _simple, _board;
        private static FieldInfo _ghostField;

        private static SceneSet _into;    // the running run's
        private static readonly List<Thing> Things = new List<Thing>();
        private static readonly Dictionary<int, One> Ones = new Dictionary<int, One>();
        private static readonly Stack<One> Spare = new Stack<One>();
        private static readonly HashSet<int> Roots = new HashSet<int>(), Asked = new HashSet<int>();
        private static readonly Dictionary<int, int> MeshOf = new Dictionary<int, int>();
        private static readonly Dictionary<long, int> LookOf = new Dictionary<long, int>();
        private static readonly Dictionary<string, int> LookNamed = new Dictionary<string, int>();
        private static readonly List<Made> MadeNow = new List<Made>();
        private static readonly List<Went> WentNow = new List<Went>();
        private static int _wentAt;
        private static float _wentNext, _load = -1f;   // _load: when all of them went at once
        private static readonly List<Renderer> Below = new List<Renderer>();
        private static readonly List<GameObject> Tops = new List<GameObject>();     // the scene's roots, their names being read
        private static readonly List<GameObject> Last = new List<GameObject>();
        private static readonly List<Transform> Named = new List<Transform>();      // the buildings among them no sweep has met
        private static int _topAt = -1;
        private static float _topsDue;            // after a load
        private static bool _begun, _warm;
        private static readonly Dictionary<Renderer, KeyValuePair<Group, int>> Levels = new Dictionary<Renderer, KeyValuePair<Group, int>>();
        private static readonly List<Transform> Lent = new List<Transform>();   // whole objects those scripts switch
        private static readonly Collider[] Sweep = new Collider[MaxSweep], Thick = new Collider[MaxThick], Hits = new Collider[128];
        private static readonly SweepTiles Tiles = new SweepTiles(SweepReach);
        private static bool _sweeping, _hurry;
        private static Collider[] _answer = Sweep;   // the one the last column was written to
        private static Vector3 _wasAt;
        private static int _namedAt = -1;         // of Named, the next this sweep looks at
        private static int _swept, _sweepAt, _tick, _next, _nextList, _first;
        private static int _hand;                 // the blueprint in the runner's hands, as last asked
        private static float _handNext;
        private static int _heldAsked = -1;
        private static Transform _heldOutline;
        private static int _filled, _met;         // colliders: of this sweep so far, of the last whole one
        private static bool _cut;                 // even a smallest column held more than an answer
        private static float _sweepNext, _lastT;
        private static Vector3 _sweepFrom, _knownFrom;
        private static float _knownReach;         // what stands this near to _knownFrom was found by the last whole sweep

        public static void Install(ManualLogSource log, PlayerRef player)
        {
            _log = log;
            _player = player;
            _toggle = GameBridge.FindGameType("LOD_GroupToggle");
            _board = GameBridge.FindGameType("SheenBillboard");
            _simple = GameBridge.FindGameType("LOD_SimpleToggle");
            log.LogInfo("Replay buildings: every building near the runner goes into the run" + (_toggle == null ? "; NOT the levels by distance (LOD_GroupToggle is missing)" : "") + ".");
        }

        /// Another run: nothing carries over.
        public static void Reset()
        {
            foreach (KeyValuePair<int, One> one in Ones)
            {
                one.Value.Clear();
                if (Spare.Count < MaxSpare) Spare.Push(one.Value);
            }
            Things.Clear();
            Ones.Clear();
            Roots.Clear();
            Asked.Clear();
            MeshOf.Clear();
            LookOf.Clear();
            LookNamed.Clear();
            MadeNow.Clear();
            WentNow.Clear();
            _wentNext = 0f;
            _load = -1f;
            Levels.Clear();
            Below.Clear();
            Array.Clear(_answer, 0, _swept);
            _swept = _sweepAt = _next = _nextList = 0;
            Tiles.Clear();
            _sweeping = false;
            _hurry = true;
            _namedAt = -1;
            _sweepNext = _knownReach = _lastT = _topsDue = 0f;
            _hand = 0;
            _heldAsked = -1;
            _heldOutline = null;
            _failed = _begun = false;
            _topAt = -1;
            Tops.Clear();
            Named.Clear();
            _into = null;
        }

        /// Something is being put up at `p` just now; `root` when it is there already.
        public static void MadeAt(Vector3 p, Transform root)
        {
            if (!Recording || _failed) return;
            Made m;
            m.P = p;
            m.Root = m.Ghost = root;
            m.Outlined = root != null && root.name.StartsWith(OutlineGhost, StringComparison.Ordinal);
            m.T = -1f;       // told between two readings: the next one's time
            m.Looks = 0;
            m.Placed = !ReferenceEquals(root, null);
            m.Mark = 0;
            if (!m.Placed)
            {
                // What the game makes now has a lower number than this (game-notes, *Dropped copies and instance ids*).
                GameObject mark = new GameObject("ForestOverlay_Mark");
                m.Mark = mark.GetInstanceID();
                UnityEngine.Object.Destroy(mark);
            }
            m.Until = Time.unscaledTime + MadeFor;
            MadeNow.Add(m);
        }

        /// Something of it just began to move, was hit or used: it is read at every reading for a moment.
        public static void Stir(Transform part)
        {
            if (!Recording || part == null) return;
            Transform root = part.root;
            for (int i = 0; i < Things.Count; i++) if (ReferenceEquals(Things[i].Root, root)) { Things[i].Hot = _lastT + HotFor; return; }
        }

        /// RunRecorder.PropSource.
        public static void Read(RunRecorder run, float t, bool full)
        {
            Began();
            if (!full || !Recording || _failed || _player == null || !_player.Found || PlayerRef.AtTitleScreen) return;
            try
            {
                SceneSet set = run.Scene();
                if (set == null) return;
                _into = set;
                if (set.Full)
                {
                    _failed = true;
                    if (_log != null) _log.LogWarning("Replay buildings: the run holds no more changes of them, from " + t.ToString("0") + " s on they stand as they were.");
                    return;
                }
                _tick++;
                _first = FirstATick;
                _lastT = t;
                if (!_begun || _topsDue > 0f && Time.unscaledTime >= _topsDue) { _begun = true; _topsDue = 0f; ReadTops(); }
                Step("roots");
                Names();
                LookMade(set, t);
                LookWent(set, t);
                Step("made and gone");
                Look(set, t);
                Step("sweep");
                List(set, t);
                Step("lists");
                Pieces(set, t);
                Step("pieces");
                Ended();
            }
            catch (Exception e)
            {
                _failed = true;
                if (!_said && _log != null) _log.LogWarning("Replay buildings: the rest of the run goes without, " + e.GetType().Name + ": " + e.Message);
                _said = true;
            }
        }

        // What it costs, for the test (Game/BuildProbe.Recorder).
#if DEV
        private static readonly System.Diagnostics.Stopwatch Watch = new System.Diagnostics.Stopwatch();
        private static double _spent, _worst, _askWorst, _namesWorst;   // the last two: of a reading's look for buildings, by the physics and by name
        private static int _readings, _over;
        private static string _did, _slow = "", _late = "";   // what was new in this reading; the readings over 0.5 ms; foam that came late
        private static string _step;              // the dearest step of this reading, what it took, and where the step now going began
        private static double _stepMs, _stepFrom;
        private static int _cleanUps;             // the memory's, before this reading

        /// Since the last time it was asked. The slow readings go to the log: the bridge cuts what a call gives back at 160 characters.
        public static string Spent()
        {
            string said = Things.Count + " buildings, " + Ones.Count + " meshes; " + _readings + " readings, " + (_spent / Math.Max(1, _readings)).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) +
                          " ms each, worst " + _worst.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " ms, " + _over + " over 0.5 ms; sweep " + _met + " met, asked " + _askWorst.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + ", names " + _namesWorst.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + _late;
            if (_slow.Length > 0 && _log != null) _log.LogInfo("Replay buildings: readings over 0.5 ms since the last time asked: " + _slow + ".");
            _slow = _late = "";
            _spent = _worst = _askWorst = _namesWorst = 0;
            _readings = _over = 0;
            return said;
        }
#endif

        /// The first new mesh or foam of this reading, and whether its building's levels were read for it, the costly step.
        [System.Diagnostics.Conditional("DEV")]
        private static void Did(Thing n, Renderer r, bool levels)
        {
#if DEV
            if (_did == null) _did = n.Root.name + ", new: " + r.name + (levels ? ", levels read" : "");
            // Not a log line of its own: that would be in the time measured.
            if (n.Known && r is ParticleSystemRenderer && _late.Length < 200) _late += ", new foam " + r.name + " at " + _lastT.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " s";
#endif
        }

        private const string Asking = "sweep, asking", Naming = "sweep, names";

        /// A step of this reading is over.
        [System.Diagnostics.Conditional("DEV")]
        private static void Step(string name)
        {
#if DEV
            double now = Watch.Elapsed.TotalMilliseconds;
            if (name == Asking) _askWorst = Math.Max(_askWorst, now - _stepFrom);
            if (name == Naming) _namesWorst = Math.Max(_namesWorst, now - _stepFrom);
            if (now - _stepFrom > _stepMs) { _stepMs = now - _stepFrom; _step = name; }
            _stepFrom = now;
#endif
        }

        [System.Diagnostics.Conditional("DEV")]
        private static void Began()
        {
#if DEV
            _did = null;
            _step = "";
            _stepMs = _stepFrom = 0;
            _cleanUps = GC.CollectionCount(0);
            Watch.Reset();
            Watch.Start();
#endif
        }

        [System.Diagnostics.Conditional("DEV")]
        private static void Ended()
        {
#if DEV
            double ms = Watch.Elapsed.TotalMilliseconds;
            _spent += ms;
            _worst = Math.Max(_worst, ms);
            _readings++;
            if (ms <= 0.5) return;
            _over++;
            if (_slow.Length < 1000) _slow += (_slow.Length > 0 ? "; " : "") + ms.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " " + (_did ?? "nothing new") +
                                              ", " + _stepMs.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " of it " + _step + (GC.CollectionCount(0) != _cleanUps ? ", a memory clean-up fell in it" : "") + ", tick " + _tick;
#endif
        }

        // --- which buildings ------------------------------------------------------------

        private static readonly string[] OtherNames = { "HouseBoat_Small(Clone)", "EffigyHead(Clone)", "BridgeRootGhost", "Gate1", "Gate2", OutlineRoot };

        // The reinforcement of a defensive wall: its blueprint hangs on the wall and draws nothing, its outline is a root of its own
        // (PC 2027-01-02, T-2893). Other walls' outlines have this name too, under their blueprint.
        private const string OutlineRoot = "WallChunkGhost", OutlinePart = "Ghost_ExLog_WallDefensiveReinforcement", OutlineGhost = "Ghost_Ex_WallDefensiveChunkReinforcement";

        /// Of a name as the run keeps it (SceneThing.Name).
        public static bool IsBlueprint(string name) { return name.StartsWith("Ghost_", StringComparison.Ordinal) || name == "BridgeRootGhost" || name == OutlineRoot; }

        public static bool IsOutline(string name) { return name == OutlineRoot; }

        /// Of a zipline: its blueprint, once placed, is these two, each a thing of its own.
        public static bool IsZiplineEnd(string name) { return name == "Gate1" || name == "Gate2"; }

        /// The particles that are on for as long as a raft or a houseboat is there (RaftFoamFX, HouseboatSplashesRight...).
        public static bool IsFoam(string name)
        {
            return name.IndexOf("Foam", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Splash", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static bool IsFloating(string name)
        {
            return name.IndexOf("Raft", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("HouseBoat", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static bool IsBuilding(string name)
        {
            if (Array.IndexOf(OtherNames, name) >= 0) return true;
            return name.EndsWith("(Clone)", StringComparison.Ordinal) && !name.StartsWith("ForestOverlay", StringComparison.Ordinal) &&
                   (name.StartsWith("Ghost_", StringComparison.Ordinal) || name.IndexOf("built", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static void LookMade(SceneSet set, float t)
        {
            for (int i = MadeNow.Count - 1; i >= 0; i--)
            {
                Made m = MadeNow[i];
                if (m.T < 0f) { m.T = t; MadeNow[i] = m; }
                if (m.Until < 0f) continue;       // looked for long enough; kept for the sweep
                if (!ReferenceEquals(m.Root, null))
                {
                    if (m.Root != null)
                    {
                        // Put on something (a raft): that one was there before, and has a new part.
                        Transform top = m.Root.root;
                        Found(set, top, t, (top.position - m.P).sqrMagnitude <= SameSpot);
                        Stir(top);
                        LookOutline(set, m, t, false);    // before a look by name can take it for one that stood there
                    }
                    // Looked round as well: a zipline's two ends are things of their own from now on.
                    m.Root = null;
                    MadeNow[i] = m;
                    continue;
                }
                if (Time.unscaledTime > m.Until && m.Placed) { MadeNow.RemoveAt(i); continue; }
                if (Time.unscaledTime > m.Until) { m.Until = -1f; MadeNow[i] = m; continue; }
                int n = Physics.OverlapSphereNonAlloc(m.P, 4f, Hits, ~0, QueryTriggerInteraction.Collide);
                for (int k = 0; k < n; k++)
                {
                    Transform root = Hits[k].transform.root;
                    if (!Roots.Contains(root.GetInstanceID()) && (root.position - m.P).sqrMagnitude <= SameSpot) Found(set, root, t, true);
                }
                // At once, and when its parts have come apart: before it falls or slides away from where it was made.
                float since = MadeFor - (m.Until - Time.unscaledTime);
                if (m.Looks > 2 || since < m.Looks * 0.3f) continue;
                m.Looks++;
                MadeNow[i] = m;
                LookLast(set, m, t);
                LookOutline(set, m, t, m.Looks > 2);
            }
        }

        // The one that went last at every reading for a moment, as the game may put another in its place; the others in turn.
        private static void LookWent(SceneSet set, float t)
        {
            if (WentNow.Count == 0) return;
            float now = Time.unscaledTime;
            if (now - WentNow[WentNow.Count - 1].At <= SceneSet.Replaced) { LookWent(set, t, WentNow.Count - 1); return; }
            if (now < _wentNext) return;
            _wentNext = now + WatchEvery;
            for (int i = 0; i < WatchedAtOnce && i < WentNow.Count; i++)
            {
                if (--_wentAt < 0 || _wentAt >= WentNow.Count) _wentAt = WentNow.Count - 1;
                LookWent(set, t, _wentAt);
            }
        }

        private static void LookWent(SceneSet set, float t, int at)
        {
            Went w = WentNow[at];
            bool back = Time.unscaledTime - w.At > WatchFor;
            int n = back ? 0 : Physics.OverlapSphereNonAlloc(w.P, 4f, Hits, ~0, QueryTriggerInteraction.Collide);
            for (int k = 0; k < n && !back; k++)
            {
                Transform root = Hits[k].transform.root;
                if ((root.position - w.P).sqrMagnitude > SameSpot) continue;
                if (!Roots.Contains(root.GetInstanceID())) Found(set, root, t, false);
                // Met now, or by the sweep before; what else lies there is no building.
                for (int i = Things.Count - 1; i >= 0 && !back; i--) back = ReferenceEquals(Things[i].Root, root);
            }
            if (back) WentNow.RemoveAt(at);
        }

        // The newest things stand at the end of the scene's roots.
        private static void LookLast(SceneSet set, Made m, float t)
        {
            SceneManager.GetActiveScene().GetRootGameObjects(Last);
            for (int i = Last.Count - 1; i >= 0 && i >= Last.Count - LastRoots; i--)
            {
                Transform root = Last[i] != null ? Last[i].transform : null;
                if (root == null || Roots.Contains(root.GetInstanceID()) || (root.position - m.P).sqrMagnitude > MadeReach * MadeReach) continue;
                string name = root.name;
                // A blueprint may be the next one, in the runner's hands already: Found asks.
                if (!IsBuilding(name)) continue;
                if (name.StartsWith("Ghost_", StringComparison.Ordinal)) Found(set, root, t, false);
                // Not one that stood there and no sweep has met yet.
                else if (m.Placed ? IsZiplineEnd(name) : root.gameObject.GetInstanceID() < m.Mark) Found(set, root, t, true, m.T);
            }
            Last.Clear();
        }

        // --- before a run --------------------------------------------------------------

        /// Each frame while no run goes: what the first reading would have to do for the first time is
        /// done now, once (4.9 ms in the first run after the game's start otherwise).
        public static void Prepare()
        {
            if (_warm || _player == null || !_player.Found || PlayerRef.AtTitleScreen) return;
            try
            {
                _warm = true;
                Warm();
            }
            catch (Exception e)
            {
                Reset();
                if (_log != null) _log.LogWarning("Replay buildings: getting ready failed, " + e.GetType().Name + ": " + e.Message);
            }
        }

        private static void ReadTops()
        {
            SceneManager.GetActiveScene().GetRootGameObjects(Tops);
            Named.Clear();
            _namedAt = -1;            // the next sweep has the new ones
            _topAt = 0;
        }

        private static void Names()
        {
            if (_topAt < 0) return;
            for (int n = 0; n < NamesATick && _topAt < Tops.Count; n++)
            {
                GameObject top = Tops[_topAt++];
                if (top != null && IsBuilding(top.name)) Named.Add(top.transform);
            }
            if (_topAt < Tops.Count) return;
            Tops.Clear();
            _topAt = -1;
        }

        /// Every method of these now, not each at its first call in a run.
        internal static void Compile(Type[] all)
        {
            for (int i = 0; i < all.Length; i++)
            {
                MethodInfo[] methods = all[i].GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                for (int k = 0; k < methods.Length; k++)
                    if (!methods[k].IsAbstract && !methods[k].ContainsGenericParameters) methods[k].MethodHandle.GetFunctionPointer();
            }
        }

        // Compiled, and gone through once with a small building that nobody sees.
        private static void Warm()
        {
            float began = Time.realtimeSinceStartup;
            Type[] all = { typeof(SceneWatch), typeof(SweepTiles), typeof(PartWatch), typeof(Thing), typeof(One), typeof(Group), typeof(SceneSet), typeof(SceneThing), typeof(SceneGroup), typeof(NoneWait), typeof(MovePath), typeof(SceneLines), typeof(HungReader),
                           typeof(KeyList<SceneKey>), typeof(KeyList<ScenePiece>), typeof(KeyList<PathKey>), typeof(KeyList<LevelKey>) };
            Compile(all);
            Reset();
            GameObject root = new GameObject("Ghost_Warm(Clone)"), one = new GameObject("a"), two = new GameObject("b"), bone = new GameObject("c");
            Mesh mesh = new Mesh();
            try
            {
                Vector3 here = _player.Transform.position;
                root.transform.position = here;
                one.transform.parent = two.transform.parent = bone.transform.parent = root.transform;
                mesh.vertices = new[] { Vector3.zero, Vector3.up, Vector3.right };
                one.AddComponent<MeshFilter>().sharedMesh = mesh;
                one.AddComponent<MeshRenderer>();
                SkinnedMeshRenderer skin = two.AddComponent<SkinnedMeshRenderer>();
                skin.bones = new[] { bone.transform };
                skin.sharedMesh = mesh;
                SceneSet set = new SceneSet();
                Made m = new Made();
                m.P = here;
                m.T = -1f;
                m.Until = Time.unscaledTime + MadeFor;
                MadeNow.Add(m);
                for (int i = 1; i <= 6; i++)
                {
                    float t = i * 0.3f;
                    _tick++;
                    _first = FirstATick;
                    _lastT = t;
                    LookMade(set, t);
                    Went w = new Went();
                    w.At = -2f * WatchFor;   // long over
                    WentNow.Add(w);
                    LookWent(set, t);
                    Found(set, root.transform, t, true);
                    Look(set, t);
                    if (i == 6) UnityEngine.Object.DestroyImmediate(root);
                    List(set, t);
                    Pieces(set, t);
                    if (i == 6) break;
                    one.transform.localPosition = new Vector3(i, 0f, 0f);
                    bone.transform.localPosition = new Vector3(0f, i, 0f);
                    if (i > 3) root.transform.position = here + new Vector3(0f, i * 0.1f, 0f);
                }
            }
            finally
            {
                if (root != null) UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(mesh);
                Reset();
            }
            if (_log != null) _log.LogInfo("Replay buildings: ready for a run in " + ((Time.realtimeSinceStartup - began) * 1000f).ToString("0.0") + " ms.");
        }

        // --- for the older table (Game/PartWatch) ------------------------------------------

        /// Whatever is built is written down here.
        public static bool Goes { get { return Recording && !_failed; } }

        /// Every one of these is in this run's list of a building that has all of its own: nobody else needs to write down where it is.
        public static bool Draws(Renderer[] all)
        {
            if (!Recording || _failed || all.Length == 0) return false;
            for (int i = 0; i < all.Length; i++) if (!Draws(all[i])) return false;
            return true;
        }

        public static bool Draws(Renderer r)
        {
            One one;
            if (!Goes || r == null || !Ones.TryGetValue(r.GetInstanceID(), out one) || one.In == null || !one.In.Kept.Whole) return false;
            // Off it: from here on it is a thing of its own.
            return one.In.Root != null && ReferenceEquals(one.At.root, one.In.Root);
        }

        /// How a piece that comes off looks, in this run's own lists; null when nothing is written down here.
        /// From t on it is a thing of its own, and no longer drawn with its building.
        public static string LookOff(Transform piece, float t)
        {
            if (!Goes || _into == null) return null;
            PieceLook l = PieceLook.None;
            Renderer r = piece.GetComponent<Renderer>();
            One one;
            if (r != null && Ones.TryGetValue(r.GetInstanceID(), out one) && one.In != null && Off(one)) Hide(_into, one, Mathf.Max(t, one.KeyT));
            SkinnedMeshRenderer skin = r as SkinnedMeshRenderer;
            MeshFilter filter = r is MeshRenderer ? piece.GetComponent<MeshFilter>() : null;
            Mesh mesh = skin != null ? skin.sharedMesh : filter != null ? filter.sharedMesh : null;
            if (mesh == null) return l.Write();
            l.Mesh = Listed(_into, mesh, mesh.GetInstanceID());
            l.Look = Worn(_into, r, piece.gameObject);
            l.Boned = skin != null;
            l.Size = piece.lossyScale;
            return l.Write();
        }

        private static bool Off(One one) { return one.In.Root == null || !one.At.IsChildOf(one.In.Root); }

        /// The same of a whole building, by anything in it.
        public static bool Holds(Transform part)
        {
            if (!Recording || _failed || part == null) return false;
            Transform root = part.root;
            for (int i = 0; i < Things.Count; i++) if (ReferenceEquals(Things[i].Root, root)) return Things[i].Kept.Whole;
            return false;
        }

        // --- round the runner ----------------------------------------------------------------

        private static void Look(SceneSet set, float t)
        {
            Vector3 at = _player.Transform.position;
            if ((at - _wasAt).sqrMagnitude > Jump * Jump)
            {
                // Somewhere else at once: a sweep begins here now, the old place's is not gone on with.
                Array.Clear(_answer, 0, _swept);
                _swept = _sweepAt = 0;
                Tiles.Clear();
                _sweeping = false;
                _hurry = true;
                _sweepNext = 0f;
            }
            _wasAt = at;
            if (_sweeping) LookNamedOnes(set, t);
            Step(Naming);
            int looked = 0;
            for (int asks = _hurry ? AsksFirst : AsksATick; ; asks--)
            {
                // What the last column held, before the next is asked.
                for (; looked < SweepATick && _sweepAt < _swept; looked++)
                {
                    Collider c = _answer[_sweepAt++];
                    if (c == null) continue;
                    Transform root = c.transform.root;
                    // The columns have corners and reach up and down further than is followed.
                    if (!Roots.Contains(root.GetInstanceID()) && c.bounds.SqrDistance(_sweepFrom) <= SweepReach * SweepReach) Found(set, root, t, false);
                }
                Step("sweep, met");
                if (_sweepAt < _swept) return;
                Array.Clear(_answer, 0, _swept);
                _swept = _sweepAt = 0;
                if (_sweeping && Tiles.Left == 0)
                {
                    if (_namedAt >= 0) return;
                    _sweeping = _hurry = false;
                    _met = _filled;
                    if (_met > 0)
                    {
                        _knownFrom = _sweepFrom;
                        _knownReach = _cut ? 0f : SweepReach - SweepEdge;
                    }
                }
                if (!_sweeping)
                {
                    if (Time.unscaledTime < _sweepNext) return;
                    _sweepNext = Time.unscaledTime + SweepEvery;
                    _sweepFrom = at;
                    _sweeping = true;
                    _cut = false;
                    _filled = 0;
                    _namedAt = Named.Count - 1;
                    Tiles.Begin(_sweepFrom);
                }
                Ask();
                Step(Asking);
                if (asks == 1) return;
            }
        }

        private static void Ask()
        {
            Vector3 middle;
            float half;
            if (!Tiles.Next(out middle, out half)) return;
            _answer = half <= SweepTiles.Smallest ? Thick : Sweep;
            _swept = Physics.OverlapBoxNonAlloc(middle, new Vector3(half, SweepReach, half), _answer, Quaternion.identity, ~0, QueryTriggerInteraction.Collide);
            // A thicket: its quarters next, all of it is met there.
            if (_swept == _answer.Length && Tiles.Split()) { Array.Clear(_answer, 0, _swept); _swept = 0; return; }
            _cut |= _swept == _answer.Length;
            _filled += _swept;
        }

        // Those with no collider for the sweep to meet. They stood there when the names were read.
        private static void LookNamedOnes(SceneSet set, float t)
        {
            for (int n = 0; n < NamedATick && _namedAt >= 0; n++)
            {
                int i = _namedAt--;
                // A save was loaded: all of them are new objects.
                if (Named[i] == null) { Named.RemoveAt(i); if (_topsDue <= 0f) _topsDue = Time.unscaledTime + 3f; continue; }
                if (Roots.Contains(Named[i].GetInstanceID())) continue;
                if ((Named[i].position - _sweepFrom).sqrMagnitude <= SweepReach * SweepReach) Found(set, Named[i], t, false, t, true);
            }
        }

        private static void Found(SceneSet set, Transform root, float t, bool made) { Found(set, root, t, made, t, false); }
        private static void Found(SceneSet set, Transform root, float t, bool made, float from) { Found(set, root, t, made, from, false); }

        private static void Found(SceneSet set, Transform root, float t, bool made, float from, bool stood)
        {
            int id = root.GetInstanceID();
            if (Roots.Contains(id) || !made && id == _hand && t < _handNext) return;
            string name = root.name, kind;
            bool ghost = name.StartsWith("Ghost_", StringComparison.Ordinal);
            if (!IsBuilding(name) || root.hierarchyCount > 8000) { Roots.Add(id); return; }
            if (name == OutlineRoot && (root.childCount == 0 || !root.GetChild(0).name.StartsWith(OutlinePart, StringComparison.Ordinal) || ReferenceEquals(HeldOutline(), root))) return;      // asked again
            // Still in the runner's hands: asked again.
            if (ghost && !made && ReferenceEquals(InHands(), root)) { _hand = id; _handNext = t + 0.5f; return; }
            Roots.Add(id);
            kind = HungState.Name(PropSet.KindOf(name));
            Vector3 p = root.position;
            bool told = made;
            for (int i = 0; i < MadeNow.Count && !told; i++)
                if (MadeNow[i].T >= 0f && (MadeNow[i].P - p).sqrMagnitude <= SameSpot && (!made || MadeNow[i].T > from)) { made = true; from = MadeNow[i].T; }
            // A save loaded in the run: the same building stood here before, and went.
            float back = told ? -1f : set.BackSince(kind, p, t, _load);
            if (back >= 0f) { from = made ? Mathf.Max(from, back) : back; made = true; }
            // Not there at the last whole sweep: it came since.
            if (!made && !stood) made = (p - _knownFrom).sqrMagnitude < _knownReach * _knownReach && _knownReach > 0f;
            Thing n = new Thing();
            n.Root = root;
            n.P = n.WayP = p;
            n.R = n.WayR = root.rotation;
            n.Kept = set.Begin(kind, from, made, p, TurnOf(n.R));
            if (n.Kept == null) return;
            n.Floats = TakesFoam && !ghost && IsFloating(kind);
            n.Hot = t + HotFor;
            n.StillT = t;
            Things.Add(n);
        }

        // Whatever the game calls the field: one of the blueprint's scripts has its outline in it. Null: none, or it hangs on something.
        private static Transform OutlineOf(GameObject blueprint)
        {
            if (blueprint == null || !blueprint.name.StartsWith(OutlineGhost, StringComparison.Ordinal)) return null;
            MonoBehaviour[] scripts = blueprint.GetComponents<MonoBehaviour>();
            for (int i = 0; i < scripts.Length; i++)
                for (Type c = scripts[i] != null ? scripts[i].GetType() : null; c != null && c != typeof(MonoBehaviour); c = c.BaseType)
                {
                    FieldInfo[] fields = c.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                    for (int f = 0; f < fields.Length; f++)
                    {
                        if (fields[f].FieldType != typeof(Transform) && fields[f].FieldType != typeof(GameObject)) continue;
                        object of = fields[f].GetValue(scripts[i]);
                        GameObject go = of as GameObject;
                        Transform at = go != null ? go.transform : of as Transform;
                        if (at != null && at.parent == null && at.name == OutlineRoot) return at;
                    }
                }
            return null;
        }

        // The outline of the one in the runner's hands, asked once a reading.
        private static Transform HeldOutline()
        {
            if (_heldAsked == _tick) return _heldOutline;
            _heldAsked = _tick;
            return _heldOutline = OutlineOf(GhostInHands());
        }

        // The outline of the reinforcement put up just now. It is as old as the blueprint was carried, so it need not be among the last
        // roots. Should no script lead to it, the last look goes through all that stand near: this kind of blueprint alone pays for that.
        private static void LookOutline(SceneSet set, Made m, float t, bool last)
        {
            if (!m.Outlined) return;
            Transform o = m.Ghost != null ? OutlineOf(m.Ghost.gameObject) : null;
            if (o != null) { Found(set, o, t, true, m.T); return; }
            if (!last) return;
            SceneManager.GetActiveScene().GetRootGameObjects(Last);
            for (int i = Last.Count - 1; i >= 0; i--)
            {
                Transform root = Last[i] != null ? Last[i].transform : null;
                if (root != null && (root.position - m.P).sqrMagnitude <= MadeReach * MadeReach && root.name == OutlineRoot) Found(set, root, t, true, m.T);
            }
            Last.Clear();
        }

        private static Transform InHands()
        {
            GameObject g = GhostInHands();
            return g != null ? g.transform.root : null;
        }

        private static GameObject GhostInHands()
        {
            object create = GameBridge.ReadStaticField("TheForest.Utils.LocalPlayer", "Create");
            if (create == null) return null;
            if (_ghostField == null) _ghostField = create.GetType().GetField("_currentGhost", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return _ghostField != null ? _ghostField.GetValue(create) as GameObject : null;
        }

        // --- which meshes ------------------------------------------------------------------

        // One building's list a tick: first those that wait for theirs, then where something happens, then each in turn.
        private static void List(SceneSet set, float t)
        {
            Thing due = null;
            int gone = 0;
            for (int i = Things.Count - 1; i >= 0; i--)
            {
                Thing n = Things[i];
                if (n.Root == null) { gone++; Gone(set, i, t); continue; }
                if (n.Listed < 0) due = n;
                else if ((due == null || due.Listed >= 0) && n.Hot > t && n.ListNext <= t) due = n;
            }
            // All at once: a save was loaded.
            if (gone > 0 && gone > Things.Count) _topsDue = Time.unscaledTime + 5f;
            if (gone > 1 && gone > Things.Count) _load = t;
            if (due == null)
            {
                if (Things.Count == 0) return;
                if (++_nextList >= Things.Count) _nextList = 0;
                due = Things[_nextList];
                if (Far(due) || due.ListNext > t) return;
            }
            due.ListNext = t + ListEveryHot;
            ListOf(set, due, t);
        }

        private static bool Far(Thing n) { return (n.Root.position - _player.Transform.position).sqrMagnitude > Followed * Followed; }

        private static void Gone(SceneSet set, int at, float t)
        {
            Thing n = Things[at];
            if (n.Moving) n.Kept.Way.End();
            set.Gone(n.Kept, t);
            if (WentNow.Count < MaxWatched && !IsBlueprint(n.Kept.Name))
            {
                Went w;
                w.P = n.Kept.P;
                w.At = Time.unscaledTime;
                WentNow.Add(w);
            }
            for (int i = 0; i < n.Ones.Count; i++)
            {
                if (n.Ones[i].Wait.Waiting) Hide(set, n.Ones[i], t);
                Drop(n.Ones[i]);
            }
            Things.RemoveAt(at);
        }

        private static void Drop(One one)
        {
            if (one.First && !one.Read && one.In != null) one.In.Waiting--;
            One known;
            if (Ones.TryGetValue(one.Mark, out known) && ReferenceEquals(known, one)) Ones.Remove(one.Mark);
            one.Clear();
            if (Spare.Count < MaxSpare) Spare.Push(one);
        }

        private static void ListOf(SceneSet set, Thing n, float t)
        {
            Below.Clear();
            n.Root.GetComponentsInChildren<Renderer>(true, Below);
            bool first = !n.Known, same = Below.Count == n.Listed;
            int made = 0;
            // The usual case: nothing came and nothing went.
            int k = 0;
            for (int i = 0; same && i < Below.Count; i++)
            {
                while (k < n.Ones.Count && !ReferenceEquals(n.Ones[k].R, Below[i])) k++;
                same = k < n.Ones.Count || !Wanted(n, Below[i]);
                if (k == n.Ones.Count) k = 0;
            }
            if (same) { Below.Clear(); return; }
            Asked.Clear();
            bool levels = false;
            if (n.Listed >= 0) n.CameT = SceneSet.SwapAt(n.LostT, t, SceneSet.CameWith);   // else it goes on with the one begun
            for (int i = 0; i < Below.Count; i++)
            {
                Renderer r = Below[i];
                int id = r.GetInstanceID();
                One one;
                if (Ones.TryGetValue(id, out one))
                {
                    if (ReferenceEquals(one.In, n)) { Asked.Add(id); continue; }
                    // It hung elsewhere until now.
                    Hide(set, one, t);
                    one.In.Ones.Remove(one);
                    Drop(one);
                }
                if (!Wanted(n, r)) continue;
                // The rest at the next readings: a large raft at once would be felt.
                if (made++ == NewATick) { n.Listed = -1; Levels.Clear(); Below.Clear(); return; }
                // Foam that comes later has no level: reading them goes through the whole raft and the runner on it, too
                // dear for each new one while he rows (T-2604).
                bool late = n.Known && r is ParticleSystemRenderer;
                if (late) n.LateFoam++;
                else if (!levels) { ReadLevels(set, n); levels = true; }
                Did(n, r, levels);
                one = Spare.Count > 0 ? Spare.Pop() : new One();
                one.Clear();
                one.R = r;
                one.Go = r.gameObject;
                one.At = r.transform;
                one.Skin = r as SkinnedMeshRenderer;
                one.Foam = r is ParticleSystemRenderer ? r.GetComponent<ParticleSystem>() : null;
                one.Filter = one.Skin == null ? r.GetComponent<MeshFilter>() : null;
                one.Bones = one.Skin != null ? one.Skin.bones : null;
                if (one.Bones != null && one.Bones.Length == 0) one.Bones = null;
                one.In = n;
                one.Mark = id;
                one.First = first;
                one.CameT = n.CameT;
                if (first) n.Waiting++;
                KeyValuePair<Group, int> level;
                if (Levels.TryGetValue(r, out level)) { one.Group = level.Key; one.Level = level.Value; }
                for (int w = 0; one.Group != null && !one.Lent && w < Lent.Count; w++) one.Lent = one.At.IsChildOf(Lent[w]);
                Ones[id] = one;
                n.Ones.Add(one);
                Asked.Add(id);
                if (!late) n.Hot = t + HotFor;
            }
            // Taken off or destroyed.
            for (int i = n.Ones.Count - 1; i >= 0; i--)
            {
                One one = n.Ones[i];
                if (Asked.Contains(one.Mark)) continue;
                bool foam = !ReferenceEquals(one.Foam, null);
                Hide(set, one, one.R == null && !foam ? LostAt(one, t) : t);
                n.Ones.RemoveAt(i);
                Drop(one);
                if (!foam) n.Hot = t + HotFor;
            }
            n.Listed = Below.Count;
            // On a raft under way it is met elsewhere than where it was as the run began.
            if (first && !IsBlueprint(n.Root.name)) PartWatch.Met(n.Root, n.Kept.From, !n.Kept.New && (n.Root.position - n.Kept.P).sqrMagnitude < 0.01f);
            n.Known = true;
            n.Kept.Whole |= n.Waiting == 0;
            Levels.Clear();
            Lent.Clear();
            Below.Clear();
        }

        // Other particles, lines and what the runner wears on a raft are not the building's.
        private static bool Wanted(Thing n, Renderer r)
        {
            // The runner who rows hangs on the raft with all they hold: asked before the name, which is garbage.
            if (n.Floats && r is ParticleSystemRenderer) return n.LateFoam < MaxLateFoam && !r.transform.IsChildOf(_player.Transform) && IsFoam(r.name);
            SkinnedMeshRenderer s = r as SkinnedMeshRenderer;
            if (s == null && !(r is MeshRenderer)) return false;
            if (s != null && s.bones.Length > MaxBones) return false;
            // The pictures at its keys: Game/PromptWatch has them.
            if (_board != null && r.GetComponent(_board) != null) return false;
            return !r.transform.IsChildOf(_player.Transform);
        }

        private static void ReadLevels(SceneSet set, Thing n)
        {
            Levels.Clear();
            Lent.Clear();
            Component[] all = _toggle != null ? n.Root.GetComponentsInChildren(_toggle, true) : new Component[0];
            for (int i = 0; i < all.Length; i++)
            {
                Array levels = PartTable.Read(all[i], "_levels") as Array;
                if (levels == null || levels.Length == 0) continue;
                Group g = GroupOf(n, all[i], levels.Length);
                for (int l = 0; l < levels.Length; l++)
                {
                    object level = levels.GetValue(l), far = level != null ? PartTable.Read(level, "VisibleDistance") : null;
                    g.Of.Far[l] = far is float ? (float)far : 0f;
                    if (level == null) continue;
                    FieldInfo[] fields = level.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    for (int f = 0; f < fields.Length; f++)
                    {
                        IEnumerable held = fields[f].GetValue(level) as IEnumerable;
                        if (held == null || held is string) continue;
                        foreach (object o in held) TakeLevel(o, g, l);
                    }
                }
            }
            all = _simple != null ? n.Root.GetComponentsInChildren(_simple, true) : new Component[0];
            for (int i = 0; i < all.Length; i++)
            {
                object far = PartTable.Read(all[i], "VisibleDistance");
                IEnumerable held = PartTable.Read(all[i], "Renderers") as IEnumerable;
                if (held == null || !(far is float)) continue;
                Group g = GroupOf(n, all[i], 1);
                g.Of.Far[0] = (float)far;
                foreach (object o in held) TakeLevel(o, g, 0);
                held = PartTable.Read(all[i], "Components") as IEnumerable;
                if (held != null) foreach (object o in held) if (o is Transform) TakeLevel(o, g, 0);
            }
            // Unity's own: its levels are all switched on, only the finest is one to draw.
            LODGroup[] own = n.Root.GetComponentsInChildren<LODGroup>(true);
            for (int i = 0; i < own.Length; i++)
            {
                LOD[] lods = own[i].GetLODs();
                for (int l = 1; l < lods.Length; l++)
                    for (int r = 0; r < lods[l].renderers.Length; r++)
                    {
                        Renderer one = lods[l].renderers[r];
                        if (one != null && Array.IndexOf(lods[0].renderers, one) < 0) Levels[one] = new KeyValuePair<Group, int>(null, -1);
                    }
            }
        }

        private static Group GroupOf(Thing n, Component toggle, int levels)
        {
            Group g;
            if (n.Groups.TryGetValue(toggle.GetInstanceID(), out g) && g.Of.Far.Length == levels) return g;
            n.Groups[toggle.GetInstanceID()] = g = new Group();
            g.At = toggle.transform;
            g.Of.Far = new float[levels];
            return g;
        }

        // A renderer in two levels is drawn in both, so it has none. Past the last a replay goes on drawing it; no building is known to have one.
        private static void TakeLevel(object o, Group g, int level)
        {
            Renderer r = o as Renderer;
            GameObject go = o as GameObject;
            if (go != null) r = go.GetComponent<Renderer>();
            Transform whole = go != null ? go.transform : o as Transform;
            if (whole != null) Lent.Add(whole);
            if (r == null) return;
            KeyValuePair<Group, int> known;
            if (Levels.TryGetValue(r, out known) && ReferenceEquals(known.Key, g) && known.Value != level) Levels[r] = new KeyValuePair<Group, int>(null, 0);
            else if (!Levels.ContainsKey(r)) Levels[r] = new KeyValuePair<Group, int>(g, level);
        }

        // --- reading -------------------------------------------------------------------------

        private static void Pieces(SceneSet set, float t)
        {
            int left = ReadATick, hot = HotATick, waiting = 0;
            for (int i = 0; i < Things.Count; i++)
            {
                if (IsHot(Things[i], t)) waiting++;
                // A raft that sails or rocks: its place at every reading, its logs lie still in it.
                if (Things[i].Sails > t && Things[i].Root != null && !Far(Things[i])) Pose(Things[i], t);
            }
            for (int i = 0; waiting > 0 && hot > 0 && i < Things.Count; i++)
            {
                Thing n = Things[(i + _tick) % Things.Count];
                if (!IsHot(n, t)) continue;
                int price = Price(n, t), share = SceneSet.Share(hot / price, waiting--, n.Ones.Count);
                hot -= share * price;
                left -= share * price;
                Some(set, n, share, t);
            }
            for (int turns = 0; left > 0 && turns < Things.Count; turns++)
            {
                if (_next >= Things.Count) _next = 0;
                Thing n = Things[_next];
                if (n.Root == null || n.Hot > t || n.Ones.Count == 0 || Far(n)) { _next++; continue; }
                int price = Price(n, t), share = Math.Min(Math.Max(1, left / price), n.Ones.Count - n.At % n.Ones.Count);
                left -= share * price;
                Some(set, n, share, t);
                if (n.At % n.Ones.Count == 0) _next++;
            }
        }

        private static bool IsHot(Thing n, float t) { return n.Hot > t && n.Ones.Count > 0 && n.Root != null && !Far(n); }

        // While it moves each of its meshes is measured anew: that much dearer.
        private static int Price(Thing n, float t) { return n.Sails > t ? 4 : 1; }

        private static void Some(SceneSet set, Thing n, int count, float t)
        {
            Pose(n, t);
            for (int i = 0; i < count; i++)
            {
                if (n.At >= n.Ones.Count) n.At = 0;
                One one = n.Ones[n.At++];
                // Each first reading makes names: a few a tick.
                if (one.Look == Never && _first <= 0) continue;
                if (one.First && !one.Read)
                {
                    one.Read = true;
                    n.Kept.Whole |= --n.Waiting == 0 && n.Known;
                }
                // Foam turns and stops while its raft lies in the waves: that says nothing of the rest of it.
                if (ReadOne(set, one, t) && ReferenceEquals(one.Foam, null)) n.Hot = t + HotFor;
            }
        }

        // Where the building itself is: a raft sails, its logs stay where they are in it.
        private static void Pose(Thing n, float t)
        {
            if (n.Posed == _tick) return;
            Vector3 p = n.Root.position;
            Quaternion r = n.Root.rotation;
            if ((p - n.WayP).sqrMagnitude > 0.000004f || Mathf.Abs(Quaternion.Dot(r, n.WayR)) < 0.9999995f)
            {
                if (!n.Moving) n.Kept.Way.Add(n.StillT, n.WayP, TurnOf(n.WayR));
                n.Moving = true;
                n.Sails = t + HotFor;
                n.WayP = p;
                n.WayR = r;
            }
            // Its pieces are measured from where it is to the last bit: what little it rocks is none of theirs.
            if (n.Posed < 0 || p != n.P || r.x != n.R.x || r.y != n.R.y || r.z != n.R.z || r.w != n.R.w)
            {
                n.ToLocal = Matrix4x4.TRS(p, r, Vector3.one).inverse;
                n.Shift++;
            }
            n.P = p;
            n.R = r;
            if (n.Moving) n.Kept.Way.Add(t, p, TurnOf(r));
            n.StillT = t;
            n.Posed = _tick;
        }

        private static int LevelNow(Group g)
        {
            if (g.Asked == _tick) return g.Level;
            g.Asked = _tick;
            if (g.At == null) return g.Level;     // broken off what still stands: its drawn pieces fly on without it
            Vector3 to = g.At.position - _player.Transform.position;
            g.Distance = Mathf.Sqrt(to.x * to.x + to.z * to.z);
            return g.Level = g.Of.Sure(g.Distance, LevelEdge);
        }

        // One of its meshes is drawn: which level that is the distance does not say for sure near a border.
        private static void Drawn(SceneSet set, Group g, int level, float t)
        {
            if (g.Drawn == level || g.Id < 0 || g.Told >= MaxTold || g.Told > 0 && t - g.ToldT < ToldEvery) return;
            g.Drawn = level;
            g.Told++;
            g.ToldT = t;
            set.Level(g.Id, t, level);
        }

        // Destroyed: a repair does it to all of them at once and puts up new ones, which the next list is to find.
        private static float LostAt(One one, float t)
        {
            Thing n = one.In;
            if (one.Look < 0) return t;           // nobody saw it go
            float at = SceneSet.WentAt(n.LostT, Mathf.Max(one.ReadT, one.KeyT), t);
            if (at == t)
            {
                n.LostT = t;
                n.ListNext = 0f;
            }
            return at;
        }

        // Off: what comes in its place may be an object of its own, found by the next list, and came at this moment.
        private static void Switched(Thing n, float t)
        {
            if (t - n.LostT <= SceneSet.CameWith && t >= n.LostT) return;
            n.LostT = t;
            n.ListNext = 0f;
        }

        // True when something of it changed.
        private static bool ReadOne(SceneSet set, One one, float t)
        {
            if (one.R == null) return Hide(set, one, ReferenceEquals(one.Foam, null) ? LostAt(one, t) : t);
            if (one.Level < 0) return false;
            bool there = one.Go.activeInHierarchy, seen = there && one.R.enabled && (one.Foam == null || one.Foam.isPlaying);
            bool end = one.Group != null && one.Group.None.Read(t, seen) && LevelNow(one.Group) < 0 && one.Group.Of.AtTheEnd(one.Group.Distance, LevelEdge);
            if (!seen)
            {
                // One whose object is off was taken away, however near a border he stands (a fire's unlit sticks, its border
                // is at 10 m; T-2611), unless the distance switches that object itself.
                bool gone = !there && !one.Lent;
                one.Off = gone || one.Off && one.Look < 0;
                if (gone && one.Look == Never && one.Group != null)
                {
                    // Not there yet: if it comes, it is from now on, and maybe while the distance has its renderer off.
                    one.First = false;
                    one.CameT = t;
                    return false;
                }
                bool by = one.Group != null && SceneGroup.OffByDistance(gone, LevelNow(one.Group), one.Level);
                if (!by)
                {
                    bool news = one.Look >= 0 && !one.Wait.Waiting;
                    if (news && ReferenceEquals(one.Foam, null)) Switched(one.In, t);   // nothing comes in a foam's place
                    // One with no level by distance is off by the game's will.
                    if (one.Look == Hidden || one.Group == null) return Hide(set, one, t);
                    float from;
                    return one.Wait.Off(t, out from) ? Hide(set, one, Mathf.Max(from, one.KeyT)) : news;
                }
                // Past the last, or near its end with none of them drawn.
                if (end || one.Group.Level == one.Group.Of.Far.Length) Drawn(set, one.Group, one.Group.Of.Far.Length, t);
                if (one.Wait.Left() && one.Look >= 0) return Hide(set, one, t);
                if (!SceneGroup.IsThere(there, one.Look == Never, one.Look == Hidden && one.Off)) return false;
            }
            else
            {
                one.Wait.On(t, one.Group == null || LevelNow(one.Group) == one.Level);
                if (one.Group != null) Drawn(set, one.Group, one.Level, t);
            }
            Mesh mesh = one.Skin != null ? one.Skin.sharedMesh : one.Filter != null ? one.Filter.sharedMesh : null;
            if (mesh == null && one.Foam == null) return Hide(set, one, t);
            float at = one.Look != Never ? t : one.First ? one.In.Kept.From : one.CameT;
            bool first = one.Look == Never || one.Look == Hidden, changed = first;
            int id = mesh != null ? mesh.GetInstanceID() : one.Mark;
            if (id != one.Mesh || one.Piece < 0)
            {
                Hide(set, one, t);
                _first--;
                one.Mesh = id;
                one.Slant = 0;
                one.Size = mesh != null ? mesh.bounds.size : Vector3.one;
                one.Middle = mesh != null ? mesh.bounds.center : Vector3.zero;
                one.Piece = PieceOf(set, one, mesh, id);
                if (one.Piece < 0) { one.Look = Hidden; return false; }
                first = changed = true;
            }
            Material worn = one.R.sharedMaterial;
            int material = worn != null ? worn.GetInstanceID() : 0;
            int look = one.Look;
            if (first || material != one.Material)
            {
                int now = Worn(set, one.R, one.Go);
                changed |= now != look;
                look = now;
                one.Material = material;
                if (look < 0) return false;
            }
            bool moved = first;
            Vector3 p = one.P, s = one.S;
            Turn turn = one.Turn;
            HungBone[] bones = one.LastBones;
            Matrix4x4 w = one.At.localToWorldMatrix;
            if (one.Bones != null)
            {
                moved |= Bent(one);
                if (moved && !BonesNow(one, out bones)) return false;
            }
            else if (first || one.Shift != one.In.Shift || !Same(w, one.World))
            {
                Matrix4x4 m = one.In.ToLocal * w;
                if (!Local(m, one, out p, out turn, out s)) return Hide(set, one, t);
                one.World = w;
                one.Shift = one.In.Shift;
                moved |= (p - one.P).sqrMagnitude > PosTol * PosTol || Math.Abs(Turn.Dot(turn, one.Turn)) < TurnDot ||
                         Mathf.Abs(s.x - one.S.x) + Mathf.Abs(s.y - one.S.y) + Mathf.Abs(s.z - one.S.z) > SizeTol * (Mathf.Abs(s.x) + Mathf.Abs(s.y) + Mathf.Abs(s.z));
            }
            // It flies: the list that would find it gone comes up to a quarter of a second later.
            if (moved && Off(one)) return Hide(set, one, t);
            changed |= moved;
            if (!changed)
            {
                if (t - one.KeyT > StillFor) one.Moves = 0;
                one.Still = true;
                one.ReadT = t;
                return false;
            }
            if (!first && look == one.Look && t - one.KeyT < SceneSet.Apart(one.Keys, one.Moves, one.Bones != null)) { one.Still = false; one.World = default(Matrix4x4); return true; }
            SceneKey k = new SceneKey();
            k.Piece = one.Piece;
            // It lay still until the last reading: from there it moves, not from its last change.
            if (!first && moved && one.Still)
            {
                float still = (p - one.P).sqrMagnitude > Snap * Snap ? t - 0.02f : one.ReadT;
                if (still > one.KeyT + 0.01f)
                {
                    k.T = still;
                    k.Look = one.Look;
                    k.P = one.P;
                    k.R = one.Turn;
                    k.S = one.S;
                    k.Bones = one.LastBones;
                    set.Key(k);
                }
            }
            one.P = p;
            one.S = s;
            one.Turn = turn;
            if (!ReferenceEquals(bones, one.LastBones)) KeepTurns(one);
            one.LastBones = bones;
            one.Look = look;
            one.Still = !moved;
            one.ReadT = one.KeyT = t;
            one.Keys++;
            one.Moves++;
            k.T = at;
            k.Look = look;
            k.P = p;
            k.R = turn;
            k.S = s;
            k.Bones = bones;
            set.Key(k);
            return true;
        }

        private static bool Hide(SceneSet set, One one, float t)
        {
            if (one.Look == Never && one.R != null) { one.Look = Hidden; return false; }
            if (one.Look < 0 || one.Piece < 0) return false;
            t = one.Wait.Went(t, one.KeyT);
            SceneKey k = new SceneKey();
            k.T = t;
            k.Piece = one.Piece;
            k.Look = Hidden;
            set.Key(k);
            one.Look = Hidden;
            one.KeyT = one.ReadT = t;
            one.Keys++;
            return true;
        }

        /// For Game/LooseWatch, whose stones and sticks are drawn with the same lists.
        internal static int MeshOfRun(SceneSet set, Mesh mesh) { return Listed(set, mesh, mesh.GetInstanceID()); }
        internal static int LookOfRun(SceneSet set, Renderer r) { return Worn(set, r, r.gameObject); }

        private static int Listed(SceneSet set, Mesh mesh, int id)
        {
            int m;
            if (!MeshOf.TryGetValue(id, out m)) MeshOf[id] = m = set.Mesh(mesh.name, mesh.vertexCount, mesh.bounds.size);
            return m;
        }

        private static int PieceOf(SceneSet set, One one, Mesh mesh, int id)
        {
            int m;
            if (mesh != null) m = Listed(set, mesh, id);
            else if (!MeshOf.TryGetValue(id, out m)) MeshOf[id] = m = set.Mesh(one.Go.name, SceneMesh.Foam, Vector3.zero);
            if (m < 0) return -1;
            int group = -1;
            if (one.Group != null && (one.Group.Id >= 0 || one.Group.At != null))
            {
                if (one.Group.Id < 0) one.Group.Id = set.Group(one.In.Kept.Id, one.In.ToLocal.MultiplyPoint3x4(one.Group.At.position), one.Group.Of.Far);
                group = one.Group.Id;
            }
            return set.Piece(one.In.Kept.Id, m, group, group < 0 ? 0 : one.Level);
        }

        private static int Worn(SceneSet set, Renderer r, GameObject go)
        {
            // Particles can have a second one for trails they don't draw, and it can be empty.
            Material[] all = r is ParticleSystemRenderer ? new[] { r.sharedMaterial } : r.sharedMaterials;
            int layer = go.layer, shadow = (int)r.shadowCastingMode;
            bool takes = r.receiveShadows;
            long key = layer * 8 + shadow * 2 + (takes ? 1 : 0);
            unchecked { for (int i = 0; i < all.Length; i++) key = key * 1000003L + (all[i] != null ? all[i].GetInstanceID() : 0) + (key >> 41); }
            int look;
            if (LookOf.TryGetValue(key, out look)) return look;
            _first--;
            string[] names = new string[all.Length];
            for (int i = 0; i < names.Length; i++) names[i] = HungState.Name(all[i] != null ? all[i].name : "");
            // A script's own copies of one material are one look.
            string named = string.Join("+", names) + "|" + layer + "|" + shadow + (takes ? "|1" : "|0");
            if (!LookNamed.TryGetValue(named, out look)) LookNamed[named] = look = set.Look(names, layer, shadow, takes);
            return LookOf[key] = look;
        }

        private static bool Same(Matrix4x4 a, Matrix4x4 b)
        {
            return a.m03 == b.m03 && a.m13 == b.m13 && a.m23 == b.m23 && a.m00 == b.m00 && a.m11 == b.m11 && a.m22 == b.m22 &&
                   a.m01 == b.m01 && a.m02 == b.m02 && a.m10 == b.m10 && a.m12 == b.m12 && a.m20 == b.m20 && a.m21 == b.m21;
        }

        private static bool Bent(One one)
        {
            if (one.LastBones == null) return true;
            Matrix4x4 to = one.In.ToLocal;
            Quaternion back = Quaternion.Inverse(one.In.R);
            for (int i = 0; i < one.Bones.Length; i++)
            {
                if (one.Bones[i] == null) return false;
                if ((to.MultiplyPoint3x4(one.Bones[i].position) - one.LastBones[i].P).sqrMagnitude > BoneTol * BoneTol) return true;
                // A stick that falls over about its end turns in its place.
                if (Mathf.Abs(Quaternion.Dot(back * one.Bones[i].rotation, one.Turns[i])) < TurnDot) return true;
            }
            return false;
        }

        private static void KeepTurns(One one)
        {
            if (one.Turns == null || one.Turns.Length != one.Bones.Length) one.Turns = new Quaternion[one.Bones.Length];
            Quaternion back = Quaternion.Inverse(one.In.R);
            for (int i = 0; i < one.Bones.Length; i++) one.Turns[i] = back * one.Bones[i].rotation;
        }

        private static bool BonesNow(One one, out HungBone[] bones)
        {
            bones = HungReader.BonesOf(one.Bones, one.In.ToLocal);
            return bones != null;
        }

        private static Turn TurnOf(Quaternion q) { return new Turn(q.x, q.y, q.z, q.w); }

        /// A piece's place, turn and size from its matrix; false when it has no size.
        private static bool Local(Matrix4x4 m, One one, out Vector3 p, out Turn turn, out Vector3 s)
        {
            Vector3 x = m.GetColumn(0), y = m.GetColumn(1), z = m.GetColumn(2);
            p = m.GetColumn(3);
            turn = Turn.None;
            s = new Vector3(x.magnitude, y.magnitude, z.magnitude);
            if (s.x < 0.0001f || s.y < 0.0001f || s.z < 0.0001f) return false;
            Vector3 forward, up, size, shift;
            if (one.Slant == 0 && SkewedPlace.Is(x, y, z, s)) one.Slant = SkewedPlace.Order(s, one.Size);
            if (one.Slant != 0 && SkewedPlace.Of(one.Slant, x, y, z, one.Middle, out forward, out up, out size, out shift))
            {
                p += shift;
                s = size;
                turn = TurnOf(Quaternion.LookRotation(forward, up));
                return true;
            }
            if (Vector3.Dot(Vector3.Cross(y, z), x) < 0f) s.x = -s.x;   // mirrored
            turn = TurnOf(Quaternion.LookRotation(z, y));
            return true;
        }
    }
}
