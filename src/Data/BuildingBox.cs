using System;
using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The box of a structure placed or finished in a run (RunBuilding): round
    // all its meshes, each one's own box laid into the structure's frame
    // (Game/BuildWatch), else a box for its kind. In the run file: official runs
    // record their buildings too (T-2328). Tested: BuildingBoxTests.
    // ------------------------------------------------------------------
    public struct BuildingBox
    {
        public Vector3 Min, Max;
        public bool Any;

        /// A box with its middle at `c`, its half sides along `x`, `y` and `z`: what its eight corners reach, without
        /// turning each of them (3,200 calls into Unity for a large blueprint).
        public void Add(Vector3 c, Vector3 x, Vector3 y, Vector3 z)
        {
            Vector3 e = new Vector3(Math.Abs(x.x) + Math.Abs(y.x) + Math.Abs(z.x), Math.Abs(x.y) + Math.Abs(y.y) + Math.Abs(z.y), Math.Abs(x.z) + Math.Abs(y.z) + Math.Abs(z.z));
            Vector3 min = c - e, max = c + e;
            Min = Any ? new Vector3(Math.Min(Min.x, min.x), Math.Min(Min.y, min.y), Math.Min(Min.z, min.z)) : min;
            Max = Any ? new Vector3(Math.Max(Max.x, max.x), Math.Max(Max.y, max.y), Math.Max(Max.z, max.z)) : max;
            Any = true;
        }

        public Vector3 Center { get { return (Min + Max) * 0.5f; } }
        public Vector3 Size { get { return Max - Min; } }

        /// How far out of its box a building's logs may start before Cover takes the box for wrong (m).
        public const float Loose = 1f;

        /// The box of a building read from a file, grown to where its logs start when they lie outside it (T-2327: runs
        /// up to v0.24.508 could measure a floor before its logs were there). Good to one log's length,
        /// because the file keeps no mesh's size. A box measured from its logs holds them and stays as it is.
        public static void Cover(ref RunBuilding b)
        {
            if (b.Pieces == null || b.Pieces.Items.Count == 0) return;
            Vector3 none = new Vector3(0f, 0f, 0f);
            BuildingBox logs = default(BuildingBox);
            for (int i = 0; i < b.Pieces.Items.Count; i++) logs.Add(b.Pieces.Items[i].P, none, none, none);
            BuildingBox all = default(BuildingBox);
            all.Add(b.Center, new Vector3(b.Size.x * 0.5f, 0f, 0f), new Vector3(0f, b.Size.y * 0.5f, 0f), new Vector3(0f, 0f, b.Size.z * 0.5f));
            Vector3 low = all.Min - logs.Min, high = logs.Max - all.Max;
            if (Math.Max(Math.Max(Math.Max(low.x, low.y), low.z), Math.Max(Math.Max(high.x, high.y), high.z)) <= Loose) return;
            all.Add(logs.Center, new Vector3(logs.Size.x * 0.5f, 0f, 0f), new Vector3(0f, logs.Size.y * 0.5f, 0f), new Vector3(0f, 0f, logs.Size.z * 0.5f));
            b.Center = all.Center;
            b.Size = all.Size;
        }

        private static readonly string[] SizeKeys =
        {
            "cabin", "house", "platform", "shelter", "tent", "wall", "gate", "fire", "trap",
            "raft", "sled", "glider", "zipline", "bed", "rack", "stairs", "bridge", "rope",
        };

        private static readonly Vector3[] Sizes =
        {
            new Vector3(7f, 5f, 7f), new Vector3(8f, 6f, 8f), new Vector3(6f, 1f, 6f), new Vector3(4f, 3f, 4f),
            new Vector3(3f, 2f, 3f), new Vector3(4f, 3f, 0.6f), new Vector3(4f, 3f, 0.6f), new Vector3(1.5f, 1f, 1.5f),
            new Vector3(2f, 1.5f, 2f), new Vector3(4f, 1.5f, 4f), new Vector3(1.2f, 0.8f, 2.5f), new Vector3(4f, 1f, 3f),
            new Vector3(1f, 3f, 1f), new Vector3(2.2f, 0.8f, 1.2f), new Vector3(2f, 2f, 1f), new Vector3(2f, 3f, 4f),
            new Vector3(2f, 1f, 6f), new Vector3(1f, 3f, 1f),
        };

        /// A box for a structure kind (BuildingTypes name, any case) whose
        /// meshes were not read: by the first word it contains, else 2 m.
        public static Vector3 DefaultSize(string kind)
        {
            if (!string.IsNullOrEmpty(kind))
            {
                string k = kind.ToLowerInvariant();
                for (int i = 0; i < SizeKeys.Length; i++)
                    if (k.Contains(SizeKeys[i])) return Sizes[i];
            }
            return new Vector3(2f, 2f, 2f);
        }
    }
}
