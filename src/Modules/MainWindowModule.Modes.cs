using System.Collections.Generic;
using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The overlay's three ways of showing itself (T-0482; author,
    // 2026-12-09: a runner's choice) and the pause menu's look.
    //
    //   Window  the one window with tabs (MainWindowModule).
    //   Panels  a short plain list; each tab opens as its own small panel,
    //           several at once.
    //   Search  a search menu: type, FuzzyFind ranks every tab, hotkey and
    //           setting, Up / Down choose, Enter acts. `/` opens it in any
    //           mode (a text box in focus keeps its own slash).
    //
    // Every tab, hotkey and setting stays reachable in every mode: Window
    // and Panels show the tabs themselves; Search lists them all.
    // Labels are capitals like the game's own menus; rows are 12 pt.
    // ------------------------------------------------------------------
    public sealed partial class MainWindowModule
    {
        private const int PanelIdBase = 61000;
        private const float RowH = 22f;

        private ConfigEntry<UiMode> _modeCfg;
        private UiMode Mode { get { return _modeCfg == null ? UiMode.Window : _modeCfg.Value; } }

        // --- the mode switch, in the window's title row ---
        private readonly GUIContent _modeText = new GUIContent("");
        private UiMode _modeTextFor = (UiMode)(-1);

        // Sized to its text, its right edge at `right`.
        private void DrawModeButton(float right) { DrawModeButton(right, 4f, false); }

        private void DrawModeButton(float x, float y, bool leftAligned)
        {
            if (_modeTextFor != Mode) { _modeTextFor = Mode; _modeText.text = "MODE: " + UiModes.Label(Mode); }
            float bw = WinPx.CalcSize(GUI.skin.button, _modeText).x + 16f;
            Rect r = new Rect(leftAligned ? x : Mathf.Max(8f, x - bw), y, bw, 20f);
            if (WinPx.Button(r, _modeText))
            {
                _modeCfg.Value = UiModes.Next(Mode);
                Ctx.Log.LogInfo("UiMode: " + UiModes.Label(Mode));
                // Leaving the search view: its box lets go of the keyboard too, or
                // F2 is taken as typing and Esc needs a press more.
                if (Mode == UiMode.Search) BeginSearch(); else { _search = false; ReleaseFocusNow(); }
            }
        }

        // --- the pause menu's style: black behind the overlay, plain rows ---
        private static Texture2D _black;
        private GUIStyle _row, _rowOn, _rowHead;

        private void DrawBacking()
        {
            if (_black == null)
            {
                _black = new Texture2D(1, 1);
                _black.SetPixel(0, 0, Color.white);
                _black.Apply();
            }
            Color c = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.82f);
            WinPx.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _black);
            GUI.color = c;
        }

        private void EnsureRowStyles()
        {
            if (_row != null && ReferenceEquals(_rowFor, UiKit.Palette)) return;
            _rowFor = UiKit.Palette;
            _row = PlainRow(new Color(1f, 1f, 1f, 0.86f));
            _rowOn = PlainRow(new Color(0.89f, 0.765f, 0f, 1f));
            _rowHead = PlainRow(new Color(0.89f, 0.765f, 0f, 1f));
            _rowHead.fontSize = 20;
        }
        private object _rowFor;

        // No card, no frame: the text alone, left, 12 pt (author, 2026-12-09).
        private static GUIStyle PlainRow(Color text)
        {
            GUIStyle s = UiKit.Style(GUI.skin.label);
            s.fontSize = 12;
            s.alignment = TextAnchor.MiddleLeft;
            s.normal.background = null; s.hover.background = null; s.active.background = null;
            s.normal.textColor = text; s.hover.textColor = text; s.active.textColor = text;
            return s;
        }

        // --- Panels mode: a short list and one panel per open tab ---
        private readonly List<bool> _panelOpen = new List<bool>();
        private readonly List<Rect> _panelRects = new List<Rect>();
        private Rect _launchRect;
        private bool _launchPlaced;
        private readonly List<GUIContent> _launchLabels = new List<GUIContent>();
        private GUI.WindowFunction _launchFn, _panelFn;

        private void DrawPanelsMode(int windowId)
        {
            EnsureStyles();
            EnsureRowStyles();
            if (_launchFn == null) { _launchFn = LaunchWatched; _panelFn = PanelWatched; }
            List<OverlayModule> tabs = Host.Tabs();
            while (_panelOpen.Count < tabs.Count) { _panelOpen.Add(false); _panelRects.Add(new Rect()); }

            if (!_launchPlaced)
            {
                _launchRect = new Rect(24f, 70f, 250f, 0f);
                _launchPlaced = true;
            }
            _launchRect.height = 62f + tabs.Count * RowH + 6f;   // title bar, MODE row, the list
            GUIStyle frame = WindowStyle();
            WinPx.K = _f;
            Rect px;
            try { px = WinPx.Px(_launchRect); }
            finally { WinPx.K = 1f; }
            _launchId = windowId;
            Dropdown.TakeKeys();   // an open list's letters, whatever panel has the focus (T-0512)
            Rect moved = GUI.Window(windowId, px, _launchFn, _title, frame);
            if (moved.x != px.x || moved.y != px.y) { _launchRect.x = moved.x / _f; _launchRect.y = moved.y / _f; }

            float sw = Screen.width / _f, sh = Screen.height / _f;
            for (int i = 0; i < tabs.Count; i++)
            {
                if (!_panelOpen[i]) continue;
                Rect r = _panelRects[i];
                if (r.width <= 0f)
                    r = new Rect(Mathf.Min(sw - 440f, 270f + 24f * i), 70f + 24f * i, 430f, Mathf.Min(420f, sh - 100f));
                WinPx.K = _f;
                Rect ppx;
                try { ppx = WinPx.Px(r); }
                finally { WinPx.K = 1f; }
                Rect pm = GUI.Window(PanelIdBase + i, ppx, _panelFn, tabs[i].TabTitle.ToUpperInvariant(), frame);
                if (pm.x != ppx.x || pm.y != ppx.y) { r.x = pm.x / _f; r.y = pm.y / _f; }
                _panelRects[i] = r;
            }
        }
        private int _launchId;

        private void LaunchWatched(int id)
        {
            StallWatch.At(StallWatch.Hook.Window, Index);
            WinPx.K = _f;
            ReleaseFocusIfAsked();
            try { DrawLauncher(); }
            finally { WinPx.K = 1f; StallWatch.Leave(); }
        }

        private void DrawLauncher()
        {
            List<OverlayModule> tabs = Host.Tabs();
            // The window's own title bar says FOREST OVERLAY; MODE sits under it.
            DrawModeButton(8f, 26f, true);
            float y = 58f;
            for (int i = 0; i < tabs.Count; i++)
            {
                if (i >= _launchLabels.Count) _launchLabels.Add(new GUIContent(tabs[i].TabTitle.ToUpperInvariant()));
                bool on = i < _panelOpen.Count && _panelOpen[i];
                if (WinPx.Button(new Rect(8f, y, _launchRect.width - 16f, RowH), _launchLabels[i], on ? _rowOn : _row))
                {
                    _panelOpen[i] = !on;
                    Ctx.Log.LogInfo("UiMode: panel " + tabs[i].TabTitle + (on ? " closed" : " opened"));
                }
                y += RowH;
            }
            WinPx.DragWindow(new Rect(0f, 0f, _launchRect.width, 22f));
        }

        private void PanelWatched(int id)
        {
            StallWatch.At(StallWatch.Hook.Window, Index);
            WinPx.K = _f;
            ReleaseFocusIfAsked();
            EscLeavesBox();
            try
            {
                int i = id - PanelIdBase;
                List<OverlayModule> tabs = Host.Tabs();
                if (i >= 0 && i < tabs.Count && i < _panelRects.Count)
                {
                    Rect r = _panelRects[i];
                    Rect body = new Rect(Pad, 28f, r.width - Pad * 2f, r.height - 36f);
                    WinPx.BeginGroup(body);
                    StallWatch.Tab(tabs[i].Index);
                    tabs[i].DrawTab(new Rect(0f, 0f, body.width, body.height));
                    WinPx.EndGroup();
                    Rect close = new Rect(r.width - 24f, 4f, 20f, 18f);
                    if (WinPx.Button(close, "X")) _panelOpen[i] = false;
                    UiKit.DrawTip(new Rect(0f, 0f, r.width, r.height));
                }
                WinPx.DragWindow(new Rect(0f, 0f, 400f, 22f));
            }
            finally { WinPx.K = 1f; StallWatch.Leave(); }
        }

        // --- the search menu ---
        // The text box focus: read where IMGUI knows it (OnGUI), released there too.
        // GUI.FocusControl keeps a NAME that refocuses the box at every layout, so a
        // keyboardControl set to 0 elsewhere is overwritten; clear the name.
        private bool _boxFocused, _leaveAsked;

        // In the search view only its own box counts (a stray keyboard control id must not eat Esc for ever).
        private bool TextFocused() { return Dropdown.AnyOpen || (_search ? _boxFocused : GUIUtility.keyboardControl != 0); }
        private void AskLeaveFocus() { _leaveAsked = true; }
        private void ReleaseFocusNow() { _leaveAsked = true; ReleaseFocusIfAsked(); }

        private void ReleaseFocusIfAsked()
        {
            if (!_leaveAsked) return;
            _leaveAsked = false;
            Dropdown.CloseAll();   // an open dropdown list takes the first Esc (T-0622)
            Ctx.Log.LogInfo("UiMode: focus released (control " + GUIUtility.keyboardControl + ", name '" + GUI.GetNameOfFocusedControl() + "')");
            GUI.FocusControl("");
            GUIUtility.keyboardControl = 0;
            _boxFocused = false;
            _focusSearch = false;
        }

        // A real Esc while a tab's text box has focus, the overlay opened by F2
        // or / (not from the pause list): the game's Esc read does not run while
        // a box has the keyboard, so the box is let go here - the first Esc
        // leaves it, the next closes the overlay (T-0578). The search view's own
        // box is handled in DrawSearch; the pause path in Game/PauseMenuEntry.
        private void EscLeavesBox()
        {
            Event e = Event.current;
            if (e == null || e.type != EventType.KeyDown || e.keyCode != KeyCode.Escape) return;
            if (_search || (_pauseEntry != null && _pauseEntry.OverlayOpen)) return;
            if (GUIUtility.keyboardControl == 0 && !Dropdown.AnyOpen) return;
            _leaveAsked = true;
            ReleaseFocusIfAsked();
            e.Use();
        }

        private bool _search;
        private string _query = "";
        private string _queryShown = null;
        private int _selected;
        private int _firstRow;
        private bool _focusSearch;
        private readonly List<string> _sLabels = new List<string>();
        private readonly List<string> _sKeys = new List<string>();   // what the query matches: section, key and label
        private readonly List<int> _sKind = new List<int>();       // 0 tab, 1 hotkey, 2 bool setting, 3 other setting
        private readonly List<object> _sRef = new List<object>();
        private readonly List<int> _sResult = new List<int>();
        private readonly GUIContent _sRow = new GUIContent("");
        private int _belowShown = -1;
        private string _belowText = "";

        /// The `/` key (any mode): a slash typed into a text box stays there.
        private void SlashPressed()
        {
            // T-0576: a stale id with the window closed is no box; an open dropdown takes the slash as a letter (T-0512)
            if (!SearchRank.SlashOpens(_search, PanelOpen, GUIUtility.keyboardControl != 0 || (PanelOpen && Dropdown.AnyOpen))) return;
            if (!PanelOpen) OpenWindow();   // opening resets the search view, so the search starts after
            BeginSearch();
        }

        private void ResetSearch()
        {
            _search = false;
            _query = "";
            _queryShown = null;
        }

        private void BeginSearch()
        {
            if (_search) return;
            _search = true;
            _query = "";
            _queryShown = null;
            _selected = 0;
            _firstRow = 0;
            _focusSearch = true;
            BuildSearchItems();
            Ctx.Log.LogInfo("UiMode: search opened (" + _sLabels.Count + " entries)");
        }

        private void AddItem(string label, int kind, object r) { AddItem(label, label, kind, r); }

        private void AddItem(string label, string keywords, int kind, object r)
        {
            _sLabels.Add(label.ToUpperInvariant());
            _sKeys.Add(keywords + " " + label);
            _sKind.Add(kind);
            _sRef.Add(r);
        }

        private void BuildSearchItems()
        {
            _sLabels.Clear(); _sKeys.Clear(); _sKind.Clear(); _sRef.Clear();
            List<OverlayModule> tabs = Host.Tabs();
            for (int i = 0; i < tabs.Count; i++) AddItem("Open " + tabs[i].TabTitle, 0, i);
            IList<HotkeyMap.Binding> keys = Host.Hotkeys.Bindings;
            for (int i = 0; i < keys.Count; i++)
            {
                // The tab rows above already open every tab; the search key is this menu.
                if (keys[i].Id.StartsWith("tab.") || keys[i].Id == "panel.main" || keys[i].Id == "panel.search") continue;
                string label = SearchLabels.StripParentheses(keys[i].Description);
                if (keys[i].Key != KeyCode.None) label += " [" + HotkeyMap.KeyName(keys[i].Key) + "]";
                AddItem(label, 1, keys[i]);
            }
            if (Ctx.Config != null)
            {
                List<ConfigEntryBase> entries = new List<ConfigEntryBase>();
                List<string> names = new List<string>();
                foreach (ConfigDefinition d in Ctx.Config.Keys)
                {
                    if (d.Section == "Hotkeys") continue;   // listed above, with their actions
                    ConfigEntryBase e = Ctx.Config[d];
                    string name = null;
                    if (SearchLabels.IsHidden(d.Section, d.Key, e.Description == null ? null : e.Description.Description)) continue;
                    if (d.Section == "HUD")
                    {
                        // The words Edit HUD shows for the value.
                        int line = HudLines.IndexOfKey(d.Key);
                        if (line >= 0) name = "Show " + HudLines.All[line].Name;
                    }
                    entries.Add(e);
                    names.Add(name != null ? name : SearchLabels.SplitCamel(d.Key));
                }
                for (int i = 0; i < entries.Count; i++)
                {
                    // The section only where two settings would read the same.
                    int same = 0;
                    for (int k = 0; k < names.Count; k++) if (names[k] == names[i]) same++;
                    string name = same > 1 ? SearchLabels.SplitCamel(entries[i].Definition.Section) + " " + names[i] : names[i];
                    ConfigEntryBase e = entries[i];
                    string words = e.Definition.Section + " " + SearchLabels.SplitCamel(e.Definition.Key);
                    int hudLine = e.Definition.Section == "HUD" ? HudLines.IndexOfKey(e.Definition.Key) : -1;
                    HudSettings hs = Host.Hud != null ? Host.Hud.Settings : null;
                    if (e.SettingType == typeof(bool) && hudLine >= 0 && hs != null && !HudLines.All[hudLine].Locked)
                    {
                        // Edit HUD's and Settings' own path for these (HudSettings.SetShows).
                        bool on = HudLines.All[hudLine].External ? hs.ExternalShows : hs.Shows(hudLine);
                        AddItem(name + ": " + (on ? "on" : "off"), words, 2, hudLine);
                    }
                    else if (e.SettingType == typeof(bool))
                        AddItem(name + ": " + ((bool)e.BoxedValue ? "on" : "off"), words, 3, e);   // its tab's control has the side effects: Enter opens it
                    else if (e.SettingType == typeof(string))
                        AddItem(name, words, 3, e);   // a text (a URL...): its own place is the Settings tab
                    else
                        AddItem(name + ": " + e.GetSerializedValue(), words, 3, e);
                }
            }
            _queryShown = null;
        }

        private void Act(int row)
        {
            int idx = _sResult[row];
            int kind = _sKind[idx];
            object r = _sRef[idx];
            Ctx.Log.LogInfo("UiMode: search acts on " + _sLabels[idx]);
            if (kind == 0)
            {
                _active = (int)r;
                _search = false;
                if (Mode == UiMode.Panels && (int)r < _panelOpen.Count) _panelOpen[(int)r] = true;
            }
            else if (kind == 1)
            {
                _search = false;
                ((HotkeyMap.Binding)r).Action();
            }
            else if (kind == 2)
            {
                // A HUD value: the path the Settings tab's checkbox takes.
                int line = (int)r;
                HudSettings hs = Host.Hud != null ? Host.Hud.Settings : null;
                if (hs != null)
                {
                    if (HudLines.All[line].External) hs.SetExternalShows(!hs.ExternalShows);
                    else hs.SetShows(line, !hs.Shows(line));
                }
                BuildSearchItems();
            }
            else
            {
                // A value that needs typing, or a switch with side effects: its own
                // tab is the place (Settings when it has none).
                _search = false;
                ConfigEntryBase e = r as ConfigEntryBase;
                string title = e == null ? "Settings" : SearchLabels.TabFor(e.Definition.Section);
                List<OverlayModule> tabs = Host.Tabs();
                OverlayModule target = null, settings = null;
                for (int i = 0; i < tabs.Count; i++)
                {
                    if (string.Equals(tabs[i].TabTitle, title, System.StringComparison.OrdinalIgnoreCase)) target = tabs[i];
                    if (tabs[i] is SettingsModule) settings = tabs[i];
                }
                if (target == null) target = settings;
                if (target != null) OpenAt(target);
            }
        }

        private void DrawSearch()
        {
            EnsureRowStyles();
            float w = _windowRect.width - Pad * 2f;
            Event e = Event.current;
            if (e != null && e.type == EventType.KeyDown)
            {
                if (e.keyCode == KeyCode.DownArrow) { _selected = SearchRank.Move(_selected, 1, _sResult.Count); e.Use(); }
                else if (e.keyCode == KeyCode.UpArrow) { _selected = SearchRank.Move(_selected, -1, _sResult.Count); e.Use(); }
                else if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
                {
                    if (_selected < _sResult.Count) Act(_selected);
                    e.Use();
                }
                else if (e.keyCode == KeyCode.Escape)
                {
                    // In the pause menu the game's Esc read (Game/PauseMenuEntry) is
                    // the one path for a real key and an injected one alike.
                    // Outside it (F2 or /): the first Esc leaves the box, the next
                    // closes the overlay.
                    if (_pauseEntry == null || !_pauseEntry.OverlayOpen)
                    {
                        if (TextFocused()) { _leaveAsked = true; ReleaseFocusIfAsked(); }
                        else { e.Use(); TogglePanel(); return; }
                    }
                    e.Use();
                }
                if (!_search) return;
            }

            WinPx.Label(new Rect(Pad, 30f, w, 22f), "SEARCH", UiKit.Title);
            GUI.SetNextControlName("fo-search");
            string q = WinPx.TextField(new Rect(Pad, 56f, w, 24f), _query);
            if (Event.current.type == EventType.Repaint) _boxFocused = GUI.GetNameOfFocusedControl() == "fo-search";
            if (_focusSearch && Event.current.type == EventType.Repaint) { GUI.FocusControl("fo-search"); _focusSearch = false; }
            if (!ReferenceEquals(q, _query) && q != _query) { _query = q; _selected = 0; }
            if (_queryShown != _query)
            {
                _queryShown = _query;
                SearchRank.Rank(_sKeys, _query, _sResult, _sKeys.Count);   // every match reachable by Up / Down (T-0577)
                _selected = SearchRank.Move(_selected, 0, _sResult.Count);
            }

            float y = 88f;
            int rows = (int)((_windowRect.height - y - 8f) / RowH);
            if (_sResult.Count == 0) WinPx.Label(new Rect(Pad, y, w, RowH), "NOTHING MATCHES", _row);
            int shown = SearchRank.MatchRows(rows, _sResult.Count);
            Event ev = Event.current;
            if (ev.type == EventType.ScrollWheel && ev.delta.y != 0f)
            {
                // Down is a positive delta, about 3 a notch; notches in one frame
                // come summed, so the rows follow the delta's size.
                int d = Mathf.RoundToInt(ev.delta.y);
                if (d == 0) d = ev.delta.y > 0f ? 1 : -1;
                SearchRank.Scroll(ref _firstRow, ref _selected, d, shown, _sResult.Count);
                ev.Use();
            }
            _firstRow = SearchRank.FirstRow(_firstRow, _selected, shown, _sResult.Count);
            for (int k = 0; k < shown && _firstRow + k < _sResult.Count; k++)
            {
                int i = _firstRow + k;
                _sRow.text = _sLabels[_sResult[i]];
                if (WinPx.Button(new Rect(Pad, y, w, RowH), _sRow, i == _selected ? _rowOn : _row)) Act(i);
                y += RowH;
            }
            int below = _sResult.Count - _firstRow - shown;
            if (shown < rows && below > 0)
            {
                if (below != _belowShown) { _belowShown = below; _belowText = below + " MORE BELOW"; }
                WinPx.Label(new Rect(Pad, y, w, RowH), _belowText, _row);
            }
            // The drag strip is the caller's, after the MODE button (T-0575).
        }
    }
}
