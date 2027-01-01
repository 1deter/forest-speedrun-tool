using System;

namespace ForestOverlay.Data
{
    /// A key an open list reads (Core/Dropdown turns IMGUI's events into these).
    public enum ListKey { None, Up, Down, Enter, Back, Clear, Char, Tab }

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
    // A list that also takes a new value (FreeText: a spot's group; mock
    // T-0712-practice.html new2, TAB COMPLETE / ENTER KEEP): Enter keeps the
    // typed letters unless the runner lit a row (arrows or the mouse), Tab
    // completes the letters to the lit match, letters typed then taken back
    // to nothing and Enter keep nothing (no group).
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

        /// A list that also takes a new value (a spot's group): Enter keeps the typed letters
        /// (TakeTyped; "" once letters were typed and taken back: no value) unless the runner
        /// lit a row with the arrows or the mouse; Tab completes the letters to the lit match.
        public bool FreeText;

        /// A list of the game's items (T-0863): while some choice holds the typed letters
        /// together, the choices that only hold them spread out are not listed.
        public bool Tight;

        /// A plain pick list (T-0997): letters, Backspace and Ctrl+A do nothing, so a short fixed list is not a search
        /// field; Up / Down / Enter / the wheel and a click work as ever.
        public bool NoFilter;
        private string _typedChosen;
        private bool _userLit, _edited;

        /// The lit row is the runner's (arrows or the mouse), not the list's own best
        /// match: on a FreeText list only that one is taken by Enter, so only it is banded.
        public bool UserLit { get { return _userLit; } }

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

