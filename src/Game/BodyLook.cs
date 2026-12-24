using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The game's side of how the runner looks (T-1184; Data/BodyLookTrack is
    // the recording). From IL (2026-12-22, docs/game-notes.md *How the player
    // looks*): clothes, skin variation, armour pieces, blood, mud and paint
    // are all a mesh, a material (always `sharedMaterial(s)`), an object
    // switched on or off, or `_Damage1..4` / `_Color` in a renderer's property
    // block. So the visible meshes under player_BASE are the whole look, and
    // no class of the game is needed to read it.
    // ------------------------------------------------------------------
    public static class BodyLook
    {
        public static readonly int[] Damage = { Shader.PropertyToID("_Damage1"), Shader.PropertyToID("_Damage2"), Shader.PropertyToID("_Damage3"), Shader.PropertyToID("_Damage4") };
        public static readonly int Colour = Shader.PropertyToID("_Color");

        /// The body's own meshes: not a held item's, a log's, a flame's, or what hangs on the view camera.
        public static List<Renderer> MeshesOf(Transform body, ICollection<Transform> except)
        {
            List<Renderer> found = new List<Renderer>();
            Renderer[] all = body.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (!(all[i] is SkinnedMeshRenderer || all[i] is MeshRenderer)) continue;
                bool mine = true;
                for (Transform t = all[i].transform; mine && t != null && t != body; t = t.parent) mine = !except.Contains(t);
                if (mine) found.Add(all[i]);
            }
            return found;
        }

        /// What of the live body is not its look: the held models, HeldFx's own parts, the cameras, and the
        /// survival book in the hand (Game/HandBookCopy shows it to the frame; this reader sees a change up to 0.3 s late).
        public static HashSet<Transform> NotTheBody(Transform body, IEnumerable<GameObject> held)
        {
            HashSet<Transform> except = new HashSet<Transform>();
            foreach (GameObject go in held) if (go != null && go.transform != body) except.Add(go.transform);
            int[] special = { HeldFxTrack.PlayerFlamesId, HeldFxTrack.LighterFlameId, HeldFxTrack.FirstLogId, HeldFxTrack.SecondLogId };
            for (int i = 0; i < special.Length; i++)
            {
                GameObject go = HeldFx.Special(special[i]);
                if (go != null) except.Add(go.transform);
            }
            Transform moves;
            GameObject book, open;
            if (MenuWatch.Books(out moves, out book, out open)) except.Add(book.transform);
            Camera[] cams = body.GetComponentsInChildren<Camera>(true);
            for (int i = 0; i < cams.Length; i++) if (cams[i].transform != body) except.Add(cams[i].transform);
            return except;
        }

        public static Mesh MeshOf(Renderer r)
        {
            SkinnedMeshRenderer s = r as SkinnedMeshRenderer;
            if (s != null) return s.sharedMesh;
            MeshFilter f = r.GetComponent<MeshFilter>();
            return f != null ? f.sharedMesh : null;
        }

        /// `t`'s place under `root` (null: not under it). Of several siblings with one name the
        /// second is "name#2", and so on: Transform.Find would only ever give the first.
        public static string Path(Transform root, Transform t)
        {
            string path = "";
            for (; t != null && t != root; t = t.parent)
            {
                int nth = 1;
                Transform parent = t.parent;
                for (int i = 0; parent != null && i < parent.childCount && parent.GetChild(i) != t; i++) if (parent.GetChild(i).name == t.name) nth++;
                string name = nth == 1 ? t.name : t.name + "#" + nth.ToString(CultureInfo.InvariantCulture);
                path = path.Length == 0 ? name : name + "/" + path;
            }
            return t == root ? path : null;
        }

        /// The transform at a Path; null = none.
        public static Transform Find(Transform root, string path)
        {
            if (path.Length == 0) return root;
            Transform at = root;
            string[] steps = path.Split('/');
            for (int s = 0; s < steps.Length && at != null; s++) at = Child(at, steps[s]);
            return at;
        }

        private static Transform Child(Transform parent, string step)
        {
            string name = step;
            int nth = 1, mark = step.LastIndexOf('#');
            if (mark > 0 && int.TryParse(step.Substring(mark + 1), NumberStyles.None, CultureInfo.InvariantCulture, out nth)) name = step.Substring(0, mark);
            else nth = 1;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform c = parent.GetChild(i);
                if (c.name == step) return c;
                if (c.name == name && --nth == 0) return c;
            }
            return null;
        }

        public static string NameOf(UnityEngine.Object o) { return o != null ? BodyLookTrack.CleanName(o.name) : ""; }

        public static string NamesOf(Material[] ms)
        {
            if (ms.Length == 1) return NameOf(ms[0]);
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < ms.Length; i++) { if (i > 0) sb.Append(','); sb.Append(NameOf(ms[i])); }
            return sb.ToString();
        }

        /// Fire changes these materials itself (Game/HeldFxCopy).
        public static bool Burns(Renderer r)
        {
            return (HeldFx.Cloth != null && r.GetComponent(HeldFx.Cloth) != null) || (HeldFx.Burnable != null && r.GetComponent(HeldFx.Burnable) != null);
        }
    }

    /// Reads the body's meshes on the recorder's 30 Hz tick, an eighth of them
    /// each time (all as a run starts), so a change is seen within 0.3 s. Names
    /// are read only when an object behind them changes; else nothing is
    /// allocated.
    public sealed class BodyLookReader
    {
        private const int Slices = 8;

        private sealed class Part
        {
            public string Key;
            public Renderer R;
            public MeshFilter Filter;
            public bool Held;
            public bool Shown;
            public Mesh Mesh;
            public Material First;
            public string MeshName = "", Materials = "";
            public float[] Skin;
        }

        private readonly ManualLogSource _log;
        private readonly BodyLookSample _sample = new BodyLookSample();
        private readonly List<Part> _body = new List<Part>();
        private readonly Dictionary<int, List<Part>> _heldParts = new Dictionary<int, List<Part>>();
        private readonly Dictionary<int, GameObject> _models = new Dictionary<int, GameObject>();
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private Transform _root;
        private int _slice, _lastFrame = -1000;
        private bool _failed;

        public BodyLookReader(ManualLogSource log) { _log = log; }

        /// Null when it cannot be read. `body` is player_BASE.
        public BodyLookSample Read(Transform body, int[] held, int count)
        {
            if (_failed && body == _root) return null;
            try
            {
                if (body != _root) Bind(body);
                bool all = Time.frameCount - _lastFrame > 30;   // a new run
                _lastFrame = Time.frameCount;
                _slice = (_slice + 1) % Slices;
                for (int i = 0; i < _body.Count; i++) if (all || i % Slices == _slice) Look(_body[i]);
                _sample.Clear();
                for (int i = 0; i < _body.Count; i++) Put(_body[i]);
                for (int i = 0; i < count; i++)
                {
                    List<Part> parts = held[i] >= 0 ? HeldParts(held[i]) : null;
                    for (int k = 0; parts != null && k < parts.Count; k++) { Look(parts[k]); Put(parts[k]); }
                }
                return _sample;
            }
            catch (Exception ex)
            {
                _failed = true;
                _root = body;
                _log.LogWarning("Body look: not recorded until the next load (" + ex.GetType().Name + " " + ex.Message + ").");
                return null;
            }
        }

        private void Bind(Transform body)
        {
            _root = body;
            _failed = false;
            _body.Clear();
            _heldParts.Clear();
            _lastFrame = -1000;
            HeldFx.LiveModels(_models);
            HashSet<Transform> except = BodyLook.NotTheBody(body, _models.Values);
            List<Renderer> meshes = BodyLook.MeshesOf(body, except);
            HashSet<string> seen = new HashSet<string>();
            for (int i = 0; i < meshes.Count; i++)
            {
                string path = BodyLook.Path(body, meshes[i].transform);
                if (path != null && seen.Add(path)) _body.Add(Make(meshes[i], BodyLookTrack.BodyId, path, false));
            }
        }

        /// Lists an item's parts before it is held; Forget: again when it next is.
        public void List(Transform body, int id) { if (body == _root && !_failed) HeldParts(id); }
        public void Forget(int id) { _heldParts.Remove(id); }

        private List<Part> HeldParts(int id)
        {
            List<Part> parts;
            if (_heldParts.TryGetValue(id, out parts)) return parts;
            GameObject root;
            _models.TryGetValue(id, out root);
            if (root != null)
            {
                parts = new List<Part>();
                HashSet<string> seen = new HashSet<string>();
                List<Transform> holders = HeldUpgrades.HoldersOf(root);
                Renderer[] all = root.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < all.Length; i++)
                {
                    if (!(all[i] is SkinnedMeshRenderer || all[i] is MeshRenderer) || BodyLook.Burns(all[i]) || HeldUpgrades.IsUpgrade(all[i].transform, holders)) continue;
                    string path = BodyLook.Path(root.transform, all[i].transform);
                    if (path != null && seen.Add(path)) parts.Add(Make(all[i], id, path, true));
                }
            }
            _heldParts[id] = parts;
            return parts;
        }

        private static Part Make(Renderer r, int id, string path, bool held)
        {
            Part p = new Part();
            p.Key = id.ToString(System.Globalization.CultureInfo.InvariantCulture) + "/" + path;
            p.R = r;
            p.Filter = r.GetComponent<MeshFilter>();
            p.Held = held;
            return p;
        }

        private void Put(Part p) { _sample.Add(p.Key, p.Shown, p.MeshName, p.Materials, p.Skin); }

        private void Look(Part p)
        {
            if (p.R == null) { p.Shown = false; return; }
            p.Shown = p.Held || (p.R.enabled && p.R.gameObject.activeInHierarchy);
            if (!p.Shown) return;
            if (!p.Held)
            {
                SkinnedMeshRenderer s = p.R as SkinnedMeshRenderer;
                Mesh mesh = s != null ? s.sharedMesh : p.Filter != null ? p.Filter.sharedMesh : null;
                if (mesh == null) { p.Shown = false; return; }
                if (!ReferenceEquals(mesh, p.Mesh)) { p.Mesh = mesh; p.MeshName = BodyLook.NameOf(mesh); p.First = null; }   // its materials again
            }
            Material first = p.R.sharedMaterial;
            if (!ReferenceEquals(first, p.First)) { p.First = first; p.Materials = BodyLook.NamesOf(p.R.sharedMaterials); }
            if (p.Held) return;
            p.R.GetPropertyBlock(_block);
            if (_block.isEmpty && p.Skin == null) return;
            if (p.Skin == null) p.Skin = new float[BodyLookTrack.SkinValues];
            for (int i = 0; i < BodyLook.Damage.Length; i++) p.Skin[i] = _block.GetFloat(BodyLook.Damage[i]);
            Vector4 c = _block.GetVector(BodyLook.Colour);
            p.Skin[4] = c.x; p.Skin[5] = c.y; p.Skin[6] = c.z;
        }
    }
}
