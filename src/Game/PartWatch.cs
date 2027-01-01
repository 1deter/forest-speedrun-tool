using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // What moves in the world during a timed run, for the replay (T-1211
    // on; Data/PartSet): doors, lifts, lids, fires, traps, rafts, things
    // that break. Read-only.
    //
    // HOW: the game's own call that starts a thing moving (Game/PartTable)
    // tells of it; from there it is read thirty times a second until nothing
    // on it has changed for a while. Before the call nothing is known of it
    // and nothing is read, so a run pays only for what moves. The prefix
    // reads the thing once as it was before the call changed it, and a part
    // gets into the run at its first change, with that reading before it.
    //
    // WHAT BREAKS: the pieces fly by the game's dice, so each body among them
    // is followed until the game takes it away. The ones already inside the
    // thing are known in the prefix; a prefab put in its place is found by its
    // name beside it in the next frame, and what falls out by its parent.
    //
    // WHAT TELLS NOTHING (a built door pushed by the body, a holder filled by
    // hand) is read while the runner is beside it: twice a second the
    // colliders within reach are looked through.
    //
    // WHAT WAS JUST BUILT may move by itself once, before any call: a gate opens,
    // a spike trap is set. BuildWatch tells of it as its logs are made (Built),
    // else it is found where it stands, within a few frames (LookNew).
    // ------------------------------------------------------------------
    public static class PartWatch
    {
        private sealed class Slot
        {
            public string Sort, Key;
            public Transform At;
            public Animator Animator;
            public Animation Legacy;
            public AnimationState Playing;
            public Renderer Skin;
            public Material[] Skins;
            public Renderer[] Drawn;          // all of it, when it is nothing but meshes
            public PartTrack Track;
            public bool Done;
            public bool Off;                  // comes off a building: its key says how it looks
            public Transform Home;            // that building, until then
            // Hung: where its things stood when the picture was made, and at the last look.
            public int Where, Seen, Still;
            public bool Met;
            public List<GameObject> Holds;
            public float LookNext;
            // The last reading that counted, and when it still held (the run's time).
            public Vector3 P;
            public Quaternion R;
            public float V;
            public int Hash;
            public string State;
            public float Length;
            public float LastT;
            public bool Moving;
        }

        private sealed class Follow
        {
            public Component Owner;
            public PartKind Kind;
            public Vector3 P;
            public Quaternion R;
            public string Path;
            public float Began, Changed;      // Time.unscaledTime
            public bool Fresh = true;         // no reading in the run's time yet
            public float Burnt = -1f;         // it burnt as it was met, since then: what is on goes into the run as it is
            public bool Stood;                // from before the run: it burnt all the time
            public bool New;                  // just built: each log goes into the run as it stands
            public bool Looked;               // for what the call put into the world
            public bool Scene;                // it puts a cutscene's props into the world
            public float SearchNext;
            public readonly List<Slot> Slots = new List<Slot>();
            public HashSet<int> Asked;        // the things beside it whose names were read
            public readonly List<int> Inside = new List<int>();   // what lay under InsidePos before, and what is followed
        }

        private struct Pose
        {
            public Vector3 P;
            public Quaternion R;
        }

        private sealed class Spot
        {
            public Vector3 P;
            public Transform Root;      // null: not known, looked for by its place
            public int Looks;
            public float Until;         // Time.unscaledTime
            public HashSet<int> Asked;  // the transforms whose scripts were read
        }

        private struct Beside
        {
            public Component Owner;
            public PartKind Kind;
        }

        private const float LookFor = 2f;          // seconds after the call that a new thing may appear
        private const float LookReach = 4f;
        private const float SceneFor = 10f, SceneEvery = 1f;   // a cutscene's prop loads first; one with no member is searched by name
        private const float TakeReach = 5f, TakeFor = 1.5f;
        private const int MaxFollowed = 256;
        private const float NearEvery = 0.5f, NearReach = 3f;
        private const float HungEvery = 0.1f;
        private const int HungStill = 5;           // looks at one place before a rack that moved stands again
        private const float NewFor = 0.25f;        // seconds until a new building's colliders are surely there: a few physics steps
        private const int RootLooks = 3;
        private const int NewANear = 16;           // colliders asked for the first time, each look

        /// Set while a timed run records. Off, the prefix returns at once.
        public static bool Recording;
        public static string Status = "not installed";

        private static readonly List<Follow> Now = new List<Follow>();
        private static readonly List<GameObject> Objects = new List<GameObject>();
        private static readonly List<Transform> Bodies = new List<Transform>();
        private static readonly Collider[] Hits = new Collider[128];
        private static readonly Dictionary<int, Beside> OwnerOf = new Dictionary<int, Beside>();
        // How each log stood when it first moved in this run: its name in the
        // recording, also once a gate stands open.
        private static readonly Dictionary<int, Pose> First = new Dictionary<int, Pose>();
        // A rack's slot can move with what it holds: known by itself in this run.
        private static readonly Dictionary<int, PartTrack> HungOn = new Dictionary<int, PartTrack>();
        private static readonly List<Spot> New = new List<Spot>();
        private static readonly List<Component> Parts = new List<Component>();
        private static readonly List<PartKind> NewKinds = new List<PartKind>();
        private static readonly List<PartKind> NearKinds = new List<PartKind>();
        private static readonly List<PartKind> FireKinds = new List<PartKind>();
        private static readonly Dictionary<Type, PartKind> NearOf = new Dictionary<Type, PartKind>();
        private static readonly List<MonoBehaviour> Scripts = new List<MonoBehaviour>();
        // What a runner takes that went since the last reading.
        private static readonly List<Follow> Lost = new List<Follow>();
        private static readonly List<Slot> LostSlots = new List<Slot>();
        private static readonly int[] TakeAction = new int[1], TakeSign = new int[1];
        private static readonly bool[] TakeHeld = new bool[1];
        private static bool _takeKnown;
        private static float _takeAt = -100f;
        private static int _taken;                 // things to take that are followed
        private static ManualLogSource _log;
        private static Harmony _harmony;
        private static PlayerRef _player;
        private static Func<object, float> _share;
        private static float _nearNext;
        private static float _camsNext;
        private static bool _said;
        private static Component _cams;

        public static void Install(ManualLogSource log, string harmonyId, PlayerRef player)
        {
            _log = log;
            _player = player;
            string missing = "";
            int hooks = 0;
            try
            {
                _harmony = new Harmony(harmonyId + ".partwatch");
                List<PartKind> kinds = PartTable.All();
                HarmonyMethod began = new HarmonyMethod(typeof(PartWatch).GetMethod("BeganPrefix", BindingFlags.Static | BindingFlags.NonPublic));
                HashSet<MethodInfo> hooked = new HashSet<MethodInfo>();
                NearKinds.Clear();
                NewKinds.Clear();
                FireKinds.Clear();
                NearOf.Clear();
                for (int i = 0; i < kinds.Count; i++)
                {
                    if (kinds[i].Near) NearKinds.Add(kinds[i]);
                    if (kinds[i].New) NewKinds.Add(kinds[i]);
                    if (kinds[i].Burns != null) FireKinds.Add(kinds[i]);
                    for (int m = 0; m < kinds[i].Methods.Length; m++)
                    {
                        int n = 0;
                        // One it only inherits is found where it is declared; KindOf tells whose call it was.
                        for (Type t = kinds[i].Type; t != null && n == 0; t = t.BaseType)
                        {
                            MethodInfo[] all = t.GetMethods(PartTable.Any | BindingFlags.DeclaredOnly);
                            for (int k = 0; k < all.Length; k++)
                            {
                                if (all[k].Name != kinds[i].Methods[m] || all[k].IsStatic || all[k].IsAbstract) continue;
                                n++;
                                if (!hooked.Add(all[k])) continue;
                                _harmony.Patch(all[k], began);
                                hooks++;
                            }
                        }
                        if (n == 0) missing += " " + kinds[i].Owner + "." + kinds[i].Methods[m];
                    }
                }
                PartKind doors = PartTable.Named(PartTable.Doors);
                _share = doors != null ? FastField.Instance<float>(doors.Type.GetField("_alpha", PartTable.Any)) : null;
                Status = "watching " + kinds.Count + " of " + PartTable.Count + " kinds (" + hooks + " calls)" + (missing.Length > 0 ? ", not found:" + missing : "");
            }
            catch (Exception e) { Status = "error after " + hooks + " calls: " + e.Message; }
            if (log != null) log.LogInfo("Replay parts: " + Status + ".");
        }

        public static void Uninstall()
        {
            Recording = false;
            Reset();
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
        }

        /// A new run: nothing carries over.
        public static void Reset()
        {
            Now.Clear();
            New.Clear();
            OwnerOf.Clear();
            First.Clear();
            HungOn.Clear();
            Lost.Clear();
            LostSlots.Clear();
            _taken = 0;
            _takeAt = -100f;
            _nearNext = 0f;
            _camsNext = 0f;
            _said = false;
            _cams = null;
        }

        // Read-only; never throws into the game.
        private static void BeganPrefix(object __instance, MethodBase __originalMethod)
        {
            if (!Recording) return;
            try
            {
                Component owner = __instance as Component;
                if (owner != null) Began(owner, PartTable.KindOf(owner.GetType(), __originalMethod.Name));
            }
            catch (Exception e) { Say(e); }
        }

        private static void Say(Exception e)
        {
            if (_said || _log == null) return;
            _said = true;
            _log.LogWarning("Replay parts: something is missing from the recording, " + e.GetType().Name + ": " + e.Message);
        }

        private static void Began(Component owner, PartKind kind)
        {
            if (kind == null || Now.Count >= MaxFollowed) return;
            SceneWatch.Stir(owner.transform);
            float now = Time.unscaledTime;
            for (int i = 0; i < Now.Count; i++)
            {
                if (!ReferenceEquals(Now[i].Owner, owner) || !ReferenceEquals(Now[i].Kind, kind)) continue;
                // A bush's view from the pool, cut again elsewhere while its first pieces still fly.
                if (kind.Breaks && !kind.OnPlayer && (owner.transform.position - Now[i].P).sqrMagnitude > 0.01f) continue;
                Now[i].Changed = now;
                return;
            }
            Follow f = new Follow();
            f.Owner = owner;
            f.Kind = kind;
            f.P = owner.transform.position;
            f.R = owner.transform.rotation;
            f.Path = TransformPath.Of(owner.transform);
            f.Began = f.Changed = now;
            for (int i = 0; i < kind.Parts.Length; i++)
            {
                string part = kind.Parts[i];
                int at = part.IndexOf(':');
                f.Scene |= part.StartsWith("scene:", StringComparison.Ordinal);
                Take(f, part.Substring(0, at), part.Substring(at + 1));
            }
            Now.Add(f);
            if (!kind.Ridden) return;
            // Its other oars, while it still stands where all of them are found again.
            PartTable.Objects(owner, "_rb", Objects);
            if (Objects.Count == 0 || Objects[0] == null) return;
            Component[] others = Objects[0].GetComponentsInChildren(kind.Type, true);
            for (int i = 0; i < others.Length; i++) if (!ReferenceEquals(others[i], owner)) Began(others[i], kind);
        }

        // Another of its owners moves it already.
        private static bool Moved(Transform at)
        {
            for (int i = 0; i < Now.Count; i++)
                for (int k = 0; Now[i].Kind.Ridden && k < Now[i].Slots.Count; k++)
                    if (Now[i].Slots[k].Sort == PartTrack.Move && ReferenceEquals(Now[i].Slots[k].At, at)) return true;
            return false;
        }

        // The slots of one line of the table, each read as it is now.
        private static void Take(Follow f, string sort, string member)
        {
            if (sort == "broken" || sort == PartTable.Scene) return;    // not there yet
            if (sort == "inside")
            {
                Transform inside = InsideOf(f.Owner);
                for (int i = 0; inside != null && i < inside.childCount; i++) f.Inside.Add(inside.GetChild(i).GetInstanceID());
                return;
            }
            if (sort == PartTrack.Share)
            {
                Add(f, sort, member, f.Owner.transform).V = _share != null ? _share(f.Owner) : 0f;
                return;
            }
            if (sort == PartTrack.Hung)
            {
                Slot h = Add(f, sort, member, f.Owner.transform);
                PartTrack known;
                if (HungOn.TryGetValue(f.Owner.GetInstanceID(), out known) && known.Until == float.MaxValue)
                {
                    h.Track = known;
                    h.P = known.P;
                    h.R = new Quaternion(known.R.X, known.R.Y, known.R.Z, known.R.W);
                }
                HungReader.Stamp(f.Owner, member, ref h.Holds, out h.Hash, out h.Where);
                h.Seen = h.Where;
                h.State = HungReader.State(f.Owner, member, ref h.Holds, h.P, h.R);
                return;
            }
            string[] skins = null;
            int wears = member.IndexOf('>');
            if (wears >= 0)
            {
                skins = member.Substring(wears + 1).Split('>');
                member = member.Substring(0, wears);
            }
            PartTable.Objects(f.Owner, member, Objects);
            List<object> holders = skins != null && skins[0][0] == '/' ? PartTable.HoldersOf(f.Owner, member) : null;
            for (int i = 0; i < Objects.Count; i++)
            {
                GameObject g = Objects[i];
                if (g == null || f.Kind.Ridden && sort == PartTrack.Move && Moved(g.transform)) continue;
                string key = Objects.Count > 1 ? member + "#" + i.ToString(CultureInfo.InvariantCulture) : member;
                if (sort == "cut" || sort == "swing")
                {
                    PartTable.Bodies(g, Bodies);
                    for (int b = 0; b < Bodies.Count; b++) Add(f, sort == "cut" ? PartTrack.Piece : PartTrack.Move, PartTable.Key(key, null, b), Bodies[b], sort == "cut" && f.Kind.Built);
                    continue;
                }
                if (sort == "held") key = PartTable.Key(key, null, -1);   // whole, whatever bodies are in it
                Slot s = Add(f, sort == "tilt" ? PartTrack.Move : sort, key, g.transform);
                if (skins != null)
                {
                    s.Skin = g.GetComponentInChildren<Renderer>(true);
                    s.Skins = skins[0].EndsWith("[]", StringComparison.Ordinal) ? PartTable.Read(f.Owner, skins[0].Substring(0, skins[0].Length - 2)) as Material[] : null;
                    bool named = s.Skins == null;
                    if (named) s.Skins = new Material[skins.Length];
                    for (int k = 0; k < skins.Length && named; k++) 
                        s.Skins[k] = (holders != null ? PartTable.Read(holders[i], skins[k].Substring(1)) : PartTable.Read(f.Owner, skins[k])) as Material;
                }
                if (sort == PartTrack.Size) s.P = g.transform.localScale;
                if (f.Kind.Taken) s.Skin = g.GetComponent<Renderer>();
                if (sort == PartTrack.Switch) s.V = Step(s);
                if (sort != PartTrack.Clip) continue;
                s.Animator = PartTable.AnimatorOf(g);
                s.Legacy = s.Animator == null ? g.GetComponent<Animation>() : null;
                if (s.Animator == null && s.Legacy == null) f.Slots.Remove(s);
                else ReadClip(s);
            }
        }

        private static void Add(Follow f, string sort, string key, Transform at, bool off)
        {
            Slot s = Add(f, sort, key, at);
            s.Off = off;
            if (off) s.Home = at.root;
        }

        private static Slot Add(Follow f, string sort, string key, Transform at)
        {
            Slot s = new Slot();
            s.Sort = sort;
            s.Key = key;
            s.At = at;
            s.P = at.position;
            s.R = at.rotation;
            f.Slots.Add(s);
            return s;
        }

        private static float Step(Slot s)
        {
            if (!s.At.gameObject.activeInHierarchy) return 0f;
            if (s.Skins == null) return s.Skin == null || s.Skin.enabled ? 1f : 0f;
            Material m = s.Skin != null ? s.Skin.sharedMaterial : null;
            for (int i = 0; m != null && i < s.Skins.Length; i++) if (ReferenceEquals(s.Skins[i], m)) return 2f + i;
            return 1f;
        }

        private static Transform InsideOf(Component owner)
        {
            PartTable.Objects(owner, "InsidePos", Objects);
            return Objects.Count > 0 && Objects[0] != null ? Objects[0].transform : null;
        }

        /// Each frame of a run: whether Take was pressed, while something to take is near.
        public static void Tick()
        {
            if (!Recording) return;
            if (New.Count > 0) LookNew();
            if (_taken == 0) return;
            try
            {
                if (!_takeKnown)
                {
                    GameActions.Ensure(_log);
                    if (GameActions.Table == null || !GameActions.Ready) return;
                    List<int> actions = new List<int>(), signs = new List<int>();
                    int at = Array.IndexOf(GameActions.Table.Ends(new string[0], actions, signs), "Take");
                    if (at < 0) return;
                    TakeAction[0] = actions[at];
                    TakeSign[0] = signs[at];
                    _takeKnown = true;
                }
                GameActions.HeldAll(TakeAction, TakeSign, TakeHeld);
                if (TakeHeld[0]) _takeAt = Time.unscaledTime;
            }
            catch (Exception e) { Say(e); }
        }

        // One thing gone within a moment of Take is taken; several at once went with their zone.
        private static void Taken(PartSet set, float t)
        {
            if (Lost.Count == 1 && Time.unscaledTime - _takeAt < TakeFor && _player != null && _player.Found &&
                (_player.Transform.position - Lost[0].P).sqrMagnitude < TakeReach * TakeReach && TrackOf(Lost[0], LostSlots[0], set) != null)
                LostSlots[0].Track.AddStep(t, 0);
            Lost.Clear();
            LostSlots.Clear();
        }

        /// RunRecorder.PropSource: everything that moves now.
        public static void Read(RunRecorder run, float t, bool full)
        {
            if (!full || !Recording) return;
            try
            {
                LookBeside();
                if (_cams == null) Cams();
                if (Now.Count == 0) return;
                PartSet set = run.Parts();
                if (set == null) return;
                float now = Time.unscaledTime;
                _taken = 0;
                for (int i = Now.Count - 1; i >= 0; i--)
                {
                    if (Now[i].Kind.Taken) _taken++;
                    if (Follows(Now[i], set, t, now)) continue;
                    for (int k = 0; k < Now[i].Slots.Count; k++) if (Now[i].Slots[k].Track != null) Now[i].Slots[k].Track.End();
                    Now.RemoveAt(i);
                }
                if (Lost.Count > 0) Taken(set, t);
            }
            catch (Exception e)
            {
                Say(e);
                Now.Clear();
                _cams = null;
            }
        }

        // False when it is done.
        private static bool Follows(Follow f, PartSet set, float t, float now)
        {
            if (f.Fresh)
            {
                f.Fresh = false;
                float began = Mathf.Max(0f, t - (now - f.Began));
                for (int i = 0; i < f.Slots.Count; i++)
                {
                    Slot s = f.Slots[i];
                    s.LastT = f.Stood ? 0f : began;
                    if (f.Burnt < 0f || s.Sort != PartTrack.Switch || s.At == null || TrackOf(f, s, set) == null) continue;
                    // Known before a load: it burns again from when it was met, not earlier than what the run says of it last.
                    int n = s.Track.Steps.Count;
                    s.Track.AddStep(n > 0 ? Mathf.Max(f.Burnt, s.Track.Steps[n - 1].T) : s.LastT, (int)s.V);
                    s.LastT = began;
                }
            }
            bool looking = now - f.Began <= (f.Scene ? SceneFor : LookFor);
            if (looking) Look(f, set, t);
            bool pieces = false;
            for (int i = 0; i < f.Slots.Count; i++)
            {
                Slot s = f.Slots[i];
                if (s.Done) continue;
                if (ReadSlot(f, s, set, t)) f.Changed = now;
                pieces |= !s.Done && s.Sort == PartTrack.Piece && s.Track != null;
                if (f.New && f.Kind.Each && !SceneWatch.Goes && !s.Done && s.Track == null && s.Sort == PartTrack.Move && TrackOf(f, s, set) != null) s.Track.Way.Add(t, s.P, Of(s.R));
            }
            f.New = false;
            if (f.Owner == null && !pieces && !looking) return false;
            return pieces || f.Kind.Settle < 0f || looking || now - f.Changed <= f.Kind.Settle;
        }

        // The part's track, from its last reading on; null when the run holds no more.
        private static PartTrack TrackOf(Follow f, Slot s, PartSet set)
        {
            if (s.Track != null) return s.Track;
            string sort = s.Sort == "gone" ? PartTrack.Switch : s.Sort == "held" ? PartTrack.Piece : s.Sort;
            bool own = (f.Kind.OnPlayer || f.Kind.Each) && s.At != null;
            Pose at;
            at.P = own ? s.P : f.P;
            at.R = own ? s.R : f.R;
            if (own && f.Kind.Each)
            {
                Pose first;
                int id = s.At.GetInstanceID();
                if (First.TryGetValue(id, out first)) at = first; else First[id] = at;
            }
            if (s.Off && s.At != null)
            {
                s.Off = false;
                string look = SceneWatch.LookOff(s.At, s.LastT), member, none;
                int n;
                PartTable.Split(s.Key, out member, out none, out n);
                if (look != null) s.Key = PartTable.Key(member, look, n);
            }
            Vector3 p = at.P;
            PartTrack found = set.Find(sort, f.Kind.Owner, s.Key, f.Kind.Built ? f.Path : null, p);
            s.Track = found ?? set.Begin(s.LastT, sort, f.Kind.Owner, s.Key, f.Kind.OnPlayer && own ? TransformPath.Of(s.At) : f.Path, p, Of(at.R));
            if (s.Track == null) s.Done = true;
            return s.Track;
        }

        private static Turn Of(Quaternion q) { return new Turn(q.x, q.y, q.z, q.w); }

        // Nothing of it is seen: its own mesh is off, and no flame or light hangs on it.
        private static bool Undrawn(Transform piece)
        {
            Renderer r = piece.GetComponent<Renderer>();
            return r != null && !r.enabled && piece.GetComponentInChildren<Light>() == null && piece.GetComponentInChildren<ParticleSystem>() == null;
        }

        // True when it changed.
        private static bool ReadSlot(Follow f, Slot s, PartSet set, float t)
        {
            if (s.Sort == "gone")
            {
                if (TrackOf(f, s, set) != null) s.Track.AddStep(s.LastT, 0);
                s.Done = true;
                return true;
            }
            if (s.At == null) { Left(f, s, set, t); return true; }
            if (s.Track == null && InBuilding(f, s)) { s.LastT = t; return false; }
            if (s.Sort == PartTrack.Hung) return ReadHung(f, s, set, t);
            bool changed = false;
            if (s.Sort == PartTrack.Piece || s.Sort == "held")
            {
                if (!s.At.gameObject.activeInHierarchy)
                {
                    s.LastT = t;
                    if (s.Track == null) return false;
                    Left(f, s, set, t);
                    // One in the hands comes out again.
                    if (s.Sort == "held") { s.Done = false; s.Track = null; }
                    return true;
                }
                // The game draws a building's collider boxes no more once they fly than before (I-1199); a replay would: it
                // switches on a copy of which nothing is drawn (PartStage.Lit). With RecordBuildings off too (I-1726).
                if (s.Track == null && s.Off && Undrawn(s.At)) { s.LastT = t; return false; }
                changed = s.Track == null;
                if (changed) { s.P = s.At.position; s.R = s.At.rotation; }
                if (TrackOf(f, s, set) == null) return false;
                s.Track.Way.Add(t, s.At.position, Of(s.At.rotation));
            }
            else if (s.Sort == PartTrack.Move || s.Sort == PartTrack.Size)
            {
                bool size = s.Sort == PartTrack.Size;
                Vector3 p = size ? s.At.localScale : s.At.position;
                Quaternion r = size ? s.R : s.At.rotation;
                // Against the last one that counted, so a slow drift counts too.
                changed = (p - s.P).sqrMagnitude > 1e-6f || Mathf.Abs(Quaternion.Dot(r, s.R)) < 0.999995f;
                if ((changed || s.Moving) && TrackOf(f, s, set) != null)
                {
                    if (!s.Moving) s.Track.Way.Add(s.LastT, s.P, Of(s.R));
                    s.Track.Way.Add(t, p, Of(r));
                }
                if (changed) { s.P = p; s.R = r; }
            }
            else if (s.Sort == PartTrack.Share)
            {
                float v = _share != null ? _share(f.Owner) : s.V;
                changed = v != s.V;
                if ((changed || s.Moving) && TrackOf(f, s, set) != null)
                {
                    if (!s.Moving) s.Track.Line.Add(s.LastT, s.V);
                    s.Track.Line.Add(t, v);
                }
                s.V = v;
            }
            else if (s.Sort == PartTrack.Switch)
            {
                float v = Step(s);
                changed = v != s.V;
                if (changed && f.Kind.Taken)
                {
                    // Back in its pool it is another one.
                    Left(f, s, set, t);
                    return true;
                }
                if (changed && TrackOf(f, s, set) != null)
                {
                    s.Track.AddStep(s.LastT, (int)s.V);
                    s.Track.AddStep(t, (int)v);
                }
                s.V = v;
            }
            else
            {
                string state = s.State;
                float at = s.V, length = s.Length;
                changed = ReadClip(s);
                if (changed && TrackOf(f, s, set) != null)
                {
                    if (!s.Moving && state != null) s.Track.AddClip(s.LastT, state, at, length);
                    s.Track.AddClip(t, s.State, s.V, s.Length);
                }
                else if (s.Moving && s.Track != null) s.Track.HoldClip(t);
            }
            s.Moving = changed;
            s.LastT = t;
            return changed;
        }

        private static readonly Renderer[] NoMesh = new Renderer[0];

        // Read with its building already, mesh by mesh (Game/SceneWatch): a log that was hit, one put into a
        // blueprint, a splinter until it comes off. What burns or shines and what is ridden stays here.
        private static bool InBuilding(Follow f, Slot s)
        {
            // Not off it yet: the game lets go a moment after the call, and never of a flame or smoke, which goes with the building.
            if (s.Home != null && s.At != s.Home && ReferenceEquals(s.At.root, s.Home) && (SceneWatch.Goes || !HasMesh(s.At))) return true;
            if (!f.Kind.Built && !f.Kind.Each && s.Sort != PartTrack.Hung || f.Kind.Ridden) return false;
            if (s.Sort == PartTrack.Hung) return SceneWatch.Holds(f.Owner != null ? f.Owner.transform : null);
            if (s.Sort != PartTrack.Move && s.Sort != PartTrack.Size && s.Sort != PartTrack.Piece && (s.Sort != PartTrack.Switch || s.Skins != null && f.Kind.Owner != PartTable.Blueprint)) return false;
            if (s.Drawn == null && f.Kind.Each)
            {
                // Hundreds at a hit: each is one mesh's own object.
                if (s.Skin == null) s.Skin = s.At.GetComponent<Renderer>();
                if (s.Skin != null) return SceneWatch.Draws(s.Skin);
            }
            if (s.Drawn == null)
            {
                bool more = s.At.GetComponentInChildren<Light>(true) != null || s.At.GetComponentInChildren<ParticleSystem>(true) != null;
                s.Drawn = more ? NoMesh : s.At.GetComponentsInChildren<Renderer>(true);
            }
            return SceneWatch.Draws(s.Drawn);
        }

        private static bool HasMesh(Transform at)
        {
            Renderer r = at.GetComponent<Renderer>();
            return r is MeshRenderer || r is SkinnedMeshRenderer;
        }

        private static bool ReadHung(Follow f, Slot s, PartSet set, float t)
        {
            if (Time.unscaledTime < s.LookNext) return false;
            s.LookNext = Time.unscaledTime + HungEvery;
            int what, where;
            HungReader.Stamp(f.Owner, s.Key, ref s.Holds, out what, out where);
            if (!s.Met)
            {
                // Met before in this run, perhaps as another object (a load): what it held then is
                // what the run knows, and what grew or went since comes in now.
                s.Met = true;
                if (s.Track == null && (s.Track = set.Find(s.Sort, f.Kind.Owner, s.Key, f.Kind.Built ? f.Path : null, s.P)) != null)
                {
                    Turn r = s.Track.R;
                    s.P = s.Track.P;
                    s.R = new Quaternion(r.X, r.Y, r.Z, r.W);
                    HungOn[f.Owner.GetInstanceID()] = s.Track;
                }
                if (s.Track != null && s.Track.Clips.Count > 0)
                {
                    s.State = s.Track.Clips[s.Track.Clips.Count - 1].State;
                    s.Hash = ~what;
                }
            }
            s.Still = where == s.Seen ? s.Still + 1 : 0;
            s.Seen = where;
            if (what == s.Hash && where == s.Where) { s.LastT = t; return false; }
            // Under way with its rack (a raft): one picture when it stands again, and never so many that a change finds no place.
            if (what == s.Hash && (s.Still < HungStill || s.Track != null && s.Track.Clips.Count >= PartTrack.MaxHung / 2)) return s.Still < HungStill;
            string state = HungReader.State(f.Owner, s.Key, ref s.Holds, s.P, s.R);
            s.Hash = what;
            s.Where = where;
            if (state == s.State) { s.LastT = t; return false; }
            if (TrackOf(f, s, set) != null)
            {
                HungOn[f.Owner.GetInstanceID()] = s.Track;
                s.Track.AddHung(s.LastT, s.State);
                s.Track.AddHung(t, state);
            }
            s.State = state;
            s.LastT = t;
            return true;
        }

        // The game took it away.
        private static void Left(Follow f, Slot s, PartSet set, float t)
        {
            s.Done = true;
            if (f.Kind.Taken)
            {
                Lost.Add(f);
                LostSlots.Add(s);
                return;
            }
            if (s.Sort == PartTrack.Switch && f.Kind.EndsGone)
            {
                if (TrackOf(f, s, set) != null) s.Track.AddStep(t, 0);
            }
            else if (s.Track != null) s.Track.Until = ActorSet.KeyTime(t);
            if (s.Track != null) s.Track.End();
        }

        // Its state and time now, into the slot. True when they are others.
        private static bool ReadClip(Slot s)
        {
            string state = s.State;
            float at = s.V;
            if (s.Animator != null)
            {
                Animator a = s.Animator;
                if (!a.isActiveAndEnabled || !a.isInitialized || a.layerCount == 0) return false;
                AnimatorStateInfo now = a.GetCurrentAnimatorStateInfo(0);
                if (s.State == null || now.fullPathHash != s.Hash)
                {
                    s.Hash = now.fullPathHash;
                    s.State = s.Hash.ToString(CultureInfo.InvariantCulture);
                }
                s.V = now.normalizedTime;
                s.Length = now.length;
                return state != s.State || at != s.V && (now.loop || at < 1f);
            }
            if (!s.Legacy.isPlaying)
            {
                if (s.Playing == null) return false;
                // Over: it stays where the clip ended, its start when it ran backwards (a spike trap being set).
                s.V = s.Playing.speed < 0f ? 0f : 1f;
                s.Playing = null;
                return true;
            }
            if (s.Playing == null || !s.Playing.enabled)
                foreach (AnimationState st in s.Legacy)
                {
                    if (!st.enabled || st.weight <= 0f) continue;
                    s.Playing = st;
                    s.State = st.name;
                    break;
                }
            if (s.Playing == null) return false;
            s.V = s.Playing.normalizedTime;
            s.Length = s.Playing.length;
            return state != s.State || at != s.V;
        }

        // --- what the call put into the world ------------------------------------------

        private static void Look(Follow f, PartSet set, float t)
        {
            bool search = f.Scene && Time.unscaledTime >= f.SearchNext;
            if (search) f.SearchNext = Time.unscaledTime + SceneEvery;
            for (int i = 0; i < f.Kind.Parts.Length; i++)
            {
                string part = f.Kind.Parts[i];
                if (part.StartsWith("scene:", StringComparison.Ordinal)) LookScene(f, part.Substring(6), search, t);
                else if (part.StartsWith("inside:", StringComparison.Ordinal)) LookInside(f, part.Substring(7), t);
                else if (part.StartsWith("broken:", StringComparison.Ordinal) && !f.Looked) f.Looked = LookBroken(f, part.Substring(7), t);
            }
        }

        // A cutscene's prop: where it stands, and what its Animator plays.
        private static void LookScene(Follow f, string part, bool search, float t)
        {
            int at = part.IndexOf('>');
            string member = part.Substring(0, at), resource = part.Substring(at + 1);
            string key = PartTable.Key(PartTable.Scene, resource, -1);
            for (int i = 0; i < f.Slots.Count; i++) if (f.Slots[i].Key == key) return;
            GameObject g = null;
            if (member.Length > 0)
            {
                PartTable.Objects(f.Owner, member, Objects);
                g = Objects.Count > 0 ? Objects[0] : null;
            }
            else if (search) g = GameObject.Find(resource.Substring(resource.LastIndexOf('/') + 1) + "(Clone)");
            if (g == null || !g.activeInHierarchy) return;
            Add(f, PartTrack.Piece, key, g.transform).LastT = t;
            Animator a = g.GetComponentInChildren<Animator>();
            if (a == null) return;
            Slot s = Add(f, PartTrack.Clip, PartTable.Scene + "*" + resource, a.transform);
            s.Animator = a;
            s.LastT = t;
        }

        private static void LookInside(Follow f, string member, float t)
        {
            Transform inside = InsideOf(f.Owner);
            for (int i = 0; inside != null && i < inside.childCount; i++)
            {
                Transform c = inside.GetChild(i);
                int id = c.GetInstanceID();
                if (f.Inside.Contains(id)) continue;
                string kind = PropSet.KindOf(c.name);
                PartTable.Objects(f.Owner, member, Objects);
                bool mine = false;
                for (int k = 0; k < Objects.Count; k++) mine |= Objects[k] != null && Objects[k].name == kind;
                if (!mine) continue;
                f.Inside.Add(id);
                Pieces(f, member, kind, c.gameObject, t);
            }
        }

        private static bool LookBroken(Follow f, string member, float t)
        {
            // The owner itself can be gone by now; the prefab in its field is not.
            PartTable.Objects(f.Owner, member, Objects);
            if (Objects.Count == 0 || Objects[0] == null) return true;
            string kind = PropSet.KindOf(Objects[0].name);
            if (f.Asked == null) f.Asked = new HashSet<int>();
            // Only a script on the player moves; a bush's view is back in its pool by now.
            Vector3 p = f.Kind.OnPlayer && f.Owner != null ? f.Owner.transform.position : f.P;
            int n = Physics.OverlapSphereNonAlloc(p, LookReach, Hits, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
                for (Transform at = Hits[i].transform; at != null; at = at.parent)
                {
                    // Once each: a name read is a new string, and this runs in a live run.
                    if (!f.Asked.Add(at.GetInstanceID())) break;
                    if (PropSet.KindOf(at.name) != kind || Followed(at)) continue;
                    Pieces(f, member, kind, at.gameObject, t);
                    return true;
                }
            return false;
        }

        /// A building was met in the run (Game/SceneWatch) at `from`, `stood`: there before it. No call tells of a fire that burns already.
        public static void Met(Transform root, float from, bool stood)
        {
            if (!Recording) return;
            try
            {
                for (int i = 0; i < FireKinds.Count; i++)
                {
                    PartKind kind = FireKinds[i];
                    Component[] all = root.GetComponentsInChildren(kind.Type, true);
                    for (int k = 0; k < all.Length; k++)
                    {
                        PartTable.Objects(all[k], kind.Burns, Objects);
                        bool burns = false;
                        for (int n = 0; n < Objects.Count && !burns; n++) burns = Objects[n] != null && Objects[n].activeInHierarchy;
                        if (!burns) continue;
                        int had = Now.Count;
                        Began(all[k], kind);
                        if (Now.Count == had) continue;   // its call was heard, or there is no room
                        Now[had].Burnt = from;
                        Now[had].Stood = stood;
                    }
                }
            }
            catch (Exception e) { Say(e); }
        }

        private static bool Followed(Transform root)
        {
            for (int i = 0; i < Now.Count; i++)
                for (int k = 0; k < Now[i].Slots.Count; k++)
                {
                    Slot s = Now[i].Slots[k];
                    if (s.Sort == PartTrack.Piece && s.At != null && s.At.IsChildOf(root)) return true;
                }
            return false;
        }

        private static void Pieces(Follow f, string member, string prefab, GameObject g, float t)
        {
            PartTable.Bodies(g, Bodies);
            for (int b = 0; b < Bodies.Count; b++) Add(f, PartTrack.Piece, PartTable.Key(member, prefab, b), Bodies[b]).LastT = t;
        }

        // The black screen: read the whole run, three switches a reading; a game
        // loaded inside the run has new cameras.
        private static void Cams()
        {
            if (Time.unscaledTime < _camsNext) return;
            _camsNext = Time.unscaledTime + 1f;
            Component cams = GameBridge.ReadStaticField("TheForest.Utils.Scene", PartTable.CamsField) as Component;
            if (cams == null) return;
            _cams = cams;
            Began(cams, PartTable.Named(PartTable.Cams));
        }

        // --- what the run just built --------------------------------------------------------

        /// A building was finished at `p`; `root` once its logs are under it.
        public static void Built(Vector3 p, Transform root)
        {
            if (!Recording || NewKinds.Count == 0) return;
            Spot s = new Spot();
            s.P = p;
            s.Root = root;
            s.Until = Time.unscaledTime + NewFor;
            if (root == null) s.Asked = new HashSet<int>();
            // With its logs: read at once, still as it was made.
            if (root == null || !Found(s)) New.Add(s);
        }

        private static void LookNew()
        {
            for (int i = New.Count - 1; i >= 0; i--)
                if (Found(New[i]) || Time.unscaledTime > New[i].Until || New[i].Asked == null && New[i].Looks >= RootLooks) New.RemoveAt(i);
        }

        private static bool Found(Spot s)
        {
            bool any = false;
            s.Looks++;
            try
            {
                if (s.Asked == null && s.Root == null) return true;   // taken down already
                if (s.Root != null)
                {
                    s.Root.GetComponentsInChildren(true, Scripts);
                    for (int i = 0; i < Scripts.Count; i++) if (IsNew(Scripts[i])) Parts.Add(Scripts[i]);
                }
                else
                {
                    int n = Physics.OverlapSphereNonAlloc(s.P, LookReach, Hits, ~0, QueryTriggerInteraction.Collide);
                    for (int i = 0; i < n; i++)
                        for (Transform at = Hits[i].transform; at != null; at = at.parent)
                        {
                            if (!s.Asked.Add(at.GetInstanceID())) break;   // and so were those above it
                            at.GetComponents(Scripts);
                            for (int k = 0; k < Scripts.Count; k++)
                                if (IsNew(Scripts[k]) && !Parts.Contains(Scripts[k]) && StandsAt(at, s.P)) Parts.Add(Scripts[k]);
                        }
                }
                for (int i = 0; i < Parts.Count; i++) any |= FollowNew(Parts[i], KindOfNew(Parts[i].GetType()));
                if (!any && Parts.Count > 0 && s.Asked != null) s.Asked.Clear();   // its parts are not there yet
            }
            catch (Exception e) { Say(e); any = true; }
            Scripts.Clear();
            Parts.Clear();
            return any;
        }

        private static bool IsNew(Component c) { return c != null && KindOfNew(c.GetType()) != null; }

        private static PartKind KindOfNew(Type t)
        {
            for (Type c = t; c != null; c = c.BaseType)
                for (int i = 0; i < NewKinds.Count; i++) if (NewKinds[i].Type == c) return NewKinds[i];
            return null;
        }

        /// What it hangs on, or itself, stands there: a neighbour of the same kind does not.
        public static bool StandsAt(Transform one, Vector3 p)
        {
            for (; one != null; one = one.parent) if ((one.position - p).sqrMagnitude <= 0.0025f) return true;
            return false;
        }

        // False while its parts are not there yet.
        private static bool FollowNew(Component owner, PartKind kind)
        {
            Began(owner, kind);
            for (int i = Now.Count - 1; i >= 0; i--)
            {
                if (!ReferenceEquals(Now[i].Owner, owner) || !ReferenceEquals(Now[i].Kind, kind)) continue;
                if (Now[i].Slots.Count > 0) return Now[i].New = true;
                Now.RemoveAt(i);
                return false;
            }
            return false;
        }

        // --- what the runner stands beside --------------------------------------------------

        private static PartKind NearKindOf(Type t)
        {
            PartKind k;
            if (NearOf.TryGetValue(t, out k)) return k;
            for (Type c = t; c != null && k == null; c = c.BaseType)
                for (int i = 0; i < NearKinds.Count && k == null; i++) if (NearKinds[i].Type == c) k = NearKinds[i];
            NearOf[t] = k;
            return k;
        }

        private static void LookBeside()
        {
            if (NearKinds.Count == 0 || _player == null || !_player.Found || Time.unscaledTime < _nearNext) return;
            _nearNext = Time.unscaledTime + NearEvery;
            int n = Physics.OverlapSphereNonAlloc(_player.Transform.position, NearReach, Hits, ~0, QueryTriggerInteraction.Collide), asked = 0;
            for (int i = 0; i < n; i++)
            {
                Beside b;
                int id = Hits[i].GetInstanceID();
                if (!OwnerOf.TryGetValue(id, out b))
                {
                    if (++asked > NewANear) continue;
                    b.Owner = null;
                    b.Kind = null;
                    for (Transform at = Hits[i].transform; at != null && b.Owner == null; at = at.parent)
                    {
                        // One walk up, however many kinds there are.
                        at.GetComponents(Scripts);
                        for (int k = 0; k < Scripts.Count && b.Owner == null; k++)
                        {
                            if (Scripts[k] == null || (b.Kind = NearKindOf(Scripts[k].GetType())) == null) continue;
                            b.Owner = Scripts[k];
                        }
                    }
                    Scripts.Clear();
                    OwnerOf[id] = b;
                }
                if (b.Owner != null) Began(b.Owner, b.Kind);
            }
        }
    }
}
