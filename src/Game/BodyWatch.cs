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
    // The dead bodies near the runner in a timed run, for the replay
    // (T-1191; Data/BodyTrack). Read-only.
    //
    // WHERE FROM (IL, game-notes *Bodies as a replay sees them*): an
    // animal, a creature, a baby and the boss become a new body in
    // clsragdollify.metgoragdoll, which returns it (a goose in its own
    // gooseRagdollify). A cannibal plays its death first and is then
    // swapped for a `*_Dummy`; that one is met when a script of its own
    // starts.
    //
    // WHAT: each bone the skin hangs on and each loose part, ten times a
    // second while it moves and twice a second once it lies still, out to
    // Far. The look (which parts are shown, in which material) is read as
    // an actor's is: skinning swaps the material, cutting switches parts.
    //
    // A body is known from its first moment whether a run goes or not, so
    // one killed just before the start is in the run too.
    // ------------------------------------------------------------------
    public static class BodyWatch
    {
        private sealed class Body
        {
            public Transform Root;
            public string Kind;
            public bool Piece;         // cut or blown off: no flame beside it is its own
            // Found at its first reading:
            public Transform[] Bones;
            public string[] Names;
            public Renderer[] Renderers;
            public string[] Keys;
            public Transform At;       // carries the scale, as an actor's animator object
            // This run's:
            public BodyTrack Track;
            public bool Refused;
            public string Look;
            public float NextPose, NextLook, MovedAt;
            // The game's flames hanging on it (T-2271), and their numbers in the track:
            public GameObject[] Flames;
            public ParticleSystem[] FlameParticles;
            public int[] FlameSlot;
            public bool[] FlameLoose;  // it stands in the world beside the body, not on it (T-2287), at:
            public Vector3[] FlameAt;
            public int FlameN;
        }

        private const float Near = 60f;    // a body gets into the run
        private const float Far = 80f;     // and is read this far
        private const float LookNear = 12f;
        private const int MaxBodies = 96;

        /// Set while a timed run records.
        public static bool Recording;
        public static string Status = "not installed";

        private static readonly List<Body> Bodies = new List<Body>();
        private static readonly List<Transform> _lying = new List<Transform>();

        /// Every body and piece of one met in this game that is not destroyed yet, however many and whether a run
        /// goes or not: what a replay keeps out of its picture (Game/ReplayAnimals). `Lain`: grows with each.
        public static List<Transform> Lying { get { return _lying; } }
        public static int Lain;
        public static bool Watching { get { return _harmony != null; } }
        private static readonly Vector3[] Places = new Vector3[BodySet.MaxBones];
        private static readonly Turn[] Turns = new Turn[BodySet.MaxBones];
        private static readonly int[] Damage = { Shader.PropertyToID("_Damage1"), Shader.PropertyToID("_Damage2"), Shader.PropertyToID("_Damage3"), Shader.PropertyToID("_Damage4") };
        private static MaterialPropertyBlock _block;
        private static ManualLogSource _log;
        private static Harmony _harmony;
        private static ActorReader _looks;
        private static PlayerRef _player;
        private static bool _failed, _fullSaid;
        private static int _missed;        // not taken in before the run, the list was full
        private static BodySet _set;       // the run the tracks are in

        public static void Install(ManualLogSource log, string harmonyId, ActorReader looks, PlayerRef player)
        {
            _log = log;
            _looks = looks;
            _player = player;
            _block = new MaterialPropertyBlock();
            try
            {
                _harmony = new Harmony(harmonyId + ".bodywatch");
                Status = "ragdolls " + Ragdolls("clsragdollify") + ", geese " + Ragdolls("gooseRagdollify") + ", cannibals " + Dummies();
            }
            catch (Exception e) { Status = "error: " + e.Message; }
            if (log != null) log.LogInfo("Replay bodies: watching - " + Status + ".");
        }

        private static string Ragdolls(string type)
        {
            Type t = GameBridge.FindGameType(type);
            MethodInfo m = t != null ? t.GetMethod("metgoragdoll", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(Vector3) }, null) : null;
            if (m == null || m.ReturnType != typeof(Transform)) return "not found";
            _harmony.Patch(m, null, new HarmonyMethod(typeof(BodyWatch).GetMethod("RagdollPostfix", BindingFlags.Static | BindingFlags.NonPublic)));
            return "yes";
        }

        // The body has these scripts (live, game-notes); which of them has a
        // start of its own is looked up, not assumed.
        private static string Dummies()
        {
            foreach (string type in new[] { "dummyTypeSetup", "dummyAnimatorControl", "CoopMutantDummy" })
            {
                Type t = GameBridge.FindGameType(type);
                if (t == null) continue;
                foreach (string start in new[] { "Awake", "OnEnable", "Start" })
                {
                    MethodInfo m = t.GetMethod(start, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null);
                    if (m == null) continue;
                    _harmony.Patch(m, new HarmonyMethod(typeof(BodyWatch).GetMethod("DummyPrefix", BindingFlags.Static | BindingFlags.NonPublic)));
                    return "by " + type + "." + start;
                }
            }
            return "not found";
        }

        public static void Uninstall()
        {
            Recording = false;
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            _harmony = null;
            Bodies.Clear();
            _lying.Clear();
            _set = null;
        }

        // Another run than the last reading's: the bodies stay, their tracks
        // do not. Told by the run itself, not by the frame it began in: that
        // frame is read before anyone hears of the start, and a body tracked
        // twice would leave a copy that never goes.
        private static void Into(BodySet set)
        {
            if (ReferenceEquals(set, _set)) return;
            _set = set;
            for (int i = 0; i < Bodies.Count; i++)
            {
                Body b = Bodies[i];
                b.Track = null;
                b.Refused = false;
                b.Look = null;
                b.NextPose = b.NextLook = b.MovedAt = 0f;
                b.FlameN = 0;
            }
            _failed = _fullSaid = false;
            if (_missed > 0 && _log != null) _log.LogWarning("Replay bodies: " + MaxBodies + " lay here before the run, " + _missed + " more are not in the replay.");
            _missed = 0;
        }

        // --- the patches: read-only, never throw into the game ---------------------

        private static void RagdollPostfix(Transform __result)
        {
            try { Lies(__result); Met(__result); }
            catch (Exception) { }
        }

        private static void DummyPrefix(object __instance)
        {
            try
            {
                Component c = __instance as Component;
                if (c == null) return;
                Lies(DummyOf(c.transform));
                Met(c.transform.root);
            }
            catch (Exception) { }
        }

        /// The body itself, `mutant_male_Dummy(Clone)` and its kin (live; Game/SavestateBridge.IsBody), also when it hangs
        /// on something; null for one that is a fixed part of a place, which a run has as well.
        private static Transform DummyOf(Transform t)
        {
            for (; t != null; t = t.parent) if (t.name.EndsWith("_Dummy(Clone)", StringComparison.Ordinal)) return t;
            return null;
        }

        private static void Lies(Transform body)
        {
            if (body == null) return;
            for (int i = _lying.Count - 1; i >= 0; i--)
            {
                if (_lying[i] == null) _lying.RemoveAt(i);
                else if (ReferenceEquals(_lying[i], body)) return;
            }
            _lying.Add(body);
            Lain++;
        }

        /// A piece of a body, made as it was cut or blown up (Game/ThrowWatch).
        internal static void MetPiece(Transform root)
        {
            Lies(root);
            Met(root);
            if (Bodies.Count > 0 && Bodies[Bodies.Count - 1].Root == root) Bodies[Bodies.Count - 1].Piece = true;
        }

        /// Is it a body, or in one, that is followed here already? Not a thing for Game/PropWatch then.
        internal static bool Follows(Transform t)
        {
            for (int i = 0; i < Bodies.Count; i++) if (Bodies[i].Root != null && t.IsChildOf(Bodies[i].Root)) return true;
            return false;
        }

        private static void Met(Transform root)
        {
            if (root == null) return;
            for (int i = Bodies.Count - 1; i >= 0; i--)
            {
                if (Bodies[i].Root == root) return;
                if (!Recording && (Bodies[i].Root == null || !Bodies[i].Root.gameObject.activeInHierarchy)) Bodies.RemoveAt(i);
            }
            if (Bodies.Count >= MaxBodies)
            {
                if (Recording && !_fullSaid && _log != null) _log.LogWarning("Replay bodies: " + MaxBodies + " lie here already, a new one ('" + PropSet.KindOf(root.name) + "') is not in the replay.");
                if (Recording) _fullSaid = true;
                else _missed++;
                return;
            }
            Body b = new Body();
            b.Root = root;
            b.Kind = PropSet.KindOf(root.name);
            Bodies.Add(b);
        }

        // --- reading ---------------------------------------------------------------

        /// RunRecorder.PropSource, at the end of the frame.
        public static void Read(RunRecorder run, float t, bool full)
        {
            if (Bodies.Count == 0 || _player == null || !_player.Found) return;
            BodySet set = run.Bodies();
            if (set == null) return;
            Into(set);
            Vector3 player = _player.Transform.position;
            for (int i = Bodies.Count - 1; i >= 0; i--)
            {
                Body b = Bodies[i];
                if (b.Root == null || !b.Root.gameObject.activeInHierarchy)
                {
                    if (b.Track != null) set.Gone(b.Track, t);
                    Bodies.RemoveAt(i);
                    continue;
                }
                if (b.Refused) continue;
                if (t < b.NextPose)
                {
                    // A burning one turned into this body a moment ago: its flames are met in the frame it goes, not at the next pose.
                    if (b.Track != null && ActorFire.Live.Count > 0 && t < b.Track.From + FlameWindow) TryFlames(set, b, t);
                    continue;
                }
                float far = (b.Root.position - player).sqrMagnitude;
                if (far > Far * Far || (b.Track == null && far > Near * Near)) { b.NextPose = t + 0.5f; continue; }
                try { ReadOne(set, b, t, far); }
                catch (Exception e) { Fail(b, e); }
            }
        }

        private static void Fail(Body b, Exception e)
        {
            b.Refused = true;   // not tried again each frame
            if (!_failed && _log != null) _log.LogWarning("Replay bodies: '" + b.Kind + "' could not be read on: " + e.GetType().Name + ": " + e.Message);
            _failed = true;
        }

        private static void TryFlames(BodySet set, Body b, float t)
        {
            try { ReadFlames(set, b, t); }
            catch (Exception e) { Fail(b, e); }
        }

        private static void ReadOne(BodySet set, Body b, float t, float far)
        {
            if (b.Bones == null) Find(b);
            if (b.Track == null)
            {
                b.Track = set.Add(t, b.Kind, b.Names);
                if (b.Track == null) { b.Refused = true; return; }
                b.MovedAt = t;
            }
            for (int i = 0; i < b.Bones.Length; i++)
            {
                Transform bone = b.Bones[i];
                if (bone == null)
                {
                    // Gone from the body (a part taken off): it stays where it was last.
                    int n = b.Track.Count[i];
                    Places[i] = n > 0 ? b.Track.Keys[i][n - 1].P : Vector3.zero;
                    Turns[i] = n > 0 ? b.Track.Keys[i][n - 1].R : Turn.None;
                    continue;
                }
                Quaternion q = i == 0 ? bone.rotation : bone.localRotation;
                Places[i] = i == 0 ? bone.position : bone.localPosition;
                Turns[i] = new Turn(q.x, q.y, q.z, q.w);
            }
            if (set.Read(b.Track, t, Places, Turns)) b.MovedAt = t;
            bool still = t - b.MovedAt > 1f;
            b.NextPose = t + (still ? 0.5f : 0.1f);
            if (still && far < LookNear * LookNear) b.NextPose = t + 0.2f;   // being skinned or cut up
            if (b.FlameN > 0 || (ActorFire.Live.Count > 0 && t < b.Track.From + FlameWindow)) ReadFlames(set, b, t);
            if (b.FlameN > 0) b.NextPose = t + 0.1f;   // while it burns, so its flames' end is not read late
            if (t < b.NextLook) return;
            b.NextLook = t + 0.2f;
            b.Look = _looks.ReadLook(b.Renderers, ref b.Keys, b.At, b.Look);
            set.Look(b.Track, t, b.Look);
            for (int i = 0; i < b.Renderers.Length; i++)
            {
                SkinnedMeshRenderer skin = b.Renderers[i] as SkinnedMeshRenderer;
                if (skin == null || !skin.enabled || !skin.gameObject.activeInHierarchy) continue;
                skin.GetPropertyBlock(_block);
                set.Blood(b.Track, t, _block.isEmpty ? new Turn(0f, 0f, 0f, 0f)
                    : new Turn(_block.GetFloat(Damage[0]), _block.GetFloat(Damage[1]), _block.GetFloat(Damage[2]), _block.GetFloat(Damage[3])));
                break;
            }
        }

        // A body that takes over from one that burnt gets the same flame objects as
        // children of its bones at the swap (IL, tasks/notes/T-2271-questions.md A1, A2):
        // looked for among the flames the actor recorder saw (ActorFire.Live) in the
        // body's first seconds, then only asked whether they still show (particles; I-1200).
        //
        // Flames whose burn was over before the swap are not hung on it: they stay in the
        // world where the living one was and burn on for seconds (IL, the same note, A4; a
        // creepy killed 3 s after it was lit, I-1752). One of those near a new body whose
        // own burning one is gone goes into that body's track too, with its place in the world:
        // the body's top part may move (a cannibal's is laid on the ground).
        private const float FlameWindow = 3f;
        private const float LooseNear = 8f;
        private const float LooseStays = 1f;

        private static void ReadFlames(BodySet set, Body b, float t)
        {
            for (int i = b.FlameN - 1; i >= 0; i--)
            {
                GameObject g = b.Flames[i];
                // Out when its particles are: the object stays on the body for seconds after (I-1200).
                ParticleSystem ps = b.FlameParticles[i];
                bool left = b.FlameLoose[i] && g != null && (g.transform.position - b.FlameAt[i]).sqrMagnitude > LooseStays * LooseStays;
                if (g != null && !left && g.activeInHierarchy && (ps == null || ps.particleCount > 0)) continue;
                set.FireOut(b.Track, t, b.FlameSlot[i]);
                b.FlameN--;
                b.Flames[i] = b.Flames[b.FlameN];
                b.FlameParticles[i] = b.FlameParticles[b.FlameN];
                b.FlameParticles[b.FlameN] = null;
                b.FlameSlot[i] = b.FlameSlot[b.FlameN];
                b.FlameLoose[i] = b.FlameLoose[b.FlameN];
                b.FlameAt[i] = b.FlameAt[b.FlameN];
                b.Flames[b.FlameN] = null;
            }
            if (t >= b.Track.From + FlameWindow) return;
            for (int i = ActorFire.Live.Count - 1; i >= 0; i--)
            {
                GameObject g = ActorFire.Live[i];
                if (g == null) { ActorFire.Forget(i); continue; }
                Transform f = g.transform;
                bool loose = f.parent == null;
                if (loose)
                {
                    if (b.Piece) continue;
                    GameObject owner = ActorFire.LiveOn[i];
                    if (owner != null && owner.activeInHierarchy) continue;   // still the living one's
                    if ((f.position - b.Root.position).sqrMagnitude > LooseNear * LooseNear) continue;
                }
                else if (!f.IsChildOf(b.Root)) continue;
                ActorFire.Forget(i);
                bool held = false;
                for (int k = 0; k < b.FlameN && !held; k++) held = b.Flames[k] == g;
                if (held || b.FlameN >= BodyTrack.MaxFires || !g.activeInHierarchy) continue;
                ParticleSystem shows = g.GetComponent<ParticleSystem>();
                if (shows != null && shows.particleCount == 0) continue;   // burnt out before it came over: nothing to see
                // The nearest part above it that the recording follows (the root always is one).
                int bone = loose ? 0 : -1;
                for (Transform at = f.parent; at != null && bone < 0; at = at.parent)
                {
                    bone = Array.IndexOf(b.Bones, at);
                    if (at == b.Root) break;
                }
                if (bone < 0) continue;
                Transform on = b.Bones[bone];
                Vector3 p = loose ? f.position : on.InverseTransformPoint(f.position);
                Quaternion q = loose ? f.rotation : Quaternion.Inverse(on.rotation) * f.rotation;
                string name = g.name;
                int clone = name.IndexOf("(Clone)", StringComparison.Ordinal);
                if (clone > 0) name = name.Substring(0, clone);
                int slot = set.Fire(b.Track, t, bone, loose ? BodyTrack.World + name : name, p, new Turn(q.x, q.y, q.z, q.w));
                if (slot < 0) continue;
                if (b.Flames == null) { b.Flames = new GameObject[BodyTrack.MaxFires]; b.FlameSlot = new int[BodyTrack.MaxFires]; b.FlameParticles = new ParticleSystem[BodyTrack.MaxFires]; b.FlameLoose = new bool[BodyTrack.MaxFires]; b.FlameAt = new Vector3[BodyTrack.MaxFires]; }
                b.Flames[b.FlameN] = g;
                b.FlameParticles[b.FlameN] = shows;
                b.FlameSlot[b.FlameN] = slot;
                b.FlameLoose[b.FlameN] = loose;
                b.FlameAt[b.FlameN] = f.position;
                b.FlameN++;
                if (loose && !_looseSaid && _log != null)
                {
                    _looseSaid = true;
                    _log.LogInfo("Replay bodies: flames stayed in the world beside a new body ('" + b.Kind + "', " + name + "); they are recorded with it.");
                }
                else if (!loose && !_flameSaid && _log != null)
                {
                    _flameSaid = true;
                    _log.LogInfo("Replay bodies: a body took over a burning one's flames ('" + b.Kind + "', " + name + " on " + b.Names[bone] + "); they are recorded.");
                }
            }
        }

        private static bool _flameSaid, _looseSaid;

        /// The bones its skins hang on, its loose parts and what they hang on.
        private static void Find(Body b)
        {
            b.Renderers = b.Root.GetComponentsInChildren<Renderer>(true);
            HashSet<Transform> wanted = new HashSet<Transform>();
            for (int i = 0; i < b.Renderers.Length; i++)
            {
                SkinnedMeshRenderer skin = b.Renderers[i] as SkinnedMeshRenderer;
                if (skin == null) continue;
                Transform[] bones = skin.bones;
                for (int k = 0; k < bones.Length; k++) Want(wanted, bones[k], b.Root);
            }
            Rigidbody[] loose = b.Root.GetComponentsInChildren<Rigidbody>(true);
            for (int i = 0; i < loose.Length; i++) Want(wanted, loose[i].transform, b.Root);
            wanted.Add(b.Root);

            Transform[] all = b.Root.GetComponentsInChildren<Transform>(true);
            string[] names = BoneNames(all);
            List<Transform> found = new List<Transform>();
            List<string> called = new List<string>();
            for (int i = 0; i < all.Length && found.Count < BodySet.MaxBones; i++)
            {
                if (!wanted.Contains(all[i])) continue;
                found.Add(all[i]);
                called.Add(names[i]);
            }
            b.Names = called.ToArray();
            b.Bones = found.ToArray();
            b.At = b.Root;
            Animator[] anims = b.Root.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < anims.Length; i++)
                if (anims[i].runtimeAnimatorController != null) { b.At = anims[i].transform; break; }
        }

        private static void Want(HashSet<Transform> wanted, Transform bone, Transform root)
        {
            for (Transform t = bone; t != null && t != root; t = t.parent) if (!wanted.Add(t)) return;
        }

        /// The names a recording gives the parts of a body, the root first
        /// (its own name differs between a prefab and its copy).
        public static string[] BoneNames(Transform[] all)
        {
            string[] names = new string[all.Length];
            for (int i = 0; i < all.Length; i++) names[i] = i == 0 ? "root" : all[i].name;
            return ActorSet.RendererKeys(names);
        }
    }
}