        /// Choices already made elsewhere (index = item), not offered: an item capped already
        /// (the item caps' add row is the one caller). Null for none. A checkpoint's event list
        /// sets none: an event can fire more than once, so two checkpoints may share one. A
        /// caller that changes the flags in place calls Changed.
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
            AllSelected = false;
            _chosen = -1;
            _typedChosen = null;
            _userLit = false;
            _edited = false;
            Window.First = 0;
            _dirty = true;
            Ensure();
            Cursor = DropdownFilter.FirstChoice(_items, _rows, _count);
        }

        /// Whether any choice is offered on a list opened on `selected`: a list with none (one
        /// profile, a group with no other group) shows no chevron and does not open. Stops at
        /// the first offered choice; allocates nothing.
        public bool Offers(int selected)
        {
            for (int i = 0; i < _items.Length; i++)
                if (!_items[i].Header && i != selected && (_taken == null || i >= _taken.Length || !_taken[i])) return true;
            return false;
        }

        /// The typed letters (trimmed) are the pick's own text, any case (a FreeText list then
        /// keeps the pick).
        public bool TypedIsPick
        {
            get { return _selected >= 0 && _selected < _items.Length && string.Equals(_query.Trim(), (_items[_selected].Text ?? "").Trim(), StringComparison.OrdinalIgnoreCase); }
        }

        /// How many rows the list has now (headings counted), and how many show.
        public int Count { get { Ensure(); return _count; } }
        public int ShownRows { get { Ensure(); return ListWindow.Shown(_count); } }
        public bool Scrolls { get { Ensure(); return ListWindow.Scrolls(_count); } }

        /// The rows in slots: as many as show (at least one while letters match nothing: NO MATCH,
        /// or on a FreeText list what Enter will do).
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
            if (r >= 0 && !_rowHeader[r]) { Cursor = r; _userLit = true; }
        }

        /// The pointer left the rows for the bar: no row is the runner's any more (a FreeText list's Enter keeps the letters).
        public void Leave() { _userLit = false; }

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

        /// The wheel over the list: one row per notch; true when it moved. The caller then lights the
        /// row under the pointer (Hover), if it is over one.
        public bool Wheel(float deltaY)
        {
            Ensure();
            if (!Window.Wheel(deltaY, _count)) return false;
            KeepLitInView();
            return true;
        }

        /// The bar dragged or its track pressed: the list stands at row `first`; true when it moved.
        public bool ScrollTo(int first)
        {
            Ensure();
            int was = Window.First;
            Window.First = first;
            Window.Clamp(_count);
            if (Window.First == was) return false;
            KeepLitInView();
            return true;
        }

        // Scrolled away from the lit row: the nearest choice in view takes the light, so Enter never picks
        // one that is not shown (T-2883). The list lit it, not the runner: a FreeText list keeps the letters.
        private void KeepLitInView()
        {
            if (Cursor < 0 || Window.IsShown(Cursor, _count, _rowHeader)) return;
            int shown = ListWindow.Shown(_count);
            bool up = Cursor >= Window.First + shown;   // it went out at the bottom: the last choice in view
            for (int k = 0; k < shown; k++)
            {
                int r = Window.RowAt(up ? shown - 1 - k : k, _count, _rowHeader);
                if (r < 0 || _rowHeader[r]) continue;
                Cursor = r;
                _userLit = false;
                return;
            }
        }

        /// A key; true when the list used it. Enter chooses the lit row (TakeChosen).
        public bool Key(ListKey k, char c)
        {
            Ensure();
            if (NoFilter && (k == ListKey.Back || k == ListKey.Clear || k == ListKey.Char || k == ListKey.Tab)) return true;
            if (k != ListKey.Clear && k != ListKey.Back && k != ListKey.Char) AllSelected = false;
            switch (k)
            {
                case ListKey.Up:
                case ListKey.Down:
                    Cursor = DropdownFilter.Step(_items, _rows, _count, Cursor, k == ListKey.Up ? -1 : 1);
                    Window.Reveal(Cursor, _count, _rowHeader);
                    _userLit = true;
                    return true;
                case ListKey.Enter:
                    bool lit = Cursor >= 0 && Cursor < _count && !_rowHeader[Cursor];
                    if (!FreeText) { if (lit) _chosen = _rows[Cursor]; }
                    else if (lit && _userLit) _chosen = _rows[Cursor];
                    else if (_query.Trim().Length > 0) _typedChosen = _query.Trim();
                    else if (_edited) _typedChosen = "";          // letters typed and taken back: no value
                    else if (_selected >= 0) _chosen = _selected;   // nothing touched: the pick stays
                    else _typedChosen = "";
                    return true;
                case ListKey.Tab:
                    // complete the letters to the lit match (a FreeText list; Enter then keeps it)
                    if (FreeText && Cursor >= 0 && Cursor < _count && !_rowHeader[Cursor])
                    {
                        SetQuery(_items[_rows[Cursor]].Text ?? "");
                        _edited = true;
                    }
                    return true;
                case ListKey.Back:
                    if (_query.Length > 0) _edited = true;
                    SetQuery(AllSelected ? "" : DropdownFilter.Back(_query));
                    return true;
                case ListKey.Clear:
                    // Ctrl+A selects the typed letters, as a text field does; Backspace or a letter then
                    // takes them (T-0998, author QA 2026-12-19 #42: it cleared them at once)
                    AllSelected = _query.Length > 0;
                    return true;
                case ListKey.Char:
                    string from = AllSelected ? "" : _query;
                    string q = DropdownFilter.Type(from, c);
                    if (ReferenceEquals(q, from)) return c != '\0' && !char.IsControl(c);
                    _edited = true;
                    SetQuery(q);
                    return true;
            }
            return false;
        }

        /// Ctrl+A selected the typed letters (Backspace or a letter replaces them).
        public bool AllSelected { get; private set; }

        private void SetQuery(string q)
        {
            AllSelected = false;
            if (string.Equals(q, _query)) return;
            _query = q ?? "";
            _queryUpper = _query.ToUpperInvariant();
            _dirty = true;
            Ensure();
            // the lit row: the best match while typing, the first choice once the letters are gone
            // (lit by the list, not the runner: a FreeText list's Enter keeps the letters)
            Cursor = DropdownFilter.FirstChoice(_items, _rows, _count);
            _userLit = false;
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
                // only the choices that match, best first (ties keep the list's order; on a Tight list
                // the shorter name, then A-Z, as the Values picker: MODERN BOW before MODERN BOW FLASHLIGHT), no headings;
                // a Tight list (the game's items, T-0863) leaves out spread letters once a choice holds them together
                bool together = false;
                if (Tight)
                    for (int i = 0; i < _items.Length && !together; i++)
                        together = !_items[i].Header && Offered(i) && DropdownFilter.Together(_items[i].Text, letters);
                for (int i = 0; i < _items.Length; i++)
                {
                    if (_items[i].Header || !Offered(i)) continue;
                    if (together && !DropdownFilter.Together(_items[i].Text, letters)) continue;
                    int s = DropdownFilter.Score(_items[i].Text, letters, null);
                    if (s == DropdownFilter.NoMatch) continue;
                    int at = n;
                    while (at > 0 && (_scores[at - 1] < s || (Tight && _scores[at - 1] == s && ShorterFirst(i, _rows[at - 1]))))
                    { _rows[at] = _rows[at - 1]; _scores[at] = _scores[at - 1]; at--; }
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

        // A Tight list's tie: item a goes before item b when its name is shorter, then A-Z.
        private bool ShorterFirst(int a, int b)
        {
            if (_upper[a].Length != _upper[b].Length) return _upper[a].Length < _upper[b].Length;
            return string.CompareOrdinal(_upper[a], _upper[b]) < 0;
        }
    }
}
