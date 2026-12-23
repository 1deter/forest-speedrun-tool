using System;
using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // What hangs on a rack or grows in a garden (T-1583): everything drawn
    // below the objects a member holds, read into a run (Data/HungState).
    // Stamp is asked ten times a second beside one (the member's look-up makes a
    // little garbage each time); the text is made when it says something else.
    // ------------------------------------------------------------------
    public static class HungReader
    {
        private static readonly List<GameObject> Holds = new List<GameObject>();
        private static readonly List<GameObject> More = new List<GameObject>();
        private static readonly List<Renderer> Drawn = new List<Renderer>();
        private static readonly HashSet<Renderer> Once = new HashSet<Renderer>();
        private static readonly List<HungPiece> Pieces = new List<HungPiece>();

        /// The objects that hold what hangs there. `known`: those found before, null at
        /// first; the ones reached by a path (the slots of a rack) stay the same.
        public static List<GameObject> HoldsOf(Component owner, string member, ref List<GameObject> known)
        {
            if (known != null) return known;
            Holds.Clear();
            int and;
            for (int from = 0; from < member.Length; from = and + 1)
            {
                and = member.IndexOf('&', from);
                if (and < 0) and = member.Length;
                PartTable.Objects(owner, from == 0 && and == member.Length ? member : member.Substring(from, and - from), More);
                Holds.AddRange(More);
            }
            More.Clear();
            if (member.IndexOf('/') < 0) return Holds;
            return known = new List<GameObject>(Holds);
        }

        /// What is drawn below one. Unity looks at the object it is asked on even when that is
        /// switched off (each piece of armour a mannequin can wear has its own), so that is asked first.
        public static void DrawnBelow(GameObject hold, List<Renderer> into)
        {
            into.Clear();
            if (hold != null && hold.activeInHierarchy) hold.GetComponentsInChildren<Renderer>(false, into);
        }

        // A mesh drawn from its bones is where they are; its own transform can be anywhere.
        private static Vector3 PlaceOf(Renderer r) { return r is SkinnedMeshRenderer ? r.bounds.center : r.transform.position; }

        /// `what`: which renderers with which materials; `where`: their places and sizes.
        public static void Stamp(Component owner, string member, ref List<GameObject> known, out int what, out int where)
        {
            what = where = 17;
            List<GameObject> holds = HoldsOf(owner, member, ref known);
            for (int i = 0; i < holds.Count; i++)
            {
                DrawnBelow(holds[i], Drawn);
                for (int k = 0; k < Drawn.Count; k++)
                {
                    if (!Drawn[k].enabled) continue;
                    Transform at = Drawn[k].transform;
                    Material m = Drawn[k].sharedMaterial;
                    unchecked
                    {
                        what = (what * 31 + Drawn[k].GetInstanceID()) * 31 + (m != null ? m.GetInstanceID() : 0);
                        Vector3 p = PlaceOf(Drawn[k]);
                        where = ((where * 31 + Mathf.RoundToInt(p.x * 20f)) * 31 + Mathf.RoundToInt(p.y * 20f)) * 31 + Mathf.RoundToInt(p.z * 20f);
                        where = where * 31 + Mathf.RoundToInt(at.lossyScale.y * 50f);
                    }
                }
            }
            Drawn.Clear();
            Holds.Clear();
        }

        public static string State(Component owner, string member, ref List<GameObject> known, Vector3 p, Quaternion rotation)
        {
            Pieces.Clear();
            Matrix4x4 toLocal = Matrix4x4.TRS(p, rotation, Vector3.one).inverse;
            Once.Clear();
            List<GameObject> holds = HoldsOf(owner, member, ref known);
            for (int i = 0; i < holds.Count; i++)
            {
                if (holds[i] == null || !holds[i].activeInHierarchy) continue;
                HashSet<Renderer> far = FarLevels(holds[i]);
                DrawnBelow(holds[i], Drawn);
                for (int k = 0; k < Drawn.Count; k++)
                {
                    Renderer r = Drawn[k];
                    if (!r.enabled || far.Contains(r) || !Once.Add(r)) continue;
                    SkinnedMeshRenderer skinned = r as SkinnedMeshRenderer;
                    MeshFilter f = skinned == null ? r.GetComponent<MeshFilter>() : null;
                    Mesh mesh = skinned != null ? skinned.sharedMesh : f != null ? f.sharedMesh : null;
                    HungPiece one = new HungPiece();
                    Transform[] bones = skinned != null ? skinned.bones : null;
                    if (mesh == null) continue;
                    if (bones != null && bones.Length > 0)
                    {
                        one.Bones = BonesOf(bones, toLocal);
                        if (one.Bones == null) continue;
                        one.P = one.Bones[0].P;
                        one.Euler = one.Bones[0].Euler;
                        one.Scale = one.Bones[0].Scale;
                    }
                    else if (!Local(toLocal * r.transform.localToWorldMatrix, out one.P, out one.Euler, out one.Scale)) continue;
                    one.Layer = r.gameObject.layer;
                    one.Shadow = r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                    one.Mesh = mesh.name;
                    one.Vertices = mesh.vertexCount;
                    Material[] worn = r.sharedMaterials;
                    one.Materials = new string[worn.Length];
                    for (int m = 0; m < worn.Length; m++) one.Materials[m] = worn[m] != null ? worn[m].name : "";
                    Pieces.Add(one);
                }
            }
            Drawn.Clear();
            Holds.Clear();
            Once.Clear();
            return HungState.Write(Pieces);
        }

        // Null when one is gone.
        private static HungBone[] BonesOf(Transform[] bones, Matrix4x4 toLocal)
        {
            HungBone[] all = new HungBone[bones.Length];
            for (int i = 0; i < all.Length; i++)
            {
                if (bones[i] == null) return null;
                // One shrunk to nothing (a string cut, an arrow taken off) stays so.
                if (!Local(toLocal * bones[i].localToWorldMatrix, out all[i].P, out all[i].Euler, out all[i].Scale)) all[i].Scale = Vector3.zero;
            }
            return all;
        }

        /// A piece's place, turn and size from its matrix; false when it has no size.
        public static bool Local(Matrix4x4 m, out Vector3 p, out Vector3 euler, out Vector3 s)
        {
            Vector3 x = m.GetColumn(0), y = m.GetColumn(1), z = m.GetColumn(2);
            p = m.GetColumn(3);
            euler = Vector3.zero;
            s = new Vector3(x.magnitude, y.magnitude, z.magnitude);
            if (s.x < 0.0001f || s.y < 0.0001f || s.z < 0.0001f) return false;
            if (Vector3.Dot(Vector3.Cross(y, z), x) < 0f) s.x = -s.x;   // mirrored
            euler = Quaternion.LookRotation(z, y).eulerAngles;
            return true;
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
    }
}
