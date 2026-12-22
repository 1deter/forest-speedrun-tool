namespace ForestOverlay.Data
{
    /// The notices on screen (T-0761), pure: up to NoticeRules.MaxShown,
    /// oldest first (drawn top down, so the newest is lowest). The same
    /// notice again (its Key) replaces itself in place with a new clock; a
    /// fourth one sends a plain (Happened) one away first, else the oldest.
    /// A pinned line (the restart hold's) keeps its slot until taken down.
    /// Times are passed in, so it runs without Unity.
    public sealed class NoticeStack
    {
        public sealed class Entry
        {
            public string Key = "";
            public NoticeKind Kind;
            /// A sentence (a practice-file or Dev line with no short form): drawn as it is.
            public bool Sentence;
            public string What = "", Why = "";
            /// The key cap ("" = none), fixed text ("ESC"), or the bound window key when Go is set.
            public string Cap = "", Word = "";
            /// The tab the window key opens while this shows ("" = none).
            public string Go = "";
            /// Where on that tab (T-0784): a page (-1 = the tab's own choice) and a row ("" = none) lit a moment.
            public int GoPage = -1;
            public string GoRow = "";
            public float Start, Until;
            public bool Pinned;
            /// Bumped at every fill: the view rebuilds its text when it moves.
            public int Version;
        }

        private readonly Entry[] _shown = new Entry[NoticeRules.MaxShown];
        private readonly Entry[] _spare = new Entry[NoticeRules.MaxShown];
        private int _count, _spareCount;

        public NoticeStack()
        {
            for (int i = 0; i < _spare.Length; i++) _spare[i] = new Entry();
            _spareCount = _spare.Length;
        }

        public int Count { get { return _count; } }
        /// 0 = the oldest (top).
        public Entry this[int i] { get { return _shown[i]; } }

        /// The entry to fill for `key`: the one showing with that key (kept in
        /// its place), else a new one at the bottom, sending one away if all
        /// slots are taken. Null when every slot is pinned. Start / Until /
        /// Pinned are set here; the caller fills the text.
        public Entry Add(string key, float now, float seconds, bool pinned)
        {
            key = key ?? "";
            Entry e = null;
            for (int i = 0; i < _count; i++)
                if (_shown[i].Key == key) { e = _shown[i]; break; }
            if (e == null)
            {
                if (_count == _shown.Length)
                {
                    int drop = Victim();
                    if (drop < 0) return null;
                    RemoveAt(drop);
                }
                e = _spare[--_spareCount];
                _shown[_count++] = e;
                e.Key = key;
            }
            e.Start = now;
            e.Until = pinned ? float.MaxValue : now + seconds;
            e.Pinned = pinned;
            e.Version++;
            return e;
        }

        // A plain one first, oldest first; then the oldest not pinned.
        private int Victim()
        {
            for (int i = 0; i < _count; i++)
                if (!_shown[i].Pinned && _shown[i].Kind == NoticeKind.Happened) return i;
            for (int i = 0; i < _count; i++)
                if (!_shown[i].Pinned) return i;
            return -1;
        }

        /// Takes down the notice with this key, if it shows. True if it did.
        public bool Remove(string key)
        {
            for (int i = 0; i < _count; i++)
                if (_shown[i].Key == key) { RemoveAt(i); return true; }
            return false;
        }

        /// Every notice's clock starts again at `now` with its whole time (Core/Notice.Release:
        /// the game was still starting when they came, T-1053). A pinned one stays pinned.
        public void Restart(float now)
        {
            for (int i = 0; i < _count; i++)
            {
                Entry e = _shown[i];
                if (!e.Pinned) e.Until = now + (e.Until - e.Start);
                e.Start = now;
            }
        }

        /// Drops what has run out.
        public void Expire(float now)
        {
            for (int i = _count - 1; i >= 0; i--)
                if (now >= _shown[i].Until) RemoveAt(i);
        }

        public bool Has(string key)
        {
            for (int i = 0; i < _count; i++)
                if (_shown[i].Key == key) return true;
            return false;
        }

        /// The tab of the newest notice with one, "" when none (the window key's target).
        public string GoTab(float now)
        {
            Entry e = Going(now);
            return e != null ? e.Go : "";
        }

        /// The newest notice with a tab, null when none: its Go, GoPage and GoRow are where the window key goes.
        public Entry Going(float now)
        {
            for (int i = _count - 1; i >= 0; i--)
                if (_shown[i].Go.Length > 0 && now < _shown[i].Until) return _shown[i];
            return null;
        }

        private void RemoveAt(int i)
        {
            Entry e = _shown[i];
            for (int j = i; j < _count - 1; j++) _shown[j] = _shown[j + 1];
            _shown[--_count] = null;
            e.Key = e.What = e.Why = e.Cap = e.Word = e.Go = e.GoRow = "";
            e.GoPage = -1;
            e.Sentence = e.Pinned = false;
            e.Kind = NoticeKind.Happened;
            _spare[_spareCount++] = e;
        }
    }
}
