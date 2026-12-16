using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // A value that opens a list (T-0774, one list form everywhere; ui-pass.md
    // *The closing review* rounds 6-12, decisions.md *The closing review of
    // the UI pass*; mocks T-0712-deaths.html pracOpen / FALLBACK,
    // T-0712-practice.html cmp / cmpT / cpitem / cpevent, T-0712-edithud.html
    // profile). Every list behaves the same:
    //   - closed, the row shows its value and one thin chevron after it, both
    //     8 units off the row's right edge; a click anywhere on the row opens;
    //   - open, the choices are rows under the row, flush left with the
    //     labels, no box; the page's rows below move down (Height counts the
    //     open list: the caller adds it to its y); the lit row is a faint band;
    //     the caller's label takes LabelTint (the menu's yellow while open);
    //   - the pick turns grey on the row's value with a yellow caret after it;
    //     typed letters replace it and narrow the list, matched letters yellow
    //     (every list, short ones too); arrows + Enter or a click choose; the
    //     pick and the choices taken elsewhere (SetTaken) are not offered; a
    //     list with nothing to offer shows no chevron and does not open (a
    //     FreeText list still opens: it takes a new value);
    //   - ESC closes and the pick stays (the window's Esc path: CloseAll);
    //   - at most 8 rows show (Data/ListWindow), the wheel over a list that
    //     scrolls moves it one row, the flat bar at the right (Core/FlatBar);
    //     the wheel elsewhere moves the page; opening (and growing as letters
    //     are typed) scrolls a block-scrolled page so the whole list shows
    //     (BlockFrame.Show);
    //   - a row being added (Adding: an item cap, a checkpoint's item) opens
    //     with no pick and is itself the typing line, the letters at its left.
    // The state (rows, letters, lit row, scroll) is Data/ListPick, rebuilt only
    // when the letters change; nothing allocates per frame.
    //
    // Immediate-mode IMGUI gives a control drawn earlier the click first, so
    // while a list is open a page calls BeginFrame first thing (after its
    // BeginScrollView): it takes every MouseDown and the wheel and keeps the
    // click's place in screen points; the open list reads it when it draws;
    // the wheel it takes only over an open list that scrolls.
    // A page that does not call it still works: the list takes the presses
    // that land on it, and a press elsewhere closes it. One list is open at a
    // time; a page that stops drawing it (a tab change) closes it.
    //
    //     Dropdown.BeginFrame();
    //     dd.SetItems(items);
    //     int picked = dd.Draw(new Rect(x, y, w, rowH), selectedIndex, "none");
    //     label tinted dd.LabelTint(white);  if (picked >= 0) ...;  y += dd.Height;
    //
    // The game's own option rows (Modules/OptionMenusModule, T-0588) still
    // place a box they draw themselves (Place) and open the older panel over
    // it (DrawMenu, with its filter line): T-0780 moves them onto Draw.
    // ------------------------------------------------------------------
    public sealed class Dropdown
    {
        private static Dropdown _open;
        private static bool _clickSeen, _wasOpen;
        private static Vector2 _clickScreen;

        private DropdownItem[] _items = new DropdownItem[0];
        private GUIContent[] _text = new GUIContent[0], _mark = new GUIContent[0];
        private readonly GUIContent _value = new GUIContent("");
        private float[] _tw = new float[0], _mw = new float[0];
        private float _boxW, _menuW, _filterW, _measuredK = -1f;
        private bool _measured;
        private Rect _box;
        private int _selected = -1;
        private int _drawnFrame = -1;

        // The in-place list (T-0774).
        private readonly ListPick _pick = new ListPick();
        private Rect _rowRect;
        private bool _placed;            // the box is the caller's (Place): the older panel (DrawMenu)
        private int _size = 13;
        private float _listRowH = 24f;
        private GUIContent[] _rich = new GUIContent[0];
        private readonly GUIContent _typed = new GUIContent("");
        private readonly GUIContent _noMatch = new GUIContent("NO MATCH");
        private readonly GUIContent _freeHint = new GUIContent("");
        private readonly GUIContent _keepHint = new GUIContent("ENTER KEEPS IT");
        private int _shownSlots;         // the slots the page was last scrolled to show (BlockFrame.Show)
        private Rect _listScreen;        // the open list in screen points, for BeginFrame's wheel
        private Vector2 _lastMouse, _lastScreenMouse;

        private static Vector2 ScreenMouse()
        {
            Event e = Event.current;
            return e != null ? GUIUtility.GUIToScreenPoint(e.mousePosition) : Vector2.zero;
        }

        // The older panel's look (T-0622) and its filter line (T-0512), for Place.
        private bool _menu;
        private float _boxH = DropdownMath.RowH;
        private int[] _rows = new int[0];
        private int _first;
        private static float _wheel;
        private bool _filter;
        private string _query = "", _rowsFor;
        private int _rowsSel = -2;
        private int _n;
        private int[] _scores = new int[0], _pos = new int[DropdownFilter.MaxQuery];
        private GUIContent[] _lit = new GUIContent[0], _group = new GUIContent[0];
        private bool[] _plain = new bool[0];
        private readonly GUIContent _queryText = new GUIContent("");
        private int _cursor = -1;
        private bool _enter;
        private bool _reveal;
        private static readonly GUIContent FilterHint = new GUIContent("TYPE TO FILTER");
        private static readonly GUIContent NoMatchText = new GUIContent("NO MATCH");

        /// The value's gap from the row's right edge, and the chevron's gap from the value.
        public const float Edge = 8f, ChevronGap = 6f;

        /// The window's look (13 / 24) or the fullscreen menu's (15 / 28).
        public void Configure(bool menu)
        {
            _menu = menu;
            _boxH = menu ? DropdownMath.BoxH : DropdownMath.RowH;
            Look(menu ? 15 : 13, menu ? 28f : 24f);
        }

        /// The value's and the choices' text size and a choice row's height (36 / 44 of the
        /// page's row in the mocks).
        public void Look(int textSize, float listRowH)
        {
            if (textSize != _size) { _size = textSize; _styled = -1; }
            _listRowH = listRowH;
        }

        /// True while this list is open.
        public bool IsOpen { get { return _open == this; } }

        /// True while any list is open: what is not the list must not react to the pointer
        /// (hover colours, tooltips) nor the keys; the pages check this.
        public static bool AnyOpen { get { return _open != null; } }

        /// True while an older panel (Place / DrawMenu) is open over its page: the page's wheel waits.
        public static bool PanelOpen { get { return _open != null && _open._placed; } }

        /// The widest the value may be, 0 = no cap: a longer one is cut at its left.
        public float MaxWidth;

        /// The older panel slides up to stay inside the view (the game's option menus, T-0588).
        public bool FitScreen;

        /// A row being added: it opens with no pick and is the typing line (letters at its left).
        public bool Adding;

        /// The list also takes a new value: Enter with letters that match no choice keeps them;
        /// read with TakeTyped after Draw (a spot's group).
        public bool FreeText { get { return _pick.FreeText; } set { _pick.FreeText = value; } }
        private string _typedPick;

        /// A FreeText list's row while the letters match no choice: what Enter will do (upper
        /// case, e.g. "ENTER MAKES A NEW GROUP"). Mock T-0712-practice.html new2.
        public string FreeTextHint
        {
            get { return _freeHint.text; }
            set { string t = (value ?? "").ToUpperInvariant(); if (!string.Equals(t, _freeHint.text)) _freeHint.text = t; }
        }

        /// The empty value (selected -1) shows grey: a stored choice that is not among the
        /// choices now (Compare to a runner no longer on the board).
        public bool DimEmpty;
        /// The new value FreeText kept on this frame (null none).
        public string TakeTyped() { string t = _typedPick; _typedPick = null; return t; }

        /// The value's last drawn place (value and chevron; the page's own units).
        public Rect Box { get { return _box; } }

        /// While open: the open list's place and the choice under the pointer (-1 none), as
        /// of its last draw - for a picture beside the list (the Runs tab's spawn map, T-0605).
        public Rect MenuRect { get; private set; }
        public int Hot { get; private set; }

        /// The row's label colour: the menu's yellow while its list is open.
        public Color LabelTint(Color normal) { return IsOpen ? MenuRows.Yellow : normal; }

        /// The choices. Cheap when the list is the same array as before; the texts are
        /// upper-cased like the game's own menus.
        public void SetItems(DropdownItem[] items)
        {
            if (ReferenceEquals(items, _items)) return;
            _items = items ?? new DropdownItem[0];
            _pick.SetItems(_items);
            _rows = new int[_items.Length];
            _scores = new int[_items.Length];
            _first = 0;
            _text = new GUIContent[_items.Length];
            _mark = new GUIContent[_items.Length];
            _lit = new GUIContent[_items.Length];
            _rich = new GUIContent[_items.Length];
            _plain = new bool[_items.Length];
            _group = new GUIContent[_items.Length];
            for (int i = 0; i < _items.Length; i++)
            {
                _text[i] = new GUIContent(_items[i].Text.ToUpperInvariant());
                _mark[i] = new GUIContent(_items[i].Mark.ToUpperInvariant());
                _lit[i] = new GUIContent("");
                _rich[i] = new GUIContent("");
                // while letters are typed, an option with no mark of its own shows its group in grey
                string g = _items[i].Header || _items[i].Mark.Length > 0 ? "" : DropdownFilter.GroupOf(_items, i);
                _group[i] = new GUIContent(g.ToUpperInvariant());
            }
            _filter = DropdownFilter.HasFilter(_items);
            _rowsFor = null;
            _measured = false;
                        if (_selected >= _items.Length) _selected = -1;
        }

        /// Choices already made elsewhere (index = item), not offered; null for none: an item
        /// capped already (the item caps' add row). A checkpoint's event list sets none, an event
        /// can fire more than once. Flags changed in place: call TakenChanged.
        public void SetTaken(bool[] taken) { _pick.SetTaken(taken); }
        public void TakenChanged() { _pick.Changed(); }

        /// The value's room in a row: the longest choice, the chevron and the right edge (not the
        /// label); a row of fields sizes its field by it.
        public float Width
        {
            get
            {
                InStyles();
                if (_inWFor != _items || _inWK != WinPx.K || _inWSize != _size)
                {
                    _inWFor = _items; _inWK = WinPx.K; _inWSize = _size;
                    _inW = 0f;
                    // an open row draws the choice's grey mark (a time, SUGGESTED) right-aligned on
                    // it: the room holds both, so the mark never overlaps the name (I-0198)
                    for (int i = 0; i < _items.Length; i++)
                    {
                        if (_items[i].Header) continue;
                        float mw = _mark[i].text.Length > 0 ? WinPx.CalcSize(_inMark, _mark[i]).x + MarkGap : 0f;
                        _inW = Mathf.Max(_inW, WinPx.CalcSize(_inValue, _text[i]).x + ChipRoom(i) + mw);
                    }
                }
                float w = MaxWidth > 0f ? Mathf.Min(_inW, MaxWidth) : _inW;
                return w + ChevronGap + ChevronSide(_listRowH) + Edge + 2f;
            }
        }
        private DropdownItem[] _inWFor;
        private float _inW, _inWK = -1f;
        private int _inWSize;

        /// The row's height with its open list under it: what the caller adds to its y.
        public float Height { get { return _placed ? _boxH : _rowRect.height + ListHeight; } }

        /// The open list's height under the row (0 closed).
        public float ListHeight { get { return IsOpen && !_placed ? _pick.Slots * _listRowH : 0f; } }

        /// Closes whichever list is open (a tab or a category change, the window's Esc): the
        /// pick stays as it was.
        public static void CloseAll() { if (_open != null) { _open._query = ""; GUI.FocusControl(""); GUIUtility.keyboardControl = 0; } _open = null; _clickSeen = false; _wasOpen = false; }

        /// Call right after the page's BeginScrollView (or at the top of a page with no
        /// scroll view): takes the clicks, the wheel and the keys while a list is open.
        public static void BeginFrame()
        {
            // a list that just closed leaves no focus on its row: the page's arrows and Enter work again
            if (_open == null)
            {
                if (_wasOpen) { _wasOpen = false; GUI.FocusControl(""); GUIUtility.keyboardControl = 0; }
                return;
            }
            _wasOpen = true;
            if (_open._drawnFrame < Time.frameCount - 1) { CloseAll(); return; }   // its page is gone
            Event e = Event.current;
            if (e == null) return;
            if (e.type == EventType.MouseDown)
            {
                // kept in screen points: read where the list is drawn (ClickHere), inside a scroll view too (T-0583)
                _clickScreen = GUIUtility.GUIToScreenPoint(e.mousePosition);
                _clickSeen = true;
                e.Use();
            }
            else if (e.type == EventType.ScrollWheel)
            {
                // over an open list that scrolls: the list's; elsewhere the page's (I-0194)
                if (_open._placed || (_open._pick.Scrolls && _open._listScreen.Contains(GUIUtility.GUIToScreenPoint(e.mousePosition))))
                {
                    _wheel += e.delta.y;
                    e.Use();
                }
            }
            else if (e.type == EventType.KeyDown) _open.Key(e);
        }

        /// The open list's keys, read in the window module's own OnGUI before its GUI.Window:
        /// IMGUI hands a key event to a window's function only while that window has its
        /// focus, which the click that opened the list does not always give (in-game check,
        /// 2026-12-13). Used here, so the window's BeginFrame does not see them again.
        public static void TakeKeys()
        {
            Event e = Event.current;
            if (_open == null || e == null || e.type != EventType.KeyDown) return;
            if (_open._drawnFrame < Time.frameCount - 1) return;   // its page is gone; BeginFrame closes it
            _open.Key(e);
        }

        // A key while this list is open. Esc is left to the window (EscLeavesBox / the pause
        // path), which closes the list with CloseAll.
        private void Key(Event e)
        {
            KeyCode k = e.keyCode;
            if (k == KeyCode.Escape) return;
            if (_placed) { PanelKey(e); return; }
            bool ctrl = e.control || e.command;
            ListKey lk = ListKey.None;
            if (k == KeyCode.UpArrow) lk = ListKey.Up;
            else if (k == KeyCode.DownArrow) lk = ListKey.Down;
            else if (k == KeyCode.Return || k == KeyCode.KeypadEnter) { lk = ListKey.Enter; }
            else if (k == KeyCode.Tab) lk = ListKey.Tab;
            else if (k == KeyCode.Backspace) lk = ListKey.Back;
            else if (ctrl && k == KeyCode.A) lk = ListKey.Clear;
            else if (ctrl) return;
            else if (e.character != '\0') lk = ListKey.Char;
            else if (k == KeyCode.None) return;
            // every other key (a letter's KeyDown without its character, Tab, F-keys) is the list's while it is open
            if (lk != ListKey.None) _pick.Key(lk, e.character);
            e.Use();
        }

        // The older panel (Place): its filter line takes letters past six choices.
        private void PanelKey(Event e)
        {
            KeyCode k = e.keyCode;
            bool ctrl = e.control || e.command;
            if (k == KeyCode.UpArrow || k == KeyCode.DownArrow)
            {
                _cursor = DropdownFilter.Step(_items, _rows, _n, _cursor, k == KeyCode.UpArrow ? -1 : 1);
                _reveal = true;
            }
            else if (k == KeyCode.Return || k == KeyCode.KeypadEnter) _enter = true;
            else if (!_filter) return;   // a short list takes no letters
            else if (k == KeyCode.Backspace) _query = DropdownFilter.Back(_query);
            else if (ctrl && k == KeyCode.A) _query = "";
            else if (ctrl) return;
            else if (e.character != '\0') _query = DropdownFilter.Type(_query, e.character);
            else if (k == KeyCode.None) return;
            e.Use();
        }

        /// Opens this list now (what a click on its row does).
        public void Open()
        {
            if (IsOpen) return;
            if (_open != null) _open._query = "";
            _open = this;
            _clickSeen = false;
            _first = 0;
            _wheel = 0f;
            _query = "";
            _rowsFor = null;
            _cursor = -1;
            _enter = false;
            _pick.Open(Adding ? -1 : _selected);
            _shownSlots = -1;
            _lastMouse = WinPx.Mouse;
            _lastScreenMouse = ScreenMouse();
            // the letters come here, not to a text box that had the keys (T-0512)
            GUI.FocusControl(""); GUIUtility.keyboardControl = 0;
        }

        /// Closes this list if it is the open one (the pick stays).
        public void Close() { if (IsOpen) CloseAll(); }

        // ---- the in-place row (T-0774) ----------------------------------------

        /// The row `row` (the page's units, from the label's left to the row's right edge):
        /// the value `selected` (-1: `emptyText`) with its chevron at the right; open, the
        /// choices under it. Returns the chosen item on the frame it was chosen, else -1.
        /// The caller draws the label (LabelTint) and adds Height to its y.
        public int Draw(Rect row, int selected, string emptyText)
        {
            Styles();
            InStyles();
            _placed = false;
            _drawnFrame = Time.frameCount;
            _rowRect = row;
            _selected = selected;
            if (!ReferenceEquals(emptyText, _emptyFor)) { _emptyFor = emptyText; _emptyUpper = (emptyText ?? "").ToUpperInvariant(); }
            string t = selected >= 0 && selected < _text.Length ? _text[selected].text : _emptyUpper;
            if (!string.Equals(_value.text, t)) _value.text = t;
            Event e = Event.current;

            if (!IsOpen)
            {
                // nothing to offer (one profile, no other category): no chevron, no open (I-0195)
                bool offers = FreeText || _pick.Offers(Adding ? -1 : selected);
                DrawClosed(row, e, offers);
                if (offers && GUI.enabled && WinPx.Button(row, GUIContent.none, MenuRows.Flat) && !AnyOpen) Open();
                if (!IsOpen) return -1;
            }
            int picked = OpenRow(row, e);
            return picked;
        }

        private void DrawClosed(Rect row, Event e, bool offers)
        {
            float side = offers ? ChevronSide(row.height) : -ChevronGap;   // no chevron: the value at the edge
            float right = row.xMax - Edge;
            float vw = ValueWidth(_value);
            float vx = right - side - ChevronGap - vw;
            if (MaxWidth > 0f && vw > MaxWidth) { vx = right - side - ChevronGap - MaxWidth; vw = MaxWidth; }
            vx = Mathf.Max(vx, row.x);
            _box = new Rect(vx, row.y, right - vx, row.height);
            if (e == null || e.type != EventType.Repaint) { BlockFrame.Note(row); return; }
            bool hot = offers && GUI.enabled && !AnyOpen && row.Contains(WinPx.Mouse);
            bool dim = DimEmpty && _selected < 0;
            Color tint = !GUI.enabled || dim ? MenuRows.Grey : hot ? MenuRows.Hover : MenuRows.White;
            Tinted(new Rect(vx, row.y, right - side - ChevronGap - vx, row.height), _value, _inValue, tint);
            if (offers) Chevron.Draw(right - side * 0.5f, row.y + row.height * 0.5f, side, GUI.enabled ? (hot ? MenuRows.Hover : MenuRows.Grey) : MenuRows.Faint, ChevronDir.Down);
        }

        // The open row and its choices; returns the chosen item, else -1.
        private int OpenRow(Rect row, Event e)
        {
            float h = _listRowH;
            int slots = _pick.Slots;
            bool scrolls = _pick.Scrolls;
            float listTop = row.yMax;
            Rect list = new Rect(row.x - BandPad, listTop, row.width + BandPad, slots * h);
            MenuRect = list;
            float barRoom = scrolls ? FlatBar.Width + 6f : 0f;
            // in screen points for BeginFrame's wheel (it runs in the page's group, maybe not this one)
            float px = WinPx.K;
            Vector2 s0 = GUIUtility.GUIToScreenPoint(new Vector2(list.x * px, list.y * px));
            _listScreen = new Rect(s0.x, s0.y, list.width * px, list.height * px);
            // opened, or grown as letters are typed: a block-scrolled page shows the row and the whole list (I-0194)
            if (slots > _shownSlots && e != null && e.type == EventType.Repaint)
            {
                _shownSlots = slots;
                BlockFrame.Show(new Rect(row.x, row.y, row.width, row.height + slots * h));
            }

            // the press: kept by BeginFrame, or this event's own (a page that does not call BeginFrame)
            bool pressed = false;
            Vector2 click = Vector2.zero;
            if (_clickSeen) { _clickSeen = false; pressed = true; click = ClickHere(); }
            else if (e != null && e.type == EventType.MouseDown) { pressed = true; click = WinPx.Mouse; }
            else if (e != null && e.rawType == EventType.MouseDown && e.type == EventType.Used) { CloseAll(); return -1; }   // taken by a control above: outside
            if (pressed)
            {
                if (e != null && e.type == EventType.MouseDown) e.Use();
                int slot = list.Contains(click) && click.x < list.xMax - barRoom ? (int)((click.y - listTop) / h) : -1;
                if (slot >= 0 && slot < slots)
                {
                    int it = _pick.Click(slot);
                    if (it < 0) return -1;   // a heading: stays open
                }
                else { CloseAll(); return -1; }   // the row itself or outside: closes, the pick stays
            }

            // the wheel, over the list or anywhere while it is open (BeginFrame took it)
            if (e != null && e.type == EventType.ScrollWheel && scrolls && list.Contains(WinPx.Mouse)) { _wheel += e.delta.y; e.Use(); }
            if (_wheel != 0f) { if (scrolls) _pick.Wheel(_wheel); _wheel = 0f; }

            string typedNew = _pick.TakeTyped();
            if (typedNew != null) { _typedPick = typedNew; CloseAll(); return -1; }
            int chosen = _pick.TakeChosen();
            if (chosen >= 0)
            {
                _selected = chosen;
                CloseAll();
                return chosen;
            }

            // the mouse lights the row it moves over; the arrows light theirs
            Vector2 m = WinPx.Mouse;
            Vector2 ms = ScreenMouse();
            Hot = -1;
            if (list.Contains(m))
            {
                int slot = (int)((m.y - listTop) / h);
                Hot = _pick.ItemAt(slot);
                // moved on the screen, not the page scrolled under it: the runner lit this row
                if (ms != _lastScreenMouse) _pick.Hover(slot);
            }
            _lastScreenMouse = ms;

            DrawOpenValue(row, e);
            // the rows, noted as the page's rows (they move what is under them down)
            float textR = list.xMax - barRoom - Edge;
            int lit = _pick.Cursor;
            bool typed = _pick.Typed;
            for (int k = 0; k < slots; k++)
            {
                Rect r = new Rect(list.x, listTop + k * h, list.width - barRoom, h);
                int rowIx = _pick.RowAt(k);
                int it = rowIx < 0 ? -1 : _pick.ItemOfRow(rowIx);
                if (it < 0)
                {
                    // a FreeText list says what Enter does with the letters (mock new2: ENTER KEEP)
                    GUIContent none = !FreeText ? _noMatch : _pick.TypedIsPick || _freeHint.text.Length == 0 ? _keepHint : _freeHint;
                    Tinted(new Rect(row.x, r.y, textR - row.x, h), none, _inRow, MenuRows.Grey);
                    continue;
                }
                if (_items[it].Header)
                {
                    Tinted(new Rect(row.x, r.y + 3f, textR - row.x, h - 3f), _text[it], _inHead, MenuRows.Grey);
                    continue;
                }
                // On a FreeText list the list's own best match is not banded: Enter keeps the
                // letters then, so only a row the runner lit looks lit (T-0774 checker).
                bool on = rowIx == lit && (!FreeText || _pick.UserLit);
                if (on && e != null && e.type == EventType.Repaint) MenuRows.Fill(r, new Color(1f, 1f, 1f, 0.08f));
                float cx = Chip(it, row.x, r.y, h);
                Rect tr = new Rect(cx, r.y, textR - cx, h);
                if (typed && !_pick.Plain(it))
                {
                    string s = _pick.LitText(it);
                    if (!ReferenceEquals(_rich[it].text, s)) _rich[it].text = s;
                    WinPx.Label(tr, _rich[it], on ? _inRichOn : _inRichOff);
                }
                else WinPx.Label(tr, _text[it], on ? _inRowOn : _inRow);
                GUIContent mk = _mark[it].text.Length > 0 ? _mark[it] : typed ? _group[it] : null;
                if (mk != null && mk.text.Length > 0) WinPx.Label(tr, mk, _inMark);
            }
            if (scrolls)
                FlatBar.Paint(new Rect(list.xMax - FlatBar.Width, listTop, FlatBar.Width, slots * h), _pick.Count, _pick.ShownRows, _pick.Window.First);
            return -1;
        }

        // The open row's value: the pick grey with a yellow caret after it, or the typed
        // letters white; a row being added types at its left.
        private void DrawOpenValue(Rect row, Event e)
        {
            bool typed = _pick.Typed;
            if (typed && !ReferenceEquals(_typedFor, _pick.QueryUpper)) { _typedFor = _pick.QueryUpper; _typed.text = _typedFor; }
            GUIContent c = typed ? _typed : Adding ? GUIContent.none : _value;
            float vw = c == GUIContent.none ? 0f : ValueWidth(c);
            float right = row.xMax - Edge - CaretW;
            float vx = Adding ? row.x : Mathf.Max(row.x, right - vw);
            if (MaxWidth > 0f && !Adding && vw > MaxWidth) vx = right - MaxWidth;
            float vr = Adding ? Mathf.Min(row.x + vw, right) : right;
            _box = new Rect(vx, row.y, row.xMax - Edge - vx, row.height);
            if (e == null || e.type != EventType.Repaint) { BlockFrame.Note(row); return; }
            if (c != GUIContent.none) Tinted(new Rect(vx, row.y, vr - vx, row.height), c, _inValue, typed ? MenuRows.White : MenuRows.Grey);
            float ch = _size + 4f;
            MenuRows.Fill(new Rect(vr + 2f, row.y + (row.height - ch) * 0.5f, Mathf.Max(MenuRows.Px, 1.5f), ch), MenuRows.Yellow);
        }

        private string _typedFor, _emptyFor, _emptyUpper = "";
        private const float BandPad = 6f, CaretW = 6f, MarkGap = 12f;

        private float ValueWidth(GUIContent c) { return WinPx.CalcSize(_inValue, c).x; }

        private static float ChevronSide(float rowH)
        {
            // thin: the size the rows' text would give it, never a box's caret
            float px = ChevronImage.Side(rowH * WinPx.K * 0.7f);
            return px / WinPx.K;
        }

        private static void Tinted(Rect r, GUIContent c, GUIStyle s, Color tint)
        {
            Color was = GUI.color;
            GUI.color = new Color(tint.r, tint.g, tint.b, tint.a * was.a);
            WinPx.Label(r, c, s);
            GUI.color = was;
        }

        // ---- the older panel over a placed box (the game's option rows, T-0588; T-0780) ----

        /// Where the box is and which option it shows, for a box the caller draws itself (the
        /// game's own option row, T-0588): draws nothing, takes no click. Call it every frame
        /// the list may be open; DrawMenu draws the panel over it.
        public void Place(Rect box, int selected)
        {
            Styles();
            Measure();
            _placed = true;
            _selected = selected;
            _drawnFrame = Time.frameCount;
            _box = box;
            string t = selected >= 0 && selected < _text.Length ? _text[selected].text : "";
            if (!string.Equals(_value.text, t)) _value.text = t;
        }

        /// The placed box's panel, drawn over everything (call it last on the page).
        /// `viewTop` / `viewBottom` are the visible part of the page in its own units.
        /// Returns the picked option's index on the frame it was picked, else -1. An in-place
        /// list (Draw) draws its choices itself: -1.
        public int DrawMenu(float viewTop, float viewBottom)
        {
            if (!IsOpen || !_placed || _items.Length == 0) return -1;
            // the open panel lies over the page's rows: not one of them (a block-scrolled page, T-0775)
            BlockFrame.Mute();
            try
            {
                Styles();
                Measure();
                _drawnFrame = Time.frameCount;
                return DrawOver(viewTop, viewBottom);
            }
            finally { BlockFrame.Unmute(); }
        }

        // The click, in this page's units (it was kept in screen points).
        private static Vector2 ClickHere()
        {
            Vector2 p = GUIUtility.ScreenToGUIPoint(_clickScreen);
            return WinPx.K == 1f ? p : p / WinPx.K;
        }

        // The rows under the pick, rebuilt only when the letters or the pick change.
        private void BuildRows()
        {
            if (ReferenceEquals(_rowsFor, _query) && _rowsSel == _selected) return;
            bool typedNow = _query.Length > 0, typedBefore = !string.IsNullOrEmpty(_rowsFor);
            _rowsFor = _query;
            _rowsSel = _selected;
            string letters = DropdownFilter.Letters(_query);
            _n = DropdownFilter.Rows(_items, _selected, letters, _rows, _scores);
            if (letters.Length > 0)
                for (int k = 0; k < _n; k++)
                {
                    int i = _rows[k];
                    int count = Mathf.Min(letters.Length, _pos.Length);
                    if (letters.Length > _pos.Length || DropdownFilter.Score(_text[i].text, letters, _pos) == DropdownFilter.NoMatch) count = 0;
                    // a choice with a '<' of its own is never rich text (a name from the site or a file could
                    // hold markup): it shows plain, its letters not lit
                    if (_text[i].text.IndexOf('<') >= 0) count = 0;
                    _lit[i].text = DropdownFilter.Lit(_text[i].text, _pos, count, AccentHex());
                    _plain[i] = count == 0;
                }
            _queryText.text = _query.ToUpperInvariant();
            // the lit row starts on the first row, the best match once letters are typed
            if (typedNow || typedBefore || _cursor < 0) { _cursor = DropdownFilter.FirstChoice(_items, _rows, _n); _first = 0; }
            else if (_cursor >= _n) _cursor = DropdownFilter.FirstChoice(_items, _rows, _n);
        }

        private static string _accentHex;
        private static Color _accentFor;
        private static string AccentHex()
        {
            Color c = UiKit.Accent;
            if (_accentHex != null && c == _accentFor) return _accentHex;
            _accentFor = c;
            _accentHex = "#" + ((int)(Mathf.Clamp01(c.r) * 255f)).ToString("x2") + ((int)(Mathf.Clamp01(c.g) * 255f)).ToString("x2") +
                         ((int)(Mathf.Clamp01(c.b) * 255f)).ToString("x2");
            return _accentHex;
        }

        // The open list over its box (the fullscreen menu, or a list with a filter line): one
        // panel from the box's top - the pick, the filter line (T-0512), the rows.
        private int DrawOver(float viewTop, float viewBottom)
        {
            const float rowH = DropdownMath.OverRowH, headH = DropdownMath.HeaderH, pickH = DropdownMath.OverRowH;
            BuildRows();
            bool typed = _query.Length > 0;
            int n = _n;
            float lineH = _filter ? rowH : 0f;
            float topH = pickH + lineH;           // the pick and the filter line stay put; the rows scroll
            float top = _box.y - 1f;
            float maxH = Mathf.Min(340f + lineH, FitScreen ? viewBottom - viewTop - 8f : viewBottom - top - 4f);
            int fitAll = DropdownMath.OverFit(_items, _rows, n, 0, maxH, topH, rowH, headH);
            bool scrolls = fitAll < n;
            if (_wheel != 0f)
            {
                if (scrolls) _first = RowScroll.Wheel(_first, _wheel, n, fitAll);
                _wheel = 0f;
            }
            if (_reveal) { _reveal = false; if (scrolls) _first = DropdownFilter.Reveal(_first, _cursor, fitAll, n); }
            _first = RowScroll.Clamp(_first, n, scrolls ? fitAll : n);
            int shown = DropdownMath.OverFit(_items, _rows, n, _first, maxH, topH, rowH, headH);
            float h = n == 0 ? topH + 2f + (typed ? rowH : 0f) : DropdownMath.OverHeight(_items, _rows, n, _first, shown, topH, rowH, headH);
            if (FitScreen) top = DropdownMath.FitTop(top, h, viewTop, viewBottom);
            float w = Mathf.Max(_menuW, Mathf.Max(_boxW, _box.width) + 2f);
            if (typed) w = Mathf.Max(w, _filterW);   // the panel keeps its width while typing
            if (MaxWidth > 0f) w = Mathf.Max(_box.width + 2f, Mathf.Min(w, MaxWidth + 2f));
            Rect panel = new Rect(_box.x - 1f, top, w, h);
            MenuRect = panel;
            Hot = DropdownMath.HitOver(_items, _rows, n, _first, shown, panel.x, panel.y, panel.width, topH, rowH, headH, WinPx.Mouse.x, WinPx.Mouse.y);
            Rect line = new Rect(panel.x + 1f, panel.y + 1f + pickH, panel.width - 2f, lineH);
            int picked = -1;

            if (_enter)
            {
                _enter = false;
                if (_cursor >= 0 && _cursor < n && !_items[_rows[_cursor]].Header) { picked = _rows[_cursor]; _selected = picked; _query = ""; _open = null; }
            }
            if (picked < 0 && _clickSeen)
            {
                _clickSeen = false;
                Vector2 click = ClickHere();
                if (_filter && line.Contains(click)) { }   // the filter line: keeps the list open
                else
                {
                    // past the filter line, the rows start lineH lower: hit-test as if the pick row were that tall
                    int hit = DropdownMath.HitOver(_items, _rows, n, _first, shown, panel.x, panel.y, panel.width, topH, rowH, headH, click.x, click.y);
                    if (hit == -2) { _query = ""; _open = null; }
                    else if (hit >= 0) { picked = hit; _selected = hit; _query = ""; _open = null; }
                    else if (!panel.Contains(click)) { _query = ""; _open = null; }
                }
            }
            if (picked >= 0 || !IsOpen) return picked;

            // the mouse lights the row it moves over; the arrows light theirs
            Vector2 m = WinPx.Mouse;
            if (m != _lastMouse)
            {
                _lastMouse = m;
                int over = DropdownMath.HitOver(_items, _rows, n, _first, shown, panel.x, panel.y, panel.width, topH, rowH, headH, m.x, m.y);
                if (over >= 0)
                    for (int k = _first; k < _first + shown && k < n; k++) if (_rows[k] == over) { _cursor = k; break; }
            }

            Event e = Event.current;
            if (e != null && e.type == EventType.Repaint)
            {
                Fill(panel, new Color(0.031f, 0.031f, 0.031f, 1f));
                Frame(panel, UiKit.Accent);
                Rect pick = new Rect(panel.x + 1f, panel.y + 1f, panel.width - 2f, pickH);
                if (_selected >= 0 && _selected < _text.Length)
                {
                    // a picture item's pick row looks like the closed row: the cube and its see-through twin, centred (T-0722)
                    float cx = _items[_selected].Art is Color ? PickPair(_selected, pick, pickH) : Chip(_selected, pick.x + DropdownMath.PadX, pick.y, pickH);
                    WinPx.Label(new Rect(cx, pick.y, pick.xMax - DropdownMath.CaretW - cx, pickH), _text[_selected], _valueStyle);
                    if (_mark[_selected].text.Length > 0 && _selected < _tw.Length)
                    {
                        float mx = pick.x + DropdownMath.PadX + _tw[_selected] + DropdownMath.Gap;
                        WinPx.Label(new Rect(mx, pick.y, Mathf.Max(0f, pick.xMax - mx), pickH), _mark[_selected], _markStyleL);
                    }
                }
                else WinPx.Label(new Rect(pick.x + DropdownMath.PadX, pick.y, pick.width - DropdownMath.PadX - DropdownMath.CaretW, pickH), _value, _valueStyle);
                CaretUp(pick, UiKit.Accent);
                if (_filter) DrawLine(line);
                int cur = _cursor >= 0 && _cursor < n ? _rows[_cursor] : -1;
                float y = pick.yMax + lineH;
                float textW = panel.width - 2f - DropdownMath.PadX * 2f - (scrolls ? 10f : 0f);
                if (n == 0 && typed)
                    WinPx.Label(new Rect(pick.x + DropdownMath.PadX, y, textW, rowH), NoMatchText, _markStyleLeft);
                for (int k = _first; k < _first + shown && k < n; k++)
                {
                    int i = _rows[k];
                    float rh = _items[i].Header ? headH : rowH;
                    Rect row = new Rect(panel.x + 1f, y, panel.width - 2f - (scrolls ? 8f : 0f), rh);
                    y += rh;
                    if (_items[i].Header)
                    {
                        WinPx.Label(new Rect(row.x + DropdownMath.PadX, row.y + 4f, row.width - DropdownMath.PadX, rh - 4f), _text[i], _headerStyle);
                        continue;
                    }
                    bool lit = i == cur;
                    if (lit) Fill(row, new Color(1f, 1f, 1f, 0.05f));
                    float cx = Chip(i, row.x + DropdownMath.PadX, row.y, rh);
                    Rect tr = new Rect(cx, row.y, textW - (cx - row.x - DropdownMath.PadX), rh);
                    // the lit row: the okayed hover colour; while typing white, so the yellow letters show
                    bool rich = typed && !_plain[i];
                    WinPx.Label(tr, typed ? _lit[i] : _text[i], lit ? (rich ? _rowLit : _rowHover) : rich ? _rowRich : _row);
                    GUIContent mk = _mark[i].text.Length > 0 ? _mark[i] : typed ? _group[i] : null;
                    if (mk != null && mk.text.Length > 0) WinPx.Label(tr, mk, _markStyle);
                }
                if (scrolls) FlatBar.Paint(new Rect(panel.xMax - 9f, pick.yMax + lineH, 8f, h - topH - 2f), n, shown, _first);
            }
            return -1;
        }

        // The filter line: the typed letters and a blinking caret, or grey words while nothing is typed.
        private void DrawLine(Rect line)
        {
            Fill(line, new Color(1f, 1f, 1f, 0.05f));
            Rect tr = new Rect(line.x + DropdownMath.PadX, line.y, line.width - DropdownMath.PadX * 2f, line.height);
            float cx = tr.x;
            if (_query.Length > 0)
            {
                WinPx.Label(tr, _queryText, _valueStyle);
                cx += WinPx.CalcSize(_valueStyle, _queryText).x + 1f;
            }
            if (Mathf.Repeat(Time.unscaledTime, 1f) < 0.5f) Fill(new Rect(cx, line.y + (line.height - 16f) * 0.5f, 1f, 16f), Color.white);
            if (_query.Length == 0) WinPx.Label(new Rect(cx + 4f, tr.y, tr.width - 4f, tr.height), FilterHint, _markStyleL);
        }

        // An up-pointing chevron, the open panel's pick row (Core/Chevron).
        private static void CaretUp(Rect box, Color c) { Chevron.InBox(box, DropdownMath.CaretW, c, ChevronDir.Up); }

        // ---- the in-place list's styles: this list's text size (Look) ----------

        private GUIStyle _inValue, _inRow, _inRowOn, _inRichOn, _inRichOff, _inHead, _inMark;
        private int _styled = -1;
        private object _inStylesFor;

        private void InStyles()
        {
            if (_inValue != null && _styled == _size && ReferenceEquals(_inStylesFor, UiKit.Palette)) return;
            _styled = _size;
            _inStylesFor = UiKit.Palette;
            _inValue = Bold(Label(_size, TextAnchor.MiddleLeft, Color.white));   // tinted by GUI.color
            _inRow = Bold(Label(_size, TextAnchor.MiddleLeft, MenuRows.Grey));
            _inRowOn = Bold(Label(_size, TextAnchor.MiddleLeft, Color.white));
            _inRichOff = Bold(Label(_size, TextAnchor.MiddleLeft, MenuRows.Grey));
            _inRichOn = Bold(Label(_size, TextAnchor.MiddleLeft, Color.white));
            _inRichOff.richText = true; _inRichOn.richText = true;   // only the typed rows: their letters lit yellow
            _inHead = Label(Mathf.Max(9, _size - 3), TextAnchor.MiddleLeft, Color.white);
            _inMark = Label(Mathf.Max(9, _size - 2), TextAnchor.MiddleRight, MenuRows.Grey);
        }

        private static GUIStyle Bold(GUIStyle s) { s.fontStyle = FontStyle.Bold; return s; }

        // --- measuring ---------------------------------------------------------

        private void Measure()
        {
            if (_measured && _measuredK == WinPx.K) return;
            Styles();
            _measured = true;
            _measuredK = WinPx.K;
            _tw = new float[_items.Length];
            _mw = new float[_items.Length];
            for (int i = 0; i < _items.Length; i++)
            {
                _tw[i] = WinPx.CalcSize(_items[i].Header ? _headerStyle : _row, _text[i]).x + ChipRoom(i);
                _mw[i] = _mark[i].text.Length > 0 ? WinPx.CalcSize(_markStyle, _mark[i]).x : 0f;
            }
            _boxW = DropdownMath.BoxWidth(_items, _tw, _mw);
            _menuW = DropdownMath.MenuWidth(_items, _tw, _mw, _boxW + 2f);
            // while typing, each choice may show its group at its right: wide enough for that too
            _filterW = _menuW;
            if (_filter)
                for (int i = 0; i < _items.Length; i++)
                    if (!_items[i].Header && _group[i].text.Length > 0)
                        _filterW = Mathf.Max(_filterW, DropdownMath.ItemWidth(_tw[i], WinPx.CalcSize(_markStyle, _group[i]).x) + DropdownMath.PadX * 2f + 10f);
        }

        // --- drawing ---------------------------------------------------------------

        // An item with a picture (the ghost tint list, T-0710 / T-0722): the game's flat tilted swatch cube in the
        // tint's colour, drawn by Core/CubeIcon (the ghost shader on a GUI quad followed the world's light).
        private const float ChipW = 27f, ChipH = 24f, ChipGap = 8f;   // ChipH x CubeImage.Aspect wide

        private float ChipRoom(int i) { return _items[i].Art is Color ? ChipW + ChipGap : 0f; }

        // The pick row of a picture item: the cube and the same cube half see-through, sized and placed as the
        // game's closed row shows its tint and opacity cubes (tester run 14 at 1080p, box 265 px: the pair spans
        // 102 px, each cube about 45 px wide, centred 3.5 px right of the box's centre; T-0722). Returns where
        // text would start (none follows).
        private const float PairCube = 0.17f, PairSpan = 0.385f, PairNudge = 0.013f;

        private float PickPair(int i, Rect pick, float h)
        {
            float w = pick.width;
            float cw = w * PairCube, ch = Mathf.Min(cw / CubeImage.Aspect, h);
            float left = pick.x + w * (0.5f + PairNudge) - w * PairSpan * 0.5f, cy = pick.y + h * 0.5f;
            Color c = (Color)_items[i].Art;
            CubeIcon.Draw(left, cy, cw, ch, c);
            Color was = GUI.color;
            GUI.color = new Color(was.r, was.g, was.b, was.a * 0.4f);   // the opacity cube, dimmer like the game's
            CubeIcon.Draw(left + w * PairSpan - cw, cy, cw, ch, c);
            GUI.color = was;
            return pick.xMax - DropdownMath.CaretW;
        }

        // Item i's picture at x, centred in a row of height h; returns where its text starts.
        private float Chip(int i, float x, float y, float h)
        {
            object art = _items[i].Art;
            if (!(art is Color)) return x;
            CubeIcon.Draw(x, y + h * 0.5f, ChipH, (Color)art);
            return x + ChipW + ChipGap;
        }

        private static readonly Color LineColour = new Color(1f, 1f, 1f, 0.28f);
        private static readonly Color HoverColour = new Color(1f, 0.93f, 0.55f, 1f);
        private static Texture2D _white;
        private static GUIStyle _valueStyle, _row, _rowCur, _rowHover, _rowLit, _rowRich, _headerStyle, _markStyle, _markStyleL, _markStyleLeft, _flat;
        private static object _stylesFor;

        private static void Styles()
        {
            if (_valueStyle != null && ReferenceEquals(_stylesFor, UiKit.Palette)) return;
            _stylesFor = UiKit.Palette;
            if (_white == null)
            {
                _white = new Texture2D(1, 1);
                _white.SetPixel(0, 0, Color.white);
                _white.Apply();
            }
            _valueStyle = Label(14, TextAnchor.MiddleLeft, UiKit.TextColour);
            _row = Label(14, TextAnchor.MiddleLeft, UiKit.DimColour);
            _rowCur = Label(14, TextAnchor.MiddleLeft, UiKit.TextColour);
            _rowHover = Label(14, TextAnchor.MiddleLeft, HoverColour);
            _rowLit = Label(14, TextAnchor.MiddleLeft, UiKit.TextColour);
            _rowRich = Label(14, TextAnchor.MiddleLeft, UiKit.DimColour);
            _rowRich.richText = true; _rowLit.richText = true;   // only the typed rows: their letters lit in the accent (T-0512)
            _headerStyle = Label(11, TextAnchor.MiddleLeft, UiKit.DimColour);
            _markStyle = Label(11, TextAnchor.MiddleRight, UiKit.DimColour);
            _markStyleL = Label(11, TextAnchor.MiddleLeft, UiKit.DimColour);
            _markStyleLeft = Label(14, TextAnchor.MiddleLeft, UiKit.DimColour);
            _flat = UiKit.Style(GUI.skin.button);
            _flat.normal.background = null; _flat.hover.background = null; _flat.active.background = null;
            _flat.onNormal.background = null; _flat.onHover.background = null; _flat.onActive.background = null;
            _flat.focused.background = null; _flat.onFocused.background = null;
        }

        private static GUIStyle Label(int size, TextAnchor anchor, Color colour)
        {
            GUIStyle s = UiKit.Style(GUI.skin.label);
            s.fontSize = size;
            s.alignment = anchor;
            s.wordWrap = false;
            s.richText = false;   // a name from the site or a file is never markup; only the typed rows turn it on (T-0512)
            s.clipping = TextClipping.Clip;   // a choice longer than a capped box (MaxWidth) is cut at its edge
            s.padding = new RectOffset(0, 0, 0, 0);
            s.normal.background = null; s.hover.background = null; s.active.background = null;
            s.normal.textColor = colour; s.hover.textColor = colour; s.active.textColor = colour;
            return s;
        }

        private static void Fill(Rect r, Color c)
        {
            Color was = GUI.color;
            GUI.color = c;
            WinPx.DrawTexture(r, _white);
            GUI.color = was;
        }

        private static void Frame(Rect r, Color c)
        {
            Color was = GUI.color;
            GUI.color = c;
            WinPx.DrawTexture(new Rect(r.x, r.y, r.width, 1f), _white);
            WinPx.DrawTexture(new Rect(r.x, r.yMax - 1f, r.width, 1f), _white);
            WinPx.DrawTexture(new Rect(r.x, r.y, 1f, r.height), _white);
            WinPx.DrawTexture(new Rect(r.xMax - 1f, r.y, 1f, r.height), _white);
            GUI.color = was;
        }

    }
}
