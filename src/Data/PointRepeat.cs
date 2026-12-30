using System.Collections.Generic;
using UnityEngine;

namespace ForestOverlay.Data
{
    /// A building's list of points that loads wrote on top of itself (T-2648): what of it is real. Pure (tested).
    public static class PointRepeat
    {
        /// So many times over before a list is taken for a written-over one: twice the same way could be a built thing.
        public const int Least = 4;

        /// How many entries stay after a load in place. `wanted`: what the game noted at the capture; its own load cuts the
        /// list to that. 0 or less, or more than there are: no cut. A note taken of a list already written over is a whole
        /// number of repeats, so what is left is looked at again.
        public static int After(IList<Vector3> points, int wanted)
        {
            int n = wanted > 0 && wanted < points.Count ? wanted : points.Count;
            return Once(points, n);
        }

        /// The first `n` points without their repeats: the length of the shortest run of 2 or more points that the whole is
        /// made of at least `Least` times; else `n`.
        public static int Once(IList<Vector3> points, int n)
        {
            for (int p = 2; p <= n / Least; p++)
            {
                if (n % p != 0) continue;
                int i = p;
                while (i < n && Same(points[i], points[i - p])) i++;
                if (i >= n) return p;
            }
            return n;
        }

        // Exactly: a copy written over has the same numbers (Vector3's == lets near ones pass).
        private static bool Same(Vector3 a, Vector3 b) { return a.x == b.x && a.y == b.y && a.z == b.z; }
    }

    /// Whether a saved state is far bigger than the one before it (T-2648). Pure (tested).
    public sealed class StateGrowth
    {
        /// In characters of the state's text; below it a bigger bag or a few more buildings would be told too.
        public const long LeastMore = 300000;
        private long _last;

        /// True when `now` is over 1.5 times the last one and LeastMore bigger; `before` is the last one's size, 0 for the first.
        public bool Far(long now, out long before)
        {
            before = _last;
            _last = now;
            return before > 0 && now - before >= LeastMore && now > before + before / 2;
        }
    }
}
