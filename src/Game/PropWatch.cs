using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // What flies, rolls and lies near the runner in a timed run, and the
    // explosions, for the replay (Data/PropTrack). Read-only: it notes that
    // a fuse started or a blast began and reads where each thing is; it
    // changes nothing.
    //
    // BOMBS (T-1190; IL, game-notes *Bombs as a replay sees them*):
    // Bomb.Start starts every fuse, whoever threw or tripped the bomb.
    // Bomb.Explode frees the object in its `Explosion` field to the scene's
    // root and switches it on. Explode.Start is every blast, the worm's too,
    // which has no Bomb.
    //
    // THE REST (T-1195): what Game/ThrowWatch hands in - arrows, spears,
    // molotovs, flares, dropped items, logs.
    //
    // A thing is known from its first moment on whether a run is going or
    // not (one thrown just before the start still flies in it): that is one
    // list entry a throw. Places are read only while a run records: each
    // frame while it moves, four times a second once it lies still.
    //
    // PARTS: a molotov's bottle goes and its flame comes, a flare burns out.
    // So which of its renderers and lights are seen is kept too, in the
    // order the prefab has them; a replay's copy has the same.
    //
    // PIECES (T-2285): a molotov's bottle breaks into pieces that fly metres
    // apart, some of them burning (live, 2027-01-01). Once one has moved from
    // its place in the bottle it is a thing of its own, by the kind
    // "Molotov/SmirBroken/<piece>", and no part of the bottle any more.
    // ------------------------------------------------------------------
    public static class PropWatch
    {
        private struct Part
        {
            public Renderer R;
            public ParticleSystem Particles;   // R draws these
            public Light L;
        }

        private sealed class Thing
        {
            public Component Bomb;      // null for anything else
            public bool IsBomb;
            public Transform Root;
            public Transform Moves;     // what the physics moves: Root or a part of it
            public Vector3 Off;         // Root's place and turn as Moves sees them
            public Quaternion Turned;
            public string Kind;
            public int Key;
            public float Born;          // Time.realtimeSinceStartup
            public Part[] Parts;
            public Transform Broken;    // holds the pieces it breaks into, null = it doesn't
            public Vector3?[] Whole;    // where its children are while it is whole, null = it was told of
            // This run's:
            public bool Again;          // the same object, thrown another time
            public Vector3 P;           // where it was last seen to move, and when
            public Quaternion Q;
            public float MovedAt, Next, NextParts;
        }

        private struct Blast
        {
            public string Kind;
            public Vector3 P;
            public int Key;
        }

        /// Set while a timed run records.
        public static bool Recording;
        public static string Status = "not installed";

        private const int MaxThings = 512;
        private const float FreshSeconds = 10f;   // one thrown this long before a start may still fly
        private const int MaxPending = 64;

        private static readonly List<Thing> Things = new List<Thing>();
        private static readonly List<Blast> Pending = new List<Blast>();
        private static readonly HashSet<int> Known = new HashSet<int>();   // explosion objects a Bomb has already told of
        private static ManualLogSource _log;
        private static Harmony _harmony;
        private static FieldInfo _explosion;
        private static Type _bombType;
        private static PropSet _set;   // the run being read
        private static bool _fullSaid;

        public static void Install(ManualLogSource log, string harmonyId)
        {
            _log = log;
            try
            {
                const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                Type bomb = _bombType = GameBridge.FindGameType("Bomb");
                Type explode = GameBridge.FindGameType("Explode");
                MethodInfo fuse = bomb != null ? bomb.GetMethod("Start", inst, null, Type.EmptyTypes, null) : null;
                MethodInfo blast = bomb != null ? bomb.GetMethod("Explode", inst, null, Type.EmptyTypes, null) : null;
                MethodInfo any = explode != null ? explode.GetMethod("Start", inst, null, Type.EmptyTypes, null) : null;
                if (bomb != null) _explosion = bomb.GetField("Explosion", inst);
                _harmony = new Harmony(harmonyId + ".propwatch");
                Patch(fuse, "FusePrefix");
                Patch(blast, "BlastPrefix");
                Patch(any, "ExplodePrefix");
                Status = fuse != null && blast != null && any != null && _explosion != null
                    ? "watching bombs and explosions"
                    : "not everything found (Bomb.Start " + (fuse != null) + ", Bomb.Explode " + (blast != null) +
                      ", Bomb.Explosion " + (_explosion != null) + ", Explode.Start " + (any != null) + ")";
            }
            catch (Exception e) { Status = "error: " + e.Message; }
            if (log != null) log.LogInfo("Replay props: " + Status + ".");
        }

        private static void Patch(MethodInfo target, string prefix)
        {
            if (target != null)
                _harmony.Patch(target, new HarmonyMethod(typeof(PropWatch).GetMethod(prefix, BindingFlags.Static | BindingFlags.NonPublic)));
        }

        public static void Uninstall()
        {
            Recording = false;
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            Things.Clear();
            Pending.Clear();
            Known.Clear();
            _set = null;
        }

        /// A run began or ended: no blast carries over. The things do.
        public static void Reset()
        {
            Pending.Clear();
            Known.Clear();
            ThrowWatch.Reset();
        }

        /// RunRecorder.PropSource: where each thing is, then the blasts since
        /// the last frame.
        public static void Read(RunRecorder run, float t, bool full)
        {
            ThrowWatch.Look();
            if (Pending.Count == 0 && Things.Count == 0) return;
            try { ReadInto(run.Props(), t); }
            catch (Exception e)
            {
                // Dropped, not tried again each frame: the actors are read after this.
                if (_log != null) _log.LogWarning("Replay props: reading failed, " + Things.Count + " thing(s) dropped from the recording: " + e.GetType().Name + ": " + e.Message);
                Pending.Clear();
                Things.Clear();
                PropSet set = run.Props();
                if (set != null) set.LeaveAll(t);
            }
        }

        /// For ThrowWatch.Prepare: compiled, and `thing` followed, read and moved once, into a list nobody keeps.
        /// What is known from before a run stays known (Into, at its first reading).
        public static void Warm(GameObject thing)
        {
            SceneWatch.Compile(new[] { typeof(PropWatch), typeof(Thing), typeof(PropSet), typeof(PropTrack), typeof(MovePath), typeof(KeyList<PropState>), typeof(KeyList<PathKey>) });
            PropSet set = new PropSet();
            Follow(thing.transform);
            if (!Follows(thing)) return;
            for (int i = 0; i < 6; i++)
            {
                ReadInto(set, i * 0.4f);
                if (i < 2) thing.transform.position += Vector3.up;
            }
            Forget(thing.GetInstanceID());
            set.LeaveAll(3f);
            _set = null;
        }

        private static void ReadInto(PropSet set, float t)
        {
            if (set == null) return;
            if (!ReferenceEquals(set, _set)) Into(set, t);
            for (int i = Things.Count - 1; i >= 0; i--) if (Things[i].Broken != null) Pieces(Things[i]);
            // A bomb is read before its blast ends it: one thrown at the
            // feet with no fuse left has a place too.
            for (int i = Things.Count - 1; i >= 0; i--)
            {
                Thing b = Things[i];
                if (t < b.Next) continue;
                if (b.Again)
                {
                    set.Leave(t, b.Key, PropTrack.Gone);
                    b.Again = false;
                }
                if (!b.IsBomb && b.Moves == null && b.Root != null)
                {
                    // Its loose part is gone, the rest (a flame, a glow) goes on where it is.
                    b.Moves = b.Root;
                    b.Off = Vector3.zero;
                    b.Turned = Quaternion.identity;
                }
                bool gone = b.IsBomb ? b.Bomb == null || b.Moves == null : b.Moves == null || b.Root == null;
                if (!gone && !b.IsBomb && !b.Root.gameObject.activeInHierarchy)
                {
                    if (Time.realtimeSinceStartup - b.Born < 0.5f) continue;   // made switched off, not shown yet
                    gone = true;
                }
                if (gone)
                {
                    Things.RemoveAt(i);
                    if (!IsPending(b.Key)) set.Leave(t, b.Key, PropTrack.Gone);
                    continue;
                }
                Vector3 p = b.Moves.position;
                Quaternion q = b.Moves.rotation;
                if ((p - b.P).sqrMagnitude > 0.005f * 0.005f || Math.Abs(Quaternion.Dot(q, b.Q)) < 0.99999f)
                {
                    b.P = p;
                    b.Q = q;
                    b.MovedAt = t;
                }
                float still = t - b.MovedAt;
                b.Next = still > 1f ? t + 0.25f : 0f;
                Quaternion at = q * b.Turned;
                if (!set.Read(t, b.Key, b.Kind, p + q * b.Off, new Turn(at.x, at.y, at.z, at.w)))
                {
                    if (!_fullSaid && _log != null) _log.LogWarning("Replay props: the run holds no more things or keys, the rest is not in the replay.");
                    _fullSaid = true;
                    continue;
                }
                if (t < b.NextParts) continue;
                b.NextParts = t + 0.1f;
                set.State(t, b.Key, b.Parts.Length, Seen(b.Parts));
            }
            for (int i = 0; i < Pending.Count; i++)
            {
                Blast b = Pending[i];
                set.Blast(t, b.Kind, b.P, b.Key);
                if (b.Key != 0) Forget(b.Key);
            }
            Pending.Clear();
        }

        // Another run than the last reading's (told by its set: the frame a
        // run begins in is read before anyone hears of the start). What lay
        // there long before belongs to the world, not to this run.
        private static void Into(PropSet set, float t)
        {
            _set = set;
            _fullSaid = false;
            float now = Time.realtimeSinceStartup;
            for (int i = Things.Count - 1; i >= 0; i--)
            {
                Thing b = Things[i];
                if (!b.IsBomb && now - b.Born > FreshSeconds) { Things.RemoveAt(i); continue; }
                b.MovedAt = t;
                b.Next = b.NextParts = 0f;
            }
        }

        private static void Pieces(Thing of)
        {
            if (!of.Broken.gameObject.activeInHierarchy || of.Root == null) return;
            for (int i = 0; i < of.Whole.Length && i < of.Broken.childCount && Things.Count < MaxThings; i++)
            {
                Transform piece = of.Broken.GetChild(i);
                if (of.Whole[i] == null || !piece.gameObject.activeInHierarchy || (piece.localPosition - of.Whole[i].Value).sqrMagnitude < 0.02f * 0.02f) continue;
                of.Whole[i] = null;
                bool seen = false;
                for (int k = 0; k < of.Parts.Length; k++)
                {
                    Component c = of.Parts[k].R != null ? (Component)of.Parts[k].R : of.Parts[k].L;
                    if (c == null || !c.transform.IsChildOf(piece)) continue;
                    of.Parts[k] = new Part();
                    seen = true;
                }
                if (!seen) continue;
                string way = piece.name;
                for (Transform up = piece.parent; up != null && up != of.Root; up = up.parent) way = up.name + "/" + way;
                string kind = PropSet.PieceKind(of.Kind, way);
                if (kind.Length == 0) continue;
                Add(null, piece, piece, piece.gameObject.GetInstanceID(), kind);
                of.NextParts = 0f;
            }
        }

        private static Part[] PartsOf(Transform root)
        {
            Renderer[] seen = root.GetComponentsInChildren<Renderer>(true);
            Light[] lights = root.GetComponentsInChildren<Light>(true);
            if (seen.Length + lights.Length > PropSet.MaxParts) return new Part[0];
            Part[] parts = new Part[seen.Length + lights.Length];
            for (int i = 0; i < seen.Length; i++)
            {
                parts[i].R = seen[i];
                if (seen[i] is ParticleSystemRenderer) parts[i].Particles = seen[i].GetComponent<ParticleSystem>();
            }
            for (int i = 0; i < lights.Length; i++) parts[seen.Length + i].L = lights[i];
            return parts;
        }

        private static ulong Seen(Part[] parts)
        {
            ulong seen = 0;
            for (int i = 0; i < parts.Length; i++)
            {
                Part p = parts[i];
                bool on = p.R != null ? p.R.enabled && p.R.gameObject.activeInHierarchy && (p.Particles == null || p.Particles.isPlaying || p.Particles.particleCount > 0)
                    : p.L != null && p.L.enabled && p.L.gameObject.activeInHierarchy;
                if (on) seen |= 1UL << i;
            }
            return seen;
        }

        private static bool IsPending(int key)
        {
            for (int i = 0; i < Pending.Count; i++) if (Pending[i].Key == key) return true;
            return false;
        }

        private static void Forget(int key)
        {
            for (int i = Things.Count - 1; i >= 0; i--) if (Things[i].Key == key) Things.RemoveAt(i);
        }

        /// What a script on a thrown thing belongs to: the nearest object made
        /// from a prefab, up to the one the physics moves, else that one. Not
        /// above it: a trap's bomb is not the trap. Null with no Rigidbody.
        public static Transform Thrown(Component script)
        {
            Rigidbody body = script.GetComponentInParent<Rigidbody>();
            if (body == null) return null;
            for (Transform up = script.transform; up != body.transform; up = up.parent)
                if (up.name.IndexOf("(Clone)", StringComparison.Ordinal) > 0) return up;
            return body.transform;
        }

        /// Is it, or a part of it, among them already?
        public static bool Follows(GameObject root)
        {
            int key = root.GetInstanceID();
            Transform at = root.transform;
            for (int i = 0; i < Things.Count; i++) if (Things[i].Key == key || Things[i].Root != null && Things[i].Root.IsChildOf(at)) return true;
            return false;
        }

        /// Is it a part of one thrown a moment ago?
        public static bool Within(Transform part)
        {
            for (int i = 0; part != null && i < Things.Count; i++)
                if (Things[i].Root != null && Things[i].Root != part && Time.realtimeSinceStartup - Things[i].Born < FreshSeconds && part.IsChildOf(Things[i].Root)) return true;
            return false;
        }

        /// Something was thrown, shot, dropped or put down (Game/ThrowWatch).
        /// A bomb is left to its own fuse, a body to Game/BodyWatch: a dead bird was followed here as
        /// well, and a replay showed it a second time, whole as its prefab (T-2641).
        public static void Follow(Transform root)
        {
            if (root == null || BodyWatch.Follows(root) || (_bombType != null && root.GetComponentInChildren(_bombType, true) != null)) return;
            Rigidbody body = root.GetComponentInChildren<Rigidbody>(true);
            Add(null, root, body != null ? body.transform : root, root.gameObject.GetInstanceID(), PropSet.KindOf(root.name));
            BurnWatch.Bottle(root);
        }

        private static void Add(Component bomb, Transform root, Transform moves, int key, string kind)
        {
            float now = Time.realtimeSinceStartup;
            for (int i = Things.Count - 1; i >= 0; i--)
            {
                Thing had = Things[i];
                if (had.Key == key)
                {
                    // Told of twice in the same throw; later it is one of a pool that was used again.
                    if (had.IsBomb || now - had.Born < 0.5f) return;
                    had.Born = now;
                    had.Again = true;
                    had.Next = 0f;
                    return;
                }
                if (!Recording && (had.Moves == null || (!had.IsBomb && now - had.Born > FreshSeconds))) Things.RemoveAt(i);
            }
            if (Things.Count >= MaxThings)
            {
                if (Recording && !_fullSaid && _log != null) _log.LogWarning("Replay props: " + MaxThings + " things lie here already, a new one ('" + root.name + "') is not in the replay.");
                if (Recording) _fullSaid = true;
                return;
            }
            Thing b = new Thing();
            b.Bomb = bomb;
            b.IsBomb = bomb != null;
            b.Root = root;
            b.Moves = moves;
            Quaternion back = Quaternion.Inverse(moves.rotation);
            b.Off = back * (root.position - moves.position);
            b.Turned = back * root.rotation;
            b.Kind = kind;
            b.Key = key;
            b.Born = now;
            b.Parts = PartsOf(root);
            b.Broken = bomb == null ? BurnWatch.BreaksAt(root) : null;
            b.Whole = new Vector3?[b.Broken != null ? b.Broken.childCount : 0];
            for (int i = 0; i < b.Whole.Length; i++) b.Whole[i] = b.Broken.GetChild(i).localPosition;
            Things.Add(b);
        }

        // --- the patches: read-only, never throw into the game ---------------------

        private static void FusePrefix(object __instance)
        {
            try
            {
                Component bomb = __instance as Component;
                if (bomb == null) return;
                // The multi-thrower's bomb rides in a shell that has the Rigidbody
                // (MultiThrowerProjectile(Clone)/MTP_BombTimed(Clone)/Bomb_Timed, live
                // 2026-12-22): what is shown is the nearest object made from a prefab.
                Transform moves = Thrown(bomb) ?? bomb.transform;
                Add(bomb, moves, moves, bomb.GetInstanceID(), PropSet.KindOf(moves.name));
            }
            catch (Exception) { }
        }

        private static void BlastPrefix(object __instance)
        {
            try
            {
                Component bomb = __instance as Component;
                if (bomb == null) return;
                int key = bomb.GetInstanceID();
                if (!Recording) { Forget(key); return; }
                if (Pending.Count >= MaxPending || IsPending(key)) return;
                GameObject shown = _explosion != null ? _explosion.GetValue(bomb) as GameObject : null;
                Blast b;
                b.Key = key;
                b.Kind = PropSet.KindOf(bomb.name);
                for (int i = 0; i < Things.Count; i++) if (Things[i].Key == key) b.Kind = Things[i].Kind;
                b.P = shown != null ? shown.transform.position : bomb.transform.position;
                if (shown != null) Known.Add(shown.GetInstanceID());
                Pending.Add(b);
            }
            catch (Exception) { }
        }

        private static void ExplodePrefix(object __instance)
        {
            if (!Recording || Pending.Count >= MaxPending) return;
            try
            {
                Component c = __instance as Component;
                if (c == null || Known.Contains(c.gameObject.GetInstanceID()) || Known.Contains(c.transform.root.gameObject.GetInstanceID())) return;
                Blast b;
                b.Key = 0;
                b.Kind = PropSet.KindOf(c.name);
                b.P = c.transform.position;
                Pending.Add(b);
            }
            catch (Exception) { }
        }
    }
}
