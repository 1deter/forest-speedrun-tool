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
        private readonly List<int> _idOf = new List<int>();
        private readonly HashSet<int> _ids = new HashSet<int>();

        public int Count { get { return _all.Count; } }

        /// False = known already. `id` is the thing's own and never given twice.
        public bool Add(int id, T one)
        {
            if (!_ids.Add(id)) return false;
            _all.Add(one);
            _idOf.Add(id);
            return true;
        }

        /// Forgets those that are gone: at every load, or the old world stays in memory through them.
        public void Prune(Predicate<T> gone)
        {
            int kept = 0;
            for (int i = 0; i < _all.Count; i++)
            {
                if (gone(_all[i])) { _ids.Remove(_idOf[i]); continue; }
                _all[kept] = _all[i];
                _idOf[kept++] = _idOf[i];
            }
            _all.RemoveRange(kept, _all.Count - kept);
            _idOf.RemoveRange(kept, _idOf.Count - kept);
        }

        /// All that are still there, into `into`.
        public void Living(List<T> into, Predicate<T> gone)
        {
            Prune(gone);
            into.Clear();
            into.AddRange(_all);
        }

        public void Clear()
        {
            _all.Clear();
            _idOf.Clear();
            _ids.Clear();
        }
    }
}
