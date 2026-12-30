using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace ForestOverlay.Data
{
    /// Which live pickups a capture's pickup list accounts for, after a Full
    /// load. Pure (tested).
    ///
    /// Positions are not exact across loads: a bottle settled 0.27 m away
    /// and the modern axe 1.2 m (bridge, v0.24.51), and an item may come
    /// back at another of its spawn points. So each captured pickup accounts
    /// for one live pickup of the same item: the nearest within `near`
    /// first (a pile, a small settle), then any left over at any distance
    /// (a random spawn point). A live pickup left unmatched is one more of
    /// its item than the capture had - taken before the capture.
    public static class PickupMatch
    {
        public struct Entry
        {
            public int Id;
            public Vector3 Position;
        }

        /// Parses SavestateFile.PickupKey's "id@x,y,z".
        public static bool TryParse(string key, out Entry e)
        {
            e = new Entry();
            if (string.IsNullOrEmpty(key)) return false;
            int at = key.IndexOf('@');
            if (at <= 0) return false;
            string[] p = key.Substring(at + 1).Split(',');
            float x, y, z;
            if (p.Length != 3 ||
                !int.TryParse(key.Substring(0, at), NumberStyles.Integer, CultureInfo.InvariantCulture, out e.Id) ||
                !float.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out x) ||
                !float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out y) ||
                !float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out z)) return false;
            e.Position = new Vector3(x, y, z);
            return true;
        }

        /// For each live pickup, whether a captured one accounts for it.
        public static bool[] Match(IList<Entry> captured, IList<Entry> live, float near)
        {
            return Match(captured, live, near, true);
        }

        /// `farToo` false: only the near pass - for items that also lie
        /// everywhere as greebles (sticks), where "any one left over" would
        /// account for every new one.
        public static bool[] Match(IList<Entry> captured, IList<Entry> live, float near, bool farToo)
        {
            bool[] liveUsed = new bool[live.Count];
            bool[] capUsed = new bool[captured.Count];

            Dictionary<int, List<int>> capById = new Dictionary<int, List<int>>();
            for (int i = 0; i < captured.Count; i++)
            {
                List<int> l;
                if (!capById.TryGetValue(captured[i].Id, out l)) capById[captured[i].Id] = l = new List<int>();
                l.Add(i);
            }

            List<Pair> pairs = new List<Pair>();
            for (int li = 0; li < live.Count; li++)
            {
                List<int> caps;
                if (!capById.TryGetValue(live[li].Id, out caps)) continue;
                for (int k = 0; k < caps.Count; k++)
                {
                    Pair p;
                    p.Cap = caps[k];
                    p.Live = li;
                    p.Dist = Vector3.Distance(captured[caps[k]].Position, live[li].Position);
                    pairs.Add(p);
                }
            }
            pairs.Sort(delegate(Pair a, Pair b) { return a.Dist.CompareTo(b.Dist); });

            // Near first, then whatever is left, both nearest first.
            for (int pass = 0; pass < (farToo ? 2 : 1); pass++)
            {
                for (int i = 0; i < pairs.Count; i++)
                {
                    Pair p = pairs[i];
                    if (pass == 0 && p.Dist > near) break;
                    if (capUsed[p.Cap] || liveUsed[p.Live]) continue;
                    capUsed[p.Cap] = true;
                    liveUsed[p.Live] = true;
                }
            }
            return liveUsed;
        }

        /// As Match, but live pickups flagged in `ignore` take no part: they
        /// claim no captured entry (a layer rock must not use up the capture's
        /// entry for a zone rock of the same item, T-0532) and come back
        /// false. Captured entries need no filter: one left unclaimed only
        /// accounts for more live pickups.
        public static bool[] MatchIgnoring(IList<Entry> captured, IList<Entry> live, IList<bool> ignore, float near)
        {
            List<Entry> kept = new List<Entry>();
            List<int> at = new List<int>();
            for (int i = 0; i < live.Count; i++)
                if (!ignore[i]) { kept.Add(live[i]); at.Add(i); }
            bool[] m = Match(captured, kept, near, true);
            bool[] r = new bool[live.Count];
            for (int k = 0; k < at.Count; k++) r[at[k]] = m[k];
            return r;
        }

        public const string PoolRoot = "Pooling";
        /// How far from the place of a capture its list tells about pooled things (m).
        public const float CloneReach = 50f;
        // Bushes, plants and mushrooms are flat pictures with nothing to take from 10 m on (game-notes
        // *LOD ranges*, small bushes and pickups; less at a low frame rate): beyond this, one that is not
        // in the list may just have been too far off.
        private const float PlantReach = 8f;

        /// The same for one thing by its full path; 0 for one that is no pool's.
        public static float PoolReach(string path)
        {
            if (!path.StartsWith(PoolRoot + "/", StringComparison.Ordinal)) return 0f;
            return path.StartsWith(PoolRoot + "/Pool_Greebles/", StringComparison.Ordinal) ? CloneReach : PlantReach;
        }

        /// Whether a capture's list says that a pool's pickup was gone at it: near enough to be in it, and it
        /// is not, nor a step beside its place.
        public static bool SaysGone(ICollection<string> captured, string key, string path, Vector3 capturedAt)
        {
            Entry e;
            float reach = PoolReach(path);
            return captured != null && reach > 0f && TryParse(key, out e) && (e.Position - capturedAt).sqrMagnitude <= reach * reach &&
                   !captured.Contains(key) && !ListedBeside(captured, key);
        }

        /// Whether one of this item is listed within `within` of `position`.
        public static bool KindNear(IList<Entry> captured, int id, Vector3 position, float within)
        {
            for (int i = 0; i < captured.Count; i++)
                if (captured[i].Id == id && (captured[i].Position - position).sqrMagnitude <= within * within) return true;
            return false;
        }

        /// Whether two of a pool's objects are made from one prefab: "Stick(Clone)002" and "Stick(Clone)011".
        public static bool SamePrefab(string a, string b)
        {
            int at = a.IndexOf("(Clone)", StringComparison.Ordinal);
            return at > 0 && b.IndexOf("(Clone)", StringComparison.Ordinal) == at && string.CompareOrdinal(a, 0, b, 0, at) == 0;
        }

        /// Which live pickups to remove: those no captured one accounts for
        /// (`Match`) AND that `removable` marks. The match pool is every live
        /// pickup, the removal only some: a new sapling stick must not pair
        /// with a captured greeble stick that lies beside it (T-0067).
        public static bool[] Removable(IList<Entry> captured, IList<Entry> live, IList<bool> removable, float near, bool farToo)
        {
            bool[] matched = Match(captured, live, near, farToo);
            bool[] r = new bool[live.Count];
            for (int i = 0; i < r.Length; i++) r[i] = !matched[i] && removable[i];
            return r;
        }

        /// Which of the places `gone` each of `have` takes (an index, -1 none): one of the same item, nearest
        /// first by the ground (a new stick still hangs in the air), within `reach`; those marked `last`
        /// only what the others leave.
        public static int[] TakePlaces(IList<Entry> gone, IList<Entry> have, IList<bool> last, float reach)
        {
            int[] place = new int[have.Count];
            for (int i = 0; i < place.Length; i++) place[i] = -1;
            bool[] taken = new bool[gone.Count];
            for (int pass = 0; pass < 2; pass++)
                while (true)
                {
                    int bestHave = -1, bestGone = -1;
                    float least = reach * reach;
                    for (int h = 0; h < have.Count; h++)
                    {
                        if (place[h] >= 0 || last[h] != (pass == 1)) continue;
                        for (int g = 0; g < gone.Count; g++)
                        {
                            if (taken[g] || gone[g].Id != have[h].Id) continue;
                            float dx = gone[g].Position.x - have[h].Position.x, dz = gone[g].Position.z - have[h].Position.z, d = dx * dx + dz * dz;
                            if (d > least) continue;
                            least = d;
                            bestHave = h;
                            bestGone = g;
                        }
                    }
                    if (bestHave < 0) break;
                    place[bestHave] = bestGone;
                    taken[bestGone] = true;
                }
            return place;
        }

        /// Whether the capture's list has this key or one a step beside it: a place is written to
        /// 0.1 m, and one that settled by a millimetre can read as the next step.
        public static bool ListedBeside(ICollection<string> captured, string key)
        {
            Entry e;
            if (!TryParse(key, out e)) return false;
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                    for (int z = -1; z <= 1; z++)
                        if (captured.Contains(SavestateFile.PickupKey(e.Id, e.Position.x + x * 0.1f, e.Position.y + y * 0.1f, e.Position.z + z * 0.1f))) return true;
            return false;
        }

        /// How far the nearest captured pickup of this key's item lies, for a log line: "0.3 m", or "none".
        public static string NearestListed(ICollection<string> captured, string key)
        {
            Entry e, c;
            float least = -1f;
            if (TryParse(key, out e))
                foreach (string k in captured)
                {
                    // Its kind first: thousands of keys, nearly all of another.
                    if (string.CompareOrdinal(k, 0, key, 0, key.IndexOf('@') + 1) != 0 || !TryParse(k, out c)) continue;
                    float d = Vector3.Distance(c.Position, e.Position);
                    if (least < 0f || d < least) least = d;
                }
            return least < 0f ? "none" : least.ToString("0.0", CultureInfo.InvariantCulture) + " m";
        }

        /// Whether any captured pickup, of any item, sits within `within`
        /// of `position` (a greeble slot that re-rolled its item on a load).
        public static bool SpotTaken(IList<Entry> captured, Vector3 position, float within)
        {
            for (int i = 0; i < captured.Count; i++)
                if (Vector3.Distance(captured[i].Position, position) <= within) return true;
            return false;
        }

        private struct Pair
        {
            public int Cap;
            public int Live;
            public float Dist;
        }
    }
}
