using System.Collections.Generic;

namespace ForestOverlay.Data
{
    /// A frozen copy. Only the ids a segment actually references are
    /// stored, because that is all anything will ask for.
    ///
    /// It also keeps the marks of item-change triggers (IItemMarks, T-1285):
    /// an item with no mark of its own is measured from its start count.
    public sealed class ItemSnapshot : IItemCounts, IItemMarks
    {
        private readonly Dictionary<int, int> _counts = new Dictionary<int, int>();
        private readonly Dictionary<int, int> _marks = new Dictionary<int, int>();

        public void Capture(IItemCounts source, IList<int> ids)
        {
            _counts.Clear();
            _marks.Clear();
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
            _marks.Clear();
            if (counts == null) return;
            for (int i = 0; i < counts.Count; i++) _counts[counts[i].Key] = counts[i].Value;
        }

        public int MarkOf(int itemId)
        {
            int v;
            return _marks.TryGetValue(itemId, out v) ? v : AmountOf(itemId);
        }

        public void Mark(int itemId, int count)
        {
            _marks[itemId] = count;
        }

        /// The clock starts: every item is measured from what is held now.
        public void MarkAll(IItemCounts source, IList<int> ids)
        {
            _marks.Clear();
            if (source == null || ids == null) return;
            for (int i = 0; i < ids.Count; i++) _marks[ids[i]] = source.AmountOf(ids[i]);
        }

        /// A checkpoint state's marks put back, after Load (none: the start counts).
        public void LoadMarks(IList<KeyValuePair<int, int>> marks)
        {
            _marks.Clear();
            if (marks == null) return;
            for (int i = 0; i < marks.Count; i++) _marks[marks[i].Key] = marks[i].Value;
        }
    }
}
