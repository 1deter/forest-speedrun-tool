using System;

namespace ForestOverlay.Data
{
    /// A key an open list reads (Core/Dropdown turns IMGUI's events into these).
    public enum ListKey { None, Up, Down, Enter, Back, Clear, Char }

    // ------------------------------------------------------------------
    // The open list's state (T-0774, one list form everywhere; ui-pass.md
    // *The closing review* rounds 6-11, decisions.md *The closing review of
    // the UI pass*): the row opens in place into its choices; typing
    // happens on the row's value - the pick shows grey, the first letter
    // replaces it and the list narrows to the choices that hold the typed
    // letters in order (Data/DropdownFilter: best first, no headings); the
    // pick and the choices already taken elsewhere are never offered; up /
    // down light a row, Enter chooses it; at most ListWindow.MaxRows rows
    // show, the wheel moves one row. A row being added (an item cap, a
    // checkpoint's item) opens with no pick: it is itself the typing line.
    //
    // The rows, their lit letters and the typed text are rebuilt only when
    // the letters, the pick, the items or the taken flags change; reading
    // them allocates nothing. Pure; the drawing is Core/Dropdown.
    // ------------------------------------------------------------------
    public sealed class ListPick
    {
        private DropdownItem[] _items = new DropdownItem[0];
        private string[] _upper = new string[0];
        private string[] _lit = new string[0];
        private bool[] _plain = new bool[0];
        private bool[] _taken;
        private int[] _rows = new int[0], _scores = new int[0];
        private bool[] _rowHeader = new bool[0];
        private readonly int[] _pos = new int[DropdownFilter.MaxQuery];
        private int _count, _selected = -1;
        private string _query = "", _queryUpper = "";
        private bool _dirty = true;

        /// Which rows show (MaxRows at most) and where the list is scrolled.
        public readonly ListWindow Window = new ListWindow();

        /// The colour the matched letters take (Unity rich text, e.g. "#e3c300").
        public string Accent = "#e3c300";

        /// The lit row (a row index, -1 none).
        public int Cursor { get; private set; }

        /// The item Enter chose (-1 none); read it with TakeChosen.
        private int _chosen = -1;

        /// A list that also takes a new value (a spot's group): Enter with letters typed and
        /// no choice matching them keeps the letters (TakeTyped).
        public bool FreeText;
        private string _typedChosen;

        public DropdownItem[] Items { get { return _items; } }

        /// The choices. Cheap when the array is the one set before.
        public void SetItems(DropdownItem[] items)
        {
            items = items ?? new DropdownItem[0];
            if (ReferenceEquals(items, _items)) return;
            _items = items;
            int n = items.Length;
            _upper = new string[n];
            _lit = new string[n];
            _plain = new bool[n];
            _rows = new int[n + 1];
            _scores = new int[n + 1];
            _rowHeader = new bool[n + 1];
            for (int i = 0; i < n; i++) { _upper[i] = (items[i].Text ?? "").ToUpperInvariant(); _lit[i] = _upper[i]; _plain[i] = true; }
            if (_selected >= n) _selected = -1;
            _dirty = true;
        }

        /// Choices already made elsewhere (index = item), not offered: an item capped already,
        /// an event used by another checkpoint. Null for none. A caller that changes the flags
        /// in place calls Changed.
        public void SetTaken(bool[] taken)
        {
            if (ReferenceEquals(taken, _taken)) return;
            _taken = taken;
            _dirty = true;
        }

        /// The items or the taken flags changed in place: the rows are rebuilt on the next read.
        public void Changed() { _dirty = true; }

        /// The pick (the item the row shows; never offered). -1: none (a row being added).
        public int Selected
        {
            get { return _selected; }
            set { if (value != _selected) { _selected = value; _dirty = true; } }
        }

        /// What is typed (as typed) and its upper-cased form, the one drawn.
        public string Query { get { return _query; } }
        public string QueryUpper { get { return _queryUpper; } }
        public bool Typed { get { return _query.Length > 0; } }

        /// The item's text as shown (upper case).
        public string Text(int item) { return item >= 0 && item < _upper.Length ? _upper[item] : ""; }

        /// The item's text with its matched letters lit (rich text) while letters are typed;
        /// Plain(item): no markup in it (draw it without rich text).
        public string LitText(int item) { Ensure(); return item >= 0 && item < _lit.Length ? _lit[item] : ""; }
        public bool Plain(int item) { Ensure(); return item < 0 || item >= _plain.Length || _plain[item]; }

        /// Opens the list on `selected`: no letters, the first choice lit, scrolled to the top.
        public void Open(int selected)
        {
            _selected = selected;
            _query = "";
            _queryUpper = "";
            _chosen = -1;
            _typedChosen = null;
            Window.First = 0;
            _dirty = true;
            Ensure();
            Cursor = DropdownFilter.FirstChoice(_items, _rows, _count);
        }

        /// How many rows the list has now (headings counted), and how many show.
        public int Count { get { Ensure(); return _count; } }
        public int ShownRows { get { Ensure(); return ListWindow.Shown(_count); } }
        public bool Scrolls { get { Ensure(); return ListWindow.Scrolls(_count); } }

        /// The rows in slots: as many as show (at least one while letters match nothing: NO MATCH).
        public int Slots { get { Ensure(); return _count == 0 ? (Typed ? 1 : 0) : ListWindow.Shown(_count); } }

