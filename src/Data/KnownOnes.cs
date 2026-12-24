using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Things of one kind, noted as the game wakes them (T-2154): asking
    // the scene for them costs 9 ms a kind, felt as a replay begins.
    // ------------------------------------------------------------------
    public sealed class KnownOnes<T> where T : class
    {
        private readonly List<T> _all = new List<T>();
        private readonly HashSet<int> _ids = new HashSet<int>();

        public int Count { get { return _all.Count; } }

        /// False = known already. `id` is the thing's own and never given twice.
        public bool Add(int id, T one)
        {
            if (!_ids.Add(id)) return false;
            _all.Add(one);
            return true;
        }

        /// All that are still there, into `into`; the others are forgotten.
        public void Living(List<T> into, Predicate<T> gone)
        {
            into.Clear();
            int kept = 0;
            for (int i = 0; i < _all.Count; i++)
            {
                if (gone(_all[i])) continue;
                into.Add(_all[i]);
                _all[kept++] = _all[i];
            }
            _all.RemoveRange(kept, _all.Count - kept);
        }

        public void Clear()
        {
            _all.Clear();
            _ids.Clear();
        }
    }
}
