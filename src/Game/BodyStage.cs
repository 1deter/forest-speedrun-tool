using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // A run's dead bodies on stage in its replay (T-1191): copies of the
    // game's body prefabs with nothing but bones and renderers
    // (Game/ActorReplica builds and dresses them, as it does the living),
    // each bone set where the recording has it. No physics, no pickup: the
    // watcher can neither bump into one nor skin it.
    //
    // The copies are made at the start, at most MaxPerKind of a kind; when
    // more lie there at once the nearest get them.
    // ------------------------------------------------------------------
    public sealed class BodyStage
    {
        private const int MaxPerKind = 8;
        private const float ShareEvery = 0.25f;   // seconds between looks at who is nearest

        private sealed class Copy
        {
            public ActorReplica R;
            public Transform[] All;                // every part of it
            public Dictionary<string, int> ByName;
            public SkinnedMeshRenderer[] Skins;
            public int Body = -1;
            public Transform[] Bones;              // of the body it shows, in the recording's order
            public string LookKey;
            public ActorLookParts Look;
            public Turn Blood;
            public float ShownT = -1f;
            // The flames of the body it shows (T-2271), by their number in its recording:
            public readonly GameObject[] Flames = new GameObject[BodyTrack.MaxFires];
            public readonly bool[] FlameFailed = new bool[BodyTrack.MaxFires];
            public readonly bool[] FlameQuiet = new bool[BodyTrack.MaxFires];   // makes no new particles: its last moments
            public readonly float[] FlameFade = new float[BodyTrack.MaxFires];
        }

        private readonly List<Copy> _copies = new List<Copy>();
        // Kept between replays: finding them walks every loaded object (about 25 ms a script).
        private static readonly Dictionary<string, GameObject> _prefabs = new Dictionary<string, GameObject>();
        private BodySet _set;
        private float[] _dist = new float[0];
        private bool[] _on = new bool[0];
        private readonly int[] _picked = new int[MaxPerKind];
        private readonly List<string> _kinds = new List<string>();
        private float _shareAt;
        private float _lastT;
        private float _nextChange;                // when the next body comes
        private static readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();
        private static readonly int[] Damage = { Shader.PropertyToID("_Damage1"), Shader.PropertyToID("_Damage2"), Shader.PropertyToID("_Damage3"), Shader.PropertyToID("_Damage4") };

        public void Set(BodySet set, ManualLogSource log)
        {
            Clear();
            if (set == null || set.Empty) return;
            _set = set;
            _dist = new float[set.Bodies.Count];
            _on = new bool[set.Bodies.Count];
            ReadPrefabs(set);
            // A burnt body's flames (T-2271): a flame no living copy has shown yet is looked up
            // among the loaded fire markers, here at the start and once (the same walk as above).
            bool flames = false;
            for (int i = 0; i < set.Bodies.Count && !flames; i++)
                for (int k = 0; k < set.Bodies[i].Fires.Count && !flames; k++) flames = !ActorFlames.Knows(set.Bodies[i].Fires[k].Prefab);
            if (flames) Read("spawnParticleController", "go", true);
            ActorReplica.ReadMaterials();
            string missing = "";
            float ms = 0f;
            for (int i = 0; i < set.Bodies.Count; i++)
            {
                string kind = set.Bodies[i].Kind;
                if (_kinds.Contains(kind)) continue;
                _kinds.Add(kind);
                GameObject prefab;
                string why = "the game has no such body here";
                int want = Math.Min(MaxPerKind, set.Most(kind));
                for (int k = 0; k < want; k++)
                {
                    ActorReplica r = _prefabs.TryGetValue(kind, out prefab) && prefab != null ? ActorReplica.Build(kind, prefab, out why) : null;
                    if (r != null && r.Left > 0) { why = r.Left + " component(s) could not be removed"; r.Destroy(); r = null; }
                    if (r == null) { missing += (missing.Length > 0 ? ", " : "") + "'" + kind + "' (" + why + ")"; break; }
                    ms += r.BuildMs;
                    _copies.Add(Take(r));
                }
            }
            log.LogInfo("Replay bodies: " + set.Bodies.Count + " recorded, " + _copies.Count + " copy(ies) of " + _kinds.Count + " kind(s), " + ms.ToString("0") + " ms" +
                        (missing.Length > 0 ? "; not shown: " + missing : "") + ".");
        }

        private static Copy Take(ActorReplica r)
        {
            Copy c = new Copy();
            c.R = r;
            if (r.Anim != null) r.Anim.enabled = false;   // the bones are set here
            c.All = r.Root.GetComponentsInChildren<Transform>(true);
            c.ByName = new Dictionary<string, int>();
            string[] names = BodyWatch.BoneNames(c.All);
            for (int i = 0; i < names.Length; i++) if (!c.ByName.ContainsKey(names[i])) c.ByName[names[i]] = i;
            c.Skins = r.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            // A body's bones lie away from its root: the skin's own bounds would hide it.
            for (int i = 0; i < c.Skins.Length; i++) c.Skins[i].updateWhenOffscreen = true;
            return c;
        }

        // The prefabs by name, from every script that makes a body; no
        // further than until each kind of this run is there.
        private static void ReadPrefabs(BodySet set)
        {
            string[] makers = { "clsragdollify", "vargamragdoll", "getAnimatorParams", "dummyMutant", "gooseRagdollify", "vargamragdoll", "mutantTypeSetup", "dummyMutant" };
            for (int i = 0; i < makers.Length && Missing(set); i += 2) Read(makers[i], makers[i + 1]);
            if (!Missing(set)) return;
            // A cut-off or blown-off piece, a burnt body: no field of a script leads to them all.
            for (int i = 0; i < set.Bodies.Count; i++)
            {
                string kind = set.Bodies[i].Kind;
                GameObject g;
                if (_prefabs.TryGetValue(kind, out g) && g != null) continue;
                g = LoosePrefabs.Thing(kind);
                if (g != null) _prefabs[kind] = g;
            }
        }

        private static bool Missing(BodySet set)
        {
            GameObject g;
            for (int i = 0; i < set.Bodies.Count; i++)
                if (!_prefabs.TryGetValue(set.Bodies[i].Kind, out g) || g == null) return true;
            return false;
        }

        private static void Read(string type, string field) { Read(type, field, false); }

        private static void Read(string type, string field, bool flame)
        {
            Type t = GameBridge.FindGameType(type);
            FieldInfo f = t != null ? t.GetField(field, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) : null;
            if (f == null) return;
            UnityEngine.Object[] all = Resources.FindObjectsOfTypeAll(t);
            for (int i = 0; i < all.Length; i++)
            {
                object v = f.GetValue(all[i]);
                GameObject g = v as GameObject;
                Component c = v as Component;
                if (g == null && c != null) g = c.gameObject;
                if (g == null) continue;
                if (flame) { ActorFlames.Learn(g); continue; }
                string kind = PropSet.KindOf(g.name);
                GameObject had;
                if (!_prefabs.TryGetValue(kind, out had) || had == null) _prefabs[kind] = g;
            }
        }

        /// Every body as it lay at t, seen from `viewer`.
        public void Show(float t, Vector3 viewer)
        {
            if (_set == null || _copies.Count == 0) return;
            if (t < _lastT || t - _lastT > 0.5f || t >= _nextChange || Time.unscaledTime >= _shareAt) Share(t, viewer);
            _lastT = t;
            for (int i = 0; i < _copies.Count; i++)
            {
                Copy c = _copies[i];
                if (c.Body < 0) continue;
                if (!c.R.Alive) { c.Body = -1; continue; }
                BodyTrack b = _set.Bodies[c.Body];
                string look = b.ShownAt(t) ? b.LookAt(t) : null;
                if (look == null) { Douse(c); c.R.Show(false); c.ShownT = -1f; continue; }   // gone, or not to be seen yet
                bool fresh = c.ShownT < 0f;
                c.R.Show(true);
                // Lying still before and now: nothing to set.
                if (fresh || t < b.StillFrom || c.ShownT < b.StillFrom) Pose(c, b, t);
                float was = c.ShownT;
                c.ShownT = t;
                bool dressed = !ReferenceEquals(look, c.LookKey);
                if (dressed)
                {
                    c.LookKey = look;
                    c.Look = ActorLookParts.Parse(look);
                    c.R.Dress(look, c.Look);
                }
                Turn blood = b.BloodAt(t);
                bool other = blood.X != c.Blood.X || blood.Y != c.Blood.Y || blood.Z != c.Blood.Z || blood.W != c.Blood.W;
                if (other || (dressed && b.Blood.Count > 0)) Bleed(c, blood);
                if (b.Fires.Count > 0) Burn(c, b, t, fresh || t < was || t - was > 0.25f || (Time.timeScale == 0f && t != was));
            }
        }

        // The game's own flame on the bone the run's body carried it on, while it burnt there.
        private static void Burn(Copy c, BodyTrack b, float t, bool jumped)
        {
            for (int s = 0; s < b.Fires.Count && s < c.Flames.Length; s++)
            {
                if (!b.FireAt(s, t))
                {
                    if (c.Flames[s] != null) UnityEngine.Object.Destroy(c.Flames[s]);
                    c.Flames[s] = null;
                    continue;
                }
                BodyTrack.Fire f = b.Fires[s];
                if (c.Flames[s] != null)
                {
                    if (f.InWorld) Place(c.Flames[s].transform, f);   // it stands while the body's top part may move
                    // As in the run: no new particles for the last moments before it was out.
                    float gone = c.FlameFade[s] - (f.Until - t);
                    bool quiet = gone > 0f;
                    if (jumped)
                    {
                        // A jump, a step or a drag (also while paused): worked out anew for this moment.
                        ActorFlames.State(c.Flames[s], 5f, quiet ? gone : 0f);
                        c.FlameQuiet[s] = quiet;
                    }
                    else if (quiet != c.FlameQuiet[s])
                    {
                        c.FlameQuiet[s] = quiet;
                        ActorFlames.Making(c.Flames[s], !quiet);
                    }
                    continue;
                }
                if (c.FlameFailed[s]) continue;
                Transform bone = f.Bone < c.Bones.Length ? c.Bones[f.Bone] : null;
                GameObject flame = bone != null ? ActorFlames.Make(f.Prefab, bone) : null;
                if (flame == null) { c.FlameFailed[s] = true; continue; }   // not tried again each frame
                Place(flame.transform, f);
                // The game's flame keeps its own size when it is hung on the bone (PC, I-1202: 1.10
                // on a bone of 1.10, the copy's was 1.21): the bone's size is taken out again.
                Vector3 own = flame.transform.localScale, bones = bone.lossyScale;
                if (bones.x > 0.001f && bones.y > 0.001f && bones.z > 0.001f)
                    flame.transform.localScale = new Vector3(own.x / bones.x, own.y / bones.y, own.z / bones.z);
                // It burnt on the living one before it came over: whole from its first frame here.
                c.FlameFade[s] = ActorFlames.Fade(flame);
                float fading = c.FlameFade[s] - (f.Until - t);
                ActorFlames.State(flame, 5f, fading > 0f ? fading : 0f);
                c.FlameQuiet[s] = fading > 0f;
                c.Flames[s] = flame;
            }
        }

        private static void Place(Transform flame, BodyTrack.Fire f)
        {
            Turn r = f.R.Unit();
            Quaternion q = new Quaternion(r.X, r.Y, r.Z, r.W);
            if (f.InWorld) { flame.position = f.P; flame.rotation = q; }
            else { flame.localPosition = f.P; flame.localRotation = q; }
        }

        private static void Douse(Copy c)
        {
            for (int s = 0; s < c.Flames.Length; s++)
            {
                if (c.Flames[s] != null) UnityEngine.Object.Destroy(c.Flames[s]);
                c.Flames[s] = null;
                c.FlameFailed[s] = false;
            }
        }

        private static void Pose(Copy c, BodyTrack b, float t)
        {
            for (int k = 0; k < c.Bones.Length; k++)
            {
                Transform bone = c.Bones[k];
                Vector3 p;
                Turn r;
                if (bone == null || !b.BoneAt(k, t, out p, out r)) continue;
                r = r.Unit();
                Quaternion q = new Quaternion(r.X, r.Y, r.Z, r.W);
                if (k == 0) { bone.position = p; bone.rotation = q; }
                else { bone.localPosition = p; bone.localRotation = q; }
            }
        }

        private static void Bleed(Copy c, Turn blood)
        {
            c.Blood = blood;
            for (int i = 0; i < c.Skins.Length; i++)
            {
                if (c.Skins[i] == null) continue;
                c.Skins[i].GetPropertyBlock(Block);
                Block.SetFloat(Damage[0], blood.X);
                Block.SetFloat(Damage[1], blood.Y);
                Block.SetFloat(Damage[2], blood.Z);
                Block.SetFloat(Damage[3], blood.W);
                c.Skins[i].SetPropertyBlock(Block);
            }
        }

        /// The copies of each kind to the nearest bodies there; one that shows
        /// such a body already keeps it.
        private void Share(float t, Vector3 viewer)
        {
            _shareAt = Time.unscaledTime + ShareEvery;
            int n = _set.Bodies.Count;
            // A new body gets its copy in the frame it comes, as the living one goes.
            _nextChange = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                float from = _set.Bodies[i].From;
                if (from > t && from < _nextChange) _nextChange = from;
            }
            for (int k = 0; k < _kinds.Count; k++)
            {
                int have = 0;
                for (int i = 0; i < _copies.Count; i++) if (_copies[i].R.Kind == _kinds[k]) have++;
                if (have == 0) continue;
                for (int i = 0; i < n; i++)
                {
                    BodyTrack b = _set.Bodies[i];
                    Vector3 p = Vector3.zero;
                    Turn r;
                    _on[i] = b.Kind == _kinds[k] && b.ShownAt(t) && b.Bones.Length > 0 && b.BoneAt(0, t, out p, out r);
                    if (_on[i]) _dist[i] = (p - viewer).sqrMagnitude;
                }
                int picked = ActorPlay.Nearest(_dist, _on, n, _picked, have);
                for (int i = 0; i < _copies.Count; i++)
                {
                    Copy c = _copies[i];
                    if (c.R.Kind != _kinds[k] || c.Body < 0) continue;
                    bool keep = false;
                    for (int m = 0; m < picked && !keep; m++) if (_picked[m] == c.Body) { keep = true; _picked[m] = -1; }
                    if (!keep) { Douse(c); c.Body = -1; c.R.Show(false); c.ShownT = -1f; }
                }
                for (int m = 0; m < picked; m++)
                {
                    if (_picked[m] < 0) continue;
                    for (int i = 0; i < _copies.Count; i++)
                    {
                        Copy c = _copies[i];
                        if (c.R.Kind != _kinds[k] || c.Body >= 0 || !c.R.Alive) continue;
                        Give(c, _picked[m]);
                        break;
                    }
                }
            }
        }

        private void Give(Copy c, int body)
        {
            Douse(c);
            c.Body = body;
            c.ShownT = -1f;
            c.LookKey = null;
            string[] names = _set.Bodies[body].Bones;
            c.Bones = new Transform[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                int at;
                if (c.ByName.TryGetValue(names[i], out at)) c.Bones[i] = c.All[at];
            }
        }

        public void Clear()
        {
            for (int i = 0; i < _copies.Count; i++) _copies[i].R.Destroy();
            _copies.Clear();
            _kinds.Clear();
            _set = null;
            _shareAt = 0f;
            _lastT = 0f;
        }
    }
}
