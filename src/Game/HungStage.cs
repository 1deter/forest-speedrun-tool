using System;
using System.Collections.Generic;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // What hung on a rack and grew in a garden, in a replay (T-1583): drawn
    // from the run alone, from its first second to its last, and what the
    // watcher's own rack or garden has there is not drawn meanwhile. A
    // picture only: no item is moved, no slot is told.
    // ------------------------------------------------------------------
    internal sealed class HungStage
    {
        private const float LookEvery = 0.5f;
        private const float Reach = 0.3f, Near = 80f;   // as PartStage finds an owner again

        private sealed class Hung
        {
            public PartTrack Track;
            public Component Owner;        // the watcher's; null when it is not here
            public Type Kind;
            public string Name;            // the owner's
            public string Member;
            public List<GameObject> Holds; // kept while they can't change
            public readonly List<Renderer> Off = new List<Renderer>();
            public readonly Dictionary<string, GameObject> Models = new Dictionary<string, GameObject>();
            public GameObject Shown;
            public bool Again;             // one stood there before it in the run: nothing of it is known until its first moment
            public float LookNext;
        }

        private readonly ManualLogSource _log;
        private readonly List<Hung> _all = new List<Hung>();
        private readonly List<Renderer> _drawn = new List<Renderer>();
        private readonly List<HungPiece> _pieces = new List<HungPiece>();
        private readonly Collider[] _hits = new Collider[64];
        private float _last;
        private Dictionary<string, Mesh> _meshes;
        private Dictionary<string, Material> _materials;

        public HungStage(ManualLogSource log) { _log = log; }

        public int Count { get { return _all.Count; } }

        public void Add(PartTrack track, Type kind, Component owner, string member)
        {
            Hung h = new Hung();
            h.Track = track;
            h.Owner = owner;
            h.Kind = kind;
            h.Name = PropSet.KindOf(track.Path.Substring(track.Path.LastIndexOf('/') + 1));
            h.Member = member;
            for (int i = 0; i < _all.Count; i++)
                h.Again |= _all[i].Track.Owner == track.Owner && _all[i].Track.Key == track.Key && (_all[i].Track.P - track.P).sqrMagnitude < 0.0025f;
            _all.Add(h);
        }

        /// Every model of the run, made before it plays. The watcher's own are hidden from here on:
        /// a stand-in copied from a live raft must not have them.
        public void Make()
        {
            if (_all.Count == 0) return;
            HashSet<string> missing = new HashSet<string>();
            Look();
            for (int i = 0; i < _all.Count; i++)
            {
                KeyList<ClipKey> keys = _all[i].Track.Clips;
                for (int k = 0; k < keys.Count; k++)
                    if (keys[k].State.Length > 0 && !_all[i].Models.ContainsKey(keys[k].State)) _all[i].Models[keys[k].State] = ModelOf(_all[i].Track, keys[k].State, missing);
            }
            _meshes = null;
            _materials = null;
            for (int i = 0; i < _all.Count; i++) HideLive(_all[i]);
            if (missing.Count == 0) return;
            string[] names = new string[missing.Count];
            missing.CopyTo(names);
            _log.LogWarning("Replay parts: not shown on a rack or in a garden, not in this game: " + string.Join(", ", names) + ".");
        }

        // One search each a replay, before it plays.
        private void Look()
        {
            _meshes = new Dictionary<string, Mesh>();
            _materials = new Dictionary<string, Material>();
            UnityEngine.Object[] all = Resources.FindObjectsOfTypeAll(typeof(Mesh));
            for (int i = 0; i < all.Length; i++)
            {
                Mesh m = (Mesh)all[i];
                string key = KeyOf(HungState.Name(m.name), m.vertexCount);
                if (!_meshes.ContainsKey(key)) _meshes[key] = m;
            }
            all = Resources.FindObjectsOfTypeAll(typeof(Material));
            for (int i = 0; i < all.Length; i++)
            {
                string full = all[i].name, name = HungState.Name(full);
                // The game's own before a script's copy of it.
                if (!_materials.ContainsKey(name) || full == name) _materials[name] = (Material)all[i];
            }
        }

        private static string KeyOf(string mesh, int vertices) { return mesh + "," + vertices.ToString(System.Globalization.CultureInfo.InvariantCulture); }

        private GameObject ModelOf(PartTrack track, string state, HashSet<string> missing)
        {
            HungState.Read(state, _pieces);
            GameObject holder = new GameObject("ForestOverlay_Hung");
            holder.SetActive(false);
            for (int i = 0; i < _pieces.Count; i++)
            {
                HungPiece p = _pieces[i];
                Mesh mesh;
                if (!_meshes.TryGetValue(KeyOf(p.Mesh, p.Vertices), out mesh)) { missing.Add(p.Mesh); continue; }
                Material[] worn = new Material[p.Materials.Length];
                bool dressed = worn.Length > 0;
                for (int k = 0; k < worn.Length; k++)
                    if (!_materials.TryGetValue(p.Materials[k], out worn[k])) { missing.Add(p.Materials[k]); dressed = false; }
                if (!dressed) continue;
                GameObject g = new GameObject(p.Mesh);
                g.transform.SetParent(holder.transform, false);
                g.transform.localPosition = p.P;
                g.transform.localRotation = Quaternion.Euler(p.Euler);
                g.transform.localScale = p.Scale;
                if (p.Bones == null) g.AddComponent<MeshFilter>().sharedMesh = mesh;
                Renderer r = p.Bones == null ? g.AddComponent<MeshRenderer>() : null;
                if (r == null) r = Boned(g, holder.transform, mesh, p.Bones);
                r.sharedMaterials = worn;
                // As it was: one on a layer the world's camera leaves out is not seen here either.
                g.layer = p.Layer;
                if (p.Shadow) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            }
            Turn turn = track.R;
            holder.transform.position = track.P;
            holder.transform.rotation = new Quaternion(turn.X, turn.Y, turn.Z, turn.W);
            return holder;
        }

        // Drawn from its bones, each where the run had it.
        private static Renderer Boned(GameObject g, Transform holder, Mesh mesh, HungBone[] bones)
        {
            Transform[] all = new Transform[bones.Length];
            for (int i = 0; i < all.Length; i++)
            {
                all[i] = new GameObject("Bone").transform;
                all[i].SetParent(holder, false);
                all[i].localPosition = bones[i].P;
                all[i].localRotation = Quaternion.Euler(bones[i].Euler);
                all[i].localScale = bones[i].Scale;
            }
            SkinnedMeshRenderer r = g.AddComponent<SkinnedMeshRenderer>();
            r.sharedMesh = mesh;
            r.bones = all;
            r.rootBone = all[0];
            r.updateWhenOffscreen = true;   // its box is worked out from the bones
            return r;
        }

        public void Show(float t, Vector3 eye)
        {
            // After a jump others have drawn again what they had hidden.
            bool jump = t < _last || t > _last + 1f;
            _last = t;
            for (int i = 0; i < _all.Count; i++)
            {
                Hung h = _all[i];
                if (jump) h.LookNext = 0f;
                if (h.Owner == null) Find(h, eye);
                HideLive(h);
                GameObject now = null;
                string state;
                float at;
                // Before its first moment it was as that moment found it; once its rack is gone there is nothing.
                if (t < h.Track.Until && (!h.Again || t >= h.Track.From) && h.Track.ClipAt(Mathf.Max(t, h.Track.Clips[0].T), out state, out at) && state.Length > 0) h.Models.TryGetValue(state, out now);
                if (ReferenceEquals(now, h.Shown)) continue;
                if (h.Shown != null) h.Shown.SetActive(false);
                if (now != null) now.SetActive(true);
                h.Shown = now;
            }
        }

        // Its cave came in since, or came in anew.
        private void Find(Hung h, Vector3 eye)
        {
            if (Time.realtimeSinceStartup < h.LookNext || (h.Track.P - eye).sqrMagnitude > Near * Near) return;
            h.LookNext = Time.realtimeSinceStartup + LookEvery;
            int hits = Physics.OverlapSphereNonAlloc(h.Track.P, 2.5f, _hits, ~0, QueryTriggerInteraction.Collide);
            float best = Reach * Reach;
            for (int i = 0; i < hits; i++)
            {
                Component c = _hits[i].GetComponentInParent(h.Kind);
                if (c == null || PropSet.KindOf(c.name) != h.Name) continue;
                float d = (c.transform.position - h.Track.P).sqrMagnitude;
                if (d < best) { best = d; h.Owner = c; }
            }
            h.Holds = null;
            if (h.Owner != null) h.LookNext = 0f;
        }

        private void HideLive(Hung h)
        {
            for (int k = 0; k < h.Off.Count; k++) if (h.Off[k] != null && h.Off[k].enabled) h.Off[k].enabled = false;
            if (h.Owner == null || Time.realtimeSinceStartup < h.LookNext) return;
            h.LookNext = Time.realtimeSinceStartup + LookEvery;
            List<GameObject> holds = HungReader.HoldsOf(h.Owner, h.Member, ref h.Holds);
            for (int i = 0; i < holds.Count; i++)
            {
                if (holds[i] == null) continue;
                holds[i].GetComponentsInChildren<Renderer>(false, _drawn);
                for (int k = 0; k < _drawn.Count; k++)
                    if (_drawn[k].enabled) { _drawn[k].enabled = false; h.Off.Add(_drawn[k]); }
            }
            _drawn.Clear();
        }

        /// The watcher's own is seen again, every model gone.
        public void Clear()
        {
            for (int i = 0; i < _all.Count; i++)
            {
                for (int k = 0; k < _all[i].Off.Count; k++) if (_all[i].Off[k] != null) _all[i].Off[k].enabled = true;
                foreach (GameObject g in _all[i].Models.Values) if (g != null) UnityEngine.Object.Destroy(g);
            }
            _all.Clear();
        }
    }
}
