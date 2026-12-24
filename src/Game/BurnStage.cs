using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The run's burning bushes, saplings and trees in its replay (T-2292; the
    // practice file; recorded by Game/BurnWatch).
    //
    // A PICTURE ONLY: nothing of the watcher's is lit, so nothing spreads,
    // burns down or is saved. A flame is a copy of the game's own flame
    // prefab with everything but its particles and light taken off, at the
    // recorded place. The plant itself darkens as the game does it (IL,
    // FireDamage.BurnMaterial and Update): its own renderers wear the burnt
    // material, with _BurnAmount in their property block. Both are put back
    // when the playhead leaves the fire, the game gives the plant another
    // view, or the replay ends. That it is gone, and its falling pieces, are
    // Game/WorldStage's and Game/PartStage's.
    //
    // The game's time runs at the replay's speed and stands with it
    // (Game/WorldPace), so the particles need no clock of their own; one
    // that was lit before the playhead came there starts as far on.
    // ------------------------------------------------------------------
    internal sealed class BurnStage
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const float Near = 120f;           // a plant not found yet is looked for this near the camera
        private const float LookEvery = 0.5f;      // seconds, the real clock
        private const float SmokeFrom = 0.85f;     // IL
        private const float SmokeFor = 15f;        // seconds of the game's time; its own length is the prefab's
        private const float Grown = 2f;            // a flame looks the same from then on

        private sealed class Actor
        {
            public Component Lod;
            public Transform View;                 // the one that wears the burnt material now
            public readonly List<Renderer> Worn = new List<Renderer>();
            public readonly List<Material> Was = new List<Material>();
            public readonly List<bool> Bare = new List<bool>();   // it had no property block
            public float Share = -1f;
            public GameObject Flame;
            public string FlameName;
        }

        private readonly ManualLogSource _log;
        private readonly WorldStage _world;
        private readonly List<int> _changed = new List<int>();
        private readonly List<int> _burning = new List<int>();
        private readonly List<GameObject> _smokes = new List<GameObject>();
        private readonly Dictionary<string, GameObject> _prefabs = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, Stack<GameObject>> _spare = new Dictionary<string, Stack<GameObject>>();
        private WorldPlay _play;
        private Actor[] _actors;
        private GameObject _nursery;
        private float _lookNext, _last;
        private int _lookAt;
        private bool _searched, _said;

        private static bool _bound;
        private static Type _fire;
        private static FieldInfo _flamePrefab, _burnt, _more, _structure;
        private static PropertyInfo _isBurning;
        private static readonly int BurnAmount = Shader.PropertyToID("_BurnAmount");
        private static readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();

        public BurnStage(ManualLogSource log, WorldStage world)
        {
            _log = log;
            _world = world;
        }

        private static void Bind()
        {
            if (_bound) return;
            _bound = true;
            _fire = PartTable.FindType("FireDamage");
            if (_fire == null) return;
            _flamePrefab = _fire.GetField("FireParticleSystem", Any);
            _burnt = _fire.GetField("BurnMaterial", Any);
            _more = _fire.GetField("AdditionalBurnMaterials", Any);
            _structure = _fire.GetField("Structure", Any);
            _isBurning = _fire.GetProperty("isBurning", Any | BindingFlags.DeclaredOnly);
        }

        public void Set(WorldSet set)
        {
            Clear();
            WorldSet fires = set != null ? set.Only(true) : null;
            if (fires == null || fires.Empty) return;
            Bind();
            if (_fire == null) { Say("the game's FireDamage was not found"); return; }
            _play = new WorldPlay(fires);
            _actors = new Actor[_play.Things.Count];
            int plants = 0, found = 0, flames = 0;
            for (int i = 0; i < _actors.Length; i++)
            {
                _actors[i] = new Actor();
                if (_play.Things[i].Kind == WorldMark.Flame) { flames++; continue; }
                plants++;
                if (Find(i)) found++;
            }
            _log.LogInfo("Replay fires: " + plants + " plant(s) burn, " + found + " found here now, with " + flames + " flame(s)" + (_prefabs.Count > 0 ? "" : ", no flame of the game's found yet") + ".");
        }

        /// Everything as the game had it, every copy gone.
        public void Clear()
        {
            for (int i = 0; _actors != null && i < _actors.Length; i++)
            {
                Undress(_actors[i]);
                if (_actors[i].Flame != null) UnityEngine.Object.Destroy(_actors[i].Flame);
            }
            _actors = null;
            _play = null;
            for (int i = 0; i < _smokes.Count; i++) if (_smokes[i] != null) UnityEngine.Object.Destroy(_smokes[i]);
            _smokes.Clear();
            foreach (KeyValuePair<string, Stack<GameObject>> s in _spare)
                foreach (GameObject g in s.Value) if (g != null) UnityEngine.Object.Destroy(g);
            _spare.Clear();
            _prefabs.Clear();
            _changed.Clear();
            _burning.Clear();
            if (_nursery != null) UnityEngine.Object.Destroy(_nursery);
            _nursery = null;
            _lookNext = _last = 0f;
            _lookAt = 0;
            _searched = _said = false;
        }

        private bool Find(int i)
        {
            WorldThing t = _play.Things[i];
            Component lod = _world.SceneObject(t.Name, t.P);
            if (lod == null) return false;
            _actors[i].Lod = lod;
            GameObject near = WorldStage.NearView(lod);
            Learn(near != null ? near.GetComponentInChildren(_fire, true) : null);
            return true;
        }

        // Which flame is a plant's own field: the plants tell what the prefabs are.
        private void Learn(Component fire)
        {
            GameObject flame = fire != null && _flamePrefab != null ? WorldStage.Object(_flamePrefab.GetValue(fire)) : null;
            if (flame != null) _prefabs[PropSet.KindOf(flame.name)] = flame;
        }

        // --- every frame -------------------------------------------------------------------

        public void Show(float t, Vector3 eye)
        {
            if (_play == null) return;
            _play.Go(t, _changed);
            for (int i = 0; i < _changed.Count; i++) Apply(_changed[i], t);
            LookFor(eye);
            for (int i = 0; i < _burning.Count; i++) Burn(_burning[i], t);
            _last = t;
        }

        private void Apply(int i, float t)
        {
            WorldThing n = _play.Things[i];
            Actor a = _actors[i];
            if (n.Kind == WorldMark.Flame)
            {
                bool lit = _play.StateOf(i) == WorldMark.Lit;
                if (lit) Light(a, n, t - _play.Mark(n.Now).T);
                else if (a.Flame != null) PutOut(a);
                return;
            }
            BurnState s;
            bool burns = BurnState.TryRead(_play.StateOf(i), out s);
            if (burns == _burning.Contains(i)) return;
            if (burns) { _burning.Add(i); return; }
            _burning.Remove(i);
            Undress(a);
        }

        // One not found yet: its part of the world may have come in since.
        private void LookFor(Vector3 eye)
        {
            if (_burning.Count == 0 || Time.realtimeSinceStartup < _lookNext) return;
            _lookNext = Time.realtimeSinceStartup + LookEvery;
            for (int n = _burning.Count; n > 0; n--)
            {
                _lookAt = (_lookAt + 1) % _burning.Count;
                int i = _burning[_lookAt];
                if (_actors[i].Lod != null || (_play.Things[i].P - eye).sqrMagnitude > Near * Near) continue;
                Find(i);
                return;
            }
        }

        // --- a plant -------------------------------------------------------------------------

        private void Burn(int i, float t)
        {
            WorldThing n = _play.Things[i];
            Actor a = _actors[i];
            BurnState s;
            if (!BurnState.TryRead(_play.StateOf(i), out s)) return;
            float since = _play.Mark(n.Now).T, share = s.ShareAt(t - since);
            // Once, as the playhead passes it; not when it jumps over it.
            if (t > _last && t - _last < 1f && share >= SmokeFrom && _last >= since && s.ShareAt(_last - since) < SmokeFrom) Smoke(n.P);
            Transform view = WorldStage.ViewOf(a.Lod);
            if (view != a.View)
            {
                Undress(a);
                if (view != null) Dress(a, view);
            }
            if (a.Worn.Count == 0) return;
            for (int k = 0; k < a.Worn.Count; k++)
            {
                if (a.Worn[k] == null) continue;
                // Read each time: the bending of a plant somebody walks through is in the same block.
                a.Worn[k].GetPropertyBlock(Block);
                Block.SetFloat(BurnAmount, share);
                a.Worn[k].SetPropertyBlock(Block);
            }
        }

        private void Dress(Actor a, Transform view)
        {
            a.View = view;
            Component fire = view.GetComponentInChildren(_fire);
            // A far view has none. One of the watcher's own that burns looks so already.
            if (fire == null || _isBurning != null && (bool)_isBurning.GetValue(fire, null)) return;
            Learn(fire);
            Material burnt = _burnt != null ? _burnt.GetValue(fire) as Material : null;
            bool structure = _structure != null && (bool)_structure.GetValue(fire);
            if (!structure) Wear(a, fire.GetComponent<Renderer>(), burnt);
            Array more = _more != null ? _more.GetValue(fire) as Array : null;
            for (int i = 0; more != null && i < more.Length; i++)
            {
                object pair = more.GetValue(i);
                if (pair == null) continue;
                Renderer r = null;
                Material m = null;
                FieldInfo[] of = pair.GetType().GetFields(Any);
                for (int k = 0; k < of.Length; k++)
                {
                    if (of[k].IsStatic) continue;
                    object v = of[k].GetValue(pair);
                    if (v is Renderer) r = (Renderer)v;
                    // The burnt one; what it wore before may be kept beside it.
                    else if (v is Material && (m == null || of[k].Name.IndexOf("Burn", StringComparison.OrdinalIgnoreCase) >= 0)) m = (Material)v;
                }
                Wear(a, r, m);
            }
        }

        private static void Wear(Actor a, Renderer r, Material m)
        {
            if (r == null || m == null || a.Worn.Contains(r)) return;
            r.GetPropertyBlock(Block);
            a.Worn.Add(r);
            a.Was.Add(r.sharedMaterial);
            a.Bare.Add(Block.isEmpty);
            r.sharedMaterial = m;
        }

        private static void Undress(Actor a)
        {
            for (int i = 0; i < a.Worn.Count; i++)
            {
                Renderer r = a.Worn[i];
                if (r == null) continue;
                r.sharedMaterial = a.Was[i];
                if (a.Bare[i]) { r.SetPropertyBlock(null); continue; }
                r.GetPropertyBlock(Block);
                Block.SetFloat(BurnAmount, 0f);
                r.SetPropertyBlock(Block);
            }
            a.Worn.Clear();
            a.Was.Clear();
            a.Bare.Clear();
            a.View = null;
        }

        /// A burnt bush's piece is as dark as the bush was (IL, FinishedBurning); one the game marks with UnParent is not.
        public static void Char(GameObject copy, GameObject of, Component fire)
        {
            Bind();
            Material burnt = _burnt != null && fire != null ? _burnt.GetValue(fire) as Material : null;
            if (burnt == null || of.GetComponent("UnParent") != null) return;
            Renderer[] all = copy.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (!(all[i] is MeshRenderer) && !(all[i] is SkinnedMeshRenderer)) continue;
                all[i].sharedMaterial = burnt;
                all[i].GetPropertyBlock(Block);
                Block.SetFloat(BurnAmount, BurnState.Full);
                all[i].SetPropertyBlock(Block);
            }
        }

        // --- flames and smoke -----------------------------------------------------------------

        private void Light(Actor a, WorldThing n, float age)
        {
            if (a.Flame != null) return;
            a.Flame = Take(n.Name);
            if (a.Flame == null) return;
            a.FlameName = n.Name;
            // In the world, upright, in its own size, as the game's.
            a.Flame.transform.position = n.P;
            a.Flame.SetActive(true);
            Start(a.Flame, age);
        }

        private void PutOut(Actor a)
        {
            a.Flame.SetActive(false);
            Stack<GameObject> s;
            if (!_spare.TryGetValue(a.FlameName, out s)) _spare[a.FlameName] = s = new Stack<GameObject>();
            s.Push(a.Flame);
            a.Flame = null;
        }

        private GameObject Take(string name)
        {
            Stack<GameObject> s;
            while (_spare.TryGetValue(name, out s) && s.Count > 0)
            {
                GameObject g = s.Pop();
                if (g != null) return g;
            }
            GameObject from;
            _prefabs.TryGetValue(name, out from);
            if (from == null && !_searched)
            {
                // None of the run's plants is here: any other of the world tells as well.
                _searched = true;
                UnityEngine.Object[] all = UnityEngine.Object.FindObjectsOfType(_fire);
                for (int i = 0; i < all.Length; i++) Learn(all[i] as Component);
                _prefabs.TryGetValue(name, out from);
            }
            if (from == null) { Say("the game's flame '" + name + "' was not found"); return null; }
            return Bare(from);
        }

        // Made under an inactive holder and stripped there, so no script of it ever wakes.
        private GameObject Bare(GameObject prefab)
        {
            if (_nursery == null)
            {
                _nursery = new GameObject("ForestOverlay replay fires (off)");
                _nursery.SetActive(false);
            }
            GameObject g = UnityEngine.Object.Instantiate(prefab, _nursery.transform) as GameObject;
            if (g == null) return null;
            ArmsReplica.Strip(g);
            int left = ArmsReplica.Remaining(g);
            if (left > 0)
            {
                UnityEngine.Object.Destroy(g);
                Say("'" + prefab.name + "' is not shown, " + left + " component(s) could not be taken off");
                return null;
            }
            g.SetActive(false);
            g.transform.SetParent(null, false);
            g.transform.rotation = Quaternion.identity;
            return g;
        }

        private static void Start(GameObject g, float age)
        {
            ParticleSystem[] all = g.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < all.Length; i++)
            {
                all[i].Clear(false);
                if (age > 0.1f) all[i].Simulate(Mathf.Min(age, Grown), false, true);
                all[i].Play(false);
            }
        }

        private void Smoke(Vector3 p)
        {
            object prefabs = GameBridge.ReadStaticField("TheForest.Utils.Prefabs", "Instance");
            GameObject from = prefabs != null ? WorldStage.Object(ActorReplica.Member(prefabs, "BurntSmokeAndDustPrefab")) : null;
            GameObject g = from != null ? Bare(from) : null;
            if (g == null) { if (from == null) Say("the game's smoke of a burnt plant was not found"); return; }
            g.transform.position = p;
            g.SetActive(true);
            Start(g, 0f);
            _smokes.Add(g);
            UnityEngine.Object.Destroy(g, SmokeFor);
        }

        private void Say(string what)
        {
            if (_said) return;
            _said = true;
            _log.LogWarning("Replay fires: " + what + ".");
        }
    }
}
