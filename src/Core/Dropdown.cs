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
            _text = new GUIContent[_items.Length];
            _mark = new GUIContent[_items.Length];
            for (int i = 0; i < _items.Length; i++)
            {
                _text[i] = new GUIContent(_items[i].Text.ToUpperInvariant());
                _mark[i] = new GUIContent(_items[i].Mark.ToUpperInvariant());
            }
            _measured = false;
            if (_selected >= _items.Length) _selected = -1;
        }

        /// The box's width (as wide as the longest option); needs a GUI call's context (OnGUI).
        public float Width { get { Measure(); return _boxW; } }
        public float Height { get { return DropdownMath.RowH; } }

        /// Closes whichever menu is open (a tab or a category change).
        public static void CloseAll() { _open = null; _clickSeen = false; }

        /// Call right after the page's BeginScrollView (or at the top of a
        /// page with no scroll view): takes the clicks and wheel while a menu is open.
        public static void BeginFrame()
        {
            if (_open == null) return;
            if (_open._drawnFrame < Time.frameCount - 1) { CloseAll(); return; }   // its page is gone
            Event e = Event.current;
            if (e == null) return;
            if (e.type == EventType.MouseDown)
            {
                _click = WinPx.Mouse;
                _clickSeen = true;
                e.Use();
            }
            else if (e.type == EventType.ScrollWheel) e.Use();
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
            _box = new Rect(x, y, _boxW, DropdownMath.RowH);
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
        private static GUIStyle _valueStyle, _row, _rowCur, _rowHover, _headerStyle, _markStyle, _markStyleL, _markStyleLeft, _flat;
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
