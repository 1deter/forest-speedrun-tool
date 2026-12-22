using System;
using System.Collections.Generic;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Dresses the copy of the player (Game/ArmsReplica) as the runner was
    // (Data/BodyLookTrack, T-1184). The copy is made of the WATCHER, clothes
    // and all; a run without the recording leaves it so.
    //
    // Meshes and materials are found by name: on the copy itself, else among
    // everything loaded (the clothing database keeps every garment's loaded).
    // A top moves with its own list of bones (CoopPlayerVariations.BoneGroups
    // by ClothingItem._boneGroup, IL), the only mesh that does.
    // ------------------------------------------------------------------
    public sealed class BodyLookCopy
    {
        private sealed class Part
        {
            public Renderer R;
            public bool Held;
            public int Now = -2, SkinNow = -2;
            // The watcher's.
            public bool WasShown;
            public Mesh WasMesh;
            public Material[] WasMaterials;
            public Transform[] WasBones;
            public MaterialPropertyBlock WasBlock;
        }

        private readonly ManualLogSource _log;
        private readonly FigureLook _look;
        private BodyLookTrack _track;
        private BodyLookTrack.Cursor _cursor;
        private readonly List<Part> _parts = new List<Part>();     // one per track part; null = not on this copy
        private readonly List<Renderer> _others = new List<Renderer>();   // the body's, never seen in the run
        private readonly List<bool> _othersWere = new List<bool>();
        private Mesh[] _meshes;          // by the track's names
        private Material[] _materials;
        private Transform[][] _bones;    // a top's, by the track's names; null = as they are
        private Transform _body;
        private Renderer _top;           // the copy's CoopPlayerVariations.Top: the one whose bones change
        private readonly List<GameObject> _switchedOn = new List<GameObject>();   // off on the watcher

        public BodyLookCopy(FigureLook look, ManualLogSource log) { _look = look; _log = log; }

        /// The run whose look is shown from here on; null = the watcher's own.
        /// Looks names up: a hitch, so not mid-replay.
        public void Use(BodyLookTrack track, Transform live, Transform body, IEnumerable<KeyValuePair<int, GameObject>> held)
        {
            if (ReferenceEquals(_track, track)) return;
            Clear();
            _track = track;
            _body = body;
            if (track == null || !track.HasAny) return;
            try { SetUp(track, live, body, held); }
            catch (Exception ex)
            {
                Clear();
                _track = track;
                if (_log != null) _log.LogWarning("Body look: the copy keeps the watcher's (" + ex.GetType().Name + " " + ex.Message + ").");
            }
        }

        private void SetUp(BodyLookTrack track, Transform live, Transform body, IEnumerable<KeyValuePair<int, GameObject>> held)
        {
            // The copy's own body meshes, by the places the live one's have.
            Dictionary<int, GameObject> models = new Dictionary<int, GameObject>();
            HeldFx.LiveModels(models);
            List<Renderer> meshes = BodyLook.MeshesOf(live, BodyLook.NotTheBody(live, models.Values));
            Dictionary<string, Renderer> byPath = new Dictionary<string, Renderer>();
            for (int i = 0; i < meshes.Count; i++)
            {
                string path = BodyLook.Path(live, meshes[i].transform);
                if (path == null || byPath.ContainsKey(path)) continue;
                Transform twin = BodyLook.Find(body, path);
                Renderer r = twin != null ? twin.GetComponent<Renderer>() : null;
                if (r != null) byPath[path] = r;
            }
            Dictionary<int, Transform> items = new Dictionary<int, Transform>();
            foreach (KeyValuePair<int, GameObject> kv in held) if (kv.Value != null) items[kv.Key] = kv.Value.transform;

            int missing = 0;
            string first = null;
            for (int i = 0; i < track.Parts.Count; i++)
            {
                int id;
                string path;
                Renderer r = null;
                if (HeldFxTrack.Split(track.Parts[i], out id, out path))
                {
                    if (id == BodyLookTrack.BodyId) { byPath.TryGetValue(path, out r); byPath.Remove(path); }
                    else
                    {
                        Transform item;
                        Transform at = items.TryGetValue(id, out item) ? BodyLook.Find(item, path) : null;
                        r = at != null ? at.GetComponent<Renderer>() : null;
                    }
                }
                if (r == null) { missing++; if (first == null) first = track.Parts[i]; _parts.Add(null); continue; }
                Part p = new Part();
                p.R = r;
                p.Held = id != BodyLookTrack.BodyId;
                p.WasShown = r.enabled;
                p.WasMesh = BodyLook.MeshOf(r);
                p.WasMaterials = r.sharedMaterials;
                p.WasBlock = _look.BlockOf(r);
                SkinnedMeshRenderer s = r as SkinnedMeshRenderer;
                if (s != null && !p.Held) p.WasBones = s.bones;
                _parts.Add(p);
            }
            foreach (KeyValuePair<string, Renderer> kv in byPath)
            {
                _others.Add(kv.Value);
                _othersWere.Add(kv.Value.enabled);
                kv.Value.enabled = false;
            }
            int unknown = FindAssets(track);
            _cursor = new BodyLookTrack.Cursor(track);
            if (_log != null)
                _log.LogInfo("Body look: " + track.Parts.Count + " parts, " + track.Keys.Count + " changes and " + track.Skin.Count + " skin changes in the run" +
                             (missing > 0 ? ", " + missing + " parts not on the copy (first: " + first + ")" : "") +
                             (unknown > 0 ? ", " + unknown + " meshes or materials not found" : "") + ".");
        }

        private int FindAssets(BodyLookTrack track)
        {
            bool[] isMesh = new bool[track.Names.Count], isMaterial = new bool[track.Names.Count];
            for (int i = 0; i < track.Keys.Count; i++)
            {
                BodyLookKey k = track.Keys[i];
                if (k.Mesh < 0) continue;
                isMesh[k.Mesh] = true;
                for (int m = 0; m < k.Materials.Length; m++) isMaterial[k.Materials[m]] = true;
            }
            Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
            Dictionary<string, Material> materials = new Dictionary<string, Material>();
            for (int i = 0; i < _parts.Count; i++)
            {
                if (_parts[i] == null) continue;
                if (_parts[i].WasMesh != null) meshes[BodyLook.NameOf(_parts[i].WasMesh)] = _parts[i].WasMesh;
                for (int m = 0; m < _parts[i].WasMaterials.Length; m++)
                    if (_parts[i].WasMaterials[m] != null) materials[BodyLook.NameOf(_parts[i].WasMaterials[m])] = _parts[i].WasMaterials[m];
            }
            _meshes = new Mesh[track.Names.Count];
            _materials = new Material[track.Names.Count];
            if (!Fill(track, isMesh, meshes, _meshes)) { Loaded(meshes); Fill(track, isMesh, meshes, _meshes); }
            if (!Fill(track, isMaterial, materials, _materials)) { Loaded(materials); Fill(track, isMaterial, materials, _materials); }
            int unknown = 0;
            for (int i = 0; i < track.Names.Count; i++)
                if (track.Names[i].Length > 0 && ((isMesh[i] && _meshes[i] == null) || (isMaterial[i] && _materials[i] == null))) unknown++;
            FindBones(track, isMesh);
            return unknown;
        }

        private static bool Fill<T>(BodyLookTrack track, bool[] wanted, Dictionary<string, T> from, T[] into) where T : UnityEngine.Object
        {
            bool all = true;
            for (int i = 0; i < wanted.Length; i++)
            {
                if (!wanted[i] || track.Names[i].Length == 0) continue;
                T found;
                if (from.TryGetValue(track.Names[i], out found)) into[i] = found; else all = false;
            }
            return all;
        }

        /// Everything of a kind in memory by name; a file's asset before one made at run time.
        /// About 25 ms: only as a replay or a comparison is set up, and only when the run wears
        /// something the watcher does not.
        private static void Loaded<T>(Dictionary<string, T> into) where T : UnityEngine.Object
        {
            UnityEngine.Object[] all = Resources.FindObjectsOfTypeAll(typeof(T));
            for (int i = 0; i < all.Length; i++)
            {
                T o = all[i] as T;
                if (o == null) continue;
                string name = BodyLook.NameOf(o);
                if (!into.ContainsKey(name) || (o.GetInstanceID() > 0 && into[name].GetInstanceID() < 0)) into[name] = o;
            }
        }

        // A top's bones, by its mesh; hats and trousers keep theirs (IL).
        private void FindBones(BodyLookTrack track, bool[] isMesh)
        {
            _bones = new Transform[track.Names.Count][];
            Transform live = LiveBody();
            Type type = GameBridge.FindGameType("CoopPlayerVariations");
            Component variations = live == null || type == null || live.parent == null ? null : live.parent.GetComponent(type);
            System.Collections.IList groups = HeldFx.Field<System.Collections.IList>(variations, "BoneGroups");
            Array items = WorldEvents.ClothingItems();
            Renderer top = HeldFx.Field<Renderer>(variations, "Top");
            string topPath = top == null ? null : BodyLook.Path(live, top.transform);
            Transform twin = string.IsNullOrEmpty(topPath) ? null : BodyLook.Find(_body, topPath);
            _top = twin != null ? twin.GetComponent<Renderer>() : null;
            if (groups == null || items == null || _top == null) { if (_log != null) _log.LogWarning("Body look: the clothes' bones were not found; another top may sit wrong."); return; }
            for (int i = 0; i < items.Length; i++)
            {
                object item = items.GetValue(i);
                if (item == null) continue;
                Array lods = HeldFx.Field<Array>(item, "_meshLods");
                string mesh = lods != null && lods.Length > 0 ? BodyLook.NameOf(lods.GetValue(0) as UnityEngine.Object) : "";
                int name = mesh.Length == 0 ? -1 : track.Names.IndexOf(mesh);
                if (name < 0 || !isMesh[name] || _bones[name] != null) continue;
                System.Reflection.FieldInfo f = item.GetType().GetField("_boneGroup", HeldFx.Any);
                int group = f == null ? -1 : Convert.ToInt32(f.GetValue(item));
                Transform[] bones = group >= 0 && group < groups.Count ? HeldFx.Field<Transform[]>(groups[group], "Bones") : null;
                if (bones == null) continue;
                Transform[] mine = new Transform[bones.Length];
                for (int b = 0; b < bones.Length; b++)
                {
                    string path = bones[b] != null ? HeldFx.Path(live, bones[b]) : null;
                    mine[b] = path == null ? null : path.Length == 0 ? _body : _body.Find(path);
                }
                _bones[name] = mine;
            }
        }

        private static Transform LiveBody()
        {
            Animator live = AnimReader.PlayerAnimator();
            return live != null ? live.transform : null;
        }

        // --- every frame ----------------------------------------------------------------

        public void Show(float t)
        {
            if (_cursor == null || !_cursor.MoveTo(t)) return;
            for (int i = 0; i < _parts.Count; i++)
            {
                Part p = _parts[i];
                if (p == null || p.R == null || (p.Now == _cursor.Key[i] && p.SkinNow == _cursor.Skin[i])) continue;
                if (p.Now != _cursor.Key[i])
                {
                    p.Now = _cursor.Key[i];
                    if (p.Now < 0 || _track.Keys[p.Now].Mesh < 0) { if (!p.Held) p.R.enabled = false; }
                    else Dress(p, _track.Keys[p.Now]);
                }
                p.SkinNow = _cursor.Skin[i];
                if (!p.Held) _look.Restyle(p.R, Skinned(p, p.SkinNow < 0 ? null : _track.Skin[p.SkinNow].Values));
                else _look.Restyle(p.R, p.WasBlock);
            }
        }

        private void Dress(Part p, BodyLookKey k)
        {
            if (!p.Held)
            {
                SkinnedMeshRenderer s = p.R as SkinnedMeshRenderer;
                Mesh mesh = _meshes[k.Mesh];
                if (mesh != null && s != null && s.sharedMesh != mesh)
                {
                    s.sharedMesh = mesh;
                    if (ReferenceEquals(p.R, _top)) s.bones = _bones[k.Mesh] ?? p.WasBones;
                }
                else if (mesh != null && s == null)
                {
                    MeshFilter f = p.R.GetComponent<MeshFilter>();
                    if (f != null) f.sharedMesh = mesh;
                }
                // Its object may be one the watcher has switched off (an armour piece).
                for (Transform t = p.R.transform; t != null && t != _body; t = t.parent)
                {
                    if (t.gameObject.activeSelf) continue;
                    t.gameObject.SetActive(true);
                    if (!_switchedOn.Contains(t.gameObject)) _switchedOn.Add(t.gameObject);
                }
                p.R.enabled = true;
                if (mesh == null) return;   // not in this game: what it has stays, its own materials too
            }
            Material[] ms = new Material[k.Materials.Length];
            for (int i = 0; i < ms.Length; i++)
            {
                ms[i] = _materials[k.Materials[i]];
                if (ms[i] == null) return;   // not in this game: what it has stays
            }
            if (ms.Length > 0) p.R.sharedMaterials = ms;
        }

        /// The part's own block with the run's wounds and colour, none of the watcher's.
        private MaterialPropertyBlock Skinned(Part p, float[] skin)
        {
            if (skin == null && p.WasBlock == null) return null;
            // A copy of the block: only through a renderer in this Unity.
            p.R.SetPropertyBlock(p.WasBlock);
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            p.R.GetPropertyBlock(block);
            for (int i = 0; i < BodyLook.Damage.Length; i++) block.SetFloat(BodyLook.Damage[i], skin != null ? skin[i] : 0f);
            if (skin != null && skin[4] + skin[5] + skin[6] > 0f) FigureLook.SetShaderColour(block, new Vector4(skin[4], skin[5], skin[6], 1f));
            else
            {
                // None in the run: the material's own, not the watcher's cold skin. A block cannot forget one.
                Vector4 own = block.GetVector(BodyLook.Colour);
                if (own.x + own.y + own.z > 0f && FigureLook.MaterialColour(p.R, out own)) FigureLook.SetShaderColour(block, own);
            }
            return block;
        }

        /// The watcher's look back.
        private void Clear()
        {
            for (int i = 0; i < _parts.Count; i++)
            {
                Part p = _parts[i];
                if (p == null || p.R == null) continue;
                SkinnedMeshRenderer s = p.R as SkinnedMeshRenderer;
                if (!p.Held)
                {
                    MeshFilter f = s == null ? p.R.GetComponent<MeshFilter>() : null;
                    if (f != null) f.sharedMesh = p.WasMesh;
                    if (s != null) { s.sharedMesh = p.WasMesh; if (ReferenceEquals(p.R, _top)) s.bones = p.WasBones; }
                    p.R.enabled = p.WasShown;
                }
                p.R.sharedMaterials = p.WasMaterials;
                _look.Restyle(p.R, p.WasBlock);
            }
            for (int i = 0; i < _others.Count; i++) if (_others[i] != null) _others[i].enabled = _othersWere[i];
            for (int i = 0; i < _switchedOn.Count; i++) if (_switchedOn[i] != null) _switchedOn[i].SetActive(false);
            _parts.Clear();
            _others.Clear();
            _othersWere.Clear();
            _switchedOn.Clear();
            _top = null;
            _cursor = null;
            _track = null;
        }

        public void Destroy()
        {
            _parts.Clear();
            _others.Clear();
            _othersWere.Clear();
            _switchedOn.Clear();
            _top = null;
            _cursor = null;
            _track = null;
        }
    }
}
