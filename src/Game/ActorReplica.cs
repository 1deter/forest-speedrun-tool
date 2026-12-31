using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // A copy of an enemy with nothing but its animator and renderers, for
    // a replay (T-1075; decisions.md *Replays: enemies, animals, the boss
    // and breakables*; game-notes *A cannibal as a replay sees it*, all
    // proved on the PC 2026-12-22 with a probe before this was written).
    //
    // WHY a copy: a replay never touches a live enemy. It has no AI, no
    // collider, no sound and no script, so it can neither hit nor be hit.
    //
    // FROM: the game's pool prefab of the recorded kind ("mutant_male",
    // "mutant_female", "mutant_baby", an animal's "deerGo":
    // PathologicalGames.PoolManager.Pools
    // -> a pool's prefabPools -> prefab), the boss from
    // setupGirlMutant.realPrefab; birds and geese, in no pool, from
    // lb_BirdController.birdPrefabs (else one of its myBirds) and a
    // gooseController's `goose` (AirPrefab, T-1258). Made under an inactive holder, so
    // nothing on it wakes before it is stripped (ArmsReplica.Strip, then
    // particles and lights: a copy shows a body only).
    //
    // PLACED as the recording read it: the root carries the position, the
    // animator's object the yaw; an animal's animator object carries both
    // (its live root lags and does not turn). POSED like ArmsReplica.PoseLayers, with
    // the fade in normalized time by the copy's own state length read at
    // speed 1 (an enemy's animator runs at 1.2, and a fade in recorded
    // seconds was up to 43 cm off).
    //
    // DRESSED from the recorded look (Data/ActorLookParts): each shown
    // renderer by its name with its material (found among the loaded
    // materials by name) and its tint, the scale and the blend shapes.
    // By name because a live body has a renderer fewer than its prefab.
    // ------------------------------------------------------------------
    public sealed class ActorReplica
    {

        public string Kind;
        public GameObject Holder;
        public Animator Anim;
        public int Left;          // components the strip could not take (0 expected)
        public float BuildMs;

        private Transform _root, _animT;
        private bool _animal;
        private Vector3 _animScale;
        private Renderer[] _renderers;      // all of the prefab's, listed before the strip (a stripped one is null)
        private Material[] _own;            // each one's material as the prefab has it
        private string[] _ownNames;
        private bool[] _ownOn;
        private float[][] _ownWeights;      // a skinned one's blend shapes as the prefab has them
        private readonly List<GameObject> _switchedOn = new List<GameObject>();   // by the look it wears
        // A fish (T-1255): `Fish.setupFishType` picks one of fishTypeMesh / fishTypeMat by
        // the same index on every enable (IL; read live 2026-12-22: carp `temp_carp_normal`
        // + `Carp`, `temp_carp_big` + `CarpAlt`). The look records the material, so the
        // mesh follows it here. Read before the strip takes `Fish` away.
        private Mesh[] _fishMesh;
        private Material[] _fishMat;
        private int _fishSkin = -1;         // the renderer they go on
        private Mesh _fishOwn;
        private int _shaped = -1;           // the renderer whose blend shapes the look set
        private readonly Dictionary<string, int> _byKey = new Dictionary<string, int>();   // a look's renderer name -> _renderers
        private readonly List<int> _tinted = new List<int>();   // renderers whose block the look wears
        private MaterialPropertyBlock[] _ownBlock;              // each one's block as the prefab has it (null = none)
        private static readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();
        private static readonly int Damage1Id = Shader.PropertyToID("_Damage1"), Damage2Id = Shader.PropertyToID("_Damage2"),
                                    Damage3Id = Shader.PropertyToID("_Damage3"), Damage4Id = Shader.PropertyToID("_Damage4");

        /// Tints FigureLook.SetShaderColour had to write as a colour (the replay's end logs it once, then it is 0 again).
        public static int TintsRewritten;
        private string _dressed;            // the look it wears (by reference: a track's string)
        private bool _plain = true;         // as the prefab is

        public Transform Root { get { return _root; } }
        public bool Alive { get { return Holder != null && _root != null; } }

        public void Show(bool on)
        {
            if (Holder != null && Holder.activeSelf != on) Holder.SetActive(on);
        }

        // --- the prefabs ---------------------------------------------------------------

        private static readonly Dictionary<string, GameObject> Prefabs = new Dictionary<string, GameObject>();

        internal static object Member(object on, Type t, string name)
        {
            if (t == null) return null;
            const BindingFlags f = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.FlattenHierarchy;
            for (Type c = t; c != null; c = c.BaseType)
            {
                FieldInfo fi = c.GetField(name, f);
                if (fi != null) return fi.IsStatic || on != null ? fi.GetValue(fi.IsStatic ? null : on) : null;
                PropertyInfo pi = c.GetProperty(name, f);
                if (pi != null && pi.CanRead && pi.GetIndexParameters().Length == 0)
                {
                    MethodInfo g = pi.GetGetMethod(true);
                    return g.IsStatic || on != null ? pi.GetValue(g.IsStatic ? null : on, null) : null;
                }
            }
            return null;
        }

        internal static object Member(object on, string name)
        {
            return on == null ? null : Member(on, on.GetType(), name);
        }

        /// The game's prefab for a recorded kind; null with `why`.
        public static GameObject Prefab(string kind, out string why)
        {
            why = null;
            GameObject found;
            if (Prefabs.TryGetValue(kind, out found) && found != null) return found;
            try
            {
                bool boss = kind.StartsWith(ActorTrack.BossPrefix, StringComparison.Ordinal);
                bool animal = kind.StartsWith(ActorTrack.AnimalPrefix, StringComparison.Ordinal);
                string name = boss ? kind.Substring(ActorTrack.BossPrefix.Length)
                            : animal ? kind.Substring(ActorTrack.AnimalPrefix.Length) : kind;
                if (boss)
                {
                    Type setup = GameBridge.FindGameType("setupGirlMutant");
                    UnityEngine.Object[] all = setup != null ? Resources.FindObjectsOfTypeAll(setup) : new UnityEngine.Object[0];
                    for (int i = 0; i < all.Length && found == null; i++) found = Member(all[i], "realPrefab") as GameObject;
                }
                if (found == null) found = PoolPrefab(name);
                if (found == null && animal) found = AirPrefab(name);
                if (found == null) { why = "the game has no '" + name + "' loaded here"; return null; }
                Prefabs[kind] = found;
                return found;
            }
            catch (Exception e) { why = e.GetType().Name + ": " + e.Message; return null; }
        }

        // Birds and geese are in no pool (T-1258): a bird's prefab is in the
        // bird controller's birdPrefabs (else one of its own birds serves, they
        // are made once and only switched on and off), a goose's is its
        // controller's `goose`. The recorder knows both controllers; a search (15 to 25 ms
        // each, and it was made for every kind: T-2630) only for a kind they have not, once a replay.
        private static UnityEngine.Object[] _birds, _geese;

        private static GameObject AirPrefab(string name)
        {
            if (ActorReader.Last != null)
            {
                object birds = null;
                UnityEngine.Object[] geese = null;
                try { ActorReader.Last.AirControllers(out birds, out geese); }
                catch (Exception) { }   // searched for below
                GameObject known = BirdOf(birds, name) ?? GooseOf(geese, name);
                if (known != null) return known;
            }
            if (_birds == null) _birds = Search("lb_BirdController");
            for (int i = 0; i < _birds.Length; i++)
            {
                GameObject hit = BirdOf(_birds[i], name);
                if (hit != null) return hit;
            }
            if (_geese == null) _geese = Search("gooseController");
            return GooseOf(_geese, name);
        }

        private static UnityEngine.Object[] Search(string type)
        {
            Type t = GameBridge.FindGameType(type);
            return t != null ? WakeNotes.All(t) : new UnityEngine.Object[0];
        }

        private static GameObject BirdOf(object controller, string name)
        {
            if (controller as UnityEngine.Object == null) return null;
            return Named(Member(controller, "birdPrefabs") as GameObject[], name) ?? Named(Member(controller, "myBirds") as GameObject[], name);
        }

        private static GameObject GooseOf(UnityEngine.Object[] controllers, string name)
        {
            for (int i = 0; controllers != null && i < controllers.Length; i++)
            {
                GameObject goose = controllers[i] != null ? Member(controllers[i], "goose") as GameObject : null;
                if (goose != null && Same(goose.name, name)) return goose;
            }
            return null;
        }

        private static GameObject Named(GameObject[] list, string name)
        {
            for (int i = 0; list != null && i < list.Length; i++)
                if (list[i] != null && Same(list[i].name, name)) return list[i];
            return null;
        }

        // A prefab's name against a recorded kind, which is the live name up to "(Clone)".
        private static bool Same(string objectName, string name)
        {
            int clone = objectName != null ? objectName.IndexOf("(Clone)", StringComparison.Ordinal) : -1;
            string bare = clone > 0 ? objectName.Substring(0, clone) : objectName;
            return bare != null && string.Equals(bare.Trim(), name, StringComparison.OrdinalIgnoreCase);
        }

        private static GameObject PoolPrefab(string name)
        {
            object pools = Member(null, GameBridge.FindGameType("PathologicalGames.PoolManager"), "Pools");
            if (pools == null) return null;
            IDictionary byName = Member(pools, "_pools") as IDictionary;
            IEnumerable list = byName != null ? (IEnumerable)byName.Values : pools as IEnumerable;
            if (list == null) return null;
            foreach (object entry in list)
            {
                object pool = byName != null ? entry : Member(entry, "Value");
                object prefabPools = Member(pool, "prefabPools");
                if (prefabPools == null) continue;
                IEnumerable each = prefabPools is IDictionary ? (IEnumerable)((IDictionary)prefabPools).Values : prefabPools as IEnumerable;
                if (each == null) continue;
                foreach (object pp in each)
                {
                    Transform t = (Member(pp, "prefab") ?? Member(Member(pp, "Value"), "prefab")) as Transform;
                    if (t != null && string.Equals(t.name, name, StringComparison.OrdinalIgnoreCase)) return t.gameObject;
                }
            }
            return null;
        }

        /// Between replays: prefabs and materials can unload with a scene.
        public static void Forget()
        {
            Prefabs.Clear();
            _birds = _geese = null;
            Materials.Clear();
            _materialsRead = false;
        }

        // --- built -----------------------------------------------------------------------

        /// A copy of `kind`. Null with `why` when it cannot be made. Never
        /// switched on here: the caller shows it only once it knows the
        /// strip left nothing on it. 7-18 ms a cannibal on the
        /// PC: at a replay's start, never while it plays.
        public static ActorReplica Build(string kind, out string why)
        {
            GameObject prefab = Prefab(kind, out why);
            return prefab != null ? Build(kind, prefab, out why) : null;
        }

        /// The same of a prefab found elsewhere (a dead body's, Game/BodyStage).
        public static ActorReplica Build(string kind, GameObject prefab, out string why)
        {
            why = null;
            Stopwatch sw = Stopwatch.StartNew();
            ActorReplica r = new ActorReplica();
            r.Kind = kind;
            r._animal = kind.StartsWith(ActorTrack.AnimalPrefix, StringComparison.Ordinal);
            try
            {
                r.Holder = new GameObject("ForestOverlay_Actor_" + kind);
                r.Holder.SetActive(false);
                GameObject body = UnityEngine.Object.Instantiate(prefab, r.Holder.transform) as GameObject;
                if (body == null) { why = "the prefab did not copy"; r.Destroy(); return null; }
                r._root = body.transform;
                r._renderers = body.GetComponentsInChildren<Renderer>(true);
                // Named before the strip, particles' renderers too: the recorder numbers
                // same-named renderers over all of a live body's.
                string[] names = new string[r._renderers.Length];
                for (int i = 0; i < names.Length; i++) names[i] = r._renderers[i].name;
                string[] keys = ActorSet.RendererKeys(names);

                r.ReadFishTypes(body);
                r._fire = ActorFlames.Markers(body);
                ArmsReplica.Strip(body);
                StripEffects(body);
                r.Left = ArmsReplica.Remaining(body);

                Animator[] anims = body.GetComponentsInChildren<Animator>(true);
                // By its controller alone: under the inactive holder layerCount reads 0
                // (PC 2026-12-22: asking for 2 layers there left every copy without an
                // animator). The recorder follows the first animator of the body too.
                for (int i = 0; i < anims.Length && r.Anim == null; i++)
                    if (anims[i].runtimeAnimatorController != null) r.Anim = anims[i];
                for (int i = 0; i < anims.Length; i++)
                    if (anims[i] != r.Anim) UnityEngine.Object.DestroyImmediate(anims[i]);
                if (r.Anim != null)
                {
                    r.Anim.applyRootMotion = false;
                    r.Anim.fireEvents = false;
                    r.Anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    r.Anim.speed = 0f;
                }
                r._animT = r.Anim != null ? r.Anim.transform : r._root;
                r._animScale = r._animT.localScale;

                body.SetActive(true);
                for (Transform t = r._animT; t != null && t != r.Holder.transform; t = t.parent)
                    if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
                r._root.localPosition = Vector3.zero;
                r._root.localRotation = Quaternion.identity;
                for (int i = 0; i < keys.Length; i++) if (r._renderers[i] != null) r._byKey[keys[i]] = i;

                int n = r._renderers.Length;
                r._own = new Material[n];
                r._ownNames = new string[n];
                r._ownOn = new bool[n];
                r._ownWeights = new float[n][];
                r._ownBlock = new MaterialPropertyBlock[n];
                for (int i = 0; i < n; i++)
                {
                    Renderer x = r._renderers[i];
                    if (x == null) { r._ownNames[i] = ""; continue; }   // a particle's, gone with the strip
                    r._own[i] = x.sharedMaterial;
                    r._ownNames[i] = ActorSet.CleanName(r._own[i] != null ? r._own[i].name : null);
                    r._ownOn[i] = x.enabled;
                    MaterialPropertyBlock own = new MaterialPropertyBlock();
                    x.GetPropertyBlock(own);
                    if (!own.isEmpty) r._ownBlock[i] = own;
                    SkinnedMeshRenderer sk = x as SkinnedMeshRenderer;
                    if (sk == null || sk.sharedMesh == null || sk.sharedMesh.blendShapeCount == 0) continue;
                    int shapes = Math.Min(sk.sharedMesh.blendShapeCount, ActorLookParts.MaxWeights);
                    r._ownWeights[i] = new float[shapes];
                    for (int k = 0; k < shapes; k++) r._ownWeights[i][k] = sk.GetBlendShapeWeight(k);
                }
            }
            catch (Exception e)
            {
                why = e.GetType().Name + ": " + e.Message;
                r.Destroy();
                return null;
            }
            sw.Stop();
            r.BuildMs = (float)sw.Elapsed.TotalMilliseconds;
            return r;
        }

        // ArmsReplica keeps particles and lights (the player's torch);
        // an enemy's copy is its body alone. Particle systems before their
        // renderers: the renderer cannot go while its system is there.
        private static void StripEffects(GameObject body)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                Component[] all = body.GetComponentsInChildren<Component>(true);
                for (int i = all.Length - 1; i >= 0; i--)
                {
                    Component c = all[i];
                    if (c == null) continue;
                    bool go = pass == 0 ? (c is ParticleSystem || c is Light) : (c is ParticleSystemRenderer || c is TrailRenderer);
                    if (go) UnityEngine.Object.DestroyImmediate(c);
                }
            }
        }

        private ActorFlames.Marker[] _fire;   // where its flames go and what they are, read before the strip
        private bool _burning;

        /// Flames on the copy, as the run's actor had them at this moment: the game's own flame
        /// object at the place of each of the body's fire markers, stripped of its scripts (ActorFlames).
        /// `since`: how long it has burnt by now; `left`: how long until its flames are out in
        /// the run; `jumped`: the replay's time did not just play on (a jump, a step or a drag,
        /// also while paused), so the flames are worked out anew for this moment.
        public void Burn(bool on, float since, float left, bool jumped)
        {
            if (_fire == null) return;
            bool made = on && !_burning;
            if (on != _burning)
            {
                _burning = on;
                _anew = false;
                ActorFlames.Set(_fire, on, Holder != null ? Holder.transform : null);
                if (on) _fade = ActorFlames.Fade(_fire);
            }
            if (!on) return;
            // The run's flames made no new particles for the last moments before they were out.
            float quiet = left < _fade ? _fade - left : 0f;
            bool making = quiet <= 0f;
            if (jumped || (made && since > 0.05f))
            {
                // Once the bones are posed: particles made before stay where the marker was.
                _anew = true;
                _burnt = since - quiet;
                _quiet = quiet;
                _making = making;
            }
            else if (made) _making = true;
            if (making != _making)
            {
                _making = making;
                ActorFlames.Making(_fire, making);
            }
        }

        private bool _making;
        private float _fade;
        private bool _anew;            // its flames are to be worked out for this moment
        private float _burnt, _quiet;

        /// Its flames are to be made afresh in this frame: it must have its pose first.
        public bool FlamesDue { get { return _burning && _anew; } }

        /// Once the copy's bones are posed this frame: its flames go to their markers.
        public void FollowFlames(ActorTrack of, float t)
        {
            if (!_burning || _fire == null) return;
            ActorFlames.Follow(_fire);
            if (_anew) ActorFlames.State(_fire, _burnt, _quiet, of, t);
            _anew = false;
        }

        public void Destroy()
        {
            if (_fire != null) ActorFlames.Set(_fire, false, null);
            _burning = false;
            if (Holder != null) UnityEngine.Object.Destroy(Holder);
            Holder = null;
            _root = null;
            _animT = null;
            Anim = null;
        }

        // --- placed and posed ----------------------------------------------------------

        public void Place(Vector3 position, float yaw)
        {
            if (_root == null) return;
            // An animal's recorded place is its animator object's (its live root lags behind),
            // so that object goes there, whatever its offset in the prefab; a cannibal's is its root's.
            if (_animal) _animT.position = position;
            else _root.position = position;
            _animT.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        /// The recorded pose (AnimTrack.PoseAt) shown now. About 0.34 ms.
        public void Pose(AnimLayerState[] layers, int[] floatHashes, float[] floats)
        {
            ArmsReplica.Pose(Anim, layers, floatHashes, floats);   // one posing for every copy
        }

        // --- dressed -------------------------------------------------------------------

        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
        private static readonly Dictionary<string, int> Twins = new Dictionary<string, int>();   // assets of one name
        private static bool _materialsRead;

        /// Every loaded material by name, read once a replay (a few ms and
        /// some garbage: at its start, not at an actor's first frame).
        public static void ReadMaterials()
        {
            if (_materialsRead) return;
            _materialsRead = true;
            Materials.Clear();
            Twins.Clear();
            UnityEngine.Object[] all = Resources.FindObjectsOfTypeAll(typeof(Material));
            for (int i = 0; i < all.Length; i++)
            {
                Material m = all[i] as Material;
                if (m == null) continue;
                string raw = m.name;
                string name = ActorSet.CleanName(raw);
                int n;
                if (raw == name) { Twins.TryGetValue(name, out n); Twins[name] = n + 1; }
                // The asset itself before an instance of it.
                if (!Materials.ContainsKey(name) || raw == name) Materials[name] = m;
            }
        }

        private void ReadFishTypes(GameObject body)
        {
            try
            {
                Component fish = body.GetComponent("Fish");
                if (fish == null) return;
                Mesh[] meshes = Member(fish, "fishTypeMesh") as Mesh[];
                Material[] mats = Member(fish, "fishTypeMat") as Material[];
                if (meshes == null || mats == null || meshes.Length == 0 || meshes.Length != mats.Length) return;
                for (int i = 0; i < _renderers.Length; i++)
                {
                    SkinnedMeshRenderer sk = _renderers[i] as SkinnedMeshRenderer;
                    if (sk == null) continue;
                    _fishSkin = i;
                    _fishOwn = sk.sharedMesh;
                    _fishMesh = meshes;
                    _fishMat = mats;
                    return;
                }
            }
            catch (Exception) { _fishSkin = -1; }   // the copy keeps the prefab's own mesh
        }

        // The mesh that goes with the material the look put on.
        private void FishMesh(Material now)
        {
            if (_fishSkin < 0) return;
            SkinnedMeshRenderer sk = _renderers[_fishSkin] as SkinnedMeshRenderer;
            if (sk == null) return;
            Mesh want = _fishOwn;
            for (int k = 0; k < _fishMat.Length; k++)
                if (_fishMat[k] != null && _fishMesh[k] != null && (ReferenceEquals(_fishMat[k], now) || (now != null && _fishMat[k].name == now.name))) { want = _fishMesh[k]; break; }
            if (sk.sharedMesh != want) sk.sharedMesh = want;
        }

        /// A loaded material by its recorded name (ActorSet.CleanName); null when there is none.
        public static Material MaterialNamed(string name)
        {
            ReadMaterials();
            Material m;
            return Materials.TryGetValue(name, out m) && m != null ? m : null;
        }

        /// More than one loaded asset has this name: MaterialNamed gives one of them, which is chance.
        public static bool SeveralNamed(string name)
        {
            int n;
            return Twins.TryGetValue(name, out n) && n > 1;
        }

        /// How the actor looked (an ActorTrack look, taken apart once by the
        /// caller); `key` is the look's own string, so the same look is not
        /// put on twice. A null look = as the prefab is.
        public void Dress(string key, ActorLookParts look)
        {
            if (_root == null) return;
            if (ReferenceEquals(key, _dressed) && (look != null || _plain)) return;
            _dressed = key;
            int n = _renderers.Length;
            _animT.localScale = _animScale;
            // Nothing of the look before: a copy is shared by the actors of its kind.
            for (int i = 0; i < _switchedOn.Count; i++) if (_switchedOn[i] != null) _switchedOn[i].SetActive(false);
            _switchedOn.Clear();
            for (int i = 0; i < _tinted.Count; i++)
            {
                Renderer was = _renderers[_tinted[i]];
                if (was != null) was.SetPropertyBlock(_ownBlock[_tinted[i]]);   // null clears it
            }
            _tinted.Clear();
            if (_shaped >= 0)
            {
                SkinnedMeshRenderer was = _renderers[_shaped] as SkinnedMeshRenderer;
                float[] own = _ownWeights[_shaped];
                for (int k = 0; was != null && own != null && k < own.Length; k++) was.SetBlendShapeWeight(k, own[k]);
                _shaped = -1;
            }
            if (look == null || !look.AnyShown)
            {
                for (int i = 0; i < n; i++)
                {
                    Renderer r = _renderers[i];
                    if (r == null) continue;
                    r.enabled = _ownOn[i];
                    if (r.sharedMaterial != _own[i]) r.sharedMaterial = _own[i];
                    if (i == _fishSkin) FishMesh(_own[i]);
                }
                _plain = true;
                return;
            }
            _plain = false;

            float now = _animT.lossyScale.y;
            if (now > 0.001f) _animT.localScale = _animScale * (look.Scale / now);

            for (int i = 0; i < n; i++) if (_renderers[i] != null) _renderers[i].enabled = false;
            for (int e = 0; e < look.Renderers.Length; e++)
            {
                int i;
                if (!_byKey.TryGetValue(look.Renderers[e], out i)) continue;   // the prefab has none of that name
                Renderer r = _renderers[i];
                if (r == null) continue;
                r.enabled = true;
                for (Transform t = r.transform; t != null && t != _root; t = t.parent)
                    if (!t.gameObject.activeSelf) { t.gameObject.SetActive(true); _switchedOn.Add(t.gameObject); }

                Material want = _own[i];
                string name = look.Materials[e];
                Material other;
                if (name.Length > 0 && name != _ownNames[i] && Materials.TryGetValue(name, out other) && other != null) want = other;
                if (r.sharedMaterial != want) r.sharedMaterial = want;
                if (i == _fishSkin) FishMesh(want);

                if (look.Blocked[e])
                {
                    // The live one's block: its tint, and the skin's four damage values. The
                    // material alone is bloody (EnemySkin_Male2: 0.4 / 0.6 / 1 / 0) and a clean
                    // cannibal's block sets them to 0: without them the copy was red.
                    r.GetPropertyBlock(Block);
                    if (look.Tinted[e] && FigureLook.SetShaderColour(Block, new Vector4(look.R[e], look.G[e], look.B[e], 1f))) TintsRewritten++;
                    Block.SetFloat(Damage1Id, look.Damage[e * 4]);
                    Block.SetFloat(Damage2Id, look.Damage[e * 4 + 1]);
                    Block.SetFloat(Damage3Id, look.Damage[e * 4 + 2]);
                    Block.SetFloat(Damage4Id, look.Damage[e * 4 + 3]);
                    r.SetPropertyBlock(Block);
                    _tinted.Add(i);
                }

                SkinnedMeshRenderer sk = r as SkinnedMeshRenderer;
                if (e != look.Shaped || sk == null || _ownWeights[i] == null) continue;
                _shaped = i;
                int shapes = Math.Min(_ownWeights[i].Length, look.Weights.Length);
                for (int k = 0; k < shapes; k++) sk.SetBlendShapeWeight(k, look.Weights[k]);
            }
        }
    }
}
