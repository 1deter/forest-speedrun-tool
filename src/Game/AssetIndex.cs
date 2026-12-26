using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The game's own meshes and materials by the names a run keeps
    // (Data/HungState, Data/SceneSet). One search each when it is made (about
    // as long as a replay's start can take, never while one plays); let go of it after.
    // ------------------------------------------------------------------
    internal sealed class AssetIndex
    {
        private readonly Dictionary<string, List<Mesh>> _meshes = new Dictionary<string, List<Mesh>>();
        private readonly Dictionary<string, Material> _materials = new Dictionary<string, Material>();

        /// What was asked for and is not in this game, each once.
        public readonly HashSet<string> Missing = new HashSet<string>();

        public AssetIndex()
        {
            Object[] all = Resources.FindObjectsOfTypeAll(typeof(Mesh));
            for (int i = 0; i < all.Length; i++)
            {
                Mesh m = (Mesh)all[i];
                string key = KeyOf(HungState.Name(m.name), m.vertexCount);
                List<Mesh> same;
                if (!_meshes.TryGetValue(key, out same)) _meshes[key] = same = new List<Mesh>(1);
                same.Add(m);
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

        public Mesh MeshOf(string name, int vertices)
        {
            List<Mesh> same;
            if (_meshes.TryGetValue(KeyOf(name, vertices), out same)) return same[0];
            Missing.Add(name);
            return null;
        }

        /// Of several with one name ("default") the one of that size.
        public Mesh MeshOf(string name, int vertices, Vector3 size)
        {
            List<Mesh> same;
            if (!_meshes.TryGetValue(KeyOf(name, vertices), out same)) { Missing.Add(name); return null; }
            Mesh best = same[0];
            float off = float.MaxValue;
            for (int i = 0; i < same.Count && off > 0.000001f; i++)
            {
                float d = (same[i].bounds.size - size).sqrMagnitude;
                if (d >= off) continue;
                off = d;
                best = same[i];
            }
            return best;
        }

        private List<ParticleSystem> _foams;
        private Object[] _particles;

        /// A raft's or houseboat's own particles of that name: from the prefabs the game builds with, else, by a
        /// search, any that are loaded; null when there are none.
        public ParticleSystem FoamOf(string name)
        {
            if (_foams == null)
            {
                _foams = new List<ParticleSystem>();
                List<GameObject> built = new List<GameObject>();
                BuildingPrefabs.All(built, new List<GameObject>());
                for (int i = 0; i < built.Count; i++) if (SceneWatch.IsFloating(built[i].name)) _foams.AddRange(built[i].GetComponentsInChildren<ParticleSystem>(true));
            }
            for (int i = 0; i < _foams.Count; i++) if (HungState.Name(_foams[i].name) == name) return _foams[i];
            if (_particles == null) _particles = Resources.FindObjectsOfTypeAll(typeof(ParticleSystem));
            ParticleSystem best = null;
            for (int i = 0; i < _particles.Length; i++)
            {
                ParticleSystem p = (ParticleSystem)_particles[i];
                // Not a copy of the replay before, on its way out.
                if (HungState.Name(p.name) != name || p.transform.root.name.StartsWith("ForestOverlay", System.StringComparison.Ordinal)) continue;
                best = p;
                if (!p.gameObject.scene.IsValid()) break;
            }
            if (best == null) Missing.Add(name);
            return best;
        }

        /// Null when one of them is not here.
        public Material[] Worn(string[] names)
        {
            Material[] worn = new Material[names.Length];
            bool all = worn.Length > 0;
            for (int k = 0; k < worn.Length; k++)
                if (!_materials.TryGetValue(names[k], out worn[k])) { Missing.Add(names[k]); all = false; }
            return all ? worn : null;
        }

        public string Names()
        {
            string[] names = new string[Missing.Count];
            Missing.CopyTo(names);
            return string.Join(", ", names);
        }
    }
}
