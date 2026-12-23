using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The buildings of a replay as the game's own models (T-0980).
    //
    // WHERE THEY COME FROM (live, forest-tester 2026-12-22): Prefabs.Instance
    // .Constructions._blueprints holds one BuildingBlueprint per kind: _type
    // (the name a run records) and _builtPrefab, what the game puts at the
    // blueprint's place and rotation when it is finished. 106 of 129 kinds
    // have a model there. The other 23 (walls, floors, stairs, fences, docks)
    // are laid out log by log: a run records the logs (Data/BuildingPieces,
    // T-0972), and they are put together again here from the game's meshes. A
    // run from before that keeps their box (Game/ReplayDraw).
    //
    // A copy is made as the figure's is (Game/ArmsReplica): under an inactive
    // holder, so no script of it ever wakes, then stripped to what draws. Its
    // particles and lights go too: a run does not record a fire being lit.
    // 0.2 to 3.4 ms each, so all of a run's are made at once, never during a
    // live run (Modules/PracticeRunModule.Replay decides when).
    //
    // HOW THEY LOOK: a watched replay shows a finished one in its own
    // materials (solid at every opacity, as the ghost: Game/FigureLook) and
    // a placed one in the game's blueprint material. In the
    // live world all of them are blueprints, so none passes for a real one.
    // ------------------------------------------------------------------
    public static class BuildingPrefabs
    {
        private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        /// Kind -> the finished building's prefab, for the kinds that have
        /// one. Null while the game has none loaded (the title screen).
        public static Dictionary<string, GameObject> Read(out string why)
        {
            why = null;
            try
            {
                if (Instance() == null) { why = "no game loaded"; return null; }
                IList list = Blueprints();
                if (list == null) { why = "Constructions._blueprints not found"; return null; }
                Dictionary<string, GameObject> found = new Dictionary<string, GameObject>();
                for (int i = 0; i < list.Count; i++)
                {
                    object bp = list[i];
                    if (bp == null) continue;
                    object type = Member(bp.GetType(), bp, "_type");
                    GameObject built = Member(bp.GetType(), bp, "_builtPrefab") as GameObject;
                    if (type != null && built != null) found[type.ToString()] = built;
                }
                if (found.Count == 0) { why = "no _builtPrefab in " + list.Count + " blueprints"; return null; }
                return found;
            }
            catch (Exception ex) { why = ex.GetType().Name + " " + ex.Message; return null; }
        }

        private static IList Blueprints()
        {
            object prefabs = Instance();
            object constructions = prefabs == null ? null : Member(prefabs.GetType(), prefabs, "Constructions");
            return constructions == null ? null : Member(constructions.GetType(), constructions, "_blueprints") as IList;
        }

        /// Every finished building's prefab and every blueprint's. A wall, a
        /// roof and a foundation have their finished one only in the
        /// blueprint's Craft_Structure (IL 2026-12-22).
        public static void All(List<GameObject> built, List<GameObject> ghosts)
        {
            IList list = Blueprints();
            if (list == null) return;
            Type craft = GameBridge.FindGameType("TheForest.Buildings.Creation.Craft_Structure");
            Type wall = GameBridge.FindGameType("TheForest.Buildings.Creation.WallArchitect");
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == null) continue;
                GameObject b = Member(list[i].GetType(), list[i], "_builtPrefab") as GameObject;
                GameObject g = Member(list[i].GetType(), list[i], "_ghostPrefab") as GameObject;
                if (b != null) built.Add(b);
                if (g == null) continue;
                ghosts.Add(g);
                Finished(g, craft, built);
                Component w = wall == null ? null : g.GetComponent(wall);
                Component piece = w == null ? null : Member(w.GetType(), w, "_chunkArchitectPrefab") as Component;
                if (piece != null) Finished(piece.gameObject, craft, built);
            }
        }

        private static void Finished(GameObject ghost, Type craft, List<GameObject> built)
        {
            Component[] cs = craft == null ? new Component[0] : ghost.GetComponentsInChildren(craft, true);
            for (int i = 0; i < cs.Length; i++)
            {
                GameObject b = cs[i] == null ? null : Member(craft, cs[i], "Built") as GameObject;
                if (b != null) built.Add(b);
            }
        }

        /// The material the game draws a placed blueprint with, in the
        /// player's tint (docs/game-notes.md, GHOST BUILDING TINT); null when
        /// it is not there. The game's own: copy it, never change it.
        public static Material Blueprint()
        {
            try
            {
                object prefabs = Instance();
                return prefabs == null ? null : Member(prefabs.GetType(), prefabs, "GhostClear") as Material;
            }
            catch (Exception) { return null; }
        }

        /// Prefabs.Instance; null at the title screen.
        public static object Instance()
        {
            Type t = GameBridge.FindGameType("TheForest.Utils.Prefabs");
            object i = t == null ? null : Member(t, null, "Instance");
            UnityEngine.Object u = i as UnityEngine.Object;
            return u != null ? i : null;   // Unity's null: a destroyed one is none
        }

        private static object Member(Type t, object obj, string name)
        {
            FieldInfo f = t.GetField(name, Any);
            if (f != null) return f.GetValue(obj);
            PropertyInfo p = t.GetProperty(name, Any);
            return p != null && p.GetIndexParameters().Length == 0 ? p.GetValue(obj, null) : null;
        }
    }

    public enum BuildingLook { None, Own, Blueprint, Plain }

    /// The materials shared by a set of building copies: the blueprint's, and
    /// for the Views preview a plain one of each of the game's.
    public sealed class BuildingMaterials
    {
        private static readonly int TintId = Shader.PropertyToID("_TintColor");

        private readonly Dictionary<Material, Material> _plain = new Dictionary<Material, Material>();
        private Material _blueprint;
        private Material[][] _blueprints = new Material[0][];   // [n]: n of them, for a renderer with n materials
        private bool _gameBlueprint;
        private float _blueprintAlpha;
        private float _opacity = 1f;

        /// The blueprint look is the game's own material.
        public bool GameBlueprint { get { return _gameBlueprint; } }

        /// `game`: the game's blueprint material when it is there; else (and
        /// for the Views preview, where it is near black on black) a plain
        /// see-through blue.
        public void SetBlueprint(bool game)
        {
            if (_blueprint != null) UnityEngine.Object.Destroy(_blueprint);
            _blueprint = null;
            _blueprints = new Material[0][];
            Material own = game ? BuildingPrefabs.Blueprint() : null;
            _gameBlueprint = own != null && own.HasProperty(TintId);
            if (_gameBlueprint)
            {
                _blueprint = new Material(own);
                _blueprint.hideFlags = HideFlags.HideAndDontSave;
                _blueprintAlpha = own.GetColor(TintId).a;
            }
            else
            {
                Shader s = Shader.Find("Transparent/Diffuse");
                if (s == null) return;
                _blueprint = new Material(s);
                _blueprint.hideFlags = HideFlags.HideAndDontSave;
                _blueprint.renderQueue = 3900;   // as FigureLook.Plain
                _blueprint.color = ReplayBehaviour.PlacedColour;
                _blueprintAlpha = ReplayBehaviour.PlacedColour.a;
            }
            TintBlueprint();
        }

        public void Opacity(float a)
        {
            if (a == _opacity) return;
            _opacity = a;
            TintBlueprint();
        }

        private void TintBlueprint()
        {
            if (_blueprint == null) return;
            Color c = _gameBlueprint ? _blueprint.GetColor(TintId) : _blueprint.color;
            c.a = _blueprintAlpha * _opacity;
            if (_gameBlueprint) _blueprint.SetColor(TintId, c); else _blueprint.color = c;
        }

        /// `n` times the blueprint material; null without one.
        public Material[] Blueprints(int n)
        {
            if (_blueprint == null) return null;
            if (_blueprints.Length <= n) Array.Resize(ref _blueprints, n + 1);
            if (_blueprints[n] == null)
            {
                Material[] m = new Material[n];
                for (int i = 0; i < n; i++) m[i] = _blueprint;
                _blueprints[n] = m;
            }
            return _blueprints[n];
        }

        /// Plain versions of `own` for the preview's camera; `solid`: one piece
        /// with no holes in its texture, so a depth pass before it hides its
        /// own far side.
        public Material[] Plain(Material[] own, bool solid)
        {
            Material depth = solid ? FigureLook.DepthOnly() : null;
            Material[] f = new Material[own.Length + (depth != null ? 1 : 0)];
            for (int i = 0; i < own.Length; i++)
            {
                if (own[i] == null) continue;
                Material m;
                if (!_plain.TryGetValue(own[i], out m))
                {
                    m = FigureLook.Plain(own[i], null);
                    _plain[own[i]] = m;
                }
                f[i] = m != null ? m : own[i];
            }
            if (depth != null) f[own.Length] = depth;
            return f;
        }

        public void Destroy()
        {
            foreach (KeyValuePair<Material, Material> kv in _plain) if (kv.Value != null) UnityEngine.Object.Destroy(kv.Value);
            _plain.Clear();
            if (_blueprint != null) UnityEngine.Object.Destroy(_blueprint);
            _blueprint = null;
            _blueprints = new Material[0][];
        }
    }

    /// One copy of a finished building, only what draws.
    public sealed class BuildingModel
    {
        private sealed class Part
        {
            public Renderer R;
            public Material[] Own, Plain;
            public bool Solid;
            public ShadowCastingMode Shadows;
            public bool Receives;
            public int Layer;         // before it was finished
            public bool Finished;     // a blueprint's piece already put in
        }

        public string Kind;            // null = put together from pieces
        public GameObject Holder;      // the recorded place and rotation
        private Part[] _parts;
        private BuildingLook _look;

        public int Parts { get { return _parts.Length; } }

        /// Null when the prefab has nothing to draw or a script would stay on
        /// the copy (`why`). Hidden until Show.
        public static BuildingModel Copy(string kind, GameObject prefab, Transform parent, out string why)
        {
            why = null;
            GameObject holder = new GameObject("ForestOverlay_Building_" + kind);
            holder.SetActive(false);
            holder.transform.SetParent(parent, false);
            GameObject copy = UnityEngine.Object.Instantiate(prefab, holder.transform) as GameObject;
            copy.transform.localPosition = Vector3.zero;
            copy.transform.localRotation = Quaternion.identity;

            // The full-detail level only: its LODGroup goes with the strip.
            foreach (Renderer far in BuildingPieceReader.FarLevels(copy)) far.enabled = false;
            ArmsReplica.Strip(copy);
            ParticleSystem[] ps = copy.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < ps.Length; i++) UnityEngine.Object.DestroyImmediate(ps[i]);
            Light[] ls = copy.GetComponentsInChildren<Light>(true);
            for (int i = 0; i < ls.Length; i++) UnityEngine.Object.DestroyImmediate(ls[i]);
            int left = ArmsReplica.Remaining(copy);
            if (left > 0)
            {
                UnityEngine.Object.Destroy(holder);
                why = left + " components could not be removed";
                return null;
            }

            holder.SetActive(true);   // for what is on inside it
            List<Part> parts = new List<Part>();
            Renderer[] rs = copy.GetComponentsInChildren<Renderer>(false);
            for (int i = 0; i < rs.Length; i++)
            {
                if (!rs[i].enabled || FigureLook.SubMeshes(rs[i]) == 0) continue;
                parts.Add(PartOf(rs[i]));
            }
            holder.SetActive(false);
            if (parts.Count == 0)
            {
                UnityEngine.Object.Destroy(holder);
                why = "nothing to draw";
                return null;
            }
            BuildingModel m = new BuildingModel();
            m.Kind = kind;
            m.Holder = holder;
            m._parts = parts.ToArray();
            return m;
        }

        private static Part PartOf(Renderer r)
        {
            Part p = new Part();
            p.R = r;
            p.Own = r.sharedMaterials;
            p.Solid = p.Own.Length == 1 && p.Own[0] != null && p.Own[0].renderQueue < (int)RenderQueue.AlphaTest && FigureLook.SubMeshes(r) == 1;
            p.Shadows = r.shadowCastingMode;
            p.Receives = r.receiveShadows;
            return p;
        }

        /// A wall, floor, fence ... from its recorded logs; null when none of
        /// their meshes is in the game (`missing`: the names that are not).
        public static BuildingModel Assemble(string kind, BuildingPieces pieces, Dictionary<string, PieceMeshes.Entry> meshes, Transform parent, HashSet<string> missing)
        {
            GameObject holder = null;
            List<Part> parts = new List<Part>();
            for (int i = 0; i < pieces.Items.Count; i++)
            {
                BuildingPiece piece = pieces.Items[i];
                PieceMeshes.Entry e;
                string name = pieces.Meshes[piece.Mesh];
                if (!meshes.TryGetValue(name, out e) || e.Mesh == null) { missing.Add(name); continue; }
                if (holder == null)
                {
                    holder = new GameObject("ForestOverlay_Building_" + kind);
                    holder.SetActive(false);
                    holder.transform.SetParent(parent, false);
                }
                GameObject g = new GameObject(name);
                g.transform.SetParent(holder.transform, false);
                g.transform.localPosition = piece.P;
                g.transform.localRotation = Quaternion.Euler(piece.Euler);
                g.transform.localScale = piece.Scale;
                g.AddComponent<MeshFilter>().sharedMesh = e.Mesh;
                MeshRenderer r = g.AddComponent<MeshRenderer>();
                r.sharedMaterials = e.Materials;
                parts.Add(PartOf(r));
            }
            if (holder == null) return null;
            BuildingModel m = new BuildingModel();
            m.Holder = holder;
            m._parts = parts.ToArray();
            return m;
        }

        public void Place(Vector3 p, Quaternion rotation)
        {
            Holder.transform.position = p;
            Holder.transform.rotation = rotation;
        }

        public void Show(BuildingLook look, BuildingMaterials mats)
        {
            if (Holder == null) return;
            bool on = look != BuildingLook.None;
            if (on && look != _look)
            {
                _look = look;
                bool real = look == BuildingLook.Own;
                for (int i = 0; i < _parts.Length; i++)
                {
                    Part p = _parts[i];
                    if (p.R == null) continue;
                    Material[] m = p.Own;
                    if (p.Finished && look == BuildingLook.Blueprint) m = p.Own;
                    else if (look == BuildingLook.Plain) m = p.Plain ?? (p.Plain = mats.Plain(p.Own, p.Solid));
                    else if (look == BuildingLook.Blueprint) m = mats.Blueprints(p.Own.Length) ?? p.Own;
                    p.R.sharedMaterials = m;
                    p.R.SetPropertyBlock(null);
                    p.R.shadowCastingMode = real || p.Finished ? p.Shadows : ShadowCastingMode.Off;
                    p.R.receiveShadows = (real || p.Finished) && p.Receives;
                }
            }
            if (Holder.activeSelf != on) Holder.SetActive(on);
        }

        /// The piece nearest to a point in the building's own frame; null when none is in reach.
        public GameObject PieceAt(Vector3 local, float reach)
        {
            GameObject best = null;
            float at = reach * reach;
            Transform h = Holder.transform;
            for (int i = 0; i < _parts.Length; i++)
            {
                if (_parts[i].R == null) continue;
                float d = (h.InverseTransformPoint(_parts[i].R.transform.position) - local).sqrMagnitude;
                if (d < at) { at = d; best = _parts[i].R.gameObject; }
            }
            return best;
        }

        /// A piece found by its mesh's name alone can be another mesh of that name: the shape and look of the very one.
        public void Wear(GameObject piece, Renderer like)
        {
            MeshFilter from = like.GetComponent<MeshFilter>(), to = piece.GetComponent<MeshFilter>();
            if (from == null || to == null || from.sharedMesh == null) return;
            for (int i = 0; i < _parts.Length; i++)
            {
                Part p = _parts[i];
                if (p.R == null || !ReferenceEquals(p.R.gameObject, piece)) continue;
                to.sharedMesh = from.sharedMesh;
                p.Own = like.sharedMaterials;
                p.Plain = null;
                p.Shadows = like.shadowCastingMode;
                p.Receives = like.receiveShadows;
                _look = BuildingLook.None;   // put on at the next Show
            }
        }

        /// One piece of a blueprint looks finished, or as the rest again.
        public void Finish(GameObject piece, bool on)
        {
            for (int i = 0; i < _parts.Length; i++)
            {
                Part p = _parts[i];
                if (p.R == null || p.Finished == on || !ReferenceEquals(p.R.gameObject, piece)) continue;
                // As the game does it: a blueprint's own layer gets no sun.
                if (on) p.Layer = piece.layer;
                piece.layer = on ? PartTable.BuiltLayer : p.Layer;
                p.Finished = on;
                _look = BuildingLook.None;   // put on at the next Show
            }
        }

        /// The materials it was given are gone (another set): put on again at the next Show.
        public void Renew()
        {
            _look = BuildingLook.None;
            for (int i = 0; i < _parts.Length; i++) _parts[i].Plain = null;
        }

        public void SetLayer(int layer)
        {
            for (int i = 0; i < _parts.Length; i++) _parts[i].R.gameObject.layer = layer;
        }

        /// The box around it in the world, where it stands now.
        public Bounds Bounds()
        {
            Bounds b = _parts[0].R.bounds;
            for (int i = 1; i < _parts.Length; i++) b.Encapsulate(_parts[i].R.bounds);
            return b;
        }

        public void Destroy()
        {
            if (Holder != null) UnityEngine.Object.Destroy(Holder);
            Holder = null;
        }
    }

    /// A run's buildings. One model for a blueprint and the building it became.
    public sealed class ReplayBuildings
    {
        /// Past this many renderers the rest of the run's buildings keep their
        /// boxes (a run of 175 buildings has about 3,500).
        public const int MaxParts = 8000;

        private Attempt _source;
        private GameObject _root;
        private readonly List<BuildingModel> _models = new List<BuildingModel>();
        private readonly BuildingMaterials _mats = new BuildingMaterials();
        // Per building of the run.
        private int[] _modelOf = new int[0];
        private bool[] _modelled = new bool[0];
        private float[] _until = new float[0];
        // Per model: the building it stands for now (-1 none), and where it stands.
        private int[] _now = new int[0], _at = new int[0];
        private bool _shown;

        /// Another copy stands at a building's place, with its parts moving (Game/PartStage).
        public Func<Attempt, int, bool> StandIn;
        /// The run has every mesh of it (Game/SceneStage): no model at all.
        public Func<Attempt, int, bool> Covered;

        /// What draws a building of that run, once it is made; null for a box.
        public BuildingModel ModelOf(Attempt run, int building)
        {
            if (!ReferenceEquals(run, _source) || _root == null || building >= _modelOf.Length || _modelOf[building] < 0) return null;
            return _models[_modelOf[building]];
        }

        /// It was moved: back to its building's place at the next Show.
        public void PlaceAgain(BuildingModel m)
        {
            int i = _models.IndexOf(m);
            if (i >= 0 && i < _at.Length) _at[i] = -1;
        }

        /// Per building of the run: drawn here, so it needs no box.
        public bool[] Modelled { get { return _modelled; } }

        /// The models of this run are there (a scene load takes them).
        public bool IsFor(Attempt a)
        {
            return a != null && ReferenceEquals(_source, a) && (_models.Count == 0 || _root != null);
        }

        /// Makes the models of `a`: 0.2 to 3.4 ms for each kind not already
        /// there from the last run. False when the game has no blueprints
        /// loaded (`why`).
        public bool Set(Attempt a, ManualLogSource log, out string why)
        {
            why = null;
            int n = a.Buildings.Count;
            Dictionary<string, GameObject> prefabs = null;
            if (n > 0)
            {
                prefabs = BuildingPrefabs.Read(out why);
                if (prefabs == null) return false;
            }
            float t0 = Time.realtimeSinceStartup;
            // The last run's, to use again: a new best has mostly the same buildings.
            List<BuildingModel> old = new List<BuildingModel>();
            for (int i = 0; i < _models.Count; i++) if (_models[i].Holder != null) old.Add(_models[i]);
            _models.Clear();
            _source = a;
            _modelOf = new int[n];
            _modelled = new bool[n];
            _until = ReplayMarks.Until(a.Buildings);
            int want = ReplayMarks.Models(a.Buildings, _modelOf);
            _now = new int[0];
            if (n == 0) { DestroyAll(old); return true; }

            if (_root == null) _root = new GameObject("ForestOverlay_ReplayBuildings");
            _root.SetActive(true);   // a copy reads what is on inside it
            _shown = true;
            _mats.Destroy();
            _mats.SetBlueprint(true);
            for (int i = 0; i < old.Count; i++) old[i].Renew();

            // A kind without a model is tried once.
            HashSet<string> without = new HashSet<string>();
            int[] made = new int[want];
            for (int i = 0; i < want; i++) made[i] = -1;
            // The logs of each: the finished one's, else its blueprint's.
            BuildingPieces[] pieces = new BuildingPieces[want];
            bool logs = false;
            for (int i = 0; i < n; i++)
            {
                RunBuilding b = a.Buildings[i];
                if (b.Pieces == null || b.Pieces.Items.Count == 0) continue;
                if (pieces[_modelOf[i]] == null || b.State == RunBuilding.Built) pieces[_modelOf[i]] = b.Pieces;
                logs = true;
            }
            Dictionary<string, PieceMeshes.Entry> meshes = logs ? PieceIndex(log) : null;
            HashSet<string> missing = new HashSet<string>();
            int parts = 0, copied = 0, assembled = 0, boxes = 0;
            for (int i = 0; i < n; i++)
            {
                int slot = _modelOf[i];
                if (made[slot] == -1)
                {
                    BuildingModel m = null;
                    if (parts < MaxParts && pieces[slot] != null && meshes != null)
                    {
                        m = BuildingModel.Assemble(a.Buildings[i].Kind, pieces[slot], meshes, _root.transform, missing);
                        if (m != null) assembled++;
                    }
                    if (m == null && parts < MaxParts) m = Take(old, a.Buildings[i].Kind);
                    if (m == null && parts < MaxParts)
                    {
                        m = Make(a.Buildings[i].Kind, prefabs, without, log);
                        if (m != null) copied++;
                    }
                    if (m == null) { made[slot] = -2; boxes++; }
                    else { made[slot] = _models.Count; _models.Add(m); parts += m.Parts; }
                }
                _modelOf[i] = made[slot];
                _modelled[i] = made[slot] >= 0;
            }
            DestroyAll(old);
            _now = new int[_models.Count];
            _at = new int[_models.Count];
            for (int i = 0; i < _at.Length; i++) { _at[i] = -1; _models[i].Show(BuildingLook.None, _mats); }
            if (missing.Count > 0 && log != null)
                log.LogWarning("Replay: " + missing.Count + " mesh(es) of a building's pieces are not in the game, the first " + First(missing) + ".");
            if (log != null)
                log.LogInfo("Replay: " + want + " building(s), " + _models.Count + " as models (" + copied + " copied now, " + assembled + " from their logs, " + parts +
                            " parts), " + boxes + " as boxes, blueprints in " + (_mats.GameBlueprint ? "the game's material" : "plain blue") + ", " +
                            ((Time.realtimeSinceStartup - t0) * 1000f).ToString("0.0") + " ms.");
            return true;
        }

        private static string First(HashSet<string> names)
        {
            foreach (string s in names) return s;
            return "";
        }

        private static Dictionary<string, PieceMeshes.Entry> PieceIndex(ManualLogSource log)
        {
            float t0 = Time.realtimeSinceStartup;
            try
            {
                Dictionary<string, PieceMeshes.Entry> index = PieceMeshes.Index();
                float ms = (Time.realtimeSinceStartup - t0) * 1000f;
                if (ms > 1f && index != null && log != null) log.LogInfo("Replay: " + index.Count + " building meshes looked up in " + ms.ToString("0.0") + " ms.");
                return index;
            }
            catch (Exception ex)
            {
                if (log != null) log.LogWarning("Replay: the building meshes could not be read (" + ex.GetType().Name + " " + ex.Message + "); walls keep their boxes.");
                return null;
            }
        }

        private static BuildingModel Take(List<BuildingModel> from, string kind)
        {
            for (int i = 0; i < from.Count; i++)
                if (from[i].Kind == kind)
                {
                    BuildingModel m = from[i];
                    from.RemoveAt(i);
                    return m;
                }
            return null;
        }

        private BuildingModel Make(string kind, Dictionary<string, GameObject> prefabs, HashSet<string> without, ManualLogSource log)
        {
            GameObject prefab;
            if (string.IsNullOrEmpty(kind) || without.Contains(kind) || !prefabs.TryGetValue(kind, out prefab)) return null;
            string why;
            BuildingModel m = null;
            try { m = BuildingModel.Copy(kind, prefab, _root.transform, out why); }
            catch (Exception ex) { why = ex.GetType().Name + " " + ex.Message; }
            if (m == null)
            {
                without.Add(kind);
                if (log != null) log.LogInfo("Replay: " + kind + " keeps its box (" + why + ").");
            }
            return m;
        }

        private static void DestroyAll(List<BuildingModel> models)
        {
            for (int i = 0; i < models.Count; i++) models[i].Destroy();
            models.Clear();
        }

        /// The run's buildings as they stood at `t` (+inf = the end state).
        /// `watched`: a replay, finished ones look as the game's; else all are
        /// blueprints. No allocation once each look was shown.
        public void Show(float t, float opacity, bool watched)
        {
            if (_root == null || _source == null) return;
            if (!_shown) { _shown = true; _root.SetActive(true); }
            _mats.Opacity(opacity);
            for (int m = 0; m < _now.Length; m++) _now[m] = -1;
            for (int i = 0; i < _modelOf.Length; i++)
                if (_modelOf[i] >= 0 && ReplayMarks.Shows(_source.Buildings[i], _until[i], t)) _now[_modelOf[i]] = i;
            for (int m = 0; m < _now.Length; m++)
            {
                int i = _now[m];
                if (i < 0 || opacity < GhostBody.GoneBelow || watched && Covered != null && Covered(_source, i)) { _models[m].Show(BuildingLook.None, _mats); continue; }
                RunBuilding b = _source.Buildings[i];
                if (_at[m] != i) { _at[m] = i; if (_models[m].Holder != null) _models[m].Place(b.P, Quaternion.Euler(b.Euler)); }
                if (StandIn != null && watched && _models[m].Kind != null && StandIn(_source, i)) { _models[m].Show(BuildingLook.None, _mats); continue; }
                _models[m].Show(watched && b.State == RunBuilding.Built ? BuildingLook.Own : BuildingLook.Blueprint, _mats);
            }
        }

        public void Hide()
        {
            if (!_shown) return;
            _shown = false;
            if (_root != null) _root.SetActive(false);
        }

        public void Clear()
        {
            if (_source == null && _root == null) return;
            _source = null;
            _models.Clear();
            _modelOf = new int[0];
            _modelled = new bool[0];
            _now = new int[0];
            _shown = false;
            if (_root != null) UnityEngine.Object.Destroy(_root);
            _root = null;
            _mats.Destroy();
        }
    }
}
