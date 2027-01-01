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
    //     (every list but a NoFilter one, the game's tint list: no caret, no letters, T-0997);
    //     arrows + Enter or a click choose; the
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
    // The game's own option rows (Modules/OptionMenusModule, T-0780) open
    // the same list: they draw their closed value themselves (ChevronFor)
    // and call Draw only for the open row.
    // ------------------------------------------------------------------
    public sealed class Dropdown
    {
        private static Dropdown _open;
        private static bool _clickSeen, _clickLeft, _wasOpen;
        private static Vector2 _clickScreen;

        private DropdownItem[] _items = new DropdownItem[0];
        private GUIContent[] _text = new GUIContent[0], _mark = new GUIContent[0];
        private readonly GUIContent _value = new GUIContent("");
        private Rect _box;
        private int _selected = -1;
        private int _drawnFrame = -1;

        // The in-place list (T-0774).
        private readonly ListPick _pick = new ListPick();
        private Rect _rowRect;
        private int _size = 13;
        private float _listRowH = 24f;
        private GUIContent[] _rich = new GUIContent[0];
        private readonly GUIContent _typed = new GUIContent("");
        private readonly GUIContent _noMatch = new GUIContent("NO MATCH");
        private readonly GUIContent _freeHint = new GUIContent("");
        private readonly GUIContent _keepHint = new GUIContent("ENTER KEEPS IT");
        private int _shownSlots;         // the slots the page was last scrolled to show (BlockFrame.Show)
        private Rect _rowScreen;         // the open row in screen points, for TakeKeys's click-out
        private Rect _listScreen;        // the open list in screen points, for BeginFrame's wheel
        private Rect _besideScreen;      // Beside in screen points, for TakeKeys
        private Vector2 _lastScreenMouse;
        private bool _barHeld;           // the list's bar is dragged (T-2882)
        private float _barGrab;          // where on the thumb it was taken
        private static float _wheel;     // the wheel BeginFrame took over the open list
        private GUIContent[] _group = new GUIContent[0];   // a choice's group, grey at its right while letters are typed

        private static Vector2 ScreenMouse()
        {
            Event e = Event.current;
            return e != null ? GUIUtility.GUIToScreenPoint(e.mousePosition) : Vector2.zero;
        }

        /// The value's gap from the row's right edge, and the chevron's gap from the value.
        public const float Edge = 8f, ChevronGap = 6f;

        /// The window's look (13 / 24) or the fullscreen menu's (15 / 28).
        public void Configure(bool menu)
        {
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

        /// Controls beside the open list (the page's units, empty: none) that take their own press: a
        /// press there neither closes the list nor is used, so they act on the first click and do not
        /// move under it (Edit HUD's profile actions). Not for a page that calls BeginFrame.
        public Rect Beside;

        /// The widest the value may be, 0 = no cap: a longer one is cut at its left.
        public float MaxWidth;

        /// Where the value starts, from the row's left, for a field whose label sits in the row
        /// (the Runs page's DIFFICULTY / PLANE SPAWN / COMPARE TO): the value, its grey mark
        /// (SUGGESTED) and the chevron follow it, so every value sits the same gap after its label
        /// whatever its length (denis 2026-12-24: CAVE 2 sat far right of PLANE SPAWN). Below 0
        /// (the default): the value is right-aligned on the row, as on a settings row.
        public float ValueAt = -1f;

        /// A row being added: it opens with no pick and is the typing line (letters at its left).
        public bool Adding;

        /// The list also takes a new value: Enter with letters that match no choice keeps them;
        /// read with TakeTyped after Draw (a spot's group).
        public bool FreeText { get { return _pick.FreeText; } set { _pick.FreeText = value; } }

        /// A list of the game's items: spread-letter matches go once one holds the letters together (T-0863).
        public bool Tight { get { return _pick.Tight; } set { _pick.Tight = value; } }
        private string _typedPick;

        /// A plain pick list: typing does not filter it (a short fixed list, T-0997).
        public bool NoFilter { get { return _pick.NoFilter; } set { _pick.NoFilter = value; } }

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

        /// While open: the open list's place and the lit choice (-1 none) - the row the pointer or
        /// the arrow keys lit, as of its last draw - for a picture beside the list (the Runs tab's
        /// spawn map, T-0605; the arrows' row too, I-1501).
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
            _text = new GUIContent[_items.Length];
            _mark = new GUIContent[_items.Length];
            _rich = new GUIContent[_items.Length];
            _richCutFor = new string[0];   // the cuts were of the old rows' texts
            _group = new GUIContent[_items.Length];
            for (int i = 0; i < _items.Length; i++)
            {
                _text[i] = new GUIContent(_items[i].Text.ToUpperInvariant());
                _mark[i] = new GUIContent(_items[i].Mark.ToUpperInvariant());
                _rich[i] = new GUIContent("");
                // while letters are typed, an option with no mark of its own shows its group in grey
                string g = _items[i].Header || _items[i].Mark.Length > 0 ? "" : DropdownFilter.GroupOf(_items, i);
                _group[i] = new GUIContent(g.ToUpperInvariant());
            }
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

        /// A list that lies over the rows below instead of moving them down (the game's option rows,
        /// T-0780): the view's bottom in the page's units, 0 = the list moves the page (the default).
        /// Set, a list that would run past it opens upward over its row (DropdownMath.CoverTop, I-0207).
        public float CoverBottom;

        /// The open list's top for the row `row` (under it, or over it when it covers and would not fit).
        public float ListTop(Rect row)
        {
            if (CoverBottom <= 0f) return row.yMax;
            float h = ListHeight;
            if (!IsOpen) return DropdownMath.CoverTop(row.y, row.height, h, 0f, CoverBottom);
            // the side is read when the list opens and kept while it is open: typing shrinks an
            // upward list, which then stays over its row (checker, T-0780)
            if (_coverSide < 0) _coverSide = DropdownMath.CoverSide(row.y, row.height, h, 0f, CoverBottom);
            return DropdownMath.CoverTop(_coverSide, row.y, row.height, h, 0f, CoverBottom);
        }
        private int _coverSide = -1;   // DropdownMath.CoverSide while open; -1 until the open list's first draw

        /// The row's height with its open list under it: what the caller adds to its y.
        public float Height { get { return _rowRect.height + ListHeight; } }

        /// The open list's height under the row (0 closed).
        public float ListHeight { get { return IsOpen ? _pick.Slots * _listRowH : 0f; } }

        /// Closes whichever list is open (a tab or a category change, the window's Esc): the
        /// pick stays as it was.
        public static void CloseAll() { if (_open != null) { GUI.FocusControl(""); GUIUtility.keyboardControl = 0; } _open = null; _clickSeen = false; _wasOpen = false; }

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
                _clickLeft = e.button == 0;
                e.Use();
            }
            else if (e.type == EventType.ScrollWheel)
            {
                // over an open list that scrolls: the list's; elsewhere the page's (I-0194)
                if (_open._pick.Scrolls && _open._listScreen.Contains(GUIUtility.GUIToScreenPoint(e.mousePosition)))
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
            if (_open == null || e == null) return;
            if (_open._drawnFrame < Time.frameCount - 1) return;   // its page is gone; BeginFrame closes it
            if (e.type == EventType.MouseDown)
            {
                // a press anywhere that is neither the row nor its list closes it - the window's margin
                // left of the page included, which no page's own press check reaches (T-1013)
                Vector2 p = GUIUtility.GUIToScreenPoint(e.mousePosition);
                if (DropdownMath.PressCloses(_open._listScreen.Contains(p), _open._rowScreen.Contains(p), _open._besideScreen.Contains(p)))
                { CloseAll(); e.Use(); }
                return;
            }
            if (e.type != EventType.KeyDown) return;
            _open.Key(e);
        }

        /// A gamepad's step while a list is open (T-0700): Up / Down light a row, A picks it. B is the
        /// window's, like Esc. False with no list open.
        public static bool PadStep(PadKey k)
        {
            if (_open == null || _open._drawnFrame < Time.frameCount - 2) return false;
            ListKey lk = k == PadKey.Up ? ListKey.Up : k == PadKey.Down ? ListKey.Down : k == PadKey.Accept ? ListKey.Enter : ListKey.None;
            if (lk != ListKey.None) _open._pick.Key(lk, '\0');
            return true;
        }

        // A key while this list is open. Esc is left to the window (EscLeavesBox / the pause
        // path), which closes the list with CloseAll.
        private void Key(Event e)
        {
            KeyCode k = e.keyCode;
            if (k == KeyCode.Escape) return;
            MenuRows.CaretKey();   // the caret shows solid while keys come, then blinks (T-1013)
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

        /// Opens this list on `selected` (the pick it leaves out): for a list opened before its
        /// row's Draw has run this frame, whose last Draw may have been another row's (one
        /// shared list for the game's option rows: the first open listed the pick, a later
        /// one left out the previous row's pick; PC tester, T-1030).
        public void Open(int selected)
        {
            if (IsOpen) return;
            _selected = selected;
            Open();
        }

        /// Opens this list now (what a click on its row does).
        public void Open()
        {
            if (IsOpen) return;
            _open = this;
            _clickSeen = false;
            MenuRows.CaretKey();
            _wheel = 0f;
            _pick.Open(Adding ? -1 : _selected);
            _shownSlots = -1;
            _coverSide = -1;
            _barHeld = false;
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
            InStyles();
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
            if (ValueAt >= 0f) { DrawClosedLeft(row, e, offers); return; }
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
            float room = right - side - ChevronGap - vx;
            Tinted(new Rect(vx, row.y, room, row.height), Fitted(_value, room), _inValue, tint);
            if (offers) Chevron.Draw(right - side * 0.5f, row.y + row.height * 0.5f, side, GUI.enabled ? (hot ? MenuRows.Hover : MenuRows.Grey) : MenuRows.Faint, ChevronDir.Down);
        }

        // DrawClosed for a value at ValueAt: value, mark and chevron from the left, cut to the row.
        private void DrawClosedLeft(Rect row, Event e, bool offers)
        {
            float side = offers ? ChevronSide(row.height) : -ChevronGap;
            float right = row.xMax - Edge;
            float vx = Mathf.Min(row.x + ValueAt, right);
            GUIContent mk = _selected >= 0 && _selected < _mark.Length && _mark[_selected].text.Length > 0 ? _mark[_selected] : null;
            float mw = mk != null ? WinPx.CalcSize(_inMark, mk).x : 0f;
            float room = Mathf.Max(0f, right - side - ChevronGap - vx);
            float vw = Mathf.Min(ValueWidth(_value), room);
            if (mk != null && vw + ClosedMarkGap + mw > room) mk = null;   // no room for the mark: the name keeps it
            float end = vx + vw + (mk != null ? ClosedMarkGap + mw : 0f);
            _box = new Rect(vx, row.y, end + ChevronGap + Mathf.Max(side, 0f) - vx, row.height);
            if (e == null || e.type != EventType.Repaint) { BlockFrame.Note(row); return; }
            bool hot = offers && GUI.enabled && !AnyOpen && row.Contains(WinPx.Mouse);
            bool dim = DimEmpty && _selected < 0;
            Color tint = !GUI.enabled || dim ? MenuRows.Grey : hot ? MenuRows.Hover : MenuRows.White;
            Tinted(new Rect(vx, row.y, vw, row.height), Fitted(_value, vw), _inValue, tint);
            if (mk != null) WinPx.Label(new Rect(vx + vw + ClosedMarkGap, row.y, mw, row.height), mk, _inMark);
            if (offers) Chevron.Draw(end + ChevronGap + side * 0.5f, row.y + row.height * 0.5f, side, GUI.enabled ? (hot ? MenuRows.Hover : MenuRows.Grey) : MenuRows.Faint, ChevronDir.Down);
        }

        // The open row and its choices; returns the chosen item, else -1.
        private int OpenRow(Rect row, Event e)
        {
            float h = _listRowH;
            int slots = _pick.Slots;
            bool scrolls = _pick.Scrolls;
            float listTop = ListTop(row);
            // the lit band hangs BandPad left of the text; a row at the page's edge has no room for it, so
            // the text moves in by what is missing and the band starts at the edge (T-1013)
            // a value at ValueAt: the list hangs under the value, its choices start where the value does
            float lx = ValueAt >= 0f ? Mathf.Min(row.x + ValueAt, row.xMax) : row.x;
            float shift = DropdownMath.TextShift(lx, BandPad);
            float tx = lx + shift;
            Rect list = new Rect(lx - BandPad + shift, listTop, row.xMax - lx + BandPad - shift, slots * h);
            MenuRect = list;
            float barRoom = scrolls ? FlatBar.Width + 6f : 0f;
            // in screen points for BeginFrame's wheel (it runs in the page's group, maybe not this one)
            float px = WinPx.K;
            Vector2 s0 = GUIUtility.GUIToScreenPoint(new Vector2(list.x * px, list.y * px));
            _listScreen = new Rect(s0.x, s0.y, list.width * px, list.height * px);
            Vector2 r0 = GUIUtility.GUIToScreenPoint(new Vector2(row.x * px, row.y * px));
            _rowScreen = new Rect(r0.x, r0.y, row.width * px, row.height * px);
            Vector2 b0 = GUIUtility.GUIToScreenPoint(new Vector2(Beside.x * px, Beside.y * px));
            _besideScreen = new Rect(b0.x, b0.y, Beside.width * px, Beside.height * px);
            // opened, or grown as letters are typed: a block-scrolled page shows the row and the whole list (I-0194)
            if (slots > _shownSlots && e != null && e.type == EventType.Repaint)
            {
                _shownSlots = slots;
                BlockFrame.Show(new Rect(row.x, row.y, row.width, row.height + slots * h));
            }

            // the press: kept by BeginFrame, or this event's own (a page that does not call BeginFrame)
            bool pressed = false;
            Vector2 click = Vector2.zero;
            bool left = true;
            if (_clickSeen) { _clickSeen = false; pressed = true; left = _clickLeft; click = ClickHere(); }
            else if (e != null && e.type == EventType.MouseDown && !Beside.Contains(WinPx.Mouse)) { pressed = true; left = e.button == 0; click = WinPx.Mouse; }
            else if (e != null && e.rawType == EventType.MouseDown && e.type == EventType.Used) { CloseAll(); return -1; }   // taken by a control above: outside
            if (pressed)
            {
                if (e != null && e.type == EventType.MouseDown) e.Use();
                if (scrolls && list.Contains(click) && click.x >= list.xMax - barRoom)
                {
                    if (left) TakeBar(click.y - listTop, slots * h);
                    return -1;
                }
                int slot = list.Contains(click) ? (int)((click.y - listTop) / h) : -1;
                if (slot >= 0 && slot < slots)
                {
                    int it = _pick.Click(slot);
                    if (it < 0) return -1;   // a heading: stays open
                }
                else { CloseAll(); return -1; }   // the row itself or outside: closes, the pick stays
            }

            // the wheel, over the list or anywhere while it is open (BeginFrame took it)
            if (e != null && e.type == EventType.ScrollWheel && scrolls && list.Contains(WinPx.Mouse)) { _wheel += e.delta.y; e.Use(); }
            bool wheeled = false;
            if (_wheel != 0f) { if (scrolls) wheeled = _pick.Wheel(_wheel); _wheel = 0f; }
            // the bar held: the list follows the pointer, also beside the bar, until the button is let go
            if (_barHeld && e != null && e.type == EventType.Repaint)
            {
                if (!scrolls || !Input.GetMouseButton(0)) _barHeld = false;
                else DragBar(WinPx.Mouse.y - listTop, slots * h);
            }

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
            if (list.Contains(m) && m.x < list.xMax - barRoom && !_barHeld)   // the bar lights no row
            {
                int slot = (int)((m.y - listTop) / h);
                // moved on the screen, or the wheel moved the list under it; not the page scrolled under it: the runner lit this row
                if (ms != _lastScreenMouse || wheeled) _pick.Hover(slot);
            }
            // Hot: the lit row, by the pointer or the arrows (I-1501: the map named the row under the
            // pointer); only one the runner lit (at the open the list's own row is the picked one)
            Hot = _pick.UserLit ? _pick.ItemOfRow(_pick.Cursor) : -1;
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
                    Tinted(new Rect(tx, r.y, textR - tx, h), none, _inRow, FreeText ? MenuRows.White : MenuRows.Grey);   // what Enter does is a key hint
                    continue;
                }
                if (_items[it].Header)
                {
                    Tinted(new Rect(tx, r.y + 3f, textR - tx, h - 3f), _text[it], _inHead, MenuRows.Grey);
                    continue;
                }
                // On a FreeText list the list's own best match is not banded: Enter keeps the
                // letters then, so only a row the runner lit looks lit (T-0774 checker).
                bool on = rowIx == lit && (!FreeText || _pick.UserLit);
                if (on && e != null && e.type == EventType.Repaint) MenuRows.Fill(r, new Color(1f, 1f, 1f, 0.08f));
                float cx = Chip(it, tx, r.y, h);
                Rect tr = new Rect(cx, r.y, textR - cx, h);
                GUIContent mk = _mark[it].text.Length > 0 ? _mark[it] : typed ? _group[it] : null;
                float markW = mk != null && mk.text.Length > 0 ? WinPx.CalcSize(_inMark, mk).x + MarkGap : 0f;
                if (typed && !_pick.Plain(it))
                    WinPx.Label(tr, RichFitted(it, tr.width - markW, on ? _inRichOn : _inRichOff), on ? _inRichOn : _inRichOff);   // lit letters, cut with "..." too (T-1146)
                else
                    WinPx.Label(tr, RowFitted(it, tr.width - markW, on ? _inRowOn : _inRow), on ? _inRowOn : _inRow);   // a long choice ends in "..." (T-1144)
                if (mk != null && mk.text.Length > 0) WinPx.Label(tr, mk, _inMark);
            }
            if (scrolls)
                FlatBar.Paint(new Rect(list.xMax - FlatBar.Width, listTop, FlatBar.Width, slots * h), _pick.Count, _pick.ShownRows, _pick.Window.First,
                              _barHeld || (list.Contains(m) && m.x >= list.xMax - barRoom));
            return -1;
        }

        // A press on the bar, `at` from the list's top: the thumb is taken where it was pressed, a press
        // beside it brings its middle there, as every other bar (FlatBar.Draw).
        private void TakeBar(float at, float trackH)
        {
            float off, len;
            RowScroll.Thumb(trackH, _pick.Count, _pick.ShownRows, _pick.Window.First, FlatBar.MinThumb, out off, out len);
            _barGrab = at >= off && at < off + len ? at - off : len * 0.5f;
            _barHeld = true;
            _pick.Leave();
            DragBar(at, trackH);
        }

        private void DragBar(float at, float trackH)
        {
            float off, len;
            RowScroll.Thumb(trackH, _pick.Count, _pick.ShownRows, _pick.Window.First, FlatBar.MinThumb, out off, out len);
            _pick.ScrollTo(RowScroll.FirstAt(trackH, len, at - _barGrab, _pick.Count, _pick.ShownRows));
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
            float addX = row.x + DropdownMath.TextShift(row.x, BandPad);   // the typed line starts where the list's text does
            bool left = Adding || ValueAt >= 0f;
            if (!Adding && ValueAt >= 0f) addX = Mathf.Min(row.x + ValueAt, right);   // as it sat closed
            float vx = left ? addX : Mathf.Max(row.x, right - vw);
            if (MaxWidth > 0f && !left && vw > MaxWidth) vx = right - MaxWidth;
            float vr = left ? Mathf.Min(addX + vw, right) : right;
            _box = new Rect(vx, row.y, row.xMax - Edge - vx, row.height);
            if (e == null || e.type != EventType.Repaint) { BlockFrame.Note(row); return; }
            float ch = _size + 4f;
            // Ctrl+A selected the typed letters (T-0998): they sit on the selection tint until Backspace or a letter
            if (typed && _pick.AllSelected) MenuRows.Fill(new Rect(vr - vw - 1f, row.y + (row.height - ch) * 0.5f, vw + 2f, ch), MenuRows.SelectionTint);
            if (c != GUIContent.none) Tinted(new Rect(vx, row.y, vr - vx, row.height), typed ? c : Fitted(c, vr - vx), _inValue, typed ? MenuRows.White : MenuRows.Grey);
            if (MenuRows.CaretOn && !_pick.NoFilter) MenuRows.Fill(new Rect(vr + 2f, row.y + (row.height - ch) * 0.5f, Mathf.Max(MenuRows.Px, 1.5f), ch), MenuRows.Yellow);
        }

        private string _typedFor, _emptyFor, _emptyUpper = "";
        private const float BandPad = 6f, CaretW = 6f, MarkGap = 12f, ClosedMarkGap = 6f;

        private float ValueWidth(GUIContent c) { return WinPx.CalcSize(_inValue, c).x; }

        // The value as it fits `room`: itself, or cut with "..." (a capped row, MaxWidth: Edit HUD's
        // profile name; PC tester 2026-12-22, T-1144). The cut is kept until the text or room changes.
        private GUIContent Fitted(GUIContent c, float room)
        {
            if (c == null || string.IsNullOrEmpty(c.text) || ValueWidth(c) <= room + 0.5f) return c;
            if (!ReferenceEquals(c.text, _cutFor) || Mathf.Abs(room - _cutRoom) > 0.5f || _cutSize != _size || _cutK != WinPx.K)
            {
                _cutFor = c.text;
                _cutRoom = room;
                _cutSize = _size;
                _cutK = WinPx.K;
                if (_textWidth == null) _textWidth = TextWidth;
                _cut.text = TextCut.Ellipsis(c.text, room, _textWidth);
            }
            return _cut;
        }

        private float TextWidth(string t) { _measure.text = t; return ValueWidth(_measure); }

        // A list row's text as it fits `room` in `style`: itself, or cut with "..." once per text / room
        // (PC tester 2026-12-22: a long profile name in the open list was clipped, T-1144).
        private GUIContent RowFitted(int it, float room, GUIStyle style)
        {
            GUIContent c = _text[it];
            if (string.IsNullOrEmpty(c.text) || WinPx.CalcSize(style, c).x <= room + 0.5f) return c;
            if (_rowCut.Length != _text.Length) { _rowCut = new GUIContent[_text.Length]; _rowCutRoom = new float[_text.Length]; _rowCutFor = new string[_text.Length]; }
            if (_rowCut[it] == null) _rowCut[it] = new GUIContent("");
            if (!ReferenceEquals(_rowCutFor[it], c.text) || Mathf.Abs(_rowCutRoom[it] - room) > 0.5f || _rowCutK != WinPx.K || _rowCutSize != _size)
            {
                if (_rowCutK != WinPx.K || _rowCutSize != _size) { for (int k = 0; k < _rowCutFor.Length; k++) _rowCutFor[k] = null; _rowCutK = WinPx.K; _rowCutSize = _size; }
                _rowCutFor[it] = c.text;
                _rowCutRoom[it] = room;
                _rowStyle = style;
                if (_rowWidth == null) _rowWidth = RowTextWidth;
                _rowCut[it].text = TextCut.Ellipsis(c.text, room, _rowWidth);
            }
            return _rowCut[it];
        }

        private float RowTextWidth(string t) { _measure.text = t; return WinPx.CalcSize(_rowStyle, _measure).x; }

        // A typed row with its letters lit, as it fits `room`: the cut is measured on its plain text
        // (the markup has no width) and the markup kept up to it (DropdownFilter.CutLit, T-1146).
        // Kept until the lit text, the room or the size changes.
        private GUIContent RichFitted(int it, float room, GUIStyle style)
        {
            string lit = _pick.LitText(it);
            if (_richCutFor.Length != _text.Length) { _richCutFor = new string[_text.Length]; _richCutRoom = new float[_text.Length]; }
            if (ReferenceEquals(_richCutFor[it], lit) && Mathf.Abs(_richCutRoom[it] - room) <= 0.5f && _richCutK == WinPx.K && _richCutSize == _size) return _rich[it];
            if (_richCutK != WinPx.K || _richCutSize != _size) { for (int k = 0; k < _richCutFor.Length; k++) _richCutFor[k] = null; _richCutK = WinPx.K; _richCutSize = _size; }
            _richCutFor[it] = lit;
            _richCutRoom[it] = room;
            string plain = _pick.Text(it);
            _rowStyle = style;
            if (_rowWidth == null) _rowWidth = RowTextWidth;
            string cut = TextCut.Ellipsis(plain, room, _rowWidth);
            _rich[it].text = ReferenceEquals(cut, plain) ? lit : DropdownFilter.CutLit(lit, cut.Length - 3);
            return _rich[it];
        }

        private string[] _richCutFor = new string[0];
        private float[] _richCutRoom = new float[0];
        private float _richCutK;
        private int _richCutSize = -1;

        private GUIContent[] _rowCut = new GUIContent[0];
        private float[] _rowCutRoom = new float[0];
        private string[] _rowCutFor = new string[0];
        private float _rowCutK;
        private int _rowCutSize = -1;
        private GUIStyle _rowStyle;
        private System.Func<string, float> _rowWidth;

        private readonly GUIContent _cut = new GUIContent(""), _measure = new GUIContent("");
        private string _cutFor;
        private float _cutRoom;
        private int _cutSize = -1;
        private float _cutK;
        private System.Func<string, float> _textWidth;

        /// The thin chevron's side for a row `rowH` high (a row that draws its own closed value: the game's
        /// option rows, T-0780).
        public static float ChevronFor(float rowH) { return ChevronSide(rowH); }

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

        // The click, in this page's units (it was kept in screen points).
        private static Vector2 ClickHere()
        {
            Vector2 p = GUIUtility.ScreenToGUIPoint(_clickScreen);
            return WinPx.K == 1f ? p : p / WinPx.K;
        }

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

        // --- drawing ---------------------------------------------------------------

        // An item with a picture (the ghost tint list, T-1030): a Texture the item carries (the game's swatch cube
        // in the tint's colour, rendered by Game/TintPictures, alpha cleared round it), drawn ChipH tall at its own shape (both of the row's cubes: wide).
        private const float ChipW = 28f, ChipH = 28f, ChipGap = 8f;

        private float ChipRoom(int i) { return ArtOf(i) != null ? ChipWidth(ArtOf(i)) + ChipGap : 0f; }

        // A picture keeps its own shape at ChipH tall (both of the tint row's cubes side by side are wide).
        private static float ChipWidth(Texture t) { return t.height > 0 ? Mathf.Max(ChipW, ChipH * t.width / t.height) : ChipW; }

        private Texture ArtOf(int i)
        {
            Texture t = _items[i].Art as Texture;
            return t != null ? t : null;   // a destroyed texture reads as none
        }

        // Item i's picture at x, centred in a row of height h; returns where its text starts.
        private float Chip(int i, float x, float y, float h)
        {
            Texture art = ArtOf(i);
            if (art == null) return x;
            if (Event.current != null && Event.current.type == EventType.Repaint)
            {
                float k = WinPx.K, side = Mathf.Round(ChipH * k), wide = Mathf.Round(ChipWidth(art) * k);
                WinPx.DrawTexturePx(new Rect(Mathf.Round(WinPx.PxOf(x)), Mathf.Floor((y + h * 0.5f) * k - side * 0.5f + 0.5f), wide, side), art);
            }
            return x + ChipWidth(art) + ChipGap;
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

    }
}