        /// The row drawn in slot k (-1 none), and its item (-1 none).
        public int RowAt(int slot) { Ensure(); return Window.RowAt(slot, _count, _rowHeader); }
        public int ItemAt(int slot) { int r = RowAt(slot); return r < 0 ? -1 : _rows[r]; }

        /// The item in row r (-1 none); whether it is a heading.
        public int ItemOfRow(int row) { Ensure(); return row >= 0 && row < _count ? _rows[row] : -1; }
        public bool IsHeader(int row) { Ensure(); return row >= 0 && row < _count && _rowHeader[row]; }

        /// The mouse is over slot k: its row is lit (a heading lights nothing).
        public void Hover(int slot)
        {
            int r = RowAt(slot);
            if (r >= 0 && !_rowHeader[r]) Cursor = r;
        }

        /// A click on slot k: the item it chose, -1 for a heading or nothing.
        public int Click(int slot)
        {
            int r = RowAt(slot);
            if (r < 0 || _rowHeader[r]) return -1;
            _chosen = _rows[r];
            return _chosen;
        }

        /// The item Enter or a click chose since the last call (-1 none).
        public int TakeChosen()
        {
            int c = _chosen;
            _chosen = -1;
            return c;
        }

        /// The new value Enter kept (FreeText; null none) since the last call.
        public string TakeTyped()
        {
            string t = _typedChosen;
            _typedChosen = null;
            return t;
        }

        /// The wheel over the list: one row per notch; true when it moved.
        public bool Wheel(float deltaY) { Ensure(); return Window.Wheel(deltaY, _count); }

        /// A key; true when the list used it. Enter chooses the lit row (TakeChosen).
        public bool Key(ListKey k, char c)
        {
            Ensure();
            switch (k)
            {
                case ListKey.Up:
                case ListKey.Down:
                    Cursor = DropdownFilter.Step(_items, _rows, _count, Cursor, k == ListKey.Up ? -1 : 1);
                    Window.Reveal(Cursor, _count, _rowHeader);
                    return true;
                case ListKey.Enter:
                    if (Cursor >= 0 && Cursor < _count && !_rowHeader[Cursor]) _chosen = _rows[Cursor];
                    else if (FreeText && _query.Trim().Length > 0) _typedChosen = _query.Trim();
                    return true;
                case ListKey.Back: SetQuery(DropdownFilter.Back(_query)); return true;
                case ListKey.Clear: SetQuery(""); return true;
                case ListKey.Char:
                    string q = DropdownFilter.Type(_query, c);
                    if (ReferenceEquals(q, _query)) return c != '\0' && !char.IsControl(c);
                    SetQuery(q);
                    return true;
            }
            return false;
        }

        private void SetQuery(string q)
        {
            if (string.Equals(q, _query)) return;
            _query = q ?? "";
            _queryUpper = _query.ToUpperInvariant();
            _dirty = true;
            Ensure();
            // the lit row: the best match while typing, the first choice once the letters are gone
            Cursor = DropdownFilter.FirstChoice(_items, _rows, _count);
            Window.First = 0;
        }

        private bool Offered(int i) { return i != _selected && (_taken == null || i >= _taken.Length || !_taken[i]); }

        // The rows, rebuilt only when something they depend on changed.
        private void Ensure()
        {
            if (!_dirty) return;
            _dirty = false;
            string letters = DropdownFilter.Letters(_query);
            int n = 0;
            if (letters.Length == 0)
            {
                // the list's own order with its headings; a heading with nothing offered under it goes
                for (int i = 0; i < _items.Length; i++)
                {
                    if (_items[i].Header)
                    {
                        bool any = false;
                        for (int j = i + 1; j < _items.Length && !_items[j].Header; j++) if (Offered(j)) { any = true; break; }
                        if (!any) continue;
                    }
                    else if (!Offered(i)) continue;
                    _rows[n] = i;
                    _rowHeader[n] = _items[i].Header;
                    n++;
                }
                for (int i = 0; i < _items.Length; i++) { _lit[i] = _upper[i]; _plain[i] = true; }
            }
            else
            {
                // only the choices that match, best first (ties keep the list's order), no headings
                for (int i = 0; i < _items.Length; i++)
                {
                    if (_items[i].Header || !Offered(i)) continue;
                    int s = DropdownFilter.Score(_items[i].Text, letters, null);
                    if (s == DropdownFilter.NoMatch) continue;
                    int at = n;
                    while (at > 0 && _scores[at - 1] < s) { _rows[at] = _rows[at - 1]; _scores[at] = _scores[at - 1]; at--; }
                    _rows[at] = i;
                    _scores[at] = s;
                    n++;
                }
                for (int k = 0; k < n; k++)
                {
                    _rowHeader[k] = false;
                    int i = _rows[k];
                    int count = Math.Min(letters.Length, _pos.Length);
                    if (letters.Length > _pos.Length || DropdownFilter.Score(_upper[i], letters, _pos) == DropdownFilter.NoMatch) count = 0;
                    // a choice with a '<' of its own is never rich text (a name from the site or a file
                    // could hold markup): it shows plain, its letters not lit
                    if (_upper[i].IndexOf('<') >= 0) count = 0;
                    _lit[i] = count == 0 ? _upper[i] : DropdownFilter.Lit(_upper[i], _pos, count, Accent);
                    _plain[i] = count == 0;
                }
            }
            _count = n;
            Window.Clamp(n);
            if (Cursor >= n) Cursor = DropdownFilter.FirstChoice(_items, _rows, n);
        }
    }
}
