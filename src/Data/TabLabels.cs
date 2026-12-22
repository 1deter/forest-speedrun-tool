using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // A tab row's labels and the titles they were built from, one entry per
    // tab (T-1000: two lists filled by two draw paths got out of step and
    // the menu threw on every draw). Pure, tested.
    // ------------------------------------------------------------------
    public sealed class TabLabels<T> where T : class, new()
    {
        private sealed class Entry
        {
            public string Title;
            public readonly T Label = new T();
        }

        private readonly List<Entry> _entries = new List<Entry>();

        public T this[int i] { get { return _entries[i].Label; } }

        /// Tab i's title now; true when its label is new or the title differs, so the caller
        /// writes the label's text. Tabs are asked in order, from 0.
        public bool Changed(int i, string title, out T label)
        {
            bool added = i == _entries.Count;
            if (added) _entries.Add(new Entry());
            Entry e = _entries[i];
            label = e.Label;
            if (!added && string.Equals(e.Title, title)) return false;
            e.Title = title;
            return true;
        }
    }
}
