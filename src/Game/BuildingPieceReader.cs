using System;
using System.Collections.Generic;
using System.Reflection;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Walls, fences, floors, roofs, stairs, docks, foundations: the game
    // lays their logs out from the points the player set, each a copy of a
    // log prefab, so no model of them exists (T-0972). Read here into a run's
    // record (Read), and found again for its replay by the meshes' names
    // (PieceMeshes).
    //
    // IL (2026-12-22, TheForest.Buildings.Creation): the *Architect classes
    // make them in CreateStructure(bool isRepair), one frame after the
    // finished building was made; at its return the logs are under the
    // building's own transform (stairs, docks: a moment later, BuildWatch). Logs are stretched and some are children of
    // others, so a piece is read from its matrix, not from its transform's
    // own numbers. No log's mesh is ever replaced; finished ones keep their
    // prefab's material.
    // ------------------------------------------------------------------
    public static class BuildingPieceReader
    {
        /// Classes whose blueprint is a single object: its logs come under it
        /// within two frames of placing.
        public static readonly string[] Single =
        {
            "FloorArchitect", "RoofArchitect", "FoundationArchitect", "StairsArchitect", "StairsArchitect2", "DockArchitect",
            "CoasterArchitect", "CraneArchitect", "GardenArchitect", "BridgeArchitect", "RaftArchitect", "ZiplineArchitect",
        };

        /// One piece of a wall, fence or path: the wall's blueprint is split
        /// into these when it is placed.
        public static readonly string[] WallPieces =
        {
            "WallChunkArchitect", "BoneFenceChunkArchitect", "RockFenceChunkArchitect", "RockPathChunkArchitect", "SmallWallChunkArchitect",
            "StickFenceChunkArchitect", "WallDefensiveChunkArchitect", "WallDefensiveGateArchitect",
        };

        public const string Namespace = "TheForest.Buildings.Creation.";

        /// Every mesh shown under `root`, in the frame of `p` / `rotation`.
        /// False (and nothing in `into`) when there is none or too many.
        public static bool Read(Transform root, Vector3 p, Quaternion rotation, BuildingPieces into)
        {
            into.Clear();
            Matrix4x4 toLocal = Matrix4x4.TRS(p, rotation, Vector3.one).inverse;
            HashSet<Renderer> far = FarLevels(root.gameObject);
            MeshRenderer[] rs = root.GetComponentsInChildren<MeshRenderer>(false);
            for (int i = 0; i < rs.Length; i++)
            {
                if (!rs[i].enabled || far.Contains(rs[i])) continue;
                MeshFilter f = rs[i].GetComponent<MeshFilter>();
                if (f == null || f.sharedMesh == null || Marker(rs[i].transform, root)) continue;
                Matrix4x4 m = toLocal * rs[i].transform.localToWorldMatrix;
                Vector3 x = m.GetColumn(0), y = m.GetColumn(1), z = m.GetColumn(2);
                Vector3 s = new Vector3(x.magnitude, y.magnitude, z.magnitude);
                if (s.x < 0.0001f || s.y < 0.0001f || s.z < 0.0001f) continue;
                if (Vector3.Dot(Vector3.Cross(y, z), x) < 0f) s.x = -s.x;   // mirrored
                if (into.Add(f.sharedMesh.name, m.GetColumn(3), Quaternion.LookRotation(z, y).eulerAngles, s)) continue;
                if (into.Items.Count >= BuildingPieces.Max) { into.Clear(); return false; }
            }
            return into.Items.Count > 0;
        }

        /// What a LODGroup shows from afar only: a copy keeps the full detail.
        public static HashSet<Renderer> FarLevels(GameObject go)
        {
            HashSet<Renderer> far = new HashSet<Renderer>();
            LODGroup[] groups = go.GetComponentsInChildren<LODGroup>(true);
            for (int g = 0; g < groups.Length; g++)
            {
                LOD[] lods = groups[g].GetLODs();
                for (int l = 1; l < lods.Length; l++)
                    for (int r = 0; r < lods[l].renderers.Length; r++)
                    {
                        Renderer one = lods[l].renderers[r];
                        if (one != null && Array.IndexOf(lods[0].renderers, one) < 0) far.Add(one);
                    }
            }
            return far;
        }

        // A blueprint's own markers: the ring to build at, "last built here".
        private static bool Marker(Transform t, Transform root)
        {
            for (; t != null && t != root; t = t.parent)
                if (t.name == "Trigger" || t.name == "LastBuiltLocation") return true;
            return false;
        }
    }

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
