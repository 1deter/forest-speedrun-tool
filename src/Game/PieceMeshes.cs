using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace ForestOverlay.Game
{
    /// Mesh name -> the game's mesh and materials, over everything the game
    /// builds with: the finished buildings and the log prefabs their scripts
    /// hold. Read once per loaded game, when a replay first needs it.
    public static class PieceMeshes
    {
        public sealed class Entry
        {
            public Mesh Mesh;
            public Material[] Materials;
        }

        private static Dictionary<string, Entry> _index;
        private static object _indexFor;
        private static readonly Dictionary<Type, List<FieldInfo>> Fields = new Dictionary<Type, List<FieldInfo>>();

        /// Null while no game is loaded.
        public static Dictionary<string, Entry> Index()
        {
            object prefabs = BuildingPrefabs.Instance();
            if (prefabs == null) return null;
            if (_index != null && ReferenceEquals(_indexFor, prefabs)) return _index;
            Dictionary<string, Entry> index = new Dictionary<string, Entry>();
            HashSet<int> seen = new HashSet<int>();
            Queue<GameObject> next = new Queue<GameObject>();

            // The finished ones first: the first mesh of a name wins, and a
            // blueprint's has the blueprint's material.
            List<GameObject> built = new List<GameObject>(), ghosts = new List<GameObject>();
            BuildingPrefabs.All(built, ghosts);
            for (int i = 0; i < built.Count; i++) next.Enqueue(built[i]);
            Walk(next, seen, index);
            List<GameObject> late = new List<GameObject>();
            List<FieldInfo> own = FieldsOf(prefabs.GetType());
            for (int i = 0; i < own.Count; i++)
            {
                List<GameObject> into = own[i].Name.IndexOf("Ghost", StringComparison.Ordinal) >= 0 ? late : null;
                Gather(own[i].GetValue(prefabs), into, next);
            }
            Walk(next, seen, index);
            for (int i = 0; i < late.Count; i++) next.Enqueue(late[i]);
            for (int i = 0; i < ghosts.Count; i++) next.Enqueue(ghosts[i]);
            Walk(next, seen, index);
            _index = index;
            _indexFor = prefabs;
            return index;
        }

        private static void Walk(Queue<GameObject> next, HashSet<int> seen, Dictionary<string, Entry> index)
        {
            while (next.Count > 0)
            {
                GameObject go = next.Dequeue();
                if (go == null || !seen.Add(go.GetInstanceID())) continue;
                MeshFilter[] fs = go.GetComponentsInChildren<MeshFilter>(true);
                for (int i = 0; i < fs.Length; i++)
                {
                    if (fs[i].sharedMesh == null) continue;
                    string name = fs[i].sharedMesh.name;
                    MeshRenderer r = fs[i].GetComponent<MeshRenderer>();
                    if (r == null || string.IsNullOrEmpty(name) || index.ContainsKey(name)) continue;
                    Material[] mats = r.sharedMaterials;
                    if (mats.Length == 0 || mats[0] == null) continue;
                    Entry e = new Entry();
                    e.Mesh = fs[i].sharedMesh;
                    e.Materials = mats;
                    index[name] = e;
                }
                MonoBehaviour[] ms = go.GetComponentsInChildren<MonoBehaviour>(true);
                for (int i = 0; i < ms.Length; i++)
                {
                    if (ms[i] == null) continue;
                    Type t = ms[i].GetType();
                    if (t.Namespace == null || !t.Namespace.StartsWith("TheForest.Buildings", StringComparison.Ordinal)) continue;
                    List<FieldInfo> f = FieldsOf(t);
                    for (int k = 0; k < f.Count; k++) Gather(f[k].GetValue(ms[i]), null, next);
                }
            }
        }

        /// The prefabs a field holds: into `list`, or the queue without one.
        private static void Gather(object value, List<GameObject> list, Queue<GameObject> next)
        {
            Array many = value as Array;
            if (many != null)
            {
                for (int i = 0; i < many.Length; i++) Gather(many.GetValue(i), list, next);
                return;
            }
            GameObject g = value as GameObject;
            Component c = value as Component;
            if (g == null && c != null) g = c.gameObject;
            if (g == null) return;
            if (list != null) list.Add(g); else next.Enqueue(g);
        }

        // The fields that can hold a prefab, base classes included.
        private static List<FieldInfo> FieldsOf(Type t)
        {
            List<FieldInfo> found;
            if (Fields.TryGetValue(t, out found)) return found;
            found = new List<FieldInfo>();
            for (Type b = t; b != null && b != typeof(MonoBehaviour) && b != typeof(object); b = b.BaseType)
            {
                FieldInfo[] fs = b.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                for (int i = 0; i < fs.Length; i++)
                {
                    Type ft = fs[i].FieldType.IsArray ? fs[i].FieldType.GetElementType() : fs[i].FieldType;
                    if (typeof(GameObject).IsAssignableFrom(ft) || typeof(Component).IsAssignableFrom(ft)) found.Add(fs[i]);
                }
            }
            Fields[t] = found;
            return found;
        }
    }
}
