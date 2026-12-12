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
    // A page:
    //     scroll = WinPx.BeginScrollView(...);  Dropdown.BeginFrame();
    //     dd.SetItems(items);  dd.Draw(x, y, selectedIndex);  ...
    //     int picked = dd.DrawMenu(scroll.y, scroll.y + viewHeight);
    //     if (picked >= 0) ...;  WinPx.EndScrollView();
    // ------------------------------------------------------------------
    public sealed class Dropdown
    {
        private static Dropdown _open;
        private static bool _clickSeen;
        private static Vector2 _click;

        private DropdownItem[] _items = new DropdownItem[0];
        private GUIContent[] _text = new GUIContent[0], _mark = new GUIContent[0];
        private readonly GUIContent _value = new GUIContent("");
        private float[] _tw = new float[0], _mw = new float[0];
        private float _boxW, _menuW, _measuredK = -1f;
        private bool _measured;
        private Rect _box;
        private int _selected = -1;
        private int _drawnFrame = -1;

        // The fullscreen menu's look (T-0622): a 32-unit box, and the open list drawn OVER the
        // box as one panel (the pick on top, the other choices under it, the pick not repeated).
        private bool _menu, _configured;

        /// The look a dropdown with no Configure of its own draws in: the main window sets it each frame
        /// (the fullscreen menu's, or the old window's).
        public static bool MenuLook;
        private bool Menu { get { return _configured ? _menu : MenuLook; } }
        private float BoxH { get { return Menu ? DropdownMath.BoxH : DropdownMath.RowH; } }
        private int[] _rows = new int[0];
        private int _first;
        private static float _wheel;

        // The filter line (T-0512): a list of more than 6 choices has one under the pick. The
        // letters typed narrow the list (in order, anywhere) to a flat list, best match first,
        // each choice's group in grey at the right.
        private bool _filter, _focusAsk;
        private string _query = "";
        private string _queryDone = "";
        private int _hi;
        private GUIContent[] _group = new GUIContent[0];
        // The filter's texts, made when the items are set; the matches and the lit letters, made
        // when the letters change (never per event).
        private string[] _low = new string[0], _extra = new string[0];
        private int[] _score = new int[0], _pos = new int[40];
        private GUIContent[] _lit = new GUIContent[0], _litGroup = new GUIContent[0];
        private string _qn = "";
        private int _n, _builtSel = -2;
        private bool _typing;
        private Vector2 _lastMouse;
        private static bool _releaseFocus;
        private const string FilterControl = "fo-dd-filter";

        /// Which look this dropdown draws in: the fullscreen menu's, or the old window's.
        public void Configure(bool menu)
        {
            _menu = menu;
            _configured = true;
        }

        /// True while this dropdown's menu is open.
        public bool IsOpen { get { return _open == this; } }

        /// True while any menu is open: what is under it must not react to
        /// the pointer (hover colours, tooltips); the pages check this.
        public static bool AnyOpen { get { return _open != null; } }

        /// The box's last drawn place (the page's own units).
        public Rect Box { get { return _box; } }

        /// The rows. Cheap when the list is the same array as before; the
        /// texts are upper-cased like the game's own menus.
        public void SetItems(DropdownItem[] items)
        {
            if (ReferenceEquals(items, _items)) return;
            _items = items ?? new DropdownItem[0];
            _rows = new int[_items.Length];
            _first = 0;
            _text = new GUIContent[_items.Length];
            _mark = new GUIContent[_items.Length];
            _group = new GUIContent[_items.Length];
            _filter = DropdownMath.Filterable(_items);
            _low = new string[_items.Length]; _extra = new string[_items.Length];
            _score = new int[_items.Length]; _lit = new GUIContent[_items.Length]; _litGroup = new GUIContent[_items.Length];
            for (int i = 0; i < _items.Length; i++)
            {
                _low[i] = _items[i].Text.ToLowerInvariant();
                _extra[i] = (_items[i].Header ? "" : DropdownMath.GroupOf(_items, i) + " " + _items[i].Mark).ToLowerInvariant();
            }
            _queryDone = null;
            for (int i = 0; i < _items.Length; i++)
            {
                _text[i] = new GUIContent(_items[i].Text.ToUpperInvariant());
                _mark[i] = new GUIContent(_items[i].Mark.ToUpperInvariant());
                string g = _items[i].Header ? "" : DropdownMath.GroupOf(_items, i);
                _group[i] = new GUIContent(g.ToUpperInvariant());
            }
            _measured = false;
            if (_selected >= _items.Length) _selected = -1;
        }

        /// The box's width (as wide as the longest option); needs a GUI call's context (OnGUI).
        public float Width { get { Measure(); return _boxW; } }
        public float Height { get { return BoxH; } }

        /// Closes whichever menu is open (a tab or a category change).
        public static void CloseAll() { if (_open != null && _open._filter) _releaseFocus = true; _open = null; _clickSeen = false; }

        // A closed list lets go of the keyboard (OnGUI only).
        private static void LetGo()
        {
            _releaseFocus = false;
            GUI.FocusControl("");
            GUIUtility.keyboardControl = 0;
        }

        private void Close()
        {
            if (_filter) LetGo();
            _open = null;
        }

        /// Call right after the page's BeginScrollView (or at the top of a
        /// page with no scroll view): takes the clicks and wheel while a menu is open.
        public static void BeginFrame()
        {
            if (_releaseFocus && Event.current != null) LetGo();
            if (_open == null) return;
            if (_open._drawnFrame < Time.frameCount - 1) { CloseAll(); return; }   // its page is gone
            Event e = Event.current;
            if (e == null) return;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { _open.Close(); _clickSeen = false; e.Use(); return; }
            if (e.type == EventType.MouseDown)
            {
                _click = WinPx.Mouse;
                _clickSeen = true;
                e.Use();
            }
            else if (e.type == EventType.ScrollWheel) { _wheel += e.delta.y; e.Use(); }
        }

        /// The box at (x, y), showing the option `selected` (-1: none, shows
        /// `emptyText`). A click opens the menu (or closes it: the click
        /// comes through DrawMenu while it is open).
        public void Draw(float x, float y, int selected, string emptyText)
        {
            Styles();
            Measure();
            _selected = selected;
            _drawnFrame = Time.frameCount;
            _box = new Rect(x, y, _boxW, BoxH);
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
            if (WinPx.Button(_box, GUIContent.none, _flat) && !open)
            {
                _open = this;
                _clickSeen = false;
                _first = 0;
                _wheel = 0f;
                _query = "";
                _queryDone = null;
                _hi = 0;
                _focusAsk = _filter;
            }
        }

        /// The menu, drawn over everything (call it last on the page).
        /// `viewTop` / `viewBottom` are the visible part of the page in its
        /// own units (the scroll position and its height): the menu opens
        /// upward when it would not fit below. Returns the picked option's
        /// index on the frame it was picked, else -1.
        public int DrawMenu(float viewTop, float viewBottom)
        {
            if (!IsOpen || _items.Length == 0) return -1;
            Styles();
            Measure();
            _drawnFrame = Time.frameCount;
            if (Menu || _filter) return DrawOver(viewBottom);
            float h = DropdownMath.MenuHeight(_items);
            float top = DropdownMath.MenuTop(_box.y, _box.height, h, viewTop, viewBottom);
            Rect menu = new Rect(_box.x - 1f, top, _menuW, h);
            int picked = -1;

            if (_clickSeen)
            {
                _clickSeen = false;
                int row = DropdownMath.HitRow(_items, menu.x, menu.y, menu.width, _click.x, _click.y);
                if (row >= 0) { picked = row; _selected = row; _open = null; }
                else if (!menu.Contains(_click)) _open = null;   // outside: closes; a header does nothing
            }
            if (picked >= 0 || !IsOpen) return picked;

            Event e = Event.current;
            if (e != null && e.type == EventType.Repaint)
            {
                Fill(menu, new Color(0.055f, 0.055f, 0.055f, 1f));
                Frame(menu, UiKit.Accent);
                int hot = DropdownMath.HitRow(_items, menu.x, menu.y, menu.width, WinPx.Mouse.x, WinPx.Mouse.y);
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
                    WinPx.Label(new Rect(row.x + DropdownMath.PadX, row.y, row.width - DropdownMath.PadX * 2f, row.height), _text[i],
                                i == hot ? _rowHover : cur ? _rowCur : _row);
                    if (_mark[i].text.Length > 0)
                        WinPx.Label(new Rect(row.x + DropdownMath.PadX, row.y, row.width - DropdownMath.PadX * 2f, row.height), _mark[i], _markStyle);
                }
            }
            return -1;
        }

        // The open list over its box (the fullscreen menu): one panel from the box's top.
        // A long list also has the filter line under the pick.
        private int DrawOver(float viewBottom)
        {
            const float rowH = DropdownMath.OverRowH, headH = DropdownMath.HeaderH;
            float pickH = DropdownMath.OverRowH + (_filter ? DropdownMath.FilterH : 0f);
            Event ev = Event.current;

            // keys first: the arrows and Enter act on the list, Ctrl+A clears the letters, the rest goes to the filter box
            if (_filter && ev != null && ev.type == EventType.KeyDown)
            {
                if (ev.keyCode == KeyCode.DownArrow) { _hi++; _hiMove = true; ev.Use(); }
                else if (ev.keyCode == KeyCode.UpArrow) { _hi--; _hiMove = true; ev.Use(); }
                else if (ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter) { _enter = true; ev.Use(); }
                else if (ev.keyCode == KeyCode.A && (ev.control || ev.command)) { _query = ""; GUIUtility.keyboardControl = 0; _focusAsk = true; ev.Use(); }
            }
            if (!string.Equals(_query, _queryDone) || _builtSel != _selected) Refilter();
            bool typing = _typing;
            int n = _n;
            if (_filter)
            {
                // the lit row among the choices (not headings)
                int count = 0;
                for (int k = 0; k < n; k++) if (!_items[_rows[k]].Header) count++;
                _hi = count == 0 ? 0 : Mathf.Max(0, Mathf.Min(_hi, count - 1));
                // the mouse moving onto a row lights it
                Vector2 m = WinPx.Mouse;
                if (m != _lastMouse)
                {
                    _lastMouse = m;
                    int over = DropdownMath.HitOver(_items, _rows, n, _first, DropdownMath.OverFit(_items, _rows, n, _first, Mathf.Min(400f, viewBottom - _box.y - 5f), pickH, rowH, headH),
                                                    _box.x - 1f, _box.y - 1f, Mathf.Max(_menuW, _boxW + 2f), pickH, rowH, headH, m.x, m.y);
                    if (over >= 0) { int o = OrdinalOf(n, over); if (o >= 0) _hi = o; }
                }
            }
            int hiRow = _filter ? NthOption(n, _hi) : -1;

            if (_enter)
            {
                _enter = false;
                if (hiRow >= 0)
                {
                    int pick = _rows[hiRow];
                    _selected = pick;
                    Close();
                    return pick;
                }
            }

            float top = _box.y - 1f;
            float maxH = Mathf.Min(_filter ? 400f : 340f, viewBottom - top - 4f);
            int fitAll = DropdownMath.OverFit(_items, _rows, n, 0, maxH, pickH, rowH, headH);
            bool scrolls = fitAll < n;
            if (_wheel != 0f)
            {
                if (scrolls) _first = RowScroll.Wheel(_first, _wheel, n, fitAll);
                _wheel = 0f;
            }
            if (_hiMove && hiRow >= 0)
            {
                _hiMove = false;
                if (hiRow < _first) _first = hiRow;
                else if (hiRow >= _first + fitAll) _first = hiRow - fitAll + 1;
            }
            _first = RowScroll.Clamp(_first, n, scrolls ? fitAll : n);
            int shown = DropdownMath.OverFit(_items, _rows, n, _first, maxH, pickH, rowH, headH);
            float h = DropdownMath.OverHeight(_items, _rows, n, _first, shown, pickH, rowH, headH);
            if (n == 0) h += rowH;   // the NO MATCH line
            float w = Mathf.Max(_menuW, _boxW + 2f);
            Rect panel = new Rect(_box.x - 1f, top, w, h);
            Rect filterR = new Rect(panel.x + 1f, panel.y + 1f + DropdownMath.OverRowH, panel.width - 2f, DropdownMath.FilterH);
            int picked = -1;

            if (_clickSeen)
            {
                _clickSeen = false;
                int hit = DropdownMath.HitOver(_items, _rows, n, _first, shown, panel.x, panel.y, panel.width, pickH, rowH, headH, _click.x, _click.y);
                if (_filter && filterR.Contains(_click)) { }   // the filter line: stays open
                else if (hit == -2) Close();
                else if (hit >= 0) { picked = hit; _selected = hit; Close(); }
                else if (!panel.Contains(_click)) Close();
            }
            if (picked >= 0 || !IsOpen) return picked;

            Event e = Event.current;
            if (e != null && e.type == EventType.Repaint)
            {
                Fill(panel, new Color(0.031f, 0.031f, 0.031f, 1f));
                Frame(panel, UiKit.Accent);
                Rect pick = new Rect(panel.x + 1f, panel.y + 1f, panel.width - 2f, DropdownMath.OverRowH);
                if (_selected >= 0 && _selected < _text.Length)
                {
                    WinPx.Label(new Rect(pick.x + DropdownMath.PadX, pick.y, pick.width - DropdownMath.PadX - DropdownMath.CaretW, pick.height), _text[_selected], _valueStyle);
                    if (_mark[_selected].text.Length > 0 && _selected < _tw.Length)
                    {
                        float mx = pick.x + DropdownMath.PadX + _tw[_selected] + DropdownMath.Gap;
                        WinPx.Label(new Rect(mx, pick.y, Mathf.Max(0f, pick.xMax - mx), pick.height), _mark[_selected], _markStyleL);
                    }
                }
                CaretUp(pick, UiKit.Accent);
                int hot = DropdownMath.HitOver(_items, _rows, n, _first, shown, panel.x, panel.y, panel.width, pickH, rowH, headH, WinPx.Mouse.x, WinPx.Mouse.y);
                float y = panel.y + 1f + pickH;
                float textW = panel.width - 2f - DropdownMath.PadX * 2f - (scrolls ? 10f : 0f);
                if (n == 0) WinPx.Label(new Rect(panel.x + 1f + DropdownMath.PadX, y, textW, rowH), _noMatch, _markStyleLeft);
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
                    bool kb = _filter ? k == hiRow : i == hot;
                    if (kb) Fill(row, new Color(1f, 1f, 1f, 0.05f));
                    bool lit = typing && _lit[i] != null;
                    WinPx.Label(new Rect(row.x + DropdownMath.PadX, row.y, textW, rh), lit ? _lit[i] : _text[i],
                                lit ? (kb ? _rowHoverLit : _rowLit) : kb ? _rowHover : _row);
                    if (typing && _group[i].text.Length > 0)
                        WinPx.Label(new Rect(row.x + DropdownMath.PadX, row.y, textW, rh), _litGroup[i] ?? _group[i], _markStyle);
                    else if (_mark[i].text.Length > 0)
                        WinPx.Label(new Rect(row.x + DropdownMath.PadX, row.y, textW, rh), _mark[i], _markStyle);
                }
                if (scrolls) FlatBar.Paint(new Rect(panel.xMax - 9f, pick.yMax + (_filter ? DropdownMath.FilterH : 0f), 8f, h - pickH - 2f), n, shown, _first);
            }
            if (_filter) DrawFilter(filterR);
            return -1;
        }

        private bool _hiMove, _enter;

        // The matches for the letters typed: made when they change (or the pick does), not per event.
        private void Refilter()
        {
            _queryDone = _query;
            _builtSel = _selected;
            _qn = DropdownMath.NormQuery(_query);
            _typing = _filter && _qn.Length > 0;
            if (_typing)
            {
                _n = DropdownMath.FilterRows(_items, _low, _extra, _qn, _rows, _score);
                for (int k = 0; k < _n; k++)
                {
                    int i = _rows[k];
                    _lit[i] = Lit(_text[i].text);
                    _litGroup[i] = _group[i].text.Length > 0 ? Lit(_group[i].text) : null;
                }
            }
            else _n = DropdownMath.OverRows(_items, _selected, _rows);
            _hi = 0;   // the lit row: the best match once letters are typed, else the first choice
            _first = 0;
        }

        // The text with the typed letters in yellow (rich text); null when it has no match or has '<'.
        private GUIContent Lit(string text)
        {
            if (text.IndexOf('<') >= 0) return null;
            int c = DropdownMath.MatchPositions(_qn, text, _pos);
            if (c == 0) return null;
            System.Text.StringBuilder sb = new System.Text.StringBuilder(text.Length + c * 20);
            int at = 0;
            for (int i = 0; i < text.Length; i++)
            {
                bool on = at < c && _pos[at] == i;
                if (on) { sb.Append("<color=#ffed8c>").Append(text[i]).Append("</color>"); at++; }
                else sb.Append(text[i]);
            }
            return new GUIContent(sb.ToString());
        }

        // The choice number (not counting headings) of the row at `item`'s place in the list.
        private int OrdinalOf(int n, int item)
        {
            int c = 0;
            for (int k = 0; k < n; k++)
            {
                if (_items[_rows[k]].Header) continue;
                if (_rows[k] == item) return c;
                c++;
            }
            return -1;
        }
        private static readonly GUIContent _noMatch = new GUIContent("NO MATCH");
        private static readonly GUIContent _typeHint = new GUIContent("TYPE TO FILTER");

        // The filter line: a real text box (its caret, Ctrl+A and Backspace work), no frame.
        private void DrawFilter(Rect r)
        {
            Rect field = new Rect(r.x + DropdownMath.PadX, r.y, r.width - DropdownMath.PadX * 2f, r.height);
            GUI.SetNextControlName(FilterControl);
            string q = WinPx.TextField(field, _query, 40, _filterStyle);
            if (!string.Equals(q, _query)) _query = q;
            if (_focusAsk && Event.current.type == EventType.Repaint) { _focusAsk = false; GUI.FocusControl(FilterControl); }
            if (_query.Length == 0 && Event.current.type == EventType.Repaint) WinPx.Label(field, _typeHint, _markStyleLeft);
        }

        private int NthOption(int n, int nth)
        {
            int c = 0;
            for (int k = 0; k < n; k++)
            {
                if (_items[_rows[k]].Header) continue;
                if (c == nth) return k;
                c++;
            }
            return -1;
        }

        // An up-pointing triangle, the open list's pick row.
        private static void CaretUp(Rect box, Color c)
        {
            Color was = GUI.color;
            GUI.color = c;
            float cx = box.xMax - DropdownMath.CaretW * 0.5f - 1f, cy = box.y + box.height * 0.5f - 2f;
            for (int i = 0; i < 5; i++)
                WinPx.DrawTexture(new Rect(Mathf.Round(cx) - i, cy + i, i * 2 + 1, 1f), _white);
            GUI.color = was;
        }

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
                _tw[i] = WinPx.CalcSize(_items[i].Header ? _headerStyle : _row, _text[i]).x;
                _mw[i] = _mark[i].text.Length > 0 ? WinPx.CalcSize(_markStyle, _mark[i]).x : 0f;
            }
            _boxW = DropdownMath.BoxWidth(_items, _tw, _mw);
            _menuW = DropdownMath.MenuWidth(_items, _tw, _mw, _boxW + 2f);
        }

        // --- drawing ---------------------------------------------------------------

        private static readonly Color LineColour = new Color(1f, 1f, 1f, 0.28f);
        private static readonly Color HoverColour = new Color(1f, 0.93f, 0.55f, 1f);
        private static Texture2D _white;
        private static GUIStyle _valueStyle, _row, _rowCur, _rowHover, _headerStyle, _markStyle, _markStyleL, _markStyleLeft, _flat, _filterStyle, _rowLit, _rowHoverLit;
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
            _rowLit = Label(14, TextAnchor.MiddleLeft, UiKit.DimColour); _rowLit.richText = true;
            _rowHoverLit = Label(14, TextAnchor.MiddleLeft, UiKit.TextColour); _rowHoverLit.richText = true;
            _headerStyle = Label(11, TextAnchor.MiddleLeft, UiKit.DimColour);
            _markStyle = Label(11, TextAnchor.MiddleRight, UiKit.DimColour);
            _markStyleL = Label(11, TextAnchor.MiddleLeft, UiKit.DimColour);
            _markStyleLeft = Label(14, TextAnchor.MiddleLeft, UiKit.DimColour);
            _filterStyle = UiKit.Style(GUI.skin.textField);
            _filterStyle.fontSize = 14;
            _filterStyle.alignment = TextAnchor.MiddleLeft;
            _filterStyle.padding = new RectOffset(0, 0, 0, 0);
            _filterStyle.normal.background = null; _filterStyle.hover.background = null; _filterStyle.active.background = null;
            _filterStyle.focused.background = null; _filterStyle.onNormal.background = null; _filterStyle.onHover.background = null;
            _filterStyle.onActive.background = null; _filterStyle.onFocused.background = null;
            _filterStyle.normal.textColor = UiKit.TextColour; _filterStyle.focused.textColor = UiKit.TextColour;
            _filterStyle.hover.textColor = UiKit.TextColour; _filterStyle.active.textColor = UiKit.TextColour;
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
            s.clipping = TextClipping.Overflow;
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

        // A down-pointing triangle from five 1-unit rows (no glyph: the font may lack one).
        private static void Caret(Rect box, Color c)
        {
            Color was = GUI.color;
            GUI.color = c;
            float cx = box.xMax - DropdownMath.CaretW * 0.5f - 1f, cy = box.y + box.height * 0.5f - 2f;
            for (int i = 0; i < 5; i++)
                WinPx.DrawTexture(new Rect(Mathf.Round(cx) - (4 - i), cy + i, (4 - i) * 2 + 1, 1f), _white);
            GUI.color = was;
        }
    }
}
