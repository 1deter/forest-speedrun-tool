using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Is a place near any of a few? For one look over a whole world's
    // objects (30,000 of the game's placeholders) against what a run
    // changed: one hash lookup an object, whatever the run took. Coarse:
    // everything within Cell metres of a place answers true, and some up
    // to two cells away do, so the caller measures what is left.
    // ------------------------------------------------------------------
    public sealed class SpotGrid
    {
        public const float Cell = 4f;

        private readonly HashSet<long> _cells = new HashSet<long>();

        public bool Empty { get { return _cells.Count == 0; } }

        public void Clear() { _cells.Clear(); }

        public void Add(Vector3 p)
        {
            long x = At(p.x), z = At(p.z);
            for (long dx = -1; dx <= 1; dx++)
                for (long dz = -1; dz <= 1; dz++) _cells.Add(Key(x + dx, z + dz));
        }

        /// By the ground plan alone: a height is the caller's to compare.
        public bool Near(Vector3 p) { return _cells.Contains(Key(At(p.x), At(p.z))); }

        private static long At(float v) { return (long)Math.Floor(v / Cell); }

        private static long Key(long x, long z) { return (x << 32) ^ (z & 0xffffffffL); }
    }
}
