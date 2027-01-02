using System;
using System.Collections.Generic;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The run's buildings on stage in its replay (T-1588): every mesh of
    // every building the run met, made once before it plays and then put,
    // turned, dressed and shown as the run had it (Data/SceneSet). No script,
    // no collider, nothing of the game is asked or told.
    //
    // The watcher's own building in the same place is not drawn meanwhile: its
    // mesh filters let go of their meshes and get them back at the end.
    // Its renderers' switches are not touched, the game goes on setting
    // those by distance.
    //
    // Flames, lights, smoke and what flies about are Game/PartStage's; of a
    // building shown here it draws no mesh (Covers, Bare).
    // ------------------------------------------------------------------
    internal sealed class SceneStage
    {
        private const float SamePlace = 0.3f, AnyKind = 0.05f;   // from the run's building to the watcher's
        private const float Afloat = 3f;                         // one that sailed, from any place it was at
        private const float FoamFor = 3f, Jump = 0.5f;           // seconds: of foam made up after a jump; a jump on the bar, no slow frame
        private const float LookEvery = 0.2f, Slid = 6f, ZiplineLong = 150f, OutlineOff = 15f;

        private struct Shown
        {
            public GameObject Go;
            public Transform At;
            public Renderer R;
            public Transform[] Bones;
            public int Key;               // the key it stands by; -1: none yet
            public int Look;              // the look it wears; -1: not drawn
            public float Next;            // nothing changes before
            public bool Level;            // its level is the one drawn
            public ParticleSystem Foam;
            public bool OwnSize;          // its particles take their size from the object alone, not from what it hangs on
        }

        private sealed class Holder
        {
            public SceneThing Of;
            public GameObject Go;
            public int[] Pieces;
            public bool Up;
            public float Until;           // its end in the run, or when the building of this blueprint was finished
        }

        // A skin as it was found: what Unity works out anew from a mesh is kept too.
        private struct Skin { public Mesh Mesh; public Bounds Box; public Transform[] Bones; public Transform Root; }

        private readonly ManualLogSource _log;
        private Attempt _run;
        private SceneSet _set;
        private Holder[] _things = new Holder[0];
        private Shown[] _shown = new Shown[0];
        private int[] _start, _order, _level = new int[0];
        private int[][] _members = new int[0][];
        private bool[][] _has = new bool[0][];
        private Material[][] _worn = new Material[0][];
        private Mesh[] _meshes = new Mesh[0];
        private ParticleSystem[] _foams = new ParticleSystem[0];   // by the same number; null for a mesh
        private bool _foam;          // the run says where the foam is
        private readonly Dictionary<ParticleSystemRenderer, ParticleSystemRenderMode> _foamWas = new Dictionary<ParticleSystemRenderer, ParticleSystemRenderMode>();
        private readonly List<ParticleSystemRenderer> _puffs = new List<ParticleSystemRenderer>();
        private bool[] _covered = new bool[0], _modelled = new bool[0];
        private readonly List<Transform> _own = new List<Transform>();   // the watcher's buildings that are not drawn
        private readonly Dictionary<SkinnedMeshRenderer, Skin> _skinWas = new Dictionary<SkinnedMeshRenderer, Skin>();
        private Transform _player;
        private Type _board;
        private bool _pictures;      // the run's pictures at keys are shown, so the watcher's own at its buildings are not
        private readonly Dictionary<MeshFilter, Mesh> _was = new Dictionary<MeshFilter, Mesh>();
        private readonly List<MeshFilter> _filters = new List<MeshFilter>();
        private readonly List<SkinnedMeshRenderer> _skins = new List<SkinnedMeshRenderer>();
        private float _last, _lookNext;
        private int _lookAt;

        private readonly LooseStage _loose = new LooseStage();   // the stones and sticks on the ground, of the same meshes

        private AssetIndex _assets;

        public SceneStage(ManualLogSource log)
        {
            _log = log;
            NavGather.Hiders.Add(MeshesOn);
            NavGather.Hiders.Add(_loose.MeshesOn);
        }

        // For the game's way-finding (Game/NavGather), within one call of it.
        private void MeshesOn(bool on)
        {
            foreach (KeyValuePair<MeshFilter, Mesh> one in _was) LooseStage.MeshOn(one.Key, one.Value, on);
        }

        /// The names read for this replay, once, for the stage that is set after this one; null when this one read none.
        public AssetIndex TakeAssets()
        {
            AssetIndex a = _assets;
            _assets = null;
            if (a != null) a.Missing.Clear();
            return a;
        }

        // --- the start and the end ----------------------------------------------------------

        /// `prompts`: the runner's key prompts are shown in this replay.
        public void Set(Attempt run, bool prompts)
        {
            Clear();
            if (run == null || run.Scene == null || run.Scene.Empty) return;
            float began = Time.realtimeSinceStartup;
            _run = run;
            _pictures = prompts && run.Prompts != null && run.Prompts.Pictures.Count > 0;
            _set = run.Scene;
            _set.ByPiece(out _start, out _order);
            AssetIndex assets = _assets = new AssetIndex();
            _worn = new Material[_set.Looks.Count][];
            for (int i = 0; i < _worn.Length; i++) _worn[i] = assets.Worn(_set.Looks[i].Materials);
            Mesh[] meshes = _meshes = new Mesh[_set.Meshes.Count];
            _foams = new ParticleSystem[meshes.Length];
            for (int i = 0; i < meshes.Length; i++)
            {
                if (_set.Meshes[i].IsFoam) _foams[i] = assets.FoamOf(_set.Meshes[i].Name);
                else meshes[i] = assets.MeshOf(_set.Meshes[i].Name, _set.Meshes[i].Vertices, _set.Meshes[i].Size);
            }
            _things = new Holder[_set.Things.Count];
            List<int>[] of = new List<int>[_things.Length], levels = new List<int>[_set.Groups.Count];
            for (int i = 0; i < _things.Length; i++)
            {
                SceneThing n = _set.Things[i];
                of[i] = new List<int>();
                // One the run left before it was read: the watcher's own, or the model, says more.
                if (!n.Whole) continue;
                Holder h = _things[i] = new Holder();
                h.Of = n;
                h.Until = n.Until;
                h.Go = new GameObject("ForestOverlay_Building");
                h.Go.SetActive(false);
                h.Go.transform.position = n.P;
                h.Go.transform.rotation = QuaternionOf(n.R);
            }
            Drop(meshes);
            _shown = new Shown[_set.Pieces.Count];
            _has = new bool[levels.Length][];
            _level = new int[levels.Length];
            for (int i = 0; i < levels.Length; i++)
            {
                levels[i] = new List<int>();
                _has[i] = new bool[Mathf.Max(1, _set.Groups[i].Far.Length)];
                _level[i] = -1;
            }
            for (int i = 0; i < _shown.Length; i++)
            {
                ScenePiece p = _set.Pieces[i];
                _shown[i].Next = float.MaxValue;
                Holder h = _things[p.Thing];
                if (h == null || meshes[p.Mesh] == null && _foams[p.Mesh] == null || _start[i] == _start[i + 1]) continue;
                if (_foams[p.Mesh] == null) Make(ref _shown[i], h.Go.transform, i, meshes[p.Mesh]);
                else if (!MakeFoam(ref _shown[i], h.Go.transform, i, _foams[p.Mesh])) { assets.Missing.Add(_foams[p.Mesh].name); continue; }
                _foam |= _foams[p.Mesh] != null;
                of[p.Thing].Add(i);
                if (p.Group < 0) continue;
                levels[p.Group].Add(i);
                if (p.Level >= 0 && p.Level < _has[p.Group].Length) _has[p.Group][p.Level] = true;
            }
            _members = new int[levels.Length][];
            for (int i = 0; i < levels.Length; i++) _members[i] = levels[i].ToArray();
            int things = 0;
            for (int i = 0; i < _things.Length; i++)
            {
                if (_things[i] == null) continue;
                things++;
                _things[i].Pieces = of[i].ToArray();
            }
            _covered = new bool[run.Buildings.Count];
            _modelled = new bool[run.Buildings.Count];
            HashSet<int> taken = new HashSet<int>();
            for (int i = 0; i < _covered.Length; i++)
            {
                RunBuilding b = run.Buildings[i];
                int thing = _set.ThingAt(null, b.P, b.T, SamePlace, b.State == RunBuilding.Built);
                _covered[i] = Covered(thing);
                if (_covered[i]) taken.Add(thing);
                if (thing >= 0 && b.State == RunBuilding.Built) _set.MarkBuilt(thing);
            }
            for (int i = 0; i < _covered.Length; i++)
            {
                RunBuilding b = run.Buildings[i];
                bool built = b.State == RunBuilding.Built;
                if (!_covered[i]) _covered[i] = SlidAway(b, taken) || CameThere(b);
                // The recording can have stopped before the blueprint went: the finished one's model takes its place.
                for (int k = 0; built && !_covered[i] && k < _things.Length; k++)
                    if (_things[k] != null && SceneWatch.IsBlueprint(_things[k].Of.Name) && _things[k].Of.From <= b.T && _things[k].Until > b.T && (_things[k].Of.P - b.P).sqrMagnitude <= AnyKind * AnyKind) _things[k].Until = b.T;
            }
            FindOwn();
            _loose.Set(_set, _meshes, _worn);
            _last = float.MinValue;
            _log.LogInfo("Replay buildings: " + things + " of the run's " + _things.Length + " building(s) with " + _shown.Length + " mesh(es) made in " +
                         ((Time.realtimeSinceStartup - began) * 1000f).ToString("0") + " ms, " + _own.Count + " that stand here are not drawn meanwhile.");
            if (assets.Missing.Count > 0) _log.LogWarning("Replay buildings: not shown, not in this game or not to be copied: " + assets.Names() + ".");
        }

        // One with hardly a mesh in this game (made anew by a script each time) is not shown here either.
        private void Drop(Mesh[] meshes)
        {
            int[] all = new int[_things.Length], here = new int[_things.Length];
            for (int i = 0; i < _set.Pieces.Count; i++)
            {
                if (_start[i] == _start[i + 1]) continue;
                ScenePiece p = _set.Pieces[i];
                if (_set.Meshes[p.Mesh].IsFoam) continue;
                all[p.Thing]++;
                bool worn = false;
                for (int k = _start[i]; k < _start[i + 1] && !worn; k++) { int look = _set.Keys[_order[k]].Look; worn = look >= 0 && _worn[look] != null; }
                if (worn && meshes[p.Mesh] != null) here[p.Thing]++;
            }
            for (int i = 0; i < _things.Length; i++)
            {
                if (_things[i] == null || here[i] > 0 && here[i] * 2 >= all[i]) continue;
                UnityEngine.Object.Destroy(_things[i].Go);
                _things[i] = null;
            }
        }

        // Finished on a slope it slid or fell before it was first read, and a zipline's blueprint is its two ends:
        // the one that came then and there and is no other building's.
        private bool SlidAway(RunBuilding b, HashSet<int> taken)
        {
            int best = -1;
            float near = float.MaxValue;
            for (int i = 0; i < _things.Length; i++)
            {
                if (_things[i] == null || taken.Contains(i)) continue;
                SceneThing n = _things[i].Of;
                if (!n.New || n.From < b.T - 0.5f || n.From > b.T + 2f) continue;
                bool end = SceneWatch.IsZiplineEnd(n.Name);
                if (!end && SceneWatch.IsBlueprint(n.Name) == (b.State == RunBuilding.Built)) continue;
                // It was told where the runner held it, metres before the wall.
                bool outline = SceneWatch.IsOutline(n.Name);
                if (outline && (b.Kind == null || b.Kind.IndexOf("Reinforcement", StringComparison.OrdinalIgnoreCase) < 0)) continue;
                float d = (n.P - b.P).sqrMagnitude, reach = end ? ZiplineLong : outline ? OutlineOff : Slid;
                if (d >= near || d > reach * reach || end && (b.Kind == null || b.Kind.IndexOf("zipline", StringComparison.OrdinalIgnoreCase) < 0)) continue;
                near = d;
                best = i;
            }
            if (best < 0) return false;
            taken.Add(best);
            return true;
        }

        // A building put on another (a raft's shelter) is part of that one's list: meshes that came there and then.
        private bool CameThere(RunBuilding b)
        {
            Vector3 middle = b.P + Quaternion.Euler(b.Euler) * b.Center;
            float reach = b.Size.magnitude * 0.5f + 0.5f;
            for (int i = 0; i < _set.Pieces.Count; i++)
            {
                if (_start[i] == _start[i + 1] || !Covered(_set.Pieces[i].Thing)) continue;
                SceneKey k = _set.Keys[_order[_start[i]]];
                if (k.T < b.T - 0.2f || k.T > b.T + 2f || _set.Found(k)) continue;
                Vector3 p;
                Turn r;
                SceneThing n = _set.Things[_set.Pieces[i].Thing];
                if (SceneSet.EndsAt(n, b.T)) continue;   // the last log of its blueprint
                if (!n.Way.At(k.T, out p, out r)) { p = n.P; r = n.R; }
                if ((p + QuaternionOf(r) * k.P - middle).sqrMagnitude < reach * reach) return true;
            }
            return false;
        }

        private void Make(ref Shown s, Transform holder, int piece, Mesh mesh)
        {
            HungBone[] bones = null;
            for (int k = _start[piece]; k < _start[piece + 1] && bones == null; k++) bones = _set.Keys[_order[k]].Bones;
            GameObject g = s.Go = new GameObject(mesh.name);
            s.At = g.transform;
            s.At.SetParent(holder, false);
            if (bones != null)
            {
                SkinnedMeshRenderer skin = HungStage.Boned(g, holder, mesh, bones);
                s.Bones = skin.bones;
                s.R = skin;
            }
            else
            {
                g.AddComponent<MeshFilter>().sharedMesh = mesh;
                s.R = g.AddComponent<MeshRenderer>();
            }
            s.R.enabled = false;
            s.Key = -1;
            s.Look = -1;
            s.Level = _set.Pieces[piece].Group < 0;
            s.Next = float.MinValue;
        }

        private static GameObject _nursery;      // off: nothing made in it wakes up

        // The game's own particles by themselves, none of its scripts. False when they can't be had bare.
        private bool MakeFoam(ref Shown s, Transform holder, int piece, ParticleSystem of)
        {
            if (_nursery == null)
            {
                _nursery = new GameObject("ForestOverlay replay foam (off)");
                _nursery.SetActive(false);
                UnityEngine.Object.DontDestroyOnLoad(_nursery);
            }
            GameObject g = UnityEngine.Object.Instantiate(of.gameObject, _nursery.transform) as GameObject;
            // What hangs below it is in the run's list by itself.
            for (int i = g.transform.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(g.transform.GetChild(i).gameObject);
            ArmsReplica.Strip(g);
            ParticleSystemRenderer r = g.GetComponent<ParticleSystemRenderer>();
            if (ArmsReplica.Remaining(g) > 0 || r == null) { UnityEngine.Object.Destroy(g); return false; }
            s.Go = g;
            s.At = g.transform;
            s.Foam = g.GetComponent<ParticleSystem>();
            // On for as long as the run says, whatever had started it there.
            ParticleSystem.MainModule main = s.Foam.main;
            main.loop = true;
            main.playOnAwake = true;
            s.OwnSize = main.scalingMode != ParticleSystemScalingMode.Hierarchy;
            s.R = r;
            r.enabled = false;
            g.SetActive(true);
            s.At.SetParent(holder, false);
            s.Key = -1;
            s.Look = -1;
            s.Level = _set.Pieces[piece].Group < 0;
            s.Next = float.MinValue;
            return true;
        }

        // After a jump: as if it had been there for a while, not where it was thrown before.
        private void Settle()
        {
            for (int i = 0; i < _shown.Length; i++)
            {
                if (_shown[i].Foam == null || !_shown[i].Go.activeInHierarchy) continue;
                _shown[i].Foam.Simulate(FoamFor, false, true);
                _shown[i].Foam.Play(false);
            }
        }

        /// The watcher's own are drawn again, every copy is gone.
        public void Clear()
        {
            _loose.Clear();
            foreach (KeyValuePair<MeshFilter, Mesh> one in _was) if (one.Key != null && one.Key.sharedMesh == null) one.Key.sharedMesh = one.Value;
            _was.Clear();
            foreach (KeyValuePair<SkinnedMeshRenderer, Skin> one in _skinWas)
            {
                if (one.Key == null || one.Key.sharedMesh != null) continue;
                one.Key.sharedMesh = one.Value.Mesh;
                one.Key.bones = one.Value.Bones;
                one.Key.rootBone = one.Value.Root;
                one.Key.localBounds = one.Value.Box;
            }
            _skinWas.Clear();
            foreach (KeyValuePair<ParticleSystemRenderer, ParticleSystemRenderMode> one in _foamWas) if (one.Key != null) one.Key.renderMode = one.Value;
            _foamWas.Clear();
            _foam = false;
            _own.Clear();
            for (int i = 0; i < _things.Length; i++) if (_things[i] != null && _things[i].Go != null) UnityEngine.Object.Destroy(_things[i].Go);
            _things = new Holder[0];
            _shown = new Shown[0];
            _members = new int[0][];
            _has = new bool[0][];
            _level = new int[0];
            _worn = new Material[0][];
            _meshes = new Mesh[0];
            _foams = new ParticleSystem[0];
            _covered = new bool[0];
            _assets = null;
            _start = _order = null;
            _set = null;
            _run = null;
        }

        // --- what it stands for ----------------------------------------------------------------

        private bool Covered(int thing) { return thing >= 0 && _things[thing] != null; }

        /// This building of the run is shown here: no model, no stand-in, no box of it.
        public bool Covers(Attempt run, int building) { return ReferenceEquals(run, _run) && _run != null && building < _covered.Length && _covered[building]; }

        /// What moved in the run is part of a building shown here.
        public bool Covers(PartTrack track)
        {
            return Covered(ThingOf(track));
        }

        /// The run's building that what moved is part of; -1 when it knows none.
        public int ThingOf(PartTrack track)
        {
            if (_set == null || string.IsNullOrEmpty(track.Path)) return -1;
            int cut = track.Path.IndexOf('/');
            string root = HungState.Name(PropSet.KindOf(cut < 0 ? track.Path : track.Path.Substring(0, cut)));
            // Its script is on the building itself: nothing further off is meant. Of a log the place is its own.
            PartKind kind = PartTable.Of(track);
            return _set.ThingAt(root, track.P, track.From, cut < 0 && kind != null && !kind.Each ? 3f : 40f);
        }

        /// Where what stood so at `from`, on that building, is at `to`; false when that building never moved.
        /// `onto`: see SceneSet.Carry.
        public bool Carry(int thing, float from, int onto, float to, float reach, ref Vector3 p, ref Quaternion r)
        {
            if (_set == null || thing < 0 || onto < 0) return false;
            Turn q = new Turn(r.x, r.y, r.z, r.w);
            if (!_set.Carry(thing, from, onto, to, reach, ref p, ref q)) return false;
            r = QuaternionOf(q);
            return true;
        }

        /// It is not the one that stood there as the run began, however alike (SceneSet.TookPlace).
        public bool TookPlace(int thing, float reach) { return _set != null && thing >= 0 && _set.TookPlace(thing, reach); }

        /// This stands here since before the run, and in the run it was gone by the time that one was built in its place.
        public bool GoneBefore(GameObject here, RunBuilding built)
        {
            return _set != null && _set.GoneBefore(HungState.Name(PropSet.KindOf(here.name)), built.P, built.T, SamePlace);
        }

        public bool Sails(int thing) { return _set != null && thing >= 0 && _set.Sails(thing); }

        /// That building stands at t, or one a load brought back does (SceneSet.Stands).
        public bool Stands(int thing, float t, float reach) { return _set == null || thing < 0 || _set.Stands(thing, t, reach); }

        /// See SceneSet.GoesOn.
        public bool GoesOn(int thing, float t, float reach, float since) { return _set == null || thing < 0 || _set.GoesOn(thing, t, reach, since); }

        /// When the last of a building goes that was broken at t (SceneSet.OverAt).
        public float OverAt(int thing, float t) { return _set != null ? _set.OverAt(thing, t) : t + SceneSet.EmptyFor; }

        /// The very one of then, not one a load brought back.
        public bool Same(int thing, float t) { return _set == null || thing < 0 || t < _set.Things[thing].Until; }

        /// Which of the run's buildings have no box: these, and those with a model.
        public bool[] Modelled(bool[] models)
        {
            for (int i = 0; i < _modelled.Length; i++) _modelled[i] = _covered[i] || models != null && i < models.Length && models[i];
            return _modelled;
        }

        public bool IsFor(Attempt run) { return run != null && ReferenceEquals(run, _run); }

        /// Its meshes go, they are drawn here, and so does the foam when this run says where it is; its flames and lights stay.
        public void Bare(GameObject copy)
        {
            ParticleSystemRenderer[] puffs = _foam ? copy.GetComponentsInChildren<ParticleSystemRenderer>(true) : new ParticleSystemRenderer[0];
            for (int i = 0; i < puffs.Length; i++) if (SceneWatch.IsFoam(puffs[i].name)) puffs[i].renderMode = ParticleSystemRenderMode.None;
            MeshFilter[] all = copy.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < all.Length; i++) all[i].sharedMesh = null;
            SkinnedMeshRenderer[] skins = copy.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < skins.Length; i++) UnityEngine.Object.DestroyImmediate(skins[i]);
        }

        /// These buildings are shown here, so a piece's own look (PieceLook) can be found.
        public bool Knows { get { return _set != null; } }

        /// A piece that came off, as the run had it; null for one drawn from bones, and for a mesh this game has not.
        public GameObject Off(PieceLook of)
        {
            if (of.Boned || of.Mesh < 0 || of.Mesh >= _meshes.Length || _meshes[of.Mesh] == null || of.Look >= _worn.Length || _worn[of.Look] == null) return null;
            GameObject holder = new GameObject("ForestOverlay_Part"), g = new GameObject(_meshes[of.Mesh].name);
            g.transform.SetParent(holder.transform, false);
            g.transform.localScale = of.Size;
            g.AddComponent<MeshFilter>().sharedMesh = _meshes[of.Mesh];
            MeshRenderer r = g.AddComponent<MeshRenderer>();
            SceneLook l = _set.Looks[of.Look];
            r.sharedMaterials = _worn[of.Look];
            g.layer = l.Layer;
            r.shadowCastingMode = (UnityEngine.Rendering.ShadowCastingMode)l.Shadow;
            r.receiveShadows = l.Receives;
            return holder;
        }

        /// A copy of the game's own piece, in the materials and the size the run had it.
        public void Wear(PieceLook of, GameObject copy)
        {
            Renderer r = copy.GetComponent<Renderer>();
            if (r == null || of.Mesh < 0) return;
            if (of.Look < _worn.Length && _worn[of.Look] != null) r.sharedMaterials = _worn[of.Look];
            if (!of.Boned) copy.transform.localScale = of.Size;
            // The watcher's own has let go of its mesh meanwhile, and so has the copy.
            if (of.Mesh >= _meshes.Length || _meshes[of.Mesh] == null) return;
            MeshFilter f = copy.GetComponent<MeshFilter>();
            SkinnedMeshRenderer s = r as SkinnedMeshRenderer;
            if (f != null && f.sharedMesh == null) f.sharedMesh = _meshes[of.Mesh];
            if (s != null && s.sharedMesh == null) s.sharedMesh = _meshes[of.Mesh];
        }

        /// This thing of the game's is drawn with the piece's own mesh, or with none like it.
        public bool Same(PieceLook of, GameObject thing)
        {
            Mesh mesh = null;
            MeshFilter f = thing.GetComponent<MeshFilter>();
            SkinnedMeshRenderer s = thing.GetComponent<SkinnedMeshRenderer>();
            Skin was;
            if (f != null && (mesh = f.sharedMesh) == null) _was.TryGetValue(f, out mesh);
            if (s != null && (mesh = s.sharedMesh) == null && _skinWas.TryGetValue(s, out was)) mesh = was.Mesh;
            if (of.Mesh < 0 || mesh == null) return of.Mesh < 0 && mesh == null;
            if (of.Mesh >= _set.Meshes.Count) return false;
            SceneMesh m = _set.Meshes[of.Mesh];
            return HungState.Name(mesh.name) == m.Name && mesh.vertexCount == m.Vertices && (mesh.bounds.size - m.Size).sqrMagnitude < 0.0001f;
        }

        /// The copy of a piece that comes off a building not drawn meanwhile gets the meshes that one had.
        public void Dress(GameObject of, GameObject copy)
        {
            if (_was.Count + _skinWas.Count == 0) return;
            MeshFilter[] a = of.GetComponentsInChildren<MeshFilter>(true), b = copy.GetComponentsInChildren<MeshFilter>(true);
            Mesh mesh;
            for (int i = 0; i < a.Length && a.Length == b.Length; i++)
                if (b[i].sharedMesh == null && _was.TryGetValue(a[i], out mesh)) b[i].sharedMesh = mesh;
            SkinnedMeshRenderer[] c = of.GetComponentsInChildren<SkinnedMeshRenderer>(true), d = copy.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Skin skin;
            for (int i = 0; i < c.Length && c.Length == d.Length; i++)
                if (d[i].sharedMesh == null && _skinWas.TryGetValue(c[i], out skin)) { d[i].sharedMesh = skin.Mesh; d[i].localBounds = skin.Box; }
        }

        // --- the watcher's own ------------------------------------------------------------------

        private void FindOwn()
        {
            _player = GameBridge.ReadStaticField("TheForest.Utils.LocalPlayer", "Transform") as Transform;
            _board = GameBridge.FindGameType("SheenBillboard");
            List<GameObject> roots = new List<GameObject>();
            for (int s = 0; s < SceneManager.sceneCount; s++)
            {
                Scene scene = SceneManager.GetSceneAt(s);
                if (!scene.isLoaded) continue;
                scene.GetRootGameObjects(roots);
                for (int i = 0; i < roots.Count; i++)
                {
                    string name = roots[i].name;
                    if (!SceneWatch.IsBuilding(name) || !InRun(HungState.Name(PropSet.KindOf(name)), roots[i].transform.position)) continue;
                    _own.Add(roots[i].transform);
                    Hide(roots[i].transform);
                }
            }
        }

        private bool InRun(string name, Vector3 p)
        {
            for (int i = 0; i < _things.Length; i++)
            {
                if (_things[i] == null) continue;
                SceneThing n = _things[i].Of;
                // A reinforcement's outline stands exactly where its wall does, which says nothing of it.
                if (n.Name != name && SceneWatch.IsOutline(name)) continue;
                float reach = n.Name == name ? SamePlace : AnyKind;
                if ((n.P - p).sqrMagnitude <= reach * reach) return true;
                if (n.Name != name) continue;
                for (int k = 0; k < n.Way.Keys.Count; k++) if ((n.Way.Keys[k].P - p).sqrMagnitude <= Afloat * Afloat) return true;
            }
            return false;
        }

        private void Hide(Transform root)
        {
            if (root == null) return;
            root.GetComponentsInChildren<MeshFilter>(true, _filters);
            for (int i = 0; i < _filters.Count; i++)
            {
                Mesh m = _filters[i].sharedMesh;
                if (m == null || NotItsOwn(_filters[i])) continue;
                _was[_filters[i]] = m;
                _filters[i].sharedMesh = null;
            }
            _filters.Clear();
            root.GetComponentsInChildren<SkinnedMeshRenderer>(true, _skins);
            for (int i = 0; i < _skins.Count; i++)
            {
                if (_skins[i].sharedMesh == null || NotItsOwn(_skins[i])) continue;
                Skin was;
                was.Mesh = _skins[i].sharedMesh;
                was.Box = _skins[i].localBounds;
                was.Bones = _skins[i].bones;
                was.Root = _skins[i].rootBone;
                _skinWas[_skins[i]] = was;
                _skins[i].sharedMesh = null;
            }
            _skins.Clear();
            if (!_foam) return;
            root.GetComponentsInChildren<ParticleSystemRenderer>(true, _puffs);
            for (int i = 0; i < _puffs.Count; i++)
            {
                if (_foamWas.ContainsKey(_puffs[i]) || !SceneWatch.IsFoam(_puffs[i].name) || NotItsOwn(_puffs[i])) continue;
                _foamWas[_puffs[i]] = _puffs[i].renderMode;
                _puffs[i].renderMode = ParticleSystemRenderMode.None;
            }
            _puffs.Clear();
        }

        // The runner on it with what they hold, and the pictures at its keys while the run has none to show.
        // Those it has are drawn by Game/PromptStage; the watcher's stayed over food the runner had eaten (T-2255). Only the
        // mesh goes: the game switches such a renderer by the distance, and asks nothing whether it is seen (IL, SheenBillboard).
        private bool NotItsOwn(Component c)
        {
            return _player != null && c.transform.IsChildOf(_player) ||
                   _board != null && c.GetComponent(_board) != null && !(_pictures && PromptWatch.AtBuilding(c.transform));
        }

        // --- playing -----------------------------------------------------------------------------

        /// `runner`: seen from the runner's own eyes. `at`: where the runner is.
        public void Show(float t, Vector3 eye, bool runner, Vector3 at)
        {
            if (_set == null) return;
            _loose.Show(t, at);
            // One of the watcher's own a moment: something came to it, or was switched on.
            if (_own.Count > 0 && Time.realtimeSinceStartup >= _lookNext)
            {
                _lookNext = Time.realtimeSinceStartup + LookEvery / _own.Count;
                if (++_lookAt >= _own.Count) _lookAt = 0;
                Hide(_own[_lookAt]);
            }
            bool back = t < _last, jumped = back || t - _last > Jump;
            _last = t;
            for (int i = 0; i < _things.Length; i++)
            {
                Holder h = _things[i];
                if (h == null) continue;
                bool up = h.Of.ShownAt(t) && t < h.Until;
                if (up != h.Up) { h.Up = up; h.Go.SetActive(up); }
                Vector3 p;
                Turn r;
                if (!up || h.Of.Way.Keys.Count == 0 || !h.Of.Way.At(t, out p, out r)) continue;
                h.Go.transform.position = p;
                h.Go.transform.rotation = QuaternionOf(r);
            }
            for (int g = 0; g < _level.Length; g++) Level(g, eye, runner ? t : -1f);
            for (int i = 0; i < _shown.Length; i++)
                if (back ? _shown[i].Go != null : t >= _shown[i].Next) Pose(i, t);
            if (jumped && _foam) Settle();
        }

        // `t`: when the runner looks; -1 from any other place, where the distance alone decides.
        private void Level(int g, Vector3 eye, float t)
        {
            SceneGroup of = _set.Groups[g];
            Holder h = _things[of.Thing];
            if (h == null || !h.Up) return;
            Vector3 to = h.Go.transform.TransformPoint(of.P) - eye;
            float far = Mathf.Sqrt(to.x * to.x + to.z * to.z);
            int level = t >= 0f ? _set.LevelSeen(g, far, t, SceneWatch.LevelEdge) : of.LevelAt(far);
            int best = SceneGroup.Known(level, _has[g]);
            if (best == _level[g]) return;
            _level[g] = best;
            int[] all = _members[g];
            for (int i = 0; i < all.Length; i++)
            {
                _shown[all[i]].Level = _set.Pieces[all[i]].Level == best;
                Draw(ref _shown[all[i]]);
            }
        }

        private static void Draw(ref Shown s)
        {
            bool on = s.Look >= 0 && s.Level;
            if (s.R.enabled != on) s.R.enabled = on;
        }

        private void Pose(int i, float t)
        {
            int from = _start[i], to = _start[i + 1];
            // The last key at or before t.
            int lo = from, hi = to;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (_set.Keys[_order[mid]].T <= t) lo = mid + 1; else hi = mid;
            }
            int at = lo - 1;
            bool found = false;
            if (at < from)
            {
                // Before the run met its building it was as the run found it.
                found = _set.Found(_set.Keys[_order[from]]);
                if (!found) { Wear(ref _shown[i], -1); _shown[i].Next = _set.Keys[_order[from]].T; _shown[i].Key = -1; return; }
                at = from;
            }
            SceneKey k = _set.Keys[_order[at]];
            bool more = at + 1 < to;
            SceneKey n = more ? _set.Keys[_order[at + 1]] : k;
            // From key to key evenly, as long as it is the same thing that is seen.
            bool goes = more && !found && k.Look >= 0 && n.Look == k.Look && Moves(k, n);
            _shown[i].Next = goes ? float.MinValue : more ? n.T : float.MaxValue;
            if (goes || _shown[i].Key != at || _shown[i].Look != k.Look)
            {
                float f = goes ? Mathf.Clamp01((t - k.T) / Mathf.Max(0.0001f, n.T - k.T)) : 0f;
                if (k.Look >= 0) Put(ref _shown[i], k, n, f);
                _shown[i].Key = goes ? -1 : at;
            }
            Wear(ref _shown[i], k.Look);
        }

        private static bool Moves(SceneKey a, SceneKey b)
        {
            return a.Bones != null || a.P != b.P || a.S != b.S || Mathf.Abs(Turn.Dot(a.R, b.R)) < 0.9999999f;
        }

        private static void Put(ref Shown s, SceneKey k, SceneKey n, float f)
        {
            if (s.Bones != null)
            {
                for (int i = 0; k.Bones != null && i < s.Bones.Length && i < k.Bones.Length; i++)
                {
                    HungBone a = k.Bones[i], b = f > 0f && n.Bones != null && i < n.Bones.Length ? n.Bones[i] : a;
                    s.Bones[i].localPosition = Vector3.Lerp(a.P, b.P, f);
                    s.Bones[i].localRotation = Quaternion.Slerp(Quaternion.Euler(a.Euler), Quaternion.Euler(b.Euler), f);
                    s.Bones[i].localScale = Vector3.Lerp(a.Scale, b.Scale, f);
                }
                return;
            }
            s.At.localPosition = Vector3.Lerp(k.P, n.P, f);
            s.At.localRotation = QuaternionOf(Turn.Between(k.R, n.R, f));
            if (!s.OwnSize) s.At.localScale = Vector3.Lerp(k.S, n.S, f);
        }

        private void Wear(ref Shown s, int look)
        {
            if (look >= 0 && _worn[look] == null) look = -1;
            if (look != s.Look && look >= 0)
            {
                SceneLook l = _set.Looks[look];
                s.R.sharedMaterials = _worn[look];
                // As it was: one on a layer the world's camera leaves out is not seen here either.
                s.Go.layer = l.Layer;
                s.R.shadowCastingMode = (UnityEngine.Rendering.ShadowCastingMode)l.Shadow;
                s.R.receiveShadows = l.Receives;
            }
            s.Look = look;
            Draw(ref s);
        }

        private static Quaternion QuaternionOf(Turn r) { return new Quaternion(r.X, r.Y, r.Z, r.W); }
    }
}
