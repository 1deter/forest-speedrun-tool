using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // What moved in the world of a run, on stage in its replay (T-1211 on;
    // Data/PartSet, Game/PartTable): doors open, lifts stand where they
    // stood, lids lift, splinters fly.
    //
    // A PICTURE ONLY. No call of the game that opens, breaks or finishes
    // anything is ever made: those play sounds, drop items, write the save.
    // A door, a lift, an animation is posed from outside with its own
    // script asleep and put back as it was found. What breaks is hidden, and
    // its pieces are copies without scripts or bodies, moved as recorded.
    // Something switched on in the run and off here is a copy too, since
    // switching the real one on would wake its scripts.
    //
    // Before its first moment a part from before the run stands as that moment
    // found it: the run had not touched it yet, the watcher may have since. What
    // broke or was taken, and an animation in the state the run found it in, is
    // left alone until then.
    //
    // WHAT THE RUN BUILT is not in the watcher's world: a fire lit, a raft
    // rowed. Its stand-in is the building's prefab stripped to what draws,
    // put where the run had it, and its parts are posed as the live ones are;
    // Game/ReplayBuildings leaves its own copy of that building out meanwhile.
    // A wall, a floor, a big raft has no prefab with its logs: the model
    // Game/ReplayBuildings put together from the recorded ones is posed itself.
    //
    // A BUILDING RECORDED WHOLE (T-1588, Game/SceneStage) is drawn there, however
    // it moved; of what stands for one here only flames and lights are seen.
    //
    // WHAT IS RIDDEN goes with a copy, of the live one when it is here: its
    // scripts would carry the watcher along (DynamicFloor) or fight the pose.
    // ------------------------------------------------------------------
    internal sealed class PartStage
    {
        private const float Reach = 0.3f;        // from where the owner stood, metres
        private const float Near = 80f;          // looked for again this near the camera
        private const float LookEvery = 0.5f;
        private const int ChecksAFrame = 40;

        private sealed class StandIn
        {
            public GameObject Holder;
            public int Building = -1;     // the run's building it stands for
            public readonly List<Renderer> Off = new List<Renderer>();   // the live one it is a copy of
            public readonly List<Light> Dark = new List<Light>();
            public GameObject Live;
            public bool Gone;             // burnt down, taken, finished: nothing stands there any more
            public bool Carried;          // it stands on something that can sail
            public Vector3 P;             // how it was put, at the time of its first part
            public Quaternion R;
            public readonly List<Actor> For = new List<Actor>();
        }

        // A building the run put up that still stands here: not there before that, and
        // from then on the run's own model of it is seen.
        private sealed class Put
        {
            public int Building;
            public GameObject Live;
            public float LookNext;
            public bool Before;           // hidden as not built yet: then nothing of it is seen
            public List<GameObject> Keep; // shown moving themselves: no stand-in has them
            public readonly List<Renderer> Off = new List<Renderer>();
            public readonly List<Light> Dark = new List<Light>();
        }

        // A door's leaf the player's body pushes: held still while any of its logs is posed.
        private sealed class Leaf
        {
            public Rigidbody Body;
            public bool Kinematic;
            public int Logs;
        }

        private sealed class Actor
        {
            public PartTrack Track;
            public StandIn By;
            public int Logs = -1;         // the run's building of recorded logs it is, or is part of
            public int Thing = -1;        // the run's building it is part of (SceneStage)
            private string _plain;
            public string Plain { get { return _plain ?? (_plain = PartSet.Plain(Track.Path)); } }
            public bool Anew;             // of a building the run put up where one like it broke: that one stands here, not it
            public Actor Next;            // on a raft that went on, the same part followed again: from there on that one says
            public float Reach = 0.5f;    // how far from there the one a load brings back can stand
            public Vector3 Log;           // where the recorded log stands
            public List<Actor> Same;      // others that may move the same log: a gate used, hit and used again
            public BuildingModel Model;
            public Component Reads;       // whose fields name the materials: the owner, or the prefab's
            public string[] Skins;
            public Renderer Skin, CopySkin;
            public bool Ghost;            // the copy is of a piece not put in yet
            public FlameAge Flames;       // of what stands for it here
            public Material SkinWas, Worn;
            public string Wears, SlideName;
            public int Slide = -1;
            public PartKind Kind;
            public string Member, Prefab;
            public int Index;
            public bool Loose;             // came off a building, and the run says how it looks
            public PieceLook Look;
            public bool On, Failed;
            public bool Rests;            // stands as the run found it until its first moment
            public Put Under;             // the run's building it is seen on, there from that one's time on
            public Component Owner;
            public Component Mine;        // the live owner, while a stand-in is made for it
            public float Away;            // a gate's log: how far from its recorded place it is here
            public GameObject Target;
            public Component From;        // whose member it is
            // As found, for the way back.
            public Transform Parent;
            public Vector3 Place;
            public Quaternion Turned;
            public Rigidbody Body;
            public bool Kinematic, Enabled, Locked;
            public Leaf Hangs;            // the body its log hangs on
            public float Share, Speed, At;
            public object State;
            public int Hash;
            public Animator Animator;
            public Animation Legacy;
            public bool Auto;
            public Transform[] Bones;
            public Vector3[] BoneP, BoneS;
            public Quaternion[] BoneR;
            public float Shown = float.NaN;
            public string ClipNow;        // the clip it shows
            // Hidden, or shown by a copy.
            public bool Hidden;
            public bool Glows;            // hidden, but for its flames and lights
            public float Over;            // of a call that broke a building: the last of it goes then
            public bool Sudden;           // its stand-in goes up only as it breaks: a lamp dark until then stays dark
            public readonly List<Renderer> Off = new List<Renderer>();
            public readonly List<Light> Dark = new List<Light>();
            public readonly SheenHide Pictures = new SheenHide();
            // A pickup whose body is only what is reached for: its place as that one sees it (Whole).
            public bool Whole;
            public Vector3 Off0;
            public Quaternion Turn0;
            // What the runner takes out of the copy, and when.
            public GameObject Emptied;    // the copy these are in
            // What lies on the watcher's own open suitcase (CoverBag).
            public Component InsideOf;
            public GameObject Inside;
            public readonly List<GameObject> Things = new List<GameObject>();
            public readonly List<float> Go = new List<float>();
            public GameObject Copy, Bared;   // Bared: the copy, its meshes off
            public readonly List<Renderer> BareOff = new List<Renderer>();
            public PartTrack Reel;        // what a cutscene's prop plays
            public Animator Plays;
        }

        private readonly ManualLogSource _log;
        private readonly List<Actor> _actors = new List<Actor>();
        private readonly List<Actor> _broken = new List<Actor>();   // the calls that broke a building
        private readonly Dictionary<string, List<Component>> _owners = new Dictionary<string, List<Component>>();
        private readonly List<GameObject> _objects = new List<GameObject>();
        private readonly List<StandIn> _standIns = new List<StandIn>();
        private readonly Dictionary<Type, UnityEngine.Object[]> _loaded = new Dictionary<Type, UnityEngine.Object[]>();
        private readonly Dictionary<Type, List<UnityEngine.Object>> _prefabs = new Dictionary<Type, List<UnityEngine.Object>>();
        private List<GameObject> _built;     // the game's finished buildings and its blueprints
        private readonly List<Transform> _bodies = new List<Transform>();
        private BuildingMaterials _ghosts;   // the look of a piece not put in yet
        private readonly List<Renderer> _read = new List<Renderer>();
        private readonly List<Light> _lights = new List<Light>();
        private readonly Collider[] _hits = new Collider[64];
        private readonly List<PartTrack> _black = new List<PartTrack>();
        private float _lookNext;
        private readonly int[] _lookAt = new int[2];   // parts that have begun, parts that have not
        private int _lookTurn, _checkAt;
        private Attempt _run;
        private Vector3[][] _logs = new Vector3[0][];
        private readonly ReplayBuildings _models;
        private readonly HungStage _hung;
        private readonly ShovedThings _shoved = new ShovedThings();
        private readonly Predicate<Component> _another;   // of the actor in _asks
        private Actor _asks;
        private readonly SceneStage _scene;
        private string _said = "";

        private static bool _bound;
        private static FieldInfo _alpha, _locked, _state;
        private static MethodInfo _update;

        public PartStage(ManualLogSource log, ReplayBuildings models, SceneStage scene)
        {
            _scene = scene;
            _log = log;
            _models = models;
            _hung = new HungStage(log);
            _another = OfAnother;
            models.StandIn = StandsFor;
        }

        private static void Bind()
        {
            if (_bound) return;
            _bound = true;
            PartTable.All();
            PartKind doors = PartTable.Named(PartTable.Doors);
            if (doors == null) return;
            _alpha = doors.Type.GetField("_alpha", PartTable.Any);
            _locked = doors.Type.GetField("_locked", PartTable.Any);
            _state = doors.Type.GetField("_state", PartTable.Any);
            _update = doors.Type.GetMethod("UpdateDoors", PartTable.Any, null, Type.EmptyTypes, null);
        }

        // --- the start and the end ---------------------------------------------------

        public void Set(Attempt run)
        {
            Clear();
            AssetIndex assets = _scene.TakeAssets();
            PartSet set = run != null ? run.Parts : null;
            bool still = set == null || set.Empty;
            if (run == null || still && run.Buildings.Count == 0) return;
            Bind();
            _run = run;
            for (int i = 0; i < run.Buildings.Count; i++) if (run.Buildings[i].State == RunBuilding.Built) Stands(i, LiveOf(run.Buildings[i]));
            if (_puts.Count > 0) _log.LogInfo("Replay parts: " + _puts.Count + " building(s) of the run still stand here, not drawn before the run built them.");
            if (still) return;
            _logs = new Vector3[run.Buildings.Count][];
            int here = 0, unknown = 0;
            for (int i = 0; i < set.Parts.Count; i++)
            {
                PartTrack t = set.Parts[i];
                PartKind kind = PartTable.Of(t);
                if (kind == null || !t.Known || t.Keys == 0) { unknown++; continue; }
                if (t.Owner == PartTable.Cams) { _black.Add(t); continue; }
                if (t.Sort == PartTrack.Clip && t.Key.StartsWith(PartTable.Scene + "*", StringComparison.Ordinal)) continue;   // its piece plays it
                Actor a = new Actor();
                a.Track = t;
                a.Kind = kind;
                PartTable.Split(t.Key, out a.Member, out a.Prefab, out a.Index);
                if (PieceLook.Is(a.Prefab))
                {
                    a.Look = PieceLook.Parse(a.Prefab);
                    a.Loose = _scene.Knows;
                    a.Prefab = null;
                }
                List<Component> all;
                if (!_owners.TryGetValue(kind.Owner, out all))
                {
                    _owners[kind.Owner] = all = new List<Component>();
                    UnityEngine.Object[] found = WakeNotes.All(kind.Type);
                    for (int k = 0; k < found.Length; k++) all.Add(found[k] as Component);
                }
                if (t.Sort == PartTrack.Hung && _scene.Covers(t)) continue;
                a.Thing = kind.Built ? _scene.ThingOf(t) : -1;
                a.Anew = _scene.TookPlace(a.Thing, Reach);
                if (kind.OnPlayer)
                {
                    a.Owner = all.Count > 0 ? all[0] : null;
                    if (a.Member == PartTable.Scene) a.Reel = ReelOf(set, t);
                }
                else if (!a.Anew) a.Owner = OwnerOf(a, all);
                if (t.Sort == PartTrack.Hung) { _hung.Add(t, kind.Type, a.Owner, a.Member); continue; }
                _actors.Add(a);
                a.Skins = PartTable.Materials(t.Owner, a.Member);
                a.Reach = kind.Ridden || _scene.Sails(a.Thing) ? 30f : 0.5f;
            }
            WatchCost.Lap("moving parts found");
            Together();
            _hung.Make(assets);
            for (int i = 0; i < _actors.Count; i++)
                if (_actors[i].Kind.Built) _actors[i].Logs = LogsOf(_actors[i]);
            for (int i = 0; i < _actors.Count; i++) if (_actors[i].Logs >= 0 && _actors[i].Owner != null) Cover(_actors[i]);
            for (int i = 0; i < _actors.Count; i++) if (_actors[i].Kind.Arc > 0f) Pair(_actors[i]);
            // Built in the run, with no logs, and still standing here as the run left it:
            // shown like one that is not here, and the live one is not drawn.
            for (int i = 0; i < _actors.Count; i++)
            {
                Actor a = _actors[i];
                if (a.Owner == null || a.Logs >= 0 || a.Kind.Ridden || a.Track.Sort == PartTrack.Piece || !UpHere(a)) continue;
                a.Mine = a.Owner;
                a.Owner = null;
            }
            for (int i = 0; i < _actors.Count; i++)
            {
                Actor a = _actors[i];
                if (a.By == null && a.Logs < 0 && a.Track.Sort != PartTrack.Piece && a.Kind.Built && (a.Owner == null || a.Kind.Ridden)) Stand(a);
            }
            for (int i = 0; i < _actors.Count; i++)
            {
                Actor a = _actors[i];
                if (a.Mine == null) continue;
                a.Owner = a.Mine;
                if (a.By != null && !_standIns.Contains(a.By)) a.By = null;   // none could be made: the live one is shown moving
                if (a.By != null) continue;
                // A hit log of no use: the run's building is seen as it is, never the live one beside it.
                if (Hit(a)) { a.Owner = null; a.Failed = true; continue; }
                // One with recorded logs is shown by those: this part is none of them.
                for (int k = _puts.Count - 1; k >= 0; k--)
                    if (!OfLogs(_puts[k]) && a.Owner.transform.IsChildOf(_puts[k].Live.transform)) _puts.RemoveAt(k);
            }
            for (int i = 0; i < _actors.Count; i++) if (Resolve(_actors[i])) here++;
            for (int i = 0; i < _actors.Count; i++) KeepSeen(_actors[i]);
            for (int i = 0; i < _actors.Count; i++)
            {
                Actor a = _actors[i];
                if (!a.Kind.Built || !Breaks(a)) continue;
                a.Over = _scene.OverAt(a.Thing, a.Track.From);
                a.Sudden = a.By != null;
                for (int k = 0; a.Sudden && k < a.By.For.Count; k++) a.Sudden = a.By.For[k].Track.From > a.Track.From - 0.1f;
                _broken.Add(a);
            }
            Rest();
            _log.LogInfo("Replay parts: the run moved " + _actors.Count + " part(s) of the world, " + here + " found here now, " + _standIns.Count + " of its building(s) stand in, " + _hung.Count + " rack(s) and garden(s) changed" +
                         (unknown > 0 ? ", " + unknown + " this version does not show" : "") + ".");
        }

        private static PartTrack ReelOf(PartSet set, PartTrack of)
        {
            string key = of.Key.Substring(0, of.Key.LastIndexOf(':'));
            for (int i = 0; i < set.Parts.Count; i++)
            {
                PartTrack t = set.Parts[i];
                if (t.Sort == PartTrack.Clip && t.Key == key && t.Owner == of.Owner && Mathf.Abs(t.From - of.From) < 1f) return t;
            }
            return null;
        }

        /// The runner's screen was black at t: asleep, knocked out, dead.
        public bool Black(float t)
        {
            for (int i = 0; i < _black.Count; i++) if (_black[i].Shown(t) && _black[i].StepAt(t) > 0) return true;
            return false;
        }

        /// Everything as it was found, every copy gone.
        public void Clear()
        {
            _hung.Clear();
            if (_ghosts != null) { _ghosts.Destroy(); _ghosts = null; }
            // The newest first: of two that hold one thing, the first one knows how it was.
            for (int i = _actors.Count - 1; i >= 0; i--)
            {
                try { Release(_actors[i]); }
                catch (Exception e) { Say("putting '" + _actors[i].Track.Key + "' back failed, " + e.Message); }
                if (_actors[i].Copy != null) UnityEngine.Object.Destroy(_actors[i].Copy);
            }
            // After its parts: they are put back within it.
            _shoved.Clear();
            for (int i = 0; i < _standIns.Count; i++)
            {
                Draw(_standIns[i].Off, _standIns[i].Dark);
                if (_standIns[i].Holder != null) UnityEngine.Object.Destroy(_standIns[i].Holder);
            }
            for (int i = 0; i < _puts.Count; i++) Draw(_puts[i].Off, _puts[i].Dark);
            _puts.Clear();
            _run = null;
            _logs = new Vector3[0][];
            _standIns.Clear();
            _loaded.Clear();
            _prefabs.Clear();
            _built = null;
            _actors.Clear();
            _broken.Clear();
            _owners.Clear();
            _black.Clear();
            _lookAt[0] = _lookAt[1] = _checkAt = 0;
            _said = "";
        }

        private void Say(string what)
        {
            if (_said.Contains(what)) return;
            _said += what;
            _log.LogWarning("Replay parts: " + what + ".");
        }

        // --- which object it is ---------------------------------------------------------

        // Where the recording says a part of this owner stands.
        private Vector3 PlaceOf(Actor a, Component owner)
        {
            if (!a.Kind.Each) return owner.transform.position;
            GameObject g = Named(a, owner);
            return g != null ? g.transform.position : new Vector3(float.MaxValue, 0f, 0f);
        }

        private Component _lastOwner;

        private Component OwnerOf(Actor a, List<Component> all)
        {
            // By name too: what stands beside it is not it.
            string called = PropSet.KindOf(Last(a.Track.Path));
            if (a.Kind.Each)
            {
                // A wall's logs come in dozens, most of one owner.
                if (a.Kind.Arc <= 0f && _lastOwner != null && a.Kind.Type.IsInstanceOfType(_lastOwner) && At(a, _lastOwner)) return _lastOwner;
                float near = float.MaxValue;
                _lastOwner = null;
                for (int i = 0; i < all.Count; i++)
                {
                    if (all[i] == null || (all[i].transform.position - a.Track.P).sqrMagnitude > 1600f || PropSet.KindOf(all[i].name) != called || !At(a, all[i])) continue;
                    if (a.Kind.Arc <= 0f) return _lastOwner = all[i];
                    float far = (PlaceOf(a, all[i]) - a.Track.P).sqrMagnitude;
                    if (far < near) { near = far; _lastOwner = all[i]; }
                }
                return _lastOwner;
            }
            Component best = null, named = null;
            float at = Reach * Reach;
            int names = 0;
            // A building that never moved is where it stood, or not here: one of its kind elsewhere is not it.
            // Nor is one from the game's pool: its number there is given to another.
            bool moves = !a.Kind.Shoved && (!a.Kind.Built || a.Kind.Ridden || a.Thing < 0 || _scene.Sails(a.Thing));
            for (int i = 0; i < all.Count; i++)
            {
                Component c = all[i];
                if (c == null) continue;
                float d = (c.transform.position - a.Track.P).sqrMagnitude;
                if (d < at && PropSet.KindOf(c.name) == called && (!a.Kind.Built || SameBuilding(a, c))) { at = d; best = c; }
                // A lift's own place moves with it: its scene path then.
                if (moves && best == null && names < 2 && c.name == Last(a.Track.Path) && TransformPath.Of(c.transform) == a.Track.Path) { named = c; names++; }
            }
            return best != null ? best : names == 1 ? named : null;
        }

        // Where one kind of building broke in the run another can stand, while here the first is back (I-1564).
        private static bool SameBuilding(Actor a, Component here) { return PartSet.SameKind(a.Plain, PartSet.Plain(TransformPath.Of(here.transform))); }

        // The outer logs of a gate that stands the other way here are further off than the
        // gate beside it may be. Of one leaf the log nearest its hinge knows whose they all
        // are: as far from it as in the run.
        private void Together()
        {
            for (int i = 0; i < _actors.Count; i++)
            {
                Actor a = _actors[i];
                if (a.Kind.Arc <= 0f || !a.Kind.Each || a.Track.Sort != PartTrack.Move) continue;
                a.Away = a.Owner != null ? (PlaceOf(a, a.Owner) - a.Track.P).magnitude : float.MaxValue;
            }
            for (int i = 0; i < _actors.Count; i++)
            {
                Actor a = _actors[i];
                if (a.Kind.Arc <= 0f || !a.Kind.Each || a.Track.Sort != PartTrack.Move) continue;
                float best = a.Away;
                Component owner = a.Owner;
                for (int k = 0; k < _actors.Count; k++)
                {
                    Actor b = _actors[k];
                    if (b == a || b.Kind != a.Kind || b.Track.Sort != PartTrack.Move || b.Owner == null || b.Away >= best || b.Track.Path != a.Track.Path || Mathf.Abs(b.Track.From - a.Track.From) > 1f) continue;
                    float here = (PlaceOf(a, b.Owner) - PlaceOf(b, b.Owner)).magnitude, then = (a.Track.P - b.Track.P).magnitude;
                    if (Mathf.Abs(here - then) > 0.05f) continue;
                    best = b.Away;
                    owner = b.Owner;
                }
                a.Owner = owner;
            }
        }

        private bool At(Actor a, Component owner)
        {
            float reach = Mathf.Max(0.05f, a.Kind.Arc);
            return (PlaceOf(a, owner) - a.Track.P).sqrMagnitude < reach * reach;
        }

        // --- what the run built of logs --------------------------------------------------

        // The run's building with recorded logs this part belongs to; -1 for none.
        private int LogsOf(Actor a)
        {
            // Flames, ropes and the like are no logs: a stand-in shows those beside them.
            if (!a.Kind.Each && !a.Kind.Ridden && a.Member != "." && a.Track.Sort != PartTrack.Piece) return -1;
            int found = LogsOf(a, a.Log = a.Track.P);
            if (found >= 0 || a.Kind.Arc <= 0f || a.Track.Way == null) return found;
            // A new gate opens itself: its logs may be recorded shut and this part's first place open. It swings through both.
            for (int i = 0; i < a.Track.Way.Keys.Count && found < 0; i++) found = LogsOf(a, a.Log = a.Track.Way.Keys[i].P);
            return found;
        }

        private int LogsOf(Actor a, Vector3 p)
        {
            bool blueprint = a.Kind.Owner == PartTable.Blueprint;
            int best = -1;
            float at = a.Kind.Ridden ? 15f * 15f : a.Kind.Each ? 0.0025f : 0.09f;
            for (int i = 0; i < _run.Buildings.Count; i++)
            {
                RunBuilding b = _run.Buildings[i];
                if (b.Pieces == null || b.Pieces.Items.Count == 0 || b.State != (blueprint ? RunBuilding.Placed : RunBuilding.Built) || b.T > a.Track.From + 1f) continue;
                if (!a.Kind.Each)
                {
                    if (a.Kind.Ridden && (b.Kind == null || b.Kind.IndexOf("Raft", StringComparison.Ordinal) < 0)) continue;
                    float d = (b.P - p).sqrMagnitude;
                    if (d < at) { at = d; best = i; }
                    continue;
                }
                float reach = b.Center.magnitude + b.Size.magnitude;
                if ((b.P - p).sqrMagnitude > reach * reach) continue;
                Vector3[] logs = _logs[i] ?? (_logs[i] = PlacesOf(b));
                for (int k = 0; k < logs.Length; k++)
                {
                    float d = (logs[k] - p).sqrMagnitude;
                    if (d < at) { at = d; best = i; }
                }
            }
            return best;
        }

        private static Vector3[] PlacesOf(RunBuilding b)
        {
            Vector3[] all = new Vector3[b.Pieces.Items.Count];
            Quaternion r = Quaternion.Euler(b.Euler);
            for (int i = 0; i < all.Length; i++) all[i] = b.P + r * b.Pieces.Items[i].P;
            return all;
        }

        // The building's model is made after this stage is set, and made anew with another setting.
        private void Bind(Actor a)
        {
            BuildingModel m = _models.ModelOf(_run, a.Logs);
            if (m == null || m.Holder == null) return;
            RunBuilding b = _run.Buildings[a.Logs];
            bool one = a.Kind.Each || a.Track.Sort == PartTrack.Piece;
            if (one)
            {
                Quaternion back = Quaternion.Inverse(Quaternion.Euler(b.Euler));
                Vector3 p = a.Track.Way != null && a.Track.Way.Keys.Count > 0 ? a.Track.Way.Keys[0].P : a.Track.P;
                a.Target = m.PieceAt(back * (p - b.P), a.Track.Sort == PartTrack.Piece ? 0.4f : 0.06f);   // one blown away has moved by its first reading
                // A gate's log hangs there only while its leaf does: else where it was built.
                if (a.Target == null && a.Track.Sort == PartTrack.Move) a.Target = m.PieceAt(back * (a.Log - b.P), 0.06f);
                if (a.Target != null && a.Kind.New && a.Kind.Each)
                {
                    Component from = PrefabOf(a);
                    GameObject like = from != null ? Named(a, from) : null;
                    Renderer r = like != null ? like.GetComponent<Renderer>() : null;
                    if (r != null) m.Wear(a.Target, r);
                }
            }
            else if (a.Track.Sort == PartTrack.Move || a.Track.Sort == PartTrack.Switch && a.Member == ".") a.Target = m.Holder;
            a.Model = a.Target != null ? m : null;
        }

        private static string Last(string path)
        {
            int at = path.LastIndexOf('/');
            return at >= 0 ? path.Substring(at + 1) : path;
        }

        // The object the key names, from the owner. A piece only needs what it is copied from.
        private bool Resolve(Actor a)
        {
            if (a.Logs >= 0) return true;
            if (a.Track.Sort == PartTrack.Piece) return a.Target != null || Source(a) || a.Loose;
            if (a.By != null) return a.Target != null;
            a.Reads = a.Owner;
            a.Target = a.Owner != null ? Named(a, a.Owner) : null;
            // The script on the watcher's player has not met it: by its place in the scene.
            if (a.Target == null && a.Kind.OnPlayer) a.Target = GameObject.Find(a.Track.Path);
            return a.Target != null;
        }

        private GameObject Named(Actor a, Component owner)
        {
            if (a.Track.Sort == PartTrack.Share) return owner.gameObject;
            PartTable.Objects(owner, a.Member, _objects);
            if (a.Track.Key.IndexOf(':') < 0) return _objects.Count > 0 ? _objects[0] : null;
            PartTable.Bodies(_objects.Count > 0 ? _objects[0] : null, _bodies);
            return a.Index < _bodies.Count ? _bodies[a.Index].gameObject : null;
        }

        // Everything of a type in memory, prefabs too: one search a replay.
        private UnityEngine.Object[] Loaded(Type t)
        {
            UnityEngine.Object[] all;
            if (!_loaded.TryGetValue(t, out all)) _loaded[t] = all = Resources.FindObjectsOfTypeAll(t);
            return all;
        }

        // The run built it and it still stands here, as the run left it: the
        // run's own model shows it, so the live one is not drawn meanwhile.
        private void Cover(Actor a)
        {
            GameObject live = a.Owner.gameObject;
            GameObject top = a.Kind.Ridden ? null : TopAt(a.Owner.transform, _run.Buildings[a.Logs].P);
            if (top != null) { Stands(a.Logs, top); return; }
            if (a.Kind.Ridden)
            {
                PartTable.Objects(a.Owner, "_rb", _objects);
                if (_objects.Count > 0 && _objects[0] != null) live = _objects[0];
            }
            else if (a.Kind.Arc > 0f) return;   // another gate beside it
            StandIn s = null;
            for (int i = 0; i < _standIns.Count && s == null; i++) if (_standIns[i].Holder == null && ReferenceEquals(_standIns[i].Live, live)) s = _standIns[i];
            if (s == null)
            {
                s = new StandIn();
                s.Live = live;
                _standIns.Add(s);
            }
            s.For.Add(a);
        }

        private readonly List<Put> _puts = new List<Put>();

        private void Stands(int building, GameObject live)
        {
            if (live == null || _scene.GoneBefore(live, _run.Buildings[building])) return;
            for (int i = 0; i < _puts.Count; i++)
                if (ReferenceEquals(_puts[i].Live, live))
                {
                    // Built there twice: it is the last one.
                    _puts[i].Building = Mathf.Max(_puts[i].Building, building);
                    return;
                }
            Put p = new Put();
            p.Building = building;
            p.Live = live;
            _puts.Add(p);
        }

        // The highest object above (or at) this one that stands where the building was put.
        private static GameObject TopAt(Transform one, Vector3 p)
        {
            GameObject top = null;
            for (; one != null; one = one.parent) if ((one.position - p).sqrMagnitude <= 0.0025f) top = one.gameObject;
            return top;
        }

        // The run's building as it stands here, by what the physics meets of it; null when it does not.
        private static GameObject LiveOf(RunBuilding b)
        {
            Quaternion r = Quaternion.Euler(b.Euler);
            Collider[] near = Physics.OverlapSphere(b.P + r * b.Center, Mathf.Clamp(b.Size.magnitude * 0.5f, 2f, 20f), ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < near.Length; i++)
            {
                GameObject top = TopAt(near[i].transform, b.P);
                // Two walls can begin at one corner: turned alike too.
                if (top != null && Quaternion.Angle(top.transform.rotation, r) < 3f && top.GetComponentInChildren<Renderer>() != null) return top;
            }
            return null;
        }

        private bool OfLogs(Put p)
        {
            BuildingPieces logs = _run.Buildings[p.Building].Pieces;
            return logs != null && logs.Items.Count > 0;
        }

        // Which parts stand as the run found them until their first moment.
        private void Rest()
        {
            for (int i = 0; i < _actors.Count; i++)
            {
                Actor a = _actors[i];
                bool did = a.Rests;
                a.Rests = false;
                if (a.Owner == null || a.Target == null || a.By != null || a.Mine != null || a.Logs >= 0 || a.Kind.OnPlayer || a.Kind.Ridden || a.Failed || !(a.On && did || Found(a))) continue;
                a.Rests = true;
                // Of several that move one thing, the first held: it is let go last.
                for (int k = 0; k < i && a.Rests; k++)
                {
                    Actor b = _actors[k];
                    if (ReferenceEquals(b.Target, a.Target) && b.Track.Sort == a.Track.Sort) a.Rests = false;
                }
            }
        }

        // The track begins with how the run found the part.
        private static bool Found(Actor a)
        {
            PartTrack t = a.Track;
            if (t.Sort == PartTrack.Piece) return false;
            // Gone from a call on: that says nothing of before.
            if (t.Sort == PartTrack.Switch) return t.Steps.Count > 1 || t.Steps[0].V > 0f;
            if (t.Sort != PartTrack.Clip) return true;
            Animator plays = PartTable.AnimatorOf(a.Target);
            if (plays == null) return true;
            if (!plays.isActiveAndEnabled || !plays.isInitialized || plays.layerCount == 0) return false;
            // In the same state it goes on by itself (an idle one would stand still).
            return plays.GetCurrentAnimatorStateInfo(0).fullPathHash.ToString(CultureInfo.InvariantCulture) != t.Clips[0].State;
        }

        private static bool Followed(Actor a, float t) { return a.Next != null && t >= a.Next.Track.From; }

        private bool Due(Actor a, float t)
        {
            return a.Track.Shown(t) && !Followed(a, t) || a.Rests && t < a.Track.From && (a.Under == null || t >= _run.Buildings[a.Under.Building].T);
        }

        private void KeepSeen(Actor a)
        {
            if (a.Owner == null || a.Target == null || a.By != null || a.Logs >= 0 || a.Track.Sort == PartTrack.Piece) return;
            for (int i = 0; i < _puts.Count; i++)
            {
                if (a.Kind.Each && OfLogs(_puts[i]) || !a.Target.transform.IsChildOf(_puts[i].Live.transform)) continue;
                if (_puts[i].Keep == null) _puts[i].Keep = new List<GameObject>();
                _puts[i].Keep.Add(a.Target);
                a.Under = _puts[i];
            }
        }

        private void HidePut(Put p, float t)
        {
            if (p.Live == null) return;
            // One the run has no model of (a box) is seen itself from then on.
            bool before = t < _run.Buildings[p.Building].T;
            if (before != p.Before && p.Keep != null)
            {
                Draw(p.Off, p.Dark);
                p.LookNext = 0f;
            }
            p.Before = before;
            bool hide = before || _models.ModelOf(_run, p.Building) != null || StandsFor(_run, p.Building);
            if (!hide) { if (p.Off.Count > 0 || p.Dark.Count > 0) Draw(p.Off, p.Dark); return; }
            for (int k = 0; k < p.Off.Count; k++) if (p.Off[k] != null && p.Off[k].enabled) p.Off[k].enabled = false;
            if (Time.realtimeSinceStartup < p.LookNext) return;
            // Parts of it come and go with the distance.
            p.LookNext = Time.realtimeSinceStartup + LookEvery;
            if (before || p.Keep == null) { Hide(p.Live, p.Off, p.Dark); return; }
            p.Live.GetComponentsInChildren<Renderer>(false, _read);
            for (int i = 0; i < _read.Count; i++)
            {
                bool keep = !_read[i].enabled;
                for (int k = 0; k < p.Keep.Count && !keep; k++) keep = p.Keep[k] != null && _read[i].transform.IsChildOf(p.Keep[k].transform);
                if (keep) continue;
                _read[i].enabled = false;
                p.Off.Add(_read[i]);
            }
            _read.Clear();
        }

        // This owner is part of a building the run put up; false for one from before it.
        private bool UpHere(Actor a)
        {
            if (!a.Kind.Built || a.Kind.Owner == PartTable.Blueprint) return false;
            for (int i = 0; i < _run.Buildings.Count; i++)
            {
                RunBuilding b = _run.Buildings[i];
                if (b.State != RunBuilding.Built || b.T > a.Track.From + 1f) continue;
                GameObject top = TopAt(a.Owner.transform, b.P);
                if (top == null || _scene.GoneBefore(top, b)) continue;
                Stands(i, top);
                return true;
            }
            return false;
        }

        // The other parts that name this log: a log is named by where it first stood.
        private void Pair(Actor a)
        {
            for (int i = 0; i < _actors.Count; i++)
            {
                Actor b = _actors[i];
                if (b == a || !b.Kind.Each || b.Track.Sort != PartTrack.Move || (b.Track.P - a.Track.P).sqrMagnitude > 0.0001f) continue;
                if (a.Same == null) a.Same = new List<Actor>();
                if (b.Same == null) b.Same = new List<Actor>();
                if (!a.Same.Contains(b)) a.Same.Add(b);
                if (!b.Same.Contains(a)) b.Same.Add(a);
            }
        }

        // Another part has moved the same log since: that one says where it is.
        private static bool Older(Actor a, float t)
        {
            if (a.Same == null) return false;
            float last = a.Track.Way.LastKey(t);
            for (int i = 0; i < a.Same.Count; i++)
            {
                Actor b = a.Same[i];
                if (!b.Failed && ReferenceEquals(b.Target, a.Target) && b.Track.Shown(t) && b.Track.Way.LastKey(t) > last) return true;
            }
            return false;
        }

        /// The prefab a recorded building came from: the owner's scene path ends
        /// in the prefab's own.
        private Component PrefabOf(Actor a)
        {
            Component of = PrefabIn(BuiltFrom(a.Kind.Type), a.Plain);
            return of != null ? of : PrefabIn(Loaded(a.Kind.Type), a.Plain);
        }

        private static Component PrefabIn(IList<UnityEngine.Object> all, string path)
        {
            for (int i = 0; i < all.Count; i++)
            {
                Component c = all[i] as Component;
                if (c == null || c.gameObject.scene.IsValid()) continue;
                string own = PartSet.Plain(TransformPath.Of(c.transform));
                if (path == own || path.EndsWith("/" + own, StringComparison.Ordinal)) return c;
            }
            return null;
        }

        // Those of a type in what the game builds with, which it holds itself: the search of all that is loaded takes some 25 ms.
        private List<UnityEngine.Object> BuiltFrom(Type t)
        {
            List<UnityEngine.Object> all;
            if (_prefabs.TryGetValue(t, out all)) return all;
            if (_built == null) BuildingPrefabs.All(_built = new List<GameObject>(), _built);
            _prefabs[t] = all = new List<UnityEngine.Object>();
            for (int i = 0; i < _built.Count; i++)
            {
                Component[] of = _built[i] != null ? _built[i].GetComponentsInChildren(t, true) : new Component[0];
                for (int k = 0; k < of.Length; k++) all.Add(of[k]);
            }
            return all;
        }

        private void Stand(Actor first)
        {
            // An older recording's door, known by its script's place: the run's logs show it.
            if (first.Kind.Arc > 0f && first.Member.IndexOf("%r", StringComparison.Ordinal) < 0) return;
            bool live = first.Owner != null;
            Component prefab = live ? first.Owner : PrefabOf(first);
            if (prefab == null) return;
            // Of a building the run did not put up nobody knows here how it stood: a hit log alone does not say.
            Vector3 stood = Vector3.zero;
            Quaternion lay = Quaternion.identity;
            int hit = Hit(first) ? HitOf(first, prefab, ref stood, ref lay) : -1;
            if (Hit(first) && hit < 0) return;
            StandIn s = new StandIn();
            GameObject root = prefab.transform.root.gameObject;
            if (live)
            {
                // The raft itself, whatever it is moored to.
                PartTable.Objects(prefab, first.Member == "%root" ? "%root" : "_rb", _objects);
                if (_objects.Count > 0 && _objects[0] != null && prefab.transform.IsChildOf(_objects[0].transform)) root = _objects[0];
                s.Live = root;
            }
            s.Holder = new GameObject("ForestOverlay_StandIn");
            s.Holder.SetActive(false);
            GameObject g = UnityEngine.Object.Instantiate(root, s.Holder.transform) as GameObject;
            Dictionary<Type, Component[]> mine = new Dictionary<Type, Component[]>(), theirs = new Dictionary<Type, Component[]>();
            Component[] of = mine[first.Kind.Type] = root.GetComponentsInChildren(first.Kind.Type, true), its = theirs[first.Kind.Type] = g.GetComponentsInChildren(first.Kind.Type, true);
            int at = Array.IndexOf(of, prefab);
            if (at < 0 || at >= its.Length) { UnityEngine.Object.Destroy(s.Holder); return; }
            Component owner = its[at];
            // Turned and put so that the part the recording names stands where it stood; a hit one as the run put it up.
            GameObject known = hit >= 0 ? g : first.Kind.Each ? Named(first, owner) : owner.gameObject;
            if (known == null) { UnityEngine.Object.Destroy(s.Holder); return; }
            Vector3 place = known.transform.position, to = hit >= 0 ? stood : first.Track.P;
            Turn r = first.Track.R;
            Quaternion turn = (hit >= 0 ? lay : new Quaternion(r.X, r.Y, r.Z, r.W)) * Quaternion.Inverse(known.transform.rotation);
            // Everything the run says of this one, by whichever of its scripts.
            List<Component> owners = new List<Component>();
            List<GameObject> logs = new List<GameObject>();
            Dictionary<Component, Drawn> drawn = new Dictionary<Component, Drawn>();
            for (int i = 0; i < _actors.Count; i++)
            {
                Actor a = _actors[i];
                if (a.By != null || a.Logs >= 0 || a.Track.Sort == PartTrack.Piece || (a.Owner == null) == live) continue;
                if (a.Kind.Type != first.Kind.Type && (live || !a.Kind.Built)) continue;
                // Another kind of building that stood in the same place before or after.
                if (!live && a.Kind.Built && ("/" + a.Plain + "/").IndexOf("/" + PropSet.KindOf(root.name) + "/", StringComparison.Ordinal) < 0) continue;
                // What is steered goes whole: a log held where the hit found it would stay behind.
                if (first.Kind.Ridden && Hit(a)) continue;
                if (!theirs.TryGetValue(a.Kind.Type, out its))
                {
                    mine[a.Kind.Type] = root.GetComponentsInChildren(a.Kind.Type, true);
                    theirs[a.Kind.Type] = its = g.GetComponentsInChildren(a.Kind.Type, true);
                }
                for (int k = 0; k < its.Length; k++)
                {
                    GameObject log = null;
                    if (Hit(a))
                    {
                        Drawn d;
                        if (!drawn.TryGetValue(its[k], out d)) drawn[its[k]] = d = new Drawn(its[k], turn, place, to);
                        int n = LogMatch.Nearest(d.Places, d.Turns, d.Taken, a.Track.P, a.Track.R, HitReach);
                        if (n >= 0) d.Taken[n] = true;
                        log = n >= 0 ? d.Things[n] : Again(a, s.For, logs);
                        if (log == null) continue;
                    }
                    else if (a != first && !Beside(first, a, turn * (PlaceOf(a, its[k]) - place) + to)) continue;
                    s.For.Add(a);
                    owners.Add(a == first && log == null ? owner : its[k]);
                    logs.Add(log);
                    break;
                }
            }
            // Its parts are named by scripts that go next, and so do the clips of a legacy Animation.
            List<Animation> clips = new List<Animation>();
            for (int i = 0; i < s.For.Count; i++)
            {
                Actor a = s.For[i];
                a.By = s;
                a.Reads = mine[a.Kind.Type][Array.IndexOf(theirs[a.Kind.Type], owners[i])];
                // `%root` of the copy is the copy, not what holds it.
                a.Target = logs[i] != null ? logs[i] : a.Member == "%root" ? g : Named(a, owners[i]);
                Animation legacy = a.Target != null && a.Track.Sort == PartTrack.Clip ? a.Target.GetComponent<Animation>() : null;
                if (legacy != null && !clips.Contains(legacy)) clips.Add(legacy);
            }
            List<GameObject> on = new List<GameObject>();
            List<List<AnimationClip>> kept = new List<List<AnimationClip>>();
            for (int i = 0; i < clips.Count; i++)
            {
                List<AnimationClip> l = new List<AnimationClip>();
                foreach (AnimationState st in clips[i]) l.Add(st.clip);
                on.Add(clips[i].gameObject);
                kept.Add(l);
            }
            foreach (Renderer far in BuildingPieceReader.FarLevels(g)) far.enabled = false;
            if (live) Lit(root, g, false);
            ArmsReplica.Strip(g);
            int left = ArmsReplica.Remaining(g);
            if (left > 0)
            {
                for (int i = 0; i < s.For.Count; i++) { s.For[i].Target = null; s.For[i].Failed = live; }
                UnityEngine.Object.Destroy(s.Holder);
                Say("'" + root.name + "' has no stand-in, " + left + " component(s) could not be removed");
                return;
            }
            for (int i = 0; i < on.Count; i++)
            {
                Animation again = on[i].AddComponent<Animation>();
                again.playAutomatically = false;
                for (int k = 0; k < kept[i].Count; k++) if (kept[i][k] != null) again.AddClip(kept[i][k], kept[i][k].name);
            }
            // The holder at the origin until here: now so that the owner stands as recorded.
            s.Holder.transform.rotation = turn;
            s.Holder.transform.position = to - turn * place;
            s.P = s.Holder.transform.position;
            s.R = turn;
            s.Carried = !live && hit < 0 && !first.Kind.Each && !first.Kind.Ridden;
            if (live)
            {
                Component from = PrefabOf(first);
                root = from != null ? from.transform.root.gameObject : null;
            }
            // A building shown as the run drew it: its flames and lights are what is wanted of this one.
            if (_scene.Covers(first.Track)) _scene.Bare(g);
            for (int i = 0; s.Carried && i < s.For.Count; i++)
                for (int k = 0; k < s.For.Count; k++)
                {
                    Actor a = s.For[i], b = s.For[k];
                    if (a.Track.Sort != PartTrack.Switch || b.Track.Sort != PartTrack.Switch || a.Kind != b.Kind || a.Member != b.Member || !ReferenceEquals(a.Target, b.Target) || b.Track.From <= a.Track.From) continue;
                    if (a.Next == null || b.Track.From < a.Next.Track.From) a.Next = b;
                }
            if (Draws(g)) s.Building = hit >= 0 ? hit : BuildingOf(first, root, g.transform.position, live ? 5f : 30f);
            _standIns.Add(s);
        }

        // `a` is recorded where the same building's script stood as `first` was: there, or carried on by the raft both are on.
        private bool Beside(Actor first, Actor a, Vector3 at)
        {
            if ((at - a.Track.P).sqrMagnitude <= 0.0025f) return true;
            // From the earlier to the later: a load may have put another raft in its place since.
            bool later = a.Track.From > first.Track.From;
            Actor from = later ? first : a, to = later ? a : first;
            Vector3 p = later ? at : a.Track.P;
            Quaternion r = Quaternion.identity;
            return _scene.Carry(from.Thing, from.Track.From, to.Thing, to.Track.From, from.Reach, ref p, ref r) && (p - (later ? a.Track.P : at)).sqrMagnitude <= OnRaft * OnRaft;
        }

        private const float HitReach = 0.05f, OnRaft = 0.3f;

        // A log a hit turned: known by where it lay, its number is another one in the prefab.
        private static bool Hit(Actor a) { return a.Kind.Each && a.Track.Sort == PartTrack.Move && a.Member.StartsWith("%r", StringComparison.Ordinal); }

        // What is drawn below a script, where it lies once the copy stands in its place.
        private sealed class Drawn
        {
            public readonly GameObject[] Things;
            public readonly Vector3[] Places;
            public readonly Turn[] Turns;
            public readonly bool[] Taken;

            public Drawn(Component below, Quaternion turn, Vector3 place, Vector3 to)
            {
                List<GameObject> all = new List<GameObject>();
                PartTable.Objects(below, "%r", all);
                Things = all.ToArray();
                Places = new Vector3[Things.Length];
                Turns = new Turn[Things.Length];
                Taken = new bool[Things.Length];
                for (int i = 0; i < Things.Length; i++)
                {
                    Places[i] = turn * (Things[i].transform.position - place) + to;
                    Quaternion q = turn * Things[i].transform.rotation;
                    Turns[i] = new Turn(q.x, q.y, q.z, q.w);
                }
            }
        }

        // The run's building that has a log where this one lay, and how it stood then; -1 for none.
        private int HitOf(Actor a, Component prefab, ref Vector3 stood, ref Quaternion lay)
        {
            Transform root = prefab.transform.root;
            PartTable.Objects(prefab, "%r", _objects);
            int best = -1;
            float at = HitReach * HitReach;
            for (int i = 0; i < _run.Buildings.Count; i++)
            {
                RunBuilding b = _run.Buildings[i];
                if (b.State != RunBuilding.Built || b.T > a.Track.From + 1f || (b.P - a.Track.P).sqrMagnitude > 1600f || Taken(i)) continue;
                Quaternion turn = Quaternion.Euler(b.Euler) * Quaternion.Inverse(root.rotation);
                for (int k = 0; k < _objects.Count; k++)
                {
                    float d = (turn * (_objects[k].transform.position - root.position) + b.P - a.Track.P).sqrMagnitude;
                    if (d < at) { at = d; best = i; }
                }
            }
            // A raft's logs lie alike: one of another log's place says nothing.
            if (best < 0 || Floats(_run.Buildings[best]))
            {
                if (Rowed(a)) return -1;
                int settled = Settled(a, prefab, ref stood, ref lay);
                if (settled >= 0 || best < 0) return settled;
            }
            stood = _run.Buildings[best].P;
            lay = Quaternion.Euler(_run.Buildings[best].Euler);
            return best;
        }

        // Hit again when its number had changed: a second track of one log begins at the same place, turned the same.
        private static GameObject Again(Actor a, List<Actor> before, List<GameObject> logs)
        {
            GameObject log = null;
            for (int i = 0; i < before.Count; i++)
            {
                Actor b = before[i];
                if (logs[i] == null || (b.Track.P - a.Track.P).sqrMagnitude > 1e-6f || Mathf.Abs(Turn.Dot(b.Track.R, a.Track.R)) < 0.99999f) continue;
                if (a.Same == null) a.Same = new List<Actor>();
                if (b.Same == null) b.Same = new List<Actor>();
                a.Same.Add(b);
                b.Same.Add(a);
                log = logs[i];
            }
            return log;
        }

        // One of these was steered in the run: its own stand-in shows where it goes, a hit one beside it would be a second.
        private bool Rowed(Actor hit)
        {
            string top = hit.Plain.Split('/')[0];
            for (int i = 0; i < _actors.Count; i++)
                if (_actors[i].Kind.Ridden && _actors[i].Plain.Split('/')[0] == top) return true;
            return false;
        }

        private const int SettledLogs = 24;

        private static bool Floats(RunBuilding b) { return b.Kind != null && (b.Kind.IndexOf("Raft", StringComparison.Ordinal) >= 0 || b.Kind.IndexOf("HouseBoat", StringComparison.Ordinal) >= 0); }

        // One that has sunk, slid or drifted since it was put up: how it stood fits
        // the most of the logs one hit turned, and is the nearest to where it was put.
        private int Settled(Actor a, Component prefab, ref Vector3 stood, ref Quaternion lay)
        {
            string why;
            Dictionary<string, GameObject> prefabs = BuildingPrefabs.Read(out why);
            if (prefabs == null) return -1;
            Transform root = prefab.transform.root;
            int near = -1;
            float reach = 0f;
            for (int i = 0; i < _run.Buildings.Count; i++)
            {
                RunBuilding b = _run.Buildings[i];
                GameObject g;
                if (b.State != RunBuilding.Built || b.T > a.Track.From + 1f || b.Kind == null || !prefabs.TryGetValue(b.Kind, out g) || g != root.gameObject || Taken(i)) continue;
                float can = (Floats(b) ? 30f : 1f) + b.Center.magnitude + b.Size.magnitude;
                float d = (b.P - a.Track.P).magnitude;
                if (d < can && (near < 0 || d < reach)) { near = i; reach = d; }
            }
            if (near < 0) return -1;
            RunBuilding of = _run.Buildings[near];
            bool floats = Floats(of);
            List<Vector3> logs = new List<Vector3>();
            for (int i = 0; i < _actors.Count && logs.Count < SettledLogs; i++)
            {
                Actor o = _actors[i];
                if (Hit(o) && o.Kind.Type == a.Kind.Type && o.By == null && o.Logs < 0 && o.Track.Path == a.Track.Path && Mathf.Abs(o.Track.From - a.Track.From) < 1f && (o.Track.P - a.Track.P).sqrMagnitude < 400f) logs.Add(o.Track.P);
            }
            Quaternion r = new Quaternion(a.Track.R.X, a.Track.R.Y, a.Track.R.Z, a.Track.R.W), put = Quaternion.Euler(of.Euler);
            Vector3[] own = new Vector3[_objects.Count];
            for (int k = 0; k < own.Length; k++) own[k] = _objects[k].transform.position - root.position;
            int most = 0;
            float off = 0f;
            for (int k = 0; k < own.Length; k++)
            {
                Quaternion turn = r * Quaternion.Inverse(_objects[k].transform.rotation);
                Vector3 p = a.Track.P - turn * own[k];
                float away = (p - of.P).magnitude;
                if (away > (floats ? 30f : 1f) || !floats && Quaternion.Angle(turn * root.rotation, put) > 15f) continue;
                int fit = 0;
                for (int l = 0; l < logs.Count; l++)
                    for (int n = 0; n < own.Length; n++)
                        if ((turn * own[n] + p - logs[l]).sqrMagnitude < HitReach * HitReach) { fit++; break; }
                if (fit < most || fit == most && away >= off) continue;
                most = fit;
                off = away;
                stood = p;
                lay = turn * root.rotation;
            }
            // Fewer than half of them: nothing that stood there.
            return most * 2 > logs.Count ? near : -1;
        }

        private bool Draws(GameObject g)
        {
            g.GetComponentsInChildren<Renderer>(true, _read);
            bool any = false;
            for (int i = 0; i < _read.Count && !any; i++) any = _read[i].enabled && FigureLook.SubMeshes(_read[i]) > 0;
            _read.Clear();
            return any;
        }

        // Which of the run's buildings a stand-in is. A raft drifts between its
        // last log and the first oar: the nearest of its kind then.
        private int BuildingOf(Actor a, GameObject prefab, Vector3 place, float drift)
        {
            string why;
            Dictionary<string, GameObject> prefabs = BuildingPrefabs.Read(out why);
            string state = a.Kind.Owner == PartTable.Blueprint ? RunBuilding.Placed : RunBuilding.Built;
            int best = -1;
            float at = float.MaxValue;
            for (int i = 0; i < _run.Buildings.Count; i++)
            {
                RunBuilding b = _run.Buildings[i];
                if (b.State != state || b.T > a.Track.From + 1f || Taken(i)) continue;
                GameObject g;
                bool kind = prefabs != null && b.Kind != null && prefabs.TryGetValue(b.Kind, out g) && ReferenceEquals(g, prefab);
                float d = (b.P - place).sqrMagnitude, reach = kind && a.Kind.Ridden ? drift : 0.3f;
                if (d < at && d < reach * reach) { at = d; best = i; }
            }
            return best;
        }

        private bool Taken(int building)
        {
            for (int i = 0; i < _standIns.Count; i++) if (_standIns[i].Building == building) return true;
            return false;
        }

        /// A stand-in is up for this building of the run: its plain copy is not wanted (Game/ReplayBuildings).
        public bool StandsFor(Attempt run, int building)
        {
            if (!ReferenceEquals(run, _run)) return false;
            for (int i = 0; i < _standIns.Count; i++)
                if (_standIns[i].Building == building && _standIns[i].Holder != null && (_standIns[i].Gone || _standIns[i].Holder.activeSelf)) return true;
            return false;
        }

        private bool Source(Actor a)
        {
            if (a.Member == PartTable.Scene)
            {
                a.Target = Resources.Load(a.Prefab) as GameObject;
                return a.Target != null;
            }
            a.Target = SourceOf(a, a.Owner);
            if (a.Target != null) return true;
            // Its owner is not here (its cave is not loaded, or the run made it): another of its kind has the same pieces.
            string name = PropSet.KindOf(Last(a.Track.Path));
            return SourceIn(a, BuiltFrom(a.Kind.Type), name) || SourceIn(a, Loaded(a.Kind.Type), name);
        }

        private bool SourceIn(Actor a, IList<UnityEngine.Object> any, string name)
        {
            for (int i = 0; i < any.Count && a.Target == null; i++)
            {
                Component c = any[i] as Component;
                if (c != null && (a.Prefab != null || PropSet.KindOf(c.name) == name)) a.Target = SourceOf(a, c);
            }
            return a.Target != null;
        }

        private GameObject SourceOf(Actor a, Component owner)
        {
            if (owner == null) return null;
            PartTable.Objects(owner, a.Member, _objects);
            for (int i = 0; i < _objects.Count; i++)
            {
                if (_objects[i] == null || a.Prefab != null && PropSet.KindOf(_objects[i].name) != a.Prefab) continue;
                a.From = owner;
                if (a.Index < 0) return _objects[i];
                PartTable.Bodies(_objects[i], _bodies);
                if (a.Prefab != null && a.Index == 0 && AsWhole(a, _objects[i].transform)) return _objects[i];
                if (a.Index < _bodies.Count) return _bodies[a.Index].gameObject;
            }
            return null;
        }

        // A small pickup has its Rigidbody on the trigger beside its mesh (live: the cloth in a suitcase): a copy of the
        // body alone draws nothing. Where none of the bodies draws anything, the first stands for the whole thing.
        private bool AsWhole(Actor a, Transform root)
        {
            a.Whole = false;
            Transform body = _bodies[0];
            if (body == root || !Pictured(root)) return false;
            for (int i = 0; i < _bodies.Count; i++) if (Pictured(_bodies[i])) return false;
            Quaternion back = Quaternion.Inverse(body.rotation);
            a.Off0 = back * (root.position - body.position);
            a.Turn0 = back * root.rotation;
            return a.Whole = true;
        }

        // Something is drawn below it, but for the game's round pictures at a key.
        private bool Pictured(Transform of)
        {
            of.GetComponentsInChildren<Renderer>(true, _read);
            bool any = false;
            for (int i = 0; i < _read.Count && !any; i++) any = !SheenHide.Is(_read[i]);
            _read.Clear();
            return any;
        }

        private static readonly List<Transform> Goes = new List<Transform>();
        private static readonly List<string> Names = new List<string>(), States = new List<string>();
        private static readonly List<Vector3> Places = new List<Vector3>();
        private static readonly List<float> Times = new List<float>();
        private const float TakenReach = 1f;   // metres: it can be pushed between opening and taking

        // The things in a copy of an opened suitcase that the runner takes out later.
        private void Fill(Actor a)
        {
            a.Emptied = a.Copy;
            a.Things.Clear();
            a.Go.Clear();
            if (_run.World == null || _run.World.Empty) return;
            WorldStage.PickupsIn(a.Target, Goes, Names);
            if (Goes.Count == 0) return;
            States.Clear();
            Places.Clear();
            for (int i = 0; i < Goes.Count; i++)
            {
                States.Add(WorldMark.GoneAs(Goes[i].name, Goes[i].parent != null));
                Places.Add(Goes[i].position);
            }
            _run.World.TakenAt(a.Track.From, Names, States, Places, TakenReach, Times);
            // Stripped, but still the same objects in the same order.
            Transform[] of = a.Target.GetComponentsInChildren<Transform>(true), copy = a.Copy.transform.GetChild(0).GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < Goes.Count && of.Length == copy.Length; i++)
            {
                int at = Array.IndexOf(of, Goes[i]);
                if (Times[i] == float.MaxValue || at <= 0) continue;
                a.Things.Add(copy[at].gameObject);
                a.Go.Add(Times[i]);
                AsDrawn(Goes[i], copy[at]);
            }
            Goes.Clear();
            Names.Clear();
        }

        // One that Game/WorldStage hides just now is dark in the copy too.
        private void AsDrawn(Transform of, Transform copy)
        {
            Renderer[] a = of.GetComponentsInChildren<Renderer>(true), b = copy.GetComponentsInChildren<Renderer>(true);
            if (a.Length != b.Length) return;
            for (int i = 0; i < a.Length; i++) if (!SheenHide.Is(a[i]) && b[i].enabled) return;
            for (int i = 0; i < a.Length; i++) if (!SheenHide.Is(a[i])) b[i].enabled = true;
        }

        // The watcher's own open suitcase, and what lies on it: what else hid some of it (Game/WorldStage) may have lit it since.
        private void CoverBag(Actor a)
        {
            if (!ReferenceEquals(a.InsideOf, a.Owner))
            {
                a.InsideOf = a.Owner;
                PartTable.Objects(a.Owner, "InsidePos", _objects);
                a.Inside = _objects.Count > 0 ? _objects[0] : null;
            }
            Cover(a, a.Target);
            if (a.Inside != null) Cover(a, a.Inside);
        }

        private void Cover(Actor a, GameObject g)
        {
            g.GetComponentsInChildren<Renderer>(false, _read);
            bool any = false;
            for (int i = 0; i < _read.Count; i++)
            {
                if (!_read[i].enabled || SheenHide.Is(_read[i])) continue;
                _read[i].enabled = false;
                if (!a.Off.Contains(_read[i])) a.Off.Add(_read[i]);
                any = true;
            }
            _read.Clear();
            if (any) a.Pictures.Hide(g);
        }

        // One part that has begun and is not found, when the camera is near: its
        // cave or its zone may have come in since.
        private void LookFor(float t, Vector3 eye)
        {
            if (Time.realtimeSinceStartup < _lookNext) return;
            _lookNext = Time.realtimeSinceStartup + LookEvery;
            // In turn, so that what is gone for good delays none of the others.
            _lookTurn = 1 - _lookTurn;
            if (!LookFor(t, eye, _lookTurn)) LookFor(t, eye, 1 - _lookTurn);
        }

        private bool LookFor(float t, Vector3 eye, int which)
        {
            for (int n = _actors.Count; n > 0; n--)
            {
                if (_lookAt[which] >= _actors.Count) _lookAt[which] = 0;
                Actor a = _actors[_lookAt[which]++];
                if (t < a.Track.From != (which == 1)) continue;
                if (a.Target != null || a.By != null || a.Logs >= 0 || a.Anew || a.Kind.Ridden || a.Kind.Built && t < a.Track.From || a.Failed || a.Loose || a.Member == PartTable.Scene || (a.Track.P - eye).sqrMagnitude > Near * Near) continue;
                int hits = Physics.OverlapSphereNonAlloc(a.Track.P, 2.5f, _hits, ~0, QueryTriggerInteraction.Collide);
                for (int i = 0; i < hits && a.Owner == null && !a.Kind.OnPlayer; i++)
                {
                    Component c = _hits[i].GetComponentInParent(a.Kind.Type);
                    if (c == null || PropSet.KindOf(c.name) != PropSet.KindOf(Last(a.Track.Path))) continue;
                    if (a.Kind.Each ? At(a, c) : (c.transform.position - a.Track.P).sqrMagnitude < Reach * Reach && (!a.Kind.Built || SameBuilding(a, c))) a.Owner = c;
                }
                if (a.Owner == null && a.Kind.Shoved)
                {
                    _asks = a;
                    a.Owner = _shoved.Find(a.Kind.Type, a.Track.Path, a.Track.P, _another);
                    if (a.Owner != null)
                    {
                        _log.LogInfo("Replay parts: '" + a.Owner.transform.parent.name + "' stands " + (a.Owner.transform.position - a.Track.P).magnitude.ToString("0.0", CultureInfo.InvariantCulture) + " m from where the run opened it, shown there.");
                        _shoved.Take(a.Owner, a.Track.P, new Quaternion(a.Track.R.X, a.Track.R.Y, a.Track.R.Z, a.Track.R.W));
                    }
                }
                if (a.Owner == null) { Resolve(a); return true; }
                // Everything of that owner at once.
                for (int i = 0; i < _actors.Count; i++)
                {
                    Actor b = _actors[i];
                    if (b.Target != null || b.By != null || b.Logs >= 0 || b.Anew || b.Kind.Type != a.Kind.Type) continue;
                    if (a.Kind.Each ? !At(b, a.Owner) : (b.Track.P - a.Track.P).sqrMagnitude > 0.0025f || b.Kind.Built && !SameBuilding(b, a.Owner)) continue;
                    b.Owner = a.Owner;
                    Resolve(b);
                }
                Rest();
                return true;
            }
            return false;
        }

        // Another of the run's suitcases is that one.
        private bool OfAnother(Component c)
        {
            Actor a = _asks;
            for (int i = 0; i < _actors.Count; i++)
            {
                Actor b = _actors[i];
                if (b.Kind.Type != a.Kind.Type || (b.Track.P - a.Track.P).sqrMagnitude <= 0.0025f) continue;
                if (ReferenceEquals(b.Owner, c) || (c.transform.position - b.Track.P).sqrMagnitude < Reach * Reach) return true;
            }
            return false;
        }

        // The game took it for something else: its parts are looked for again.
        private void Unbind(Component owner)
        {
            for (int i = _actors.Count - 1; i >= 0; i--)
            {
                Actor a = _actors[i];
                if (!ReferenceEquals(a.Owner, owner)) continue;
                if (a.Track.Sort != PartTrack.Piece)
                {
                    if (a.On) Release(a);
                    a.Target = null;
                }
                a.Owner = null;
                a.Rests = false;
            }
        }

        // --- every frame -------------------------------------------------------------------

        public void Show(float t, Vector3 eye)
        {
            if (_actors.Count == 0 && _puts.Count == 0 && _hung.Count == 0) return;
            for (Component gone = _shoved.Lost(); gone != null; gone = _shoved.Lost()) Unbind(gone);
            if (_actors.Count > 0) LookFor(t, eye);
            for (int i = 0; i < _standIns.Count; i++)
            {
                StandIn s = _standIns[i];
                bool up = false;
                bool gone = true, ends = false, stands = false;
                Actor last = null;
                for (int k = 0; k < s.For.Count; k++)
                {
                    PartTrack p = s.For[k].Track;
                    if (!p.Shown(t) || Followed(s.For[k], t)) continue;
                    up = true;
                    if (last == null || p.From > last.Track.From) last = s.For[k];
                    stands |= _scene.Stands(s.For[k].Thing, t, s.For[k].Reach);
                    // A burnt down fire has gone, whether it was hit before or not.
                    if (!s.For[k].Kind.EndsGone) continue;
                    ends = true;
                    gone &= p.Steps != null && p.StepAt(t) == 0;
                }
                gone &= ends;
                gone |= !stands;
                s.Gone = up && gone;
                up &= !gone;
                if (s.Holder != null && s.Holder.activeSelf != up) s.Holder.SetActive(up);
                if (up && s.Carried)
                {
                    Vector3 p = s.P;
                    Quaternion r = s.R;
                    _scene.Carry(s.For[0].Thing, s.For[0].Track.From, last.Thing, t, last.Reach, ref p, ref r);
                    s.Holder.transform.position = p;
                    s.Holder.transform.rotation = r;
                }
                if (s.Live == null) continue;
                // What the run built is not there before either; its own model is, when it has one to see.
                int built = s.Holder == null ? s.For[0].Logs : s.Building;
                if (built >= 0) up = _models.ModelOf(_run, built) != null || s.Holder != null && up;
                if (!up && !s.Gone) Draw(s.Off, s.Dark);
                else if (s.Off.Count == 0) Hide(s.Live, s.Off, s.Dark);
                else for (int k = 0; k < s.Off.Count; k++) if (s.Off[k] != null && s.Off[k].enabled) s.Off[k].enabled = false;
            }
            // The newest first, as in Clear: two can hold one log.
            for (int i = _actors.Count - 1; i >= 0; i--) if (_actors[i].On && !Due(_actors[i], t)) Guard(_actors[i], t, true);
            for (int i = 0; i < _puts.Count; i++) HidePut(_puts[i], t);
            for (int i = 0; i < _actors.Count; i++) if (!_actors[i].Failed && Due(_actors[i], t)) Guard(_actors[i], t, false);
            _hung.Show(t, eye);
            HideAgain();
        }

        private void Guard(Actor a, float t, bool over)
        {
            try
            {
                if (over) { Release(a); return; }
                if (a.Target == null && a.Logs >= 0 && !(a.Loose && a.Copy != null))
                {
                    // Its model was made anew: found again as it is now.
                    if (a.On) Forget(a);
                    Bind(a);
                }
                // A piece flies on when what it was copied from has gone.
                if (a.Target == null && !(a.Track.Sort == PartTrack.Piece && (a.Copy != null || a.Loose))) { if (a.On) Forget(a); return; }
                if (!a.On) { Hold(a); a.On = true; }
                if (a.Track.Sort == PartTrack.Clip && a.Track.Clips[0].T > a.Track.From && t < a.Track.Clips[0].T)
                {
                    // First read when it already played: the end it began from (a trap being set runs backwards).
                    PoseClip(a, a.Track.Clips[0].State, a.Track.Clips[0].At < 0.5f ? 0f : 1f);
                    return;
                }
                Pose(a, Mathf.Max(t, a.Track.From), t);
            }
            catch (Exception e)
            {
                a.Failed = true;
                try { Release(a); }
                catch (Exception) { }
                Say("'" + a.Kind.Owner + " " + a.Track.Key + "' is not shown, " + e.GetType().Name + ": " + (e.InnerException ?? e).Message);
            }
        }

        // The live thing went (its scene did): nothing to put back.
        private void Forget(Actor a)
        {
            LetGo(a);
            a.On = a.Hidden = false;
            if (a.Copy != null) UnityEngine.Object.Destroy(a.Copy);
            a.Copy = null;
            a.Model = null;
            a.Skin = a.CopySkin = null;
            a.Off.Clear();
            a.Dark.Clear();
            a.Pictures.Show();
            a.Shown = float.NaN;
            a.Flames.Off();
        }

        // How it is found, before the first change.
        private void Hold(Actor a)
        {
            a.Shown = float.NaN;
            if (a.Track.Sort == PartTrack.Piece) return;
            Transform at = a.Target.transform;
            if (a.Track.Sort == PartTrack.Size) a.Place = at.localScale;
            else if (a.Track.Sort == PartTrack.Move)
            {
                a.Parent = at.parent;
                a.Place = at.localPosition;
                a.Turned = at.localRotation;
                a.Body = a.Target.GetComponent<Rigidbody>();
                a.Kinematic = a.Body != null && a.Body.isKinematic;
                if (a.Body != null) a.Body.isKinematic = true;
                else if (a.Kind.Arc > 0f) HoldLeaf(a);
            }
            else if (a.Track.Sort == PartTrack.Share)
            {
                if (_alpha == null || _update == null || _locked == null || _state == null) throw new MissingFieldException("the door's members were not found");
                Behaviour door = (Behaviour)a.Owner;
                a.Share = (float)_alpha.GetValue(door);
                a.Locked = (bool)_locked.GetValue(door);
                a.State = _state.GetValue(door);
                a.Enabled = door.enabled;
                // Locked, so the watcher's own body in the doorway starts nothing.
                _locked.SetValue(door, true);
                door.enabled = false;
            }
            else if (a.Track.Sort == PartTrack.Clip)
            {
                a.Animator = PartTable.AnimatorOf(a.Target);
                a.Legacy = a.Animator == null ? a.Target.GetComponent<Animation>() : null;
                if (a.Animator == null && a.Legacy == null) throw new MissingComponentException("no animation on it");
                if (a.Animator != null)
                {
                    a.Enabled = a.Animator.enabled;
                    a.Speed = a.Animator.speed;
                    a.Animator.fireEvents = false;
                    a.Animator.enabled = true;
                    a.Animator.speed = 0f;
                    AnimatorStateInfo now = a.Animator.GetCurrentAnimatorStateInfo(0);
                    a.Hash = now.fullPathHash;
                    a.At = now.normalizedTime;
                }
                else
                {
                    a.Enabled = a.Legacy.enabled;
                    // Switched on, it would play its first clip by itself.
                    a.Auto = a.Legacy.playAutomatically;
                    a.Legacy.playAutomatically = false;
                }
                a.Bones = (a.Animator != null ? a.Animator.gameObject : a.Target).GetComponentsInChildren<Transform>(true);
                a.BoneP = new Vector3[a.Bones.Length];
                a.BoneR = new Quaternion[a.Bones.Length];
                a.BoneS = new Vector3[a.Bones.Length];
                for (int i = 0; i < a.Bones.Length; i++)
                {
                    a.BoneP[i] = a.Bones[i].localPosition;
                    a.BoneR[i] = a.Bones[i].localRotation;
                    a.BoneS[i] = a.Bones[i].localScale;
                }
                if (a.Legacy != null) a.Legacy.enabled = false;
            }
        }

        private readonly List<Leaf> _leaves = new List<Leaf>();

        private void HoldLeaf(Actor a)
        {
            // What is drawn follows it, or hangs on it.
            PartTable.Objects(a.Owner, "_targetRb", _objects);
            Rigidbody body = _objects.Count > 0 && _objects[0] != null ? _objects[0].GetComponent<Rigidbody>() : null;
            if (body == null || a.Hangs != null) return;
            for (int i = 0; i < _leaves.Count && a.Hangs == null; i++) if (ReferenceEquals(_leaves[i].Body, body)) a.Hangs = _leaves[i];
            if (a.Hangs == null)
            {
                a.Hangs = new Leaf();
                a.Hangs.Body = body;
                a.Hangs.Kinematic = body.isKinematic;
                _leaves.Add(a.Hangs);
                body.isKinematic = true;
            }
            a.Hangs.Logs++;
        }

        // With its last log the leaf is as it was found.
        private void LetGo(Actor a)
        {
            Leaf leaf = a.Hangs;
            if (leaf == null) return;
            a.Hangs = null;
            if (--leaf.Logs > 0) return;
            _leaves.Remove(leaf);
            if (leaf.Body != null) leaf.Body.isKinematic = leaf.Kinematic;
        }

        private void Release(Actor a)
        {
            bool was = a.On;
            a.On = false;
            a.Shown = float.NaN;
            a.Flames.Off();
            Draw(a);
            if (a.Copy != null) { UnityEngine.Object.Destroy(a.Copy); a.Copy = null; }
            if (a.Skin != null) a.Skin.sharedMaterial = a.SkinWas;
            a.Skin = a.CopySkin = null;
            if (a.Model != null) a.Model.Finish(a.Target, false);
            if (!was || a.Target == null) { LetGo(a); return; }
            if (a.Track.Sort == PartTrack.Size) a.Target.transform.localScale = a.Place;
            else if (a.Track.Sort == PartTrack.Move)
            {
                Transform at = a.Target.transform;
                if (a.Model != null && ReferenceEquals(a.Target, a.Model.Holder)) _models.PlaceAgain(a.Model);
                else if (at.parent == a.Parent)
                {
                    at.localPosition = a.Place;
                    at.localRotation = a.Turned;
                }
                if (a.Body != null)
                {
                    a.Body.position = at.position;
                    a.Body.rotation = at.rotation;
                    a.Body.isKinematic = a.Kinematic;
                }
                LetGo(a);
            }
            else if (a.Track.Sort == PartTrack.Share)
            {
                Behaviour door = (Behaviour)a.Owner;
                try
                {
                    _alpha.SetValue(door, a.Share);
                    _state.SetValue(door, a.State);
                    _locked.SetValue(door, a.Locked);
                    _update.Invoke(door, null);
                }
                finally { door.enabled = a.Enabled; }
            }
            else if (a.Track.Sort == PartTrack.Clip)
            {
                if (a.Animator != null)
                {
                    if (a.Hash != 0 && a.Animator.HasState(0, a.Hash))
                    {
                        a.Animator.Play(a.Hash, 0, a.At);
                        a.Animator.Update(0f);
                    }
                    a.Animator.speed = a.Speed;
                    a.Animator.enabled = a.Enabled;
                    a.Animator.fireEvents = true;
                }
                else if (a.Legacy != null)
                {
                    a.Legacy.enabled = a.Enabled;
                    a.Legacy.playAutomatically = a.Auto;
                }
                for (int i = 0; i < a.Bones.Length; i++)
                {
                    if (a.Bones[i] == null) continue;
                    a.Bones[i].localPosition = a.BoneP[i];
                    a.Bones[i].localRotation = a.BoneR[i];
                    a.Bones[i].localScale = a.BoneS[i];
                }
                a.Bones = null;
            }
        }

        private static bool Breaks(Actor a) { return a.Member == "." && a.Track.Sort == PartTrack.Switch; }

        // What it broke stands again: a load brought it back.
        private bool Back(Actor a, float t) { return Breaks(a) && !_scene.Same(a.Thing, t) && _scene.Stands(a.Thing, t, a.Reach); }

        // What it hangs on is no more: a fire is broken while it burns, and nothing says that it went out.
        private bool Ended(Actor a, float t)
        {
            if (!_scene.GoesOn(a.Thing, t, a.Reach, a.Track.SteppedAt(t))) return true;
            return Broken(a, t, true);
        }

        // One on a raft goes without the raft, and a run can be without its list of buildings.
        // `over`: the last of what was broken has gone, too.
        private bool Broken(Actor a, float t, bool over)
        {
            if (_broken.Count == 0 || !_scene.Same(a.Thing, t)) return false;
            for (int i = 0; i < _broken.Count; i++)
            {
                Actor b = _broken[i];
                if (b != a && b.Target != null && t >= (over ? b.Over : b.Track.From) && a.Track.From <= b.Over && b.Track.StepAt(t) == 0 && a.Target.transform.IsChildOf(b.Target.transform)) return true;
            }
            return false;
        }

        // `t` never before its first moment, where it rests as the run found it; `now` the replay's own.
        private void Pose(Actor a, float t, float now)
        {
            Vector3 p;
            Turn q;
            if (a.Track.Sort == PartTrack.Move)
            {
                if (Older(a, t) || !a.Track.Way.At(t, out p, out q)) return;
                a.Target.transform.position = p;
                a.Target.transform.rotation = new Quaternion(q.X, q.Y, q.Z, q.W);
            }
            else if (a.Track.Sort == PartTrack.Size)
            {
                if (a.Track.Way.At(t, out p, out q)) a.Target.transform.localScale = p;
            }
            else if (a.Track.Sort == PartTrack.Piece)
            {
                if (!a.Track.Way.At(t, out p, out q)) return;
                if (a.Copy == null)
                {
                    a.Copy = a.Loose ? OffCopy(a) : CopyOf(a.Target, a.Index >= 0, a.Whole);
                    if (a.Copy == null)
                    {
                        a.Failed = true;
                        Say("a piece off '" + a.Track.Path + "' is not shown, " + (a.Look.Mesh < 0 ? "it has no mesh" : a.Look.Boned ? "it is drawn from bones" : "not in this game"));
                        return;
                    }
                    if (a.Target != null) _scene.Dress(a.Target, a.Copy);
                    if (a.Target != null && a.Kind.Owner == PartTable.Plant) BurnStage.Char(a.Copy, a.Target, a.From);
                    a.Plays = a.Reel != null ? a.Copy.GetComponentInChildren<Animator>() : null;
                    if (a.Plays != null) { a.Plays.fireEvents = false; a.Plays.speed = 0f; }
                }
                Quaternion turned = new Quaternion(q.X, q.Y, q.Z, q.W);
                a.Copy.transform.position = a.Whole ? p + turned * a.Off0 : p;
                a.Copy.transform.rotation = a.Whole ? turned * a.Turn0 : turned;
                string plays;
                float at;
                int hash;
                if (a.Plays != null && a.Reel.ClipAt(t, out plays, out at) && int.TryParse(plays, NumberStyles.Integer, CultureInfo.InvariantCulture, out hash) &&
                    a.Plays.isInitialized && a.Plays.HasState(0, hash)) a.Plays.Play(hash, 0, at);
            }
            else if (a.Track.Sort == PartTrack.Share)
            {
                float v;
                if (!a.Track.Line.At(t, out v)) return;
                v = Mathf.Clamp01(v);
                // The leaves are placed in the world: again each frame for the ones a lift carries.
                if (v != a.Shown) _alpha.SetValue(a.Owner, a.Shown = v);
                _update.Invoke(a.Owner, null);
            }
            else if (a.Track.Sort == PartTrack.Clip)
            {
                string state;
                float at;
                if (a.Track.ClipAt(t, out state, out at)) PoseClip(a, state, at);
            }
            else if (a.Track.Sort == PartTrack.Switch)
            {
                // By `now`: read in the frame of the change, how it was found and what it became have one time (I-1729).
                int step = a.Track.StepAt(now);
                if (a.Model != null && a.Kind.Owner == PartTable.Blueprint)
                {
                    // Finished pieces among the blueprint's; the model goes on as the finished building.
                    a.Model.Finish(a.Target, step > 1);
                    return;
                }
                if (step < 2)
                {
                    // Back before the run changed it.
                    if (a.Skin != null) { a.Skin.sharedMaterial = a.SkinWas; a.Skin = null; }
                    if (a.CopySkin != null) { UnityEngine.Object.Destroy(a.Copy); a.Copy = null; a.CopySkin = null; }   // made anew below
                }
                bool live = a.Target.activeInHierarchy, want = step > 0 ? !Ended(a, t) : live && Back(a, t);
                // A piece put into a blueprint is on another layer too: a copy has it, the live one is left as it is.
                bool put = step > 1 && a.Kind.Owner == PartTable.Blueprint;
                // Put in here since: before its moment it is still a ghost.
                bool ghost = step == 1 && a.Kind.Owner == PartTable.Blueprint && a.Target.layer == PartTable.BuiltLayer;
                // The watcher's own open suitcase can be emptied already, or hold another thing: always a copy.
                bool bag = a.Kind.Shoved && a.Member == "Interior";
                bool copy = want && (!live || put || ghost || bag);
                if (a.Copy != null && a.Ghost != ghost) { UnityEngine.Object.Destroy(a.Copy); a.Copy = null; a.CopySkin = null; }
                a.Ghost = ghost;
                // Its logs fly, its flames and light stay until the last of it goes.
                if (live && (!want || put || ghost || bag)) Hide(a, !bag && step == 0 && t < a.Over && !a.Sudden);
                else if (a.Hidden) Draw(a);
                if (bag && a.Hidden) CoverBag(a);
                if (copy && a.Copy == null)
                {
                    a.Copy = CopyOf(a.Target, false, bag);
                    if (_scene.Covers(a.Track)) _scene.Bare(a.Copy);
                    if (ghost) AsGhost(a.Copy);
                    if (put) foreach (Transform one in a.Copy.GetComponentsInChildren<Transform>(true)) one.gameObject.layer = PartTable.BuiltLayer;
                }
                if (copy)
                {
                    // It may be on something that moves.
                    a.Copy.transform.position = a.Target.transform.position;
                    a.Copy.transform.rotation = a.Target.transform.rotation;
                    a.Copy.transform.GetChild(0).localScale = a.Target.transform.lossyScale;
                }
                if (copy && bag)
                {
                    if (!ReferenceEquals(a.Emptied, a.Copy)) Fill(a);
                    for (int i = 0; i < a.Things.Count; i++) if (a.Things[i] != null && a.Things[i].activeSelf != t < a.Go[i]) a.Things[i].SetActive(t < a.Go[i]);
                }
                if (a.Copy != null && a.Copy.activeSelf != copy) a.Copy.SetActive(copy);
                if (copy && a.Kind.Burns != null) BareCopy(a, Broken(a, t, false));
                // Never the watcher's own thing: its flames are the game's.
                Burn(a, copy ? a.Copy : live && want && a.By != null ? a.Target : null, now);
                if (step < 2 || a.Skins == null) return;
                if (a.Skins[0].EndsWith("[]", StringComparison.Ordinal)) Wear(a, SlideOf(a, step - 2), copy);
                else if (step - 2 < a.Skins.Length) Wear(a, a.Skins[step - 2], copy);
            }
        }

        // After a jump, and in a pause at once: flames and smoke as old as the run's (I-1564).
        private static void Burn(Actor a, GameObject seen, float t)
        {
            if (seen == null || a.Kind.Burns == null || !seen.activeInHierarchy) { a.Flames.Off(); return; }
            float lit = a.Track.OnFor(t);
            if (!a.Flames.Wrong(ref lit, Time.deltaTime)) return;
            ParticleSystem[] all = seen.GetComponentsInChildren<ParticleSystem>(false);
            for (int i = 0; i < all.Length; i++)
            {
                if (!all[i].main.playOnAwake) continue;
                all[i].Simulate(lit, false, true);
                all[i].Play(false);
            }
        }

        // The n-th of a list of materials, its name made once for each picture shown.
        private static string SlideOf(Actor a, int n)
        {
            if (a.Slide != n || a.SlideName == null)
            {
                a.Slide = n;
                a.SlideName = a.Skins[0] + n.ToString(CultureInfo.InvariantCulture);
            }
            return a.SlideName;
        }

        private void AsGhost(GameObject copy)
        {
            if (_ghosts == null)
            {
                _ghosts = new BuildingMaterials();
                _ghosts.SetBlueprint(true);
            }
            copy.GetComponentsInChildren<Renderer>(true, _read);
            for (int i = 0; i < _read.Count; i++)
            {
                Material[] m = _ghosts.Blueprints(_read[i].sharedMaterials.Length);
                if (m == null) continue;
                _read[i].sharedMaterials = m;
                _read[i].SetPropertyBlock(null);
                _read[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _read[i].receiveShadows = false;
            }
            _read.Clear();
        }

        private static void Wear(Actor a, string material, bool copy)
        {
            if (a.Wears != material)
            {
                a.Wears = material;
                a.Worn = a.Reads != null ? PartTable.MaterialOf(a.Reads, a.Member, material) : null;
            }
            Material m = a.Worn;
            if (m == null) return;
            if (copy)
            {
                if (a.CopySkin == null) a.CopySkin = a.Copy.GetComponentInChildren<Renderer>(true);
                if (a.CopySkin != null && a.CopySkin.sharedMaterial != m) a.CopySkin.sharedMaterial = m;
                return;
            }
            if (a.Skin == null)
            {
                a.Skin = a.Target.GetComponentInChildren<Renderer>(true);
                if (a.Skin != null) a.SkinWas = a.Skin.sharedMaterial;
            }
            if (a.Skin != null && a.Skin.sharedMaterial != m) a.Skin.sharedMaterial = m;
        }

        private void PoseClip(Actor a, string state, float at)
        {
            if (a.Animator != null)
            {
                int hash;
                if (!int.TryParse(state, NumberStyles.Integer, CultureInfo.InvariantCulture, out hash) || !a.Animator.isInitialized || !a.Animator.HasState(0, hash)) return;
                a.Animator.Play(hash, 0, at);
                return;
            }
            AnimationState s = a.Legacy[state];
            if (s == null || at == a.Shown && state == a.ClipNow) return;
            a.Shown = at;
            a.ClipNow = state;
            a.Legacy.enabled = true;
            s.enabled = true;
            s.weight = 1f;
            s.normalizedTime = at;
            a.Legacy.Sample();
            s.enabled = false;
            a.Legacy.enabled = false;
        }

        // --- hidden, and copies ---------------------------------------------------------

        private void Hide(Actor a, bool glows)
        {
            if (a.Hidden && a.Glows == glows) return;
            if (a.Hidden) Draw(a);
            a.Hidden = true;
            a.Glows = glows;
            Hide(a.Target, a.Off, a.Dark, glows);
            a.Pictures.Hide(a.Target);
        }

        // The burning logs of a fire that was broken: they fly by themselves.
        private void BareCopy(Actor a, bool bare)
        {
            if (ReferenceEquals(a.Bared, a.Copy) == bare) return;
            if (bare) { a.BareOff.Clear(); Hide(a.Copy, a.BareOff, null, true); }
            else for (int i = 0; i < a.BareOff.Count; i++) if (a.BareOff[i] != null) a.BareOff[i].enabled = true;
            a.Bared = bare ? a.Copy : null;
        }

        private void Hide(GameObject g, List<Renderer> off, List<Light> dark) { Hide(g, off, dark, false); }

        private void Hide(GameObject g, List<Renderer> off, List<Light> dark, bool glows)
        {
            g.GetComponentsInChildren<Renderer>(false, _read);
            for (int i = 0; i < _read.Count; i++)
                if (_read[i].enabled && (!glows || _read[i] is MeshRenderer || _read[i] is SkinnedMeshRenderer)) { _read[i].enabled = false; off.Add(_read[i]); }
            if (glows) { _read.Clear(); return; }
            g.GetComponentsInChildren<Light>(false, _lights);
            for (int i = 0; i < _lights.Count; i++)
                if (_lights[i].enabled) { _lights[i].enabled = false; dark.Add(_lights[i]); }
            _read.Clear();
            _lights.Clear();
        }

        private static void Draw(Actor a)
        {
            a.Hidden = false;
            Draw(a.Off, a.Dark);
            a.Pictures.Show();
        }

        private static void Draw(List<Renderer> off, List<Light> dark)
        {
            for (int i = 0; i < off.Count; i++) if (off[i] != null) off[i].enabled = true;
            for (int i = 0; i < dark.Count; i++) if (dark[i] != null) dark[i].enabled = true;
            off.Clear();
            dark.Clear();
        }

        // The game switches some renderers by distance (LOD_SimpleToggle) and would draw a hidden one again.
        private void HideAgain()
        {
            for (int n = Mathf.Min(ChecksAFrame, _actors.Count); n > 0; n--)
            {
                if (_checkAt >= _actors.Count) _checkAt = 0;
                Actor a = _actors[_checkAt++];
                // The pool has taken it back, or put it up elsewhere since.
                if (a.Kind.Shoved && a.Owner != null && a.Track.Sort != PartTrack.Piece && !ShovedThings.Stands(a.Owner, a.Track.P)) { Unbind(a.Owner); continue; }
                if (!a.Hidden) continue;
                a.Pictures.Again();
                for (int i = 0; i < a.Off.Count; i++) if (a.Off[i] != null && a.Off[i].enabled) a.Off[i].enabled = false;
                for (int i = 0; i < a.Dark.Count; i++) if (a.Dark[i] != null && a.Dark[i].enabled) a.Dark[i].enabled = false;
            }
        }

        // The copy of something this stage hides, or the game has switched off far
        // away, would be hidden too.
        private void Lit(GameObject of, GameObject copy, bool piece)
        {
            Renderer[] a = of.GetComponentsInChildren<Renderer>(true), b = copy.GetComponentsInChildren<Renderer>(true);
            if (a.Length != b.Length) return;
            bool any = false;
            for (int i = 0; i < b.Length; i++)
            {
                if (!b[i].enabled) b[i].enabled = HiddenHere(a[i]);
                any |= b[i].enabled;
            }
            for (int i = 0; i < b.Length && piece && !any; i++) b[i].enabled = !ColliderBox(b[i]);
        }

        // Unity's own plain cube, switched off: a building's collider box, which the game never draws (I-1199). A run without
        // the building list names a piece by its number, which can be such a box in the prefab (I-1726).
        private static bool ColliderBox(Renderer r)
        {
            MeshFilter f = r.GetComponent<MeshFilter>();
            return f != null && f.sharedMesh != null && HungState.Name(f.sharedMesh.name) == "Cube";
        }

        private bool HiddenHere(Renderer r)
        {
            for (int i = 0; i < _actors.Count; i++) if (_actors[i].Hidden && _actors[i].Off.Contains(r)) return true;
            return false;
        }

        // As the run had it. The game's own of that number only when it is the same thing and has a light or
        // a flame on it, or bones: its number in the live building can be another one here (T-1624).
        private GameObject OffCopy(Actor a)
        {
            GameObject of = a.Target;
            if (of != null && !_scene.Same(a.Look, of)) of = null;
            bool more = of != null && (a.Look.Boned || a.Look.Mesh < 0 || of.GetComponentInChildren<Light>(true) != null || of.GetComponentInChildren<ParticleSystem>(true) != null);
            GameObject copy = more ? null : _scene.Off(a.Look);
            if (copy != null || of == null) return copy;
            copy = CopyOf(of, true);
            _scene.Wear(a.Look, copy.transform.GetChild(0).gameObject);
            return copy;
        }

        // A piece's own children that are bodies too are pieces of their own.
        private GameObject CopyOf(GameObject of, bool piece) { return CopyOf(of, piece, false); }

        // `plain`: without the round pictures at its key, which nothing would switch off again; the run's own are Game/PromptStage's.
        private GameObject CopyOf(GameObject of, bool piece, bool plain)
        {
            GameObject holder = new GameObject("ForestOverlay_Part");
            holder.SetActive(false);
            GameObject g = UnityEngine.Object.Instantiate(of, holder.transform) as GameObject;
            if (g == null) { UnityEngine.Object.Destroy(holder); throw new InvalidOperationException("it did not copy"); }
            Lit(of, g, piece);
            if (plain)
            {
                g.GetComponentsInChildren<Renderer>(true, _read);
                for (int i = 0; i < _read.Count; i++) if (SheenHide.Is(_read[i])) _read[i].enabled = false;
                _read.Clear();
            }
            if (piece)
            {
                PartTable.Bodies(g, _bodies);
                for (int i = 0; i < _bodies.Count; i++)
                    if (_bodies[i] != null && _bodies[i] != g.transform) UnityEngine.Object.DestroyImmediate(_bodies[i].gameObject);
            }
            ArmsReplica.Strip(g);
            int left = ArmsReplica.Remaining(g);
            if (left > 0) { UnityEngine.Object.Destroy(holder); throw new InvalidOperationException(left + " component(s) could not be removed"); }
            // The holder stands for the thing: at its place, the copy in its size.
            Transform at = of.transform;
            holder.transform.position = at.position;
            holder.transform.rotation = at.rotation;
            g.transform.localPosition = Vector3.zero;
            g.transform.localRotation = Quaternion.identity;
            g.transform.localScale = at.lossyScale;
            g.SetActive(true);
            holder.SetActive(true);
            return holder;
        }
    }
}
