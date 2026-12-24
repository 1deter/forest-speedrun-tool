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
    // record (PieceReading), and found again for its replay by the meshes'
    // names (Game/PieceMeshes, practice file).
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

        /// `one` is of one of these classes, or of one made from it: the pieces of a wall filled in by the game are a
        /// WallChunkArchitectH, which has no CreateStructure of its own (IL 2026-12-24, T-2327).
        public static bool Is(List<Type> types, Component one)
        {
            for (int i = 0; i < types.Count; i++) if (types[i].IsInstanceOfType(one)) return true;
            return false;
        }

        public const string Namespace = "TheForest.Buildings.Creation.";

        /// What a LODGroup shows from afar only (the run file's Game/HungReader needs it too).
        public static HashSet<Renderer> FarLevels(GameObject go) { return HungReader.FarLevels(go); }
    }

    /// The logs under a building and the box round them, some a frame: 300 at once would be felt (T-2328, no reading in a run takes 1 ms).
    public sealed class PieceReading
    {
        /// Whole once Step says so; no logs when there was none, or too many. Its box is round every one of them.
        public readonly BuildingPieces Read = new BuildingPieces();
        /// How many meshes the box is round.
        public int Meshes;

        private readonly Transform _root;
        private readonly Matrix4x4 _toLocal;
        private readonly HashSet<Renderer> _far;
        private readonly MeshRenderer[] _all;
        private int _at;
        private bool _tooMany;

        /// Every mesh shown under `root`, in the frame of `p` / `rotation`.
        public PieceReading(Transform root, Vector3 p, Quaternion rotation)
        {
            _root = root;
            _toLocal = Matrix4x4.TRS(p, rotation, Vector3.one).inverse;
            _far = BuildingPieceReader.FarLevels(root.gameObject);
            _all = root.GetComponentsInChildren<MeshRenderer>(false);
        }

        /// Looks at up to `left` more meshes; true when there is nothing more to do.
        public bool Step(ref int left)
        {
            if (_root == null) { Read.Clear(); Read.Box = default(BuildingBox); return true; }
            for (; _at < _all.Length; _at++)
            {
                if (left-- <= 0) return false;
                MeshRenderer r = _all[_at];
                if (r == null || !r.enabled || _far.Contains(r)) continue;
                MeshFilter f = r.GetComponent<MeshFilter>();
                Mesh mesh = f != null ? f.sharedMesh : null;
                if (mesh == null || Marker(r.transform, _root)) continue;
                Matrix4x4 m = _toLocal * r.transform.localToWorldMatrix;
                Vector3 at, euler, s;
                if (!HungReader.Local(m, out at, out euler, out s)) continue;
                Bounds b = mesh.bounds;
                Vector3 e = b.extents;
                Read.Box.Add(m.MultiplyPoint3x4(b.center), (Vector3)m.GetColumn(0) * e.x, (Vector3)m.GetColumn(1) * e.y, (Vector3)m.GetColumn(2) * e.z);
                Meshes++;
                if (_tooMany || Read.Add(mesh.name, at, euler, s)) continue;
                if (Read.Items.Count >= BuildingPieces.Max) { Read.Clear(); _tooMany = true; }
            }
            return true;
        }

        // A blueprint's own markers: the ring to build at, "last built here".
        private static bool Marker(Transform t, Transform root)
        {
            for (; t != null && t != root; t = t.parent)
                if (t.name == "Trigger" || t.name == "LastBuiltLocation") return true;
            return false;
        }
    }
}
