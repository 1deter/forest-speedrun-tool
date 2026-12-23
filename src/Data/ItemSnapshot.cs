using System.Collections.Generic;

namespace ForestOverlay.Data
{
    /// A frozen copy. Only the ids a segment actually references are
    /// stored, because that is all anything will ask for.
    ///
    /// It also keeps the marks of item-change triggers (IItemMarks, T-1340):
    /// an item with no mark of its own is measured from its start count.
    public sealed class ItemSnapshot : IItemCounts, IItemMarks
    {
        private readonly Dictionary<int, int> _counts = new Dictionary<int, int>();
        private readonly Dictionary<int, int> _marks = new Dictionary<int, int>();
        private readonly Dictionary<int, int> _seen = new Dictionary<int, int>();   // each item's count the frame before
        private readonly List<int> _moved = new List<int>();                        // changed since its mark
        private readonly List<int> _loaded = new List<int>();                       // marks a checkpoint state brought
        private bool _settling;

        public void Capture(IItemCounts source, IList<int> ids)
        {
            _counts.Clear();
            _marks.Clear();
            _moved.Clear();
            _seen.Clear();
            _loaded.Clear();
            _settling = false;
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
            _moved.Clear();
            _seen.Clear();
            _loaded.Clear();
            _settling = false;
            if (counts == null) return;
            for (int i = 0; i < counts.Count; i++) _counts[counts[i].Key] = counts[i].Value;
        }

        public int MarkOf(int itemId)
        {
            int v;
            return _marks.TryGetValue(itemId, out v) ? v : AmountOf(itemId);
        }

        public bool ChangedSinceMark(int itemId, int have)
        {
            if (_settling) return false;   // the hands are still coming back: judged once they are
            return _moved.Contains(itemId) || have != MarkOf(itemId);
        }

        public void Mark(int itemId, int count)
        {
            _marks[itemId] = count;
            _moved.Remove(itemId);
            _seen[itemId] = count;
            _loaded.Remove(itemId);
        }

        /// The clock starts: every item is measured from what is held now.
        public void MarkAll(IItemCounts source, IList<int> ids)
        {
            _marks.Clear();
            _moved.Clear();
            _seen.Clear();
            _loaded.Clear();
            _settling = false;
            if (source == null || ids == null) return;
            for (int i = 0; i < ids.Count; i++) _seen[ids[i]] = _marks[ids[i]] = source.AmountOf(ids[i]);
        }

        /// What is held now is the start count and every item's mark (the bag was swapped under an
        /// armed or just started run: RunTimer.BagReturning).
        public void Retake(IItemCounts source, IList<int> ids)
        {
            Capture(source, ids);
            MarkAll(source, ids);
        }

        /// A checkpoint state's marks put back, after Load (none: the start
        /// counts); `moved`: the items that had changed and come back to their
        /// mark's count when it was captured.
        public void LoadMarks(IList<KeyValuePair<int, int>> marks, IList<int> moved)
        {
            _marks.Clear();
            _moved.Clear();
            _seen.Clear();
            _loaded.Clear();
            _settling = false;
            if (marks != null)
                for (int i = 0; i < marks.Count; i++) { _marks[marks[i].Key] = marks[i].Value; _loaded.Add(marks[i].Key); }
            if (moved != null)
                for (int i = 0; i < moved.Count; i++) if (!_moved.Contains(moved[i])) _moved.Add(moved[i]);
        }

        /// True when the item moved since its mark (for a checkpoint state).
        public bool Moved(int itemId) { return _moved.Contains(itemId); }

        /// Once a frame, before the triggers: what each item reads now against
        /// the frame before.
        ///  - A change is remembered until a split counts it, so an item gained
        ///    and used up again before its checkpoint came up still splits it.
        ///  - `settling` (a restore is still putting the captured items back in
        ///    the hands: the plugin's re-equip, the game's own step 1.5 s after
        ///    a load): the change is the restore's, not the runner's. Nothing is
        ///    remembered and no item-change trigger is judged until it is over.
        ///    A mark taken from the hands as they were (the clock's start, a
        ///    split) moves with the change, so the held item coming back is no
        ///    split; a mark a checkpoint state brought is the count with the
        ///    hands whole and stays, so a change from before the capture still
        ///    is one once they are.
        /// The first look at an item only notes its count.
        public void Track(IItemCounts live, IList<int> ids, bool settling)
        {
            _settling = settling;
            if (live == null || ids == null) return;
            for (int i = 0; i < ids.Count; i++)
            {
                int id = ids[i];
                int now = live.AmountOf(id), was;
                if (!_seen.TryGetValue(id, out was)) { _seen[id] = now; continue; }
                if (now == was) continue;
                _seen[id] = now;
                if (settling) { if (!_loaded.Contains(id)) _marks[id] = MarkOf(id) + (now - was); }
                else if (!_moved.Contains(id)) _moved.Add(id);
            }
        }
    }
}
