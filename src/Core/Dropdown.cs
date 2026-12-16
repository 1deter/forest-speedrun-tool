using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // A dropdown (T-0545 slice 2, the mock's boxed controls): a thin box
    // with the value and a caret, as wide as its longest option; the menu
    // lists the options, some with a grey mark ("SUGGESTED"), some rows
    // group headers ("FROM THE BOARD") that cannot be picked.
    //
    // Immediate-mode IMGUI has no "on top": a control drawn earlier still
    // gets the click. So, while a menu is open:
    //   - BeginFrame (right after the page's BeginScrollView) takes every
    //     MouseDown and the wheel (Event.Use) and keeps the click's place,
    //     so nothing under the menu fires and the page does not scroll;
    //   - DrawMenu (the last thing the page draws) reads that click: an
    //     option picks, a click outside closes, a header does nothing; and
    //     it draws the menu over everything.
    // One menu is open at a time; opening another closes it, and a page
    // that stops drawing (a tab change) closes it. The pure parts (widths,
    // where the menu opens, which row a click hit) are Data/DropdownMath.
    //
    // A list with more than 6 choices (T-0512, docs/mocks/T-0512.html rev 2)
    // opens as the panel over its box in either look, with a filter line
    // under the pick: typed letters narrow it (Data/DropdownFilter), up /
    // down move the lit row, Enter picks it, Backspace takes a letter off,
    // Ctrl+A clears them; Esc closes it (the window's Esc path, CloseAll).
    // Arrows and Enter work on every panel. The click is kept in screen
    // points, so BeginFrame may run outside the page's scroll view.
    //
    // A page:
    //     scroll = WinPx.BeginScrollView(...);  Dropdown.BeginFrame();
    //     dd.SetItems(items);  dd.Draw(x, y, selectedIndex);  ...
    //     int picked = dd.DrawMenu(scroll.y, scroll.y + viewHeight);
    //     if (picked >= 0) ...;  WinPx.EndScrollView();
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

        // The fullscreen menu's look (T-0622): a 32-unit box, and the open list drawn OVER the
        // box as one panel (the pick on top, the other choices under it, the pick not repeated).
        private bool _menu;
        private float _boxH = DropdownMath.RowH;
        private int[] _rows = new int[0];
        private int _first;
        private static float _wheel;

        // The filter line (T-0512): what is typed, the rows it leaves, the lit row.
        private bool _filter;
        private string _query = "", _rowsFor;
        private int _rowsSel = -2;
        private int _n;
        private int[] _scores = new int[0], _pos = new int[DropdownFilter.MaxQuery];
        private GUIContent[] _lit = new GUIContent[0], _group = new GUIContent[0];
        private bool[] _plain = new bool[0];
        private readonly GUIContent _queryText = new GUIContent("");
        private int _cursor = -1;
        private bool _mouseLit;      // the lit row came from the mouse (it goes when the mouse leaves the list); keys' stays
        private bool _enter;
        private Vector2 _lastMouse;
        private static readonly GUIContent FilterHint = new GUIContent("TYPE TO FILTER");
        private static readonly GUIContent NoMatchText = new GUIContent("NO MATCH");

        /// Which look this dropdown draws in: the fullscreen menu's, or the old window's.
        public void Configure(bool menu)
        {
            _menu = menu;
            _boxH = menu ? DropdownMath.BoxH : DropdownMath.RowH;
        }

        /// True while this dropdown's menu is open.
        public bool IsOpen { get { return _open == this; } }

        /// True while any menu is open: what is under it must not react to
        /// the pointer (hover colours, tooltips); the pages check this.
        public static bool AnyOpen { get { return _open != null; } }

        /// The widest the box (and the open panel) may be, 0 = no cap: a long
        /// choice is then cut at the edge rather than running off the page.
        public float MaxWidth;

        /// The open panel slides up to stay inside the view instead of scrolling when it
        /// would run past the bottom (the game's option menus, T-0588).
        public bool FitScreen;

        /// The box's last drawn place (the page's own units).
        public Rect Box { get { return _box; } }

        /// While open: the open list's place and the option under the
        /// pointer (-1 none), as of its last draw - for a picture beside
        /// the list (the Runs tab's spawn map, T-0605).
        public Rect MenuRect { get; private set; }
        public int Hot { get; private set; }

        /// The rows. Cheap when the list is the same array as before; the
        /// texts are upper-cased like the game's own menus.
        public void SetItems(DropdownItem[] items)
        {
            if (ReferenceEquals(items, _items)) return;
            _items = items ?? new DropdownItem[0];
            _rows = new int[_items.Length];
            _scores = new int[_items.Length];
            _first = 0;
            _text = new GUIContent[_items.Length];
            _mark = new GUIContent[_items.Length];
            _lit = new GUIContent[_items.Length];
            _plain = new bool[_items.Length];
            _group = new GUIContent[_items.Length];
            for (int i = 0; i < _items.Length; i++)
            {
                _text[i] = new GUIContent(_items[i].Text.ToUpperInvariant());
                _mark[i] = new GUIContent(_items[i].Mark.ToUpperInvariant());
                _lit[i] = new GUIContent("");
                // while letters are typed, an option with no mark of its own shows its group in grey
                string g = _items[i].Header || _items[i].Mark.Length > 0 ? "" : DropdownFilter.GroupOf(_items, i);
                _group[i] = new GUIContent(g.ToUpperInvariant());
            }
            _filter = DropdownFilter.HasFilter(_items);
            _rowsFor = null;
            _measured = false;
            if (_selected >= _items.Length) _selected = -1;
        }

        /// The box's width (as wide as the longest option); needs a GUI call's context (OnGUI).
        public float Width { get { Measure(); return Capped(_boxW); } }

        private float Capped(float w) { return MaxWidth > 0f ? Mathf.Min(w, MaxWidth) : w; }
        public float Height { get { return _boxH; } }

        /// Closes whichever menu is open (a tab or a category change).
        public static void CloseAll() { if (_open != null) { _open._query = ""; GUI.FocusControl(""); GUIUtility.keyboardControl = 0; } _open = null; _clickSeen = false; _wasOpen = false; }

        /// True when this list opens with a filter line (more than 6 choices).
        public bool Filters { get { return _filter; } }

        /// Call right after the page's BeginScrollView (or at the top of a
        /// page with no scroll view): takes the clicks and wheel while a menu is open.
        public static void BeginFrame()
        {
            // a list that just closed leaves no focus on its box: the page's arrows and Enter work again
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
                // kept in screen points: read where the menu is drawn (ClickHere), inside a scroll view too (T-0583)
                _clickScreen = GUIUtility.GUIToScreenPoint(e.mousePosition);
                _clickSeen = true;
                e.Use();
            }
            else if (e.type == EventType.ScrollWheel) { _wheel += e.delta.y; e.Use(); }
            else if (e.type == EventType.KeyDown) _open.Key(e);
        }

        /// The open panel's keys, read in the window module's own OnGUI before
        /// its GUI.Window: IMGUI hands a key event to a window's function only
        /// while that window has its focus, which the click that opened the
        /// list does not always give (in-game check, 2026-12-13: the first
        /// letters did nothing until a second click). Used here, so the
        /// window's BeginFrame does not see them again.
        public static void TakeKeys()
        {
            Event e = Event.current;
            if (_open == null || e == null || e.type != EventType.KeyDown) return;
            if (_open._drawnFrame < Time.frameCount - 1) return;   // its page is gone; BeginFrame closes it
            _open.Key(e);
        }

        // A key while this panel is open (T-0512). Esc is left to the window
        // (EscLeavesBox / the pause path), which closes the list with CloseAll.
        private void Key(Event e)
        {
            KeyCode k = e.keyCode;
            if (k == KeyCode.Escape) return;
            if (!Panel) { ListKey(e); return; }
            bool ctrl = e.control || e.command;
            if (k == KeyCode.UpArrow || k == KeyCode.DownArrow)
            {
                _cursor = DropdownFilter.Step(_items, _rows, _n, _cursor, k == KeyCode.UpArrow ? -1 : 1);
                _mouseLit = false;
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
        private bool _reveal;

        // The window look's short list: Up / Down light the next choice (headers skipped), Enter picks it.
        private void ListKey(Event e)
        {
            KeyCode k = e.keyCode;
            if (k == KeyCode.UpArrow || k == KeyCode.DownArrow)
            {
                int dir = k == KeyCode.UpArrow ? -1 : 1;
                int from = _cursor >= 0 ? _cursor : _selected >= 0 ? _selected : dir > 0 ? -1 : _items.Length;
                int to = from;
                for (int i = from + dir; i >= 0 && i < _items.Length; i += dir)
                    if (!_items[i].Header) { to = i; break; }
                if (to >= 0 && to < _items.Length) { _cursor = to; _mouseLit = false; }
                e.Use();
            }
            else if (k == KeyCode.Return || k == KeyCode.KeypadEnter) { _enter = true; e.Use(); }
        }

        // Drawn as the panel over its box: the fullscreen menu's look, or any list with a filter line.
        private bool Panel { get { return _menu || _filter; } }

        /// The box at (x, y), showing the option `selected` (-1: none, shows
        /// `emptyText`). A click opens the menu (or closes it: the click
        /// comes through DrawMenu while it is open).
        public void Draw(float x, float y, int selected, string emptyText)
        {
            Styles();
            Measure();
            _selected = selected;
            _drawnFrame = Time.frameCount;
            _box = new Rect(x, y, Capped(_boxW), _boxH);
            string t = selected >= 0 && selected < _text.Length ? _text[selected].text : (emptyText ?? "").ToUpperInvariant();
            if (!string.Equals(_value.text, t)) _value.text = t;

            bool open = IsOpen;
            Event e = Event.current;
            bool hover = e != null && _box.Contains(WinPx.Mouse) && GUI.enabled && (_open == null || open);
            if (e != null && e.type == EventType.Repaint)
            {
                Fill(_box, new Color(1f, 1f, 1f, 0.03f));
                Frame(_box, open ? UiKit.Accent : hover ? HoverColour : LineColour);
                Caret(_box, open ? UiKit.Accent : hover ? HoverColour : UiKit.DimColour);
            }
            Rect textR = new Rect(_box.x + DropdownMath.PadX, _box.y, _box.width - DropdownMath.PadX - DropdownMath.CaretW, _box.height);
            WinPx.Label(textR, _value, GUI.enabled ? _valueStyle : _markStyleLeft);
            // the option's grey mark ("SUGGESTED") right after its text, as in the open menu
            if (selected >= 0 && selected < _mark.Length && _mark[selected].text.Length > 0 && selected < _tw.Length)
            {
                float mx = textR.x + _tw[selected] + DropdownMath.Gap;
                WinPx.Label(new Rect(mx, _box.y, Mathf.Max(0f, textR.xMax - mx), _box.height), _mark[selected], _markStyleL);
            }
            if (WinPx.Button(_box, GUIContent.none, _flat) && !open) Open();
        }

        /// Opens this list now (what a click on its box does); the caller drew the box
        /// itself and called Place this frame.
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
            _lastMouse = WinPx.Mouse;
            // the letters come here, not to a text box that had the keys (T-0512)
            GUI.FocusControl(""); GUIUtility.keyboardControl = 0;
        }

        /// Where the box is and which option it shows, for a box the caller draws itself
        /// (the game's own option row, T-0588): draws nothing, takes no click. Call it every
        /// frame the list may be open.
        public void Place(Rect box, int selected)
        {
            Styles();
            Measure();
            _selected = selected;
            _drawnFrame = Time.frameCount;
            _box = box;
            string t = selected >= 0 && selected < _text.Length ? _text[selected].text : "";
            if (!string.Equals(_value.text, t)) _value.text = t;
        }

        /// The menu, drawn over everything (call it last on the page).
        /// `viewTop` / `viewBottom` are the visible part of the page in its
        /// own units (the scroll position and its height): the menu opens
        /// upward when it would not fit below. Returns the picked option's
        /// index on the frame it was picked, else -1.
        public int DrawMenu(float viewTop, float viewBottom)
        {
            if (!IsOpen || _items.Length == 0) return -1;
            // the open list lies over the page's rows: not one of them (a block-scrolled page, T-0775)
            BlockFrame.Mute();
            try { return DrawMenuOpen(viewTop, viewBottom); }
            finally { BlockFrame.Unmute(); }
        }

        private int DrawMenuOpen(float viewTop, float viewBottom)
        {
            Styles();
            Measure();
            _drawnFrame = Time.frameCount;
            if (Panel) return DrawOver(viewTop, viewBottom);
            float h = DropdownMath.MenuHeight(_items);
            float top = DropdownMath.MenuTop(_box.y, _box.height, h, viewTop, viewBottom);
            Rect menu = new Rect(_box.x - 1f, top, _menuW, h);
            MenuRect = menu;
            Hot = DropdownMath.HitRow(_items, menu.x, menu.y, menu.width, WinPx.Mouse.x, WinPx.Mouse.y);
            int picked = -1;

            if (_enter)
            {
                _enter = false;
                if (_cursor >= 0 && _cursor < _items.Length && !_items[_cursor].Header) { picked = _cursor; _selected = picked; _open = null; _cursor = -1; }
            }
            if (picked < 0 && WinPx.Mouse != _lastMouse)
            {
                _lastMouse = WinPx.Mouse;
                if (Hot >= 0) { _cursor = Hot; _mouseLit = true; }   // the mouse lights the row it moves over; the arrows light theirs
                else if (_mouseLit) { _cursor = -1; _mouseLit = false; }   // and it goes out when the mouse leaves the list
            }
            if (picked < 0 && _clickSeen)
            {
                _clickSeen = false;
                Vector2 click = ClickHere();
                int row = DropdownMath.HitRow(_items, menu.x, menu.y, menu.width, click.x, click.y);
                if (row >= 0) { picked = row; _selected = row; _open = null; _cursor = -1; }
                else if (!menu.Contains(click)) _open = null;   // outside: closes; a header does nothing
            }
            if (picked >= 0 || !IsOpen) return picked;

            Event e = Event.current;
            if (e != null && e.type == EventType.Repaint)
            {
                Fill(menu, new Color(0.055f, 0.055f, 0.055f, 1f));
                Frame(menu, UiKit.Accent);
                int hot = _cursor;
                for (int i = 0; i < _items.Length; i++)
                {
                    float rowTop = menu.y + DropdownMath.RowTop(_items, i);
                    Rect row = new Rect(menu.x + 1f, rowTop, menu.width - 2f, DropdownMath.RowHeight(_items[i]));
                    if (_items[i].Header)
                    {
                        WinPx.Label(new Rect(row.x + DropdownMath.PadX, row.y + 4f, row.width - DropdownMath.PadX, row.height - 4f), _text[i], _headerStyle);
                        continue;
                    }
                    bool cur = i == _selected;
                    if (i == hot) Fill(row, new Color(1f, 1f, 1f, 0.06f));
                    if (cur) Fill(new Rect(row.x, row.y + 3f, 3f, row.height - 6f), UiKit.Accent);
                    float cx = Chip(i, row.x + DropdownMath.PadX, row.y, row.height);
                    WinPx.Label(new Rect(cx, row.y, row.xMax - DropdownMath.PadX - cx, row.height), _text[i],
                                i == hot ? _rowHover : cur ? _rowCur : _row);
                    if (_mark[i].text.Length > 0)
                        WinPx.Label(new Rect(row.x + DropdownMath.PadX, row.y, row.width - DropdownMath.PadX * 2f, row.height), _mark[i], _markStyle);
                }
            }
            return -1;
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

        // An up-pointing chevron, the open list's pick row (Core/Chevron).
        private static void CaretUp(Rect box, Color c) { Chevron.InBox(box, DropdownMath.CaretW, c, ChevronDir.Up); }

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

        // A down-pointing chevron (Core/Chevron: anti-aliased, no strips).
        private static void Caret(Rect box, Color c) { Chevron.InBox(box, DropdownMath.CaretW, c, ChevronDir.Down); }
    }
}
