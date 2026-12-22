using System;
using System.Collections.Generic;
using System.Reflection;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The parts of the game's own inventory screen, counted the same way by
    // the recorder (Game/BagWatch) and by a replay's copy of it (T-1277).
    //
    // The screen is PlayerInventory._inventoryGO, models in the world that
    // LocalPlayer.InventoryCam looks at (IL). A part's number is made from the
    // names above it, so it is the same in every install; what the game
    // makes while playing ("<name>(Clone)") has none and does not count
    // among its siblings.
    // ------------------------------------------------------------------
    public static class BagTree
    {
        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static Func<object, GameObject> _go;   // read each frame the inventory is open
        private static GameObject None(object inventory) { return null; }

        public static GameObject Bag(object inventory)
        {
            if (inventory as UnityEngine.Object == null) return null;
            if (_go == null) _go = FastField.Instance<GameObject>(inventory.GetType().GetField("_inventoryGO", Inst)) ?? None;
            return _go(inventory);
        }

        /// Every renderer below `root` but particles, parents first, and its number (0 = made while playing).
        public static void Walk(Transform root, List<Renderer> parts, List<uint> paths)
        {
            Below(root, "", false, parts, paths);
        }

        private static void Below(Transform t, string path, bool made, List<Renderer> parts, List<uint> paths)
        {
            Dictionary<string, int> seen = null;
            for (int i = 0; i < t.childCount; i++)
            {
                Transform c = t.GetChild(i);
                string name = c.name;
                bool own = made || name.IndexOf("(Clone)", StringComparison.Ordinal) >= 0;
                string at = "";
                if (!own)
                {
                    if (seen == null) seen = new Dictionary<string, int>();
                    int n;
                    seen.TryGetValue(name, out n);
                    seen[name] = n + 1;
                    at = path + "/" + name + "#" + n;
                }
                Renderer r = c.GetComponent<Renderer>();
                if (r != null && !(r is ParticleSystemRenderer))
                {
                    parts.Add(r);
                    paths.Add(own ? 0u : BagTrack.PathHash(at));
                }
                Below(c, at, own, parts, paths);
            }
        }

        /// What carries its place: a skin hangs on its bones.
        public static Transform Carrier(Renderer r)
        {
            SkinnedMeshRenderer skin = r as SkinnedMeshRenderer;
            return skin != null && skin.rootBone != null ? skin.rootBone : r.transform;
        }

        public static Mesh MeshOf(Renderer r)
        {
            SkinnedMeshRenderer skin = r as SkinnedMeshRenderer;
            if (skin != null) return skin.sharedMesh;
            MeshFilter f = r.GetComponent<MeshFilter>();
            return f != null ? f.sharedMesh : null;
        }

        /// Two meshes of one name differ in their corners.
        public static string MeshName(Mesh m)
        {
            return m != null ? ActorSet.CleanName(m.name) + ":" + m.vertexCount : "";
        }
    }
}
