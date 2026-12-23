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
                if (Mode == UiMode.Search) BeginSearch(); else { _search = false; _help = false; ReleaseFocusNow(); }   // _help first: ReleaseFocusIfAsked stops at an open help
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
            _rowOn = PlainRow(MenuRows.Yellow);
            _rowHead = PlainRow(MenuRows.Yellow);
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
            float sw = Screen.width / _f, sh = Screen.height / _f;
            if (!_layoutLoaded) LoadLayout(tabs, sw, sh);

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
            if (moved.x != px.x || moved.y != px.y) { _launchRect.x = moved.x / _f; _launchRect.y = moved.y / _f; _layoutDirty = true; }

            for (int i = 0; i < tabs.Count; i++)
            {
                if (!_panelOpen[i]) continue;
                Rect r = _panelRects[i];
                if (r.width <= 0f) r = PlacePanel(i, sw, sh);
                WinPx.K = _f;
                Rect ppx;
                try { ppx = WinPx.Px(r); }
                finally { WinPx.K = 1f; }
                Rect pm = GUI.Window(PanelIdBase + i, ppx, _panelFn, tabs[i].TabTitle.ToUpperInvariant(), frame);
                if (pm.x != ppx.x || pm.y != ppx.y) { r.x = pm.x / _f; r.y = pm.y / _f; _layoutDirty = true; }
                if (_panelRects[i] != r) _layoutDirty = true;   // placed afresh this frame
                _panelRects[i] = r;
            }
            // Written once a change is over: not mid-drag (a window drag holds hotControl).
            if (_layoutDirty && Event.current.type == EventType.Repaint && GUIUtility.hotControl == 0) SaveLayout(tabs);
        }

        // The tab row changed: each panel stays its own tab's, and the list's names are made again.
        private void SyncPanels(List<OverlayModule> was, List<OverlayModule> now)
        {
            _launchLabels.Clear();
            if (_panelOpen.Count == 0) return;
            bool[] open = new bool[now.Count];
            Rect[] rects = new Rect[now.Count];
            for (int i = 0; i < _panelOpen.Count; i++)
            {
                int at = TabKeep.Place(was, i, now);
                if (at < 0) continue;
                open[at] = _panelOpen[i];
                rects[at] = _panelRects[i];
            }
            _panelOpen.Clear();
            _panelRects.Clear();
            _panelOpen.AddRange(open);
            _panelRects.AddRange(rects);
        }

        // --- the places across sessions (T-0772; Data/PanelLayout, panels.txt) ---
        private bool _layoutLoaded, _layoutDirty, _layoutWarned;

        private string LayoutPath()
        {
            return Ctx.ConfigDirectory == null ? null : System.IO.Path.Combine(Ctx.ConfigDirectory, PanelLayout.FileName);
        }

        private void LoadLayout(List<OverlayModule> tabs, float sw, float sh)
        {
            _layoutLoaded = true;
            string path = LayoutPath();
            if (path == null || !System.IO.File.Exists(path)) return;
            List<PanelLayout.Place> places;
            try { places = PanelLayout.Parse(System.IO.File.ReadAllText(path)); }
            catch (System.Exception ex) { Ctx.Log.LogWarning("UiMode: panels layout not read: " + ex.Message); return; }
            PanelLayout.Place l = PanelLayout.Find(places, PanelLayout.Launcher);
            float launchH = 62f + tabs.Count * RowH + 6f;
            if (l != null && PanelLayout.Fits(new PanelLayout.Place(l.Name, l.X, l.Y, 250f, launchH), sw, sh))
            {
                _launchRect = new Rect(l.X, l.Y, 250f, 0f);
                _launchPlaced = true;
            }
            int opened = 0;
            for (int i = 0; i < tabs.Count; i++)
            {
                PanelLayout.Place p = PanelLayout.Find(places, tabs[i].TabTitle);
                if (p == null) continue;
                _panelOpen[i] = true;
                // A place off this screen (another resolution) is placed afresh (PanelPlace).
                _panelRects[i] = PanelLayout.Fits(p, sw, sh) ? new Rect(p.X, p.Y, p.W, p.H) : new Rect();
                opened++;
            }
            Ctx.Log.LogInfo("UiMode: panels layout restored (" + opened + " panel(s))");
        }

        private void SaveLayout(List<OverlayModule> tabs)
        {
            _layoutDirty = false;
            string path = LayoutPath();
            if (path == null) return;
            List<PanelLayout.Place> places = new List<PanelLayout.Place>();
            places.Add(new PanelLayout.Place(PanelLayout.Launcher, _launchRect.x, _launchRect.y, _launchRect.width, Mathf.Max(1f, _launchRect.height)));
            for (int i = 0; i < tabs.Count && i < _panelOpen.Count; i++)
            {
                Rect r = _panelRects[i];
                if (_panelOpen[i] && r.width > 0f) places.Add(new PanelLayout.Place(tabs[i].TabTitle, r.x, r.y, r.width, r.height));
            }
            try { SafeFile.WriteAllText(path, PanelLayout.Format(places), new System.Text.UTF8Encoding(false)); }
            catch (System.Exception ex)
            {
                if (!_layoutWarned) Ctx.Log.LogWarning("UiMode: panels layout not saved: " + ex.Message);
                _layoutWarned = true;
            }
        }
        private int _launchId;

        // A new panel goes where it hides no open one (T-0580; Data/PanelPlace):
        // right of the launcher, beside or below the others.
        private float[] _openRects = new float[0];

        private Rect PlacePanel(int i, float sw, float sh)
        {
            float w = 430f, h = Mathf.Min(420f, sh - 100f);
            if (_openRects.Length < (_panelRects.Count + 1) * 4) _openRects = new float[(_panelRects.Count + 1) * 4];
            // The launcher too: a panel never lands on the list.
            _openRects[0] = _launchRect.x; _openRects[1] = _launchRect.y; _openRects[2] = _launchRect.width; _openRects[3] = _launchRect.height;
            int n = 1;
            for (int k = 0; k < _panelRects.Count; k++)
            {
                if (k == i || !_panelOpen[k] || _panelRects[k].width <= 0f) continue;
                Rect o = _panelRects[k];
                _openRects[n * 4] = o.x; _openRects[n * 4 + 1] = o.y; _openRects[n * 4 + 2] = o.width; _openRects[n * 4 + 3] = o.height;
                n++;
            }
            float x, y;
            PanelPlace.Find(_openRects, n, _launchRect.xMax + PanelPlace.Gap, _launchRect.y, w, h, sw, sh, out x, out y);
            return new Rect(x, y, w, h);   // on screen already (PanelPlace)
        }

        private void ClosePanel(int i, OverlayModule tab)
        {
            _panelOpen[i] = false;
            _panelRects[i] = new Rect();   // placed afresh when opened again, so it never reopens over another (T-0580)
            _layoutDirty = true;
            Ctx.Log.LogInfo("UiMode: panel " + tab.TabTitle + " closed");
        }

        private static readonly GUIContent CloseText = new GUIContent("");   // the X is an icon drawn over the button (T-0593)
        private GUIStyle _closeStyle;
        private GUIStyle CloseStyle()
        {
            if (_closeStyle != null) return _closeStyle;
            _closeStyle = UiKit.Style(GUI.skin.button);
            _closeStyle.padding = new RectOffset(0, 0, 0, 0);
            _closeStyle.margin = new RectOffset(0, 0, 0, 0);
            _closeStyle.alignment = TextAnchor.MiddleCenter;
            _closeStyle.fontSize = 12;
            _closeStyle.clipping = TextClipping.Overflow;
            return _closeStyle;
        }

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
            // The window's own title bar says OVERLAY; MODE sits under it.
            DrawModeButton(8f, 26f, true);
            // EDIT HUD beside MODE, as the window has it in its title row (T-0585).
            float hudW = WinPx.CalcSize(GUI.skin.button, EditHudText).x + 16f;
            Rect hudBtn = new Rect(_launchRect.width - 8f - hudW, 26f, hudW, 20f);
            if (WinPx.Button(hudBtn, EditHudText))
            {
                Ctx.Log.LogInfo("UiMode: Edit HUD from the panels list");
                BeginHudEdit();
            }
            UiKit.Hint(hudBtn, EditHudTip);
            float y = 58f;
            for (int i = 0; i < tabs.Count; i++)
            {
                if (i >= _launchLabels.Count) _launchLabels.Add(new GUIContent(tabs[i].TabTitle.ToUpperInvariant()));
                bool on = i < _panelOpen.Count && _panelOpen[i];
                if (WinPx.Button(new Rect(8f, y, _launchRect.width - 16f, RowH), _launchLabels[i], on ? _rowOn : _row))
                {
                    if (on) ClosePanel(i, tabs[i]);
                    else
                    {
                        _panelOpen[i] = true;
                        _layoutDirty = true;
                        Ctx.Log.LogInfo("UiMode: panel " + tabs[i].TabTitle + " opened");
                    }
                }
                y += RowH;
            }
            UiKit.DrawTip(new Rect(0f, 0f, _launchRect.width, _launchRect.height));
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
                    DrawTabPage(tabs[i], new Rect(0f, 0f, body.width, body.height));
                    WinPx.EndGroup();
                    // Its glyph at every UI scale (T-0579): no padding to clip the X away.
                    Rect close = new Rect(r.width - 26f, 3f, 22f, 19f);
                    if (WinPx.Button(close, CloseText, CloseStyle())) ClosePanel(i, tabs[i]);
                    if (Event.current != null && Event.current.type == EventType.Repaint)
                        Icons.Draw(IconKind.Cross, close.x + close.width * 0.5f, close.y + close.height * 0.5f, 12f,
                                   close.Contains(WinPx.Mouse) ? Color.white : UiKit.DimColour);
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
        // The search help counts as a box too (T-0582): every Esc path (the pause
        // menu's, the game's Esc read, an injected one) leaves it first, back to the search.
        private bool TextFocused() { return Dropdown.AnyOpen || (_search ? (_help || _boxFocused) : GUIUtility.keyboardControl != 0 || TabLevelOpen()); }

        // The open tab of the fullscreen menu has a level of its own to step out of first (the Runs tab's
        // rules panel and category page, T-0594): Esc / B leaves it like a focused box.
        private bool TabLevelOpen()
        {
            if (MenuBox != null && MenuBox.BoxOpen) return true;   // a module's box is the first level ESC leaves (T-1010)
            // Edit HUD: a typed value, an open list or a nested page goes before the window does (ESC BACK, T-0773),
            // and the list itself is a level too: ESC DONE leaves Edit HUD for the menu, as DONE does (T-0877)
            HudWidgets hudw = Host.Hud.Widgets;
            if (hudw != null && EditHudLayout.Esc(hudw.Editing, _search, hudw.LevelOpen) != EditEsc.None) return true;
            if (!_fullscreenNow || _search) return false;
            List<OverlayModule> tabs = Host.Tabs();
            // the tab's own level first (it ends its typing too), then a typed value of the kit's (T-0773)
            return (_active < tabs.Count && tabs[_active].MenuLevelOpen) || MenuRows.KitTyping;
        }
        private void AskLeaveFocus() { _leaveAsked = true; }
        private void ReleaseFocusNow() { _leaveAsked = true; ReleaseFocusIfAsked(); }

        private void ReleaseFocusIfAsked()
        {
            if (!_leaveAsked) return;
            _leaveAsked = false;
            if (MenuRows.EscEndedTyping) return;   // that Esc ended a typed value already: one level per press
            MenuRows.NoteEscUsed();   // the game reads this press a frame later (T-0451)
            if (_help) { CloseHelp(); return; }   // the help is the first level Esc leaves
            if (Time.frameCount - _helpClosedFrame <= 1) return;   // that Esc closed the help already
            if (MenuBox != null && MenuBox.BoxOpen)
            {
                // the box first; alone over the game, the window goes with it (and F2's pause)
                bool alone = MenuBox.BoxAlone;
                if (MenuBox.LeaveBox("Esc") && alone) MenuBack("Esc");
                return;
            }
            if (!Dropdown.AnyOpen && GUIUtility.keyboardControl == 0 && TabLevelOpen())
            {
                HudWidgets hudw = Host.Hud.Widgets;
                EditEsc step = hudw == null ? EditEsc.None : EditHudLayout.Esc(hudw.Editing, _search, hudw.LevelOpen);
                if (step == EditEsc.LeaveLevel) hudw.LeaveLevel();   // Edit HUD's level (T-0773)
                else if (step == EditEsc.Done) { hudw.StopEditing(); Ctx.Log.LogInfo("UiMode: Esc left Edit HUD"); }   // at the list, DONE (T-0877)
                else
                {
                    List<OverlayModule> tl = Host.Tabs();
                    if (_active < tl.Count && tl[_active].MenuLevelOpen) tl[_active].LeaveMenuLevel();
                    else MenuRows.CancelTyping();   // a typed value of the kit's goes back to what it was
                }   // the tab's own level goes before the menu does
                return;
            }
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
        // box is handled in SearchKeyDown; the pause path in Game/PauseMenuEntry.
        private void EscLeavesBox()
        {
            Event e = Event.current;
            if (e == null || e.type != EventType.KeyDown || e.keyCode != KeyCode.Escape) return;
            if (_search || (_pauseEntry != null && _pauseEntry.OverlayOpen)) return;
            bool level = GUIUtility.keyboardControl != 0 || Dropdown.AnyOpen || TabLevelOpen();
            if (!level)
            {
                // Panels look with a mode on (a replay, the freecam): the game's Esc read did not close the window (T-0903); it does here.
                if (_fullscreenNow || !PanelOpen || !TakesEscItself()) return;
                e.Use();
                MenuBack("Esc");
                return;
            }
            _leaveAsked = true;
            ReleaseFocusIfAsked();
            e.Use();
        }

        /// A real Esc the game never read while a mode is on (a replay): the window then takes it itself (T-0903, Data/ModeEsc).
        private bool TakesEscItself() { return TakesEscStep(false) != PauseBackStep.Pass; }

        private PauseBackStep TakesEscStep(bool levelOpen)
        {
            bool mode = Host.AnyModeOn();
            PauseBackStep step = ModeEsc.WindowEscInPause(mode, Input.GetKeyDown(KeyCode.Escape), Game.PauseMenuEntry.GameReadFrame, Time.frameCount, levelOpen);
            bool takes = step != PauseBackStep.Pass;
#if DEV
            if (mode) Ctx.Log.LogInfo("EscTrace: the window saw Esc (frame " + Time.frameCount + ", game read at " + Game.PauseMenuEntry.GameReadFrame + ", key down " + Input.GetKeyDown(KeyCode.Escape) + ", fullscreen " + _fullscreenNow + ", in the pause menu " + (_pauseEntry != null && _pauseEntry.OverlayOpen) + ") -> " + (takes ? (step == PauseBackStep.LeaveTextBox ? "takes it: a level steps out" : "takes it: BACK") : "leaves it"));
#endif
            return step;
        }

        private bool _search;
        private string _query = "";
        private string _queryShown = null;
        private int _selected;
        private int _firstRow;
        private bool _focusSearch;
        private readonly SearchIndex _sIndex = new SearchIndex();   // the rows (Data/SearchIndex, T-0767)
        private System.Action _beginHudEdit;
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
            _help = false;
            _query = "";
            _queryShown = null;
        }

        private void BeginSearch()
        {
            if (_search) return;
            _search = true;
            _help = false;
            _query = "";
            _queryShown = null;
            _selected = 0;
            _firstRow = 0;
            _focusSearch = true;
            BuildSearchItems();
            Ctx.Log.LogInfo("UiMode: search opened (" + _sIndex.Count + " entries)");
        }

        private void AddItem(string label, string keywords, int kind, object r, string desc)
        {
            _sIndex.Add(label, keywords, kind, r, desc);
        }

        private void BuildSearchItems()
        {
            _sIndex.Clear();
            _helpRows = null;
            List<OverlayModule> tabs = Host.Tabs();
            for (int i = 0; i < tabs.Count; i++)
                AddItem("Open " + tabs[i].TabTitle, "Open " + tabs[i].TabTitle, SearchLabels.KindTab, i, SearchLabels.TabLine(tabs[i].TabTitle));
            // The window's EDIT HUD, here too (T-0585), and the help (T-0582).
            AddItem("Edit HUD", "edit hud layout move values", SearchLabels.KindAction, _beginHudEdit ?? (_beginHudEdit = BeginHudEdit),
                    "Place and size the HUD's values on screen.");
            AddItem("Help", "help commands what does ?", SearchLabels.KindHelp, null, "");
            IList<HotkeyMap.Binding> keys = Host.Hotkeys.Bindings;
            for (int i = 0; i < keys.Count; i++)
            {
                // The tab rows above already open every tab; the search key is this menu.
                if (keys[i].Id.StartsWith("tab.") || keys[i].Id == "panel.main" || keys[i].Id == "panel.search") continue;
                if (SearchLabels.IsHoldKey(keys[i].Id)) continue;   // ENTER would do nothing (I-0460)
                if (!Host.Hotkeys.Shown(keys[i])) continue;   // its feature is off: nothing it starts could be used (T-1250)
                string keyName = keys[i].Name;   // "" unbound, "Shift + \" a pair (T-0777)
                if (keyName.Length == 0 && KeyPage.IsCut(keys[i].Id)) continue;   // cut from the 1.0 UI, shown only while bound (T-0782)
                string label = SearchLabels.KeyRow(keys[i].Description, keyName);
                AddItem(label, label, SearchLabels.KindKey, keys[i], SearchLabels.KeyLine(keyName));
            }
            SettingsModule settingsTab = Host.Find<SettingsModule>();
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
                    // a declared setting lists its own row (SettingsModule.AddSearchEntries, T-0958)
                    Setting claimed = Ctx.Settings != null ? Ctx.Settings.ClaimOf(e) : null;
                    if (claimed != null && settingsTab != null && settingsTab.OnSettingsPage(claimed)) continue;
                    // a switch of a feature that is off is not offered: it would change nothing on screen (T-1250)
                    // (the timer's rows on Edit HUD declare no feature of their own, their entries' section says it)
                    if ((claimed != null && !Host.FeatureShown(claimed.Gate)) || !OverlayFeatures.ConfigShows(Ctx.Features, d.Section, d.Key)) continue;
                    if (d.Section == "HUD" && ItemValues.IsSlotKey(d.Key)) continue;   // a tracked item's slot: Edit HUD's rows (T-0752)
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
                    string desc = e.Description == null ? "" : e.Description.Description;
                    string words = e.Definition.Section + " " + SearchLabels.SplitCamel(e.Definition.Key);
                    int hudLine = e.Definition.Section == "HUD" ? HudLines.IndexOfKey(e.Definition.Key) : -1;
                    // a line Edit HUD offers no row for is not offered here either (T-0806)
                    if (hudLine >= 0 && !HudLines.Offered(hudLine) && !HudLines.IsItemSlot(hudLine)) continue;
                    if (hudLine >= 0 && !Host.ModuleShown(HudLines.All[hudLine].Module)) continue;   // nor one of a feature that is off (T-1250)
                    HudSettings hs = Host.Hud != null ? Host.Hud.Settings : null;
                    if (e.SettingType == typeof(bool) && hudLine >= 0 && hs != null && !HudLines.All[hudLine].Locked)
                    {
                        // Edit HUD's and Settings' own path for these (HudSettings.SetShows).
                        bool on = hs.Shows(hudLine);
                        AddItem(name + ": " + (on ? "on" : "off"), words, SearchLabels.KindHud, hudLine, HudLines.All[hudLine].Description);
                    }
                    else if (e.SettingType == typeof(bool))
                        AddItem(name + ": " + ((bool)e.BoxedValue ? "on" : "off"), words, SearchLabels.KindSetting, e, desc);   // its tab's control has the side effects: Enter opens it
                    else if (e.SettingType == typeof(string))
                        AddItem(name, words, SearchLabels.KindSetting, e, desc);   // a text (a URL...): its own place is the Settings tab
                    else
                        AddItem(name + ": " + e.GetSerializedValue(), words, SearchLabels.KindSetting, e, desc);
                }
            }
            // Each module's own rows, after the menu's (none yet; T-0767).
            Host.AddSearchEntries(_sIndex);
            _queryShown = null;
        }

        private void Act(int row)
        {
            SearchIndex.Entry entry = _sIndex[_sResult[row]];
            int kind = entry.Kind;
            object r = entry.Target;
            Ctx.Log.LogInfo("UiMode: search acts on " + entry.Label);
            if (kind == SearchLabels.KindTab)
            {
                _active = (int)r;
                _search = false;
                if (Mode == UiMode.Panels && (int)r < _panelOpen.Count) { _panelOpen[(int)r] = true; _layoutDirty = true; }
            }
            else if (kind == SearchLabels.KindKey)
            {
                _search = false;
                HotkeyMap.Binding b = (HotkeyMap.Binding)r;
                if (!Host.Hotkeys.Run(b) && b.Mode != KeyModes.Global)
                {
                    // a mode's key does something in its mode only: its row on KEYS is what it can open
                    SettingsModule keysPage = Host.Find<SettingsModule>();
                    if (keysPage != null) keysPage.ShowKey(b.Id);
                }
            }
            else if (kind == SearchLabels.KindAction)
            {
                // Edit HUD, or a module's own row (OverlayModule.AddSearchEntries).
                _search = false;
                System.Action run = r as System.Action;
                // A module's row throwing is that row's fault, not the menu's:
                // logged, and the menu stays up (T-0767).
                try { if (run != null) run(); }
                catch (System.Exception ex) { Ctx.Log.LogError("UiMode: search row " + entry.Label + " failed: " + ex.Message); }
            }
            else if (kind == SearchLabels.KindHelp)
            {
                OpenHelp();
            }
            else if (kind == SearchLabels.KindHud)
            {
                // A HUD value: the path the Settings tab's checkbox takes.
                int line = (int)r;
                HudSettings hs = Host.Hud != null ? Host.Hud.Settings : null;
                if (hs != null)
                {
                    hs.SetShows(line, !hs.Shows(line));
                }
                BuildSearchItems();
            }
            else
            {
                // A value that needs typing, or a switch with side effects: its own
                // tab is the place (Settings when it has none).
                _search = false;
                System.Action go = r as System.Action;   // a declared setting's row: its page, the row lit (T-0958)
                if (go != null)
                {
                    try { go(); }
                    catch (System.Exception ex) { Ctx.Log.LogError("UiMode: search row " + entry.Label + " failed: " + ex.Message); }
                    if (!_search) DropSearchFocus();   // this way out of the search lets go of its box too (I-0322)
                    return;
                }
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
            if (!_search) DropSearchFocus();
        }

        // A result that leaves the search lets go of its box too: the box kept the keyboard,
        // so '/' and the first Esc did nothing until a click (I-0322, smoke v0.24.483).
        private void DropSearchFocus()
        {
            GUI.FocusControl("");
            GUIUtility.keyboardControl = 0;
            _boxFocused = false;
            _focusSearch = false;
            Ctx.Log.LogInfo("UiMode: search left, focus released");
        }

        // The search's keys, read by the window's function and by the OnGUI that declares it (DrawPanel):
        // IMGUI hands a key to the window's function only while something in it has the focus, so once
        // the first Esc had let go of the box no key came any more, Esc included (T-1570). Whichever
        // gets the press uses it, so it acts once.
        private void SearchKeyDown(Event e)
        {
            if (e == null || e.type != EventType.KeyDown) return;
            if (_help) { HelpKeyDown(e); return; }
            if (e.keyCode == KeyCode.DownArrow) { _selected = SearchRank.Move(_selected, 1, _sResult.Count); e.Use(); }
            else if (e.keyCode == KeyCode.UpArrow) { _selected = SearchRank.Move(_selected, -1, _sResult.Count); e.Use(); }
            else if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
            {
                e.Use();
                if (_selected < _sResult.Count) Act(_selected);
            }
            else if (e.keyCode == KeyCode.Escape)
            {
                // In the pause menu the game's Esc read (Game/PauseMenuEntry) is the one path for a real
                // key and an injected one alike. Outside it (F2 or /): the first Esc leaves the box, the
                // next closes the overlay. Not the Esc that has just closed the help or left the box.
                e.Use();
                bool spent = Time.frameCount - _helpClosedFrame <= 1 || MenuRows.EscEndedTyping;
                PauseBackStep step = SearchRank.Esc(_pauseEntry != null && _pauseEntry.OverlayOpen, spent, TextFocused());
                if (step == PauseBackStep.LeaveTextBox) { _leaveAsked = true; ReleaseFocusIfAsked(); }
                else if (step == PauseBackStep.CloseOverlay)
                {
                    MenuRows.NoteEscUsed();   // read by the game a frame later, it would open the pause menu
                    Ctx.Log.LogInfo("UiMode: Esc closed the search");
                    TogglePanel();
                }
            }
        }

        private void DrawSearch()
        {
            EnsureRowStyles();
            float w = _windowRect.width - Pad * 2f;
            Event e = Event.current;
            if (_help) { DrawHelp(w); return; }
            SearchKeyDown(e);
            if (!_search || !PanelOpen) return;

            WinPx.Label(new Rect(Pad, 30f, w, 22f), "SEARCH", UiKit.Title);
            GUI.SetNextControlName("fo-search");
            string q = WinPx.TextField(new Rect(Pad, 56f, w, 24f), _query);
            if (Event.current.type == EventType.Repaint) _boxFocused = GUI.GetNameOfFocusedControl() == "fo-search";
            if (_focusSearch && Event.current.type == EventType.Repaint) { GUI.FocusControl("fo-search"); _focusSearch = false; }
            if (!ReferenceEquals(q, _query) && q != _query)
            {
                _query = q;
                _selected = 0;
                if (_query.Trim() == "?") { _query = ""; OpenHelp(); return; }   // ? is the help
            }
            if (_queryShown != _query)
            {
                _queryShown = _query;
                SearchRank.Rank(_sIndex.MatchTexts, _query, _sResult, _sIndex.Count);   // every match reachable by Up / Down (T-0577)
                _selected = SearchRank.Move(_selected, 0, _sResult.Count);
            }

            // What to type and what the keys do, wrapped under the bar (T-0582).
            float y = 86f + SearchKeys.Draw(Pad, 86f, w) + 4f;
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
                _sRow.text = _sIndex[_sResult[i]].Label;
                // Its type at the right: what Enter does on it (T-0582).
                GUIContent tag = TagText(_sIndex[_sResult[i]].Kind);
                WinPx.Label(new Rect(Pad + w - TagW, y, TagW, RowH), tag, TagStyle());
                if (WinPx.Button(new Rect(Pad, y, w - TagW - 6f, RowH), _sRow, i == _selected ? _rowOn : _row)) Act(i);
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
    
        // --- the search menu's key list, row tags and help (T-0582) ---
        private static readonly KeyList SearchKeys = new KeyList(
            "type", "search", "Up Down", "choose", "Enter", "do it", "Esc", "back", "?", "every command");
        private const float TagW = 62f;
        private static readonly GUIContent[] Tags = new GUIContent[6];
        private GUIStyle _tagStyle, _helpDim;

        private static GUIContent TagText(int kind)
        {
            if (kind < 0 || kind >= Tags.Length) return GUIContent.none;
            if (Tags[kind] == null) Tags[kind] = new GUIContent(SearchLabels.Tag(kind));
            return Tags[kind];
        }

        private GUIStyle TagStyle()
        {
            if (_tagStyle != null) return _tagStyle;
            _tagStyle = PlainRow(new Color(1f, 1f, 1f, 0.45f));
            _tagStyle.fontSize = 10;
            _tagStyle.alignment = TextAnchor.MiddleRight;
            return _tagStyle;
        }

        private GUIStyle HelpDim()
        {
            if (_helpDim != null) return _helpDim;
            _helpDim = PlainRow(new Color(1f, 1f, 1f, 0.6f));
            _helpDim.fontSize = 11;
            return _helpDim;
        }

        // The help: what each tag means, then every command with one short
        // line on what it does - plain, never a manual page.
        private bool _help;
        private int _helpFirst;
        private List<GUIContent> _helpRows;      // label, line, label, line ...
        private List<int> _helpKinds;
        private static readonly GUIContent HelpTitle = new GUIContent("EVERY COMMAND");
        private static readonly GUIContent HelpBack = new GUIContent("Esc or Enter: back to the search");
        private static readonly GUIContent[] TagLines = new GUIContent[6];

        private void OpenHelp()
        {
            _help = true;
            _helpFirst = 0;
            if (_helpRows == null)
            {
                _helpRows = new List<GUIContent>();
                _helpKinds = new List<int>();
                for (int i = 0; i < _sIndex.Count; i++)
                {
                    SearchIndex.Entry e = _sIndex[i];
                    if (e.Kind == SearchLabels.KindHelp) continue;
                    _helpRows.Add(new GUIContent(e.Label));
                    _helpRows.Add(new GUIContent(e.Help));
                    _helpKinds.Add(e.Kind);
                }
            }
            for (int k = 0; k < TagLines.Length; k++)
                if (TagLines[k] == null) TagLines[k] = new GUIContent(SearchLabels.TagMeaning(k));
            Ctx.Log.LogInfo("UiMode: search help opened (" + _helpKinds.Count + " commands)");
        }

        private int _helpClosedFrame = -100;

        private void CloseHelp()
        {
            _help = false;
            _helpClosedFrame = Time.frameCount;
            Ctx.Log.LogInfo("UiMode: search help closed");
            _focusSearch = true;
            _queryShown = null;
        }

        // The keys that close the help; true when this one did or was spent on it.
        private bool HelpKeyDown(Event e)
        {
            if (e == null || e.type != EventType.KeyDown) return false;
            if (e.keyCode == KeyCode.DownArrow || e.keyCode == KeyCode.UpArrow)
            {
                _helpFirst += e.keyCode == KeyCode.DownArrow ? 1 : -1;   // DrawHelp holds it in the list
                e.Use();
                return false;
            }
            if (e.keyCode != KeyCode.Escape && e.keyCode != KeyCode.Return && e.keyCode != KeyCode.KeypadEnter && e.keyCode != KeyCode.Backspace) return false;
            // Esc as in SearchKeyDown: in the pause menu the game's Esc read
            // (Game/PauseMenuEntry) is the one path, through TextFocused and
            // ReleaseFocusIfAsked; here only outside it, once per press.
            bool esc = e.keyCode == KeyCode.Escape;
            bool pausePath = _pauseEntry != null && _pauseEntry.OverlayOpen;
            if (!esc || (!pausePath && Time.frameCount - _helpClosedFrame > 1))
            {
                CloseHelp();
                if (esc) MenuRows.NoteEscUsed();   // read by the game a frame later, it would close the search too
            }
            e.Use();
            return true;
        }

        private void DrawHelp(float w)
        {
            Event e = Event.current;
            if (HelpKeyDown(e)) return;
            WinPx.Label(new Rect(Pad, 30f, w, 22f), HelpTitle, UiKit.Title);
            WinPx.Label(new Rect(Pad, 54f, w, 18f), HelpBack, HelpDim());
            float y = 76f;
            // The tags first: what Enter does on each kind of row.
            for (int k = 0; k <= SearchLabels.KindAction; k++)
            {
                WinPx.Label(new Rect(Pad, y, TagW, 18f), TagText(k), _row);
                WinPx.Label(new Rect(Pad + TagW + 6f, y, w - TagW - 6f, 18f), TagLines[k], HelpDim());
                y += 18f;
            }
            y += 8f;
            const float entryH = 34f;
            int count = _helpKinds == null ? 0 : _helpKinds.Count;
            int fit = Mathf.Max(1, (int)((_windowRect.height - y - 8f) / entryH));
            if (e != null && e.type == EventType.ScrollWheel && e.delta.y != 0f)
            {
                _helpFirst += e.delta.y > 0f ? 2 : -2;
                e.Use();
            }
            _helpFirst = Mathf.Clamp(_helpFirst, 0, Mathf.Max(0, count - fit));
            for (int k = 0; k < fit && _helpFirst + k < count; k++)
            {
                int i = _helpFirst + k;
                WinPx.Label(new Rect(Pad, y, w - TagW - 6f, 18f), _helpRows[i * 2], _row);
                WinPx.Label(new Rect(Pad + w - TagW, y, TagW, 18f), TagText(_helpKinds[i]), TagStyle());
                WinPx.Label(new Rect(Pad + 12f, y + 16f, w - 12f, 16f), _helpRows[i * 2 + 1], HelpDim());
                y += entryH;
            }
        }
    }
}
