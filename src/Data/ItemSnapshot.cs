using System.Collections.Generic;

namespace ForestOverlay.Data
{
    /// A frozen copy. Only the ids a segment actually references are
    /// stored, because that is all anything will ask for.
    public sealed class ItemSnapshot : IItemCounts
    {
        private readonly Dictionary<int, int> _counts = new Dictionary<int, int>();

        public void Capture(IItemCounts source, IList<int> ids)
        {
            _counts.Clear();
            if (source == null || ids == null) return;

            for (int i = 0; i < ids.Count; i++)
            {
                if (_counts.ContainsKey(ids[i])) continue;
                _counts[ids[i]] = source.AmountOf(ids[i]);
            }
        }

        public int AmountOf(int itemId)
        {
            int v;
            return _counts.TryGetValue(itemId, out v) ? v : 0;
        }

        /// A run's start counts put back (a checkpoint state's baseline).
        public void Load(IList<KeyValuePair<int, int>> counts)
        {
            _counts.Clear();
            if (counts == null) return;
            for (int i = 0; i < counts.Count; i++) _counts[counts[i].Key] = counts[i].Value;
        }
    }
}
