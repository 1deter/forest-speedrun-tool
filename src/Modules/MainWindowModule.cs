using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The one window everything lives in.
    //
    // WHY
    // Every feature used to own a floating panel behind its own hotkey.
    // That does not scale: past a handful of features you are memorising
    // keys to find things, and on a keyboard without a numpad there are
    // not enough comfortable keys to go round. One window with tabs means
    // a single key to remember, and discovering a feature is reading a tab
    // strip rather than the docs.
    //
    // Per-feature hotkeys still exist, but they now OPEN THIS WINDOW on
    // that tab rather than toggling a separate panel - and they are
    // unbound by default, so the key list stays short until someone
    // deliberately binds one in Settings.
    //
    // Tabs are collected from the modules themselves, so adding a feature
    // still means writing one class and registering it; the window picks
    // it up with no edit here.
    // ------------------------------------------------------------------
    public sealed partial class MainWindowModule : OverlayModule
    {
        public override ModuleKind Kind { get { return ModuleKind.Core; } }

        private const float TabStripHeight = 26f;
        private const float Pad = 8f;

        public override string Id { get { return "mainwindow"; } }
        public override string DisplayName { get { return "ForestOverlay"; } }
        public override bool HasPanel { get { return true; } }

        private Rect _windowRect;
        private bool _windowPlaced;
        private int _active;

        private GUIStyle _tabStyle;
        private GUIStyle _activeTabStyle;

        // HUD customiser: while editing, the window is a narrow widget list
        // at the right; the normal rectangle comes back on Done.
        private static readonly GUIContent EditHudText = new GUIContent("EDIT HUD");
        private static readonly GUIContent EditHudTip = new GUIContent(
            "Show / hide each HUD value, add text around it, drag it out of the column to place it anywhere.");

        private readonly TabLabels<GUIContent> _tabLabels = new TabLabels<GUIContent>();

        // The OVERLAY entry in the game's pause list (T-0482): it
        // opens this window over the menu and Esc backs out of it.
        private Game.PauseMenuEntry _pauseEntry;
        private int _editLookFrame = -100;   // the last frame Edit HUD was drawn (T-0818)

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            UiFont.Resolve(ctx.Log);
            _modeCfg = ctx.Config.Bind("UI", "Mode", UiMode.Window,
                "How the overlay shows itself: Window (one window with tabs), Panels (a list, each tab its own panel) or Search (a search menu).");
            _pauseEntry = new Game.PauseMenuEntry(ctx.Log, OpenFromPause, CloseFromPause, WindowShown, TextFocused, AskLeaveFocus);
            _pauseEntry.Install(OverlayPlugin.PluginGuid);
            Game.MenuShield.Install(ctx.Log, OverlayPlugin.PluginGuid);
            Game.CursorShield.Install(ctx.Log, OverlayPlugin.PluginGuid);
            ctx.Notice.TabsTop = () => PanelOpen && _fullscreenNow && !BoxAloneNow ? MenuFrame.TabsTextTop(Screen.height) : 0f;   // T-1131
        }

        public override void Tick()
        {
            if (_pauseEntry != null)
            {
                if (Host != null && Host.ToGameOnClose == null) Host.ToGameOnClose = _pauseEntry.ToGameOnClose;   // T-0809
                if (Host != null)
                {
                    if (Game.PauseMenuEntry.ModeOn == null) Game.PauseMenuEntry.ModeOn = Host.AnyModeOn;   // T-0817
                    Game.PauseMenuEntry.NoteModes(Host.AnyModeOn());
                }
                _pauseEntry.Tick();
            }
            bool editLook = OptionRows.Fresh(_editLookFrame, Time.frameCount, 2);
            Game.PauseBlur.Hold(editLook, Ctx.Log);
            Game.TitleMenuHide.Hold(EditHudLayout.HidesTitleMenu(editLook, Game.PlayerRef.AtTitleScreen), Ctx.Log);   // the title's menu under the list (T-0877)
            TickMenu();
        }

        public override void Shutdown() { if (_pauseEntry != null) _pauseEntry.Shutdown(); }

        // Each open starts from the mode as it is now; a close leaves no search behind.
        private void OpenFromPause() { ResetSearch(); if (!PanelOpen) TogglePanel(); else if (Mode == UiMode.Search) BeginSearch(); }
        private void CloseFromPause() { ResetSearch(); if (PanelOpen) TogglePanel(); }
        private bool WindowShown() { return PanelOpen; }

        /// A question, a box or Edit HUD has the screen: the command line does not open over it.
        public bool HoldsTheScreen
        {
            get { return PanelOpen && (Asking || ModalOn || (Host.Hud.Widgets != null && Host.Hud.Widgets.Editing)); }
        }

        public override void RegisterHotkeys(HotkeyMap map)
        {
            map.Add("panel.main", KeyCode.F2, "Open Forest Overlay", F2Pressed);
        }

        /// True while the window is open on this module's tab.
        /// Where the window is on screen, while it is open (else empty) -
        /// so a drag on the splits panel never starts from a click on it.
        /// In screen pixels: the window itself is laid out in its own scaled
        /// units (_f).
        public Rect ScreenRect
        {
            get
            {
                if (!PanelOpen) return new Rect();
                if (_fullscreenNow) return new Rect(0f, 0f, Screen.width, Screen.height);
                return new Rect(_windowRect.x * _f, _windowRect.y * _f, _windowRect.width * _f, _windowRect.height * _f);
            }
        }

        // The window's scale (T-0324): its units are pixels of a 768-high
        // screen (Data/UiScale.WindowFactor), so its text keeps its size
        // relative to the screen at every resolution. Drawn in pixels
        // through WinPx (T-0360), never under a scaled matrix.
        private float _f = 1f;

        /// True when the window's tab body is wide enough for the Runs tab's
        /// side-by-side layout (board | picked run); false: stack them.
        public bool RunsSideBySide
        {
            get { return WindowRects.SideBySide(_windowRect.width - Pad * 2f); }
        }

        public bool IsShowing(OverlayModule module)
        {
            if (!PanelOpen) return false;
            List<OverlayModule> tabs = _tabsSeen ?? Host.Tabs();   // the row _active counts in
            return _active < tabs.Count && ReferenceEquals(tabs[_active], module);
        }

        // The tab row _active (and the Panels look's open panels) count in. A feature ticked on or
        // off adds or takes a tab: the places move with their tabs, so ticking Views on Settings
        // leaves Settings open. Between draws only: a page being drawn keeps its row to its end.
        private List<OverlayModule> _tabsSeen;

        private void SyncTabs()
        {
            List<OverlayModule> now = Host.Tabs();
            if (ReferenceEquals(now, _tabsSeen)) return;
            List<OverlayModule> was = _tabsSeen;
            _tabsSeen = now;
            if (was == null) return;
            _active = Mathf.Max(0, TabKeep.Place(was, _active, now));
            SyncPanels(was, now);
        }

        /// Opens the window focused on a given module's tab. Used by the
        /// optional per-feature hotkeys.
        public void OpenAt(OverlayModule module)
        {
            SyncTabs();
            List<OverlayModule> tabs = Host.Tabs();

            for (int i = 0; i < tabs.Count; i++)
            {
                if (!ReferenceEquals(tabs[i], module)) continue;
                _active = i;
                break;
            }

            if (!PanelOpen) OpenWindow();
        }

        public override void DrawPanel(int windowId)
        {
            SyncTabs();
            // The screen in window units. A resolution change keeps the
            // rect's units, so the window keeps its look and its place
            // relative to the screen's height.
            _f = UiScale.WindowFactor(Screen.height);
            if (_freshOpen) { _freshOpen = false; GUI.FocusControl(""); GUIUtility.keyboardControl = 0; }
            float sw = Screen.width / _f, sh = Screen.height / _f;

            if (!_windowPlaced)
            {
                float w = Mathf.Min(760f, sw - 80f);
                float h = Mathf.Min(620f, sh - 120f);
                _windowRect = new Rect((sw - w) * 0.5f, 70f, w, h);
                _windowPlaced = true;
            }

            // Keep at least the title bar on screen: a resolution change or
            // a drag past the edge would otherwise leave an open window
            // nobody can see.
            _windowRect.x = Mathf.Clamp(_windowRect.x, 40f - _windowRect.width, sw - 40f);
            _windowRect.y = Mathf.Clamp(_windowRect.y, 0f, sh - 30f);

            HudWidgets hudw = Host.Hud.Widgets;
            bool editing = hudw != null && hudw.Editing;

            // Three looks, each with its own rect (WindowRects): editing the
            // HUD, the one-time question (a small centred dialog), the normal
            // window. Editing wins over the question.
            bool asking = Asking;
            WindowMode want = WindowRects.Pick(editing, asking);
            WinRect cur = new WinRect(_windowRect.x, _windowRect.y, _windowRect.width, _windowRect.height), next;
            if (_rects.Switch(want, cur, out next)) _windowRect = new Rect(next.X, next.Y, next.W, next.H);
            _asking = want == WindowMode.Ask;
            _fullscreenNow = want == WindowMode.Normal && Mode == UiMode.Window && !_search;
            if (want == WindowMode.Normal && BoxAloneNow) { _fullscreenNow = true; DrawBoxAlone(windowId); return; }   // the send box over the game (T-1010)
            if (_fullscreenNow) { DrawFullscreen(windowId); return; }
            // Edit HUD shows the game as it looks in play: no backing (T-0805,
            // mock T-0712-edithud: the game is not darkened).
            if (WindowRects.Backing(_pauseEntry != null && _pauseEntry.OverlayOpen, want)) DrawBacking();
            if (want == WindowMode.Edit) _editLookFrame = Time.frameCount;   // the game's pause blur goes too (T-0818, Tick)
            if (Mode == UiMode.Panels && want == WindowMode.Normal && !_search) { DrawPanelsMode(windowId); return; }
            // The normal window fits the screen on every tab, like the game's
            // own menus (author, 2026-12-11, T-0545 slice 2); the edit-HUD and
            // question looks keep their own rects.
            if (want == WindowMode.Normal)
            {
                WinRect fit = WindowRects.Fit(sw, sh);
                _windowRect = new Rect(fit.X, fit.Y, fit.W, fit.H);
            }
            if (want == WindowMode.Edit)
            {
                if (_rects.NeedsPlacing) _rects.Placed();
                PlaceEditList(sw, sh);
            }
            // The question is sized to its text: placed on entry, again when
            // the screen changes; a row answered resizes it where it was dragged.
            // At the title it keeps clear of the game's menu (T-0938); in play it is centred again, unless the runner dragged it.
            bool askTitle = _asking && Game.PlayerRef.AtTitleScreen;
            if (_asking && (_rects.NeedsPlacing || _askTitle != askTitle || _askF != _f || _askSw != sw || _askSh != sh || _askBlocks != QuestionBlocks))
            {
                float qw = Mathf.Min(AskBoxLayout.Width, sw - 40f);
                float qh;
                WinPx.K = _f;
                try { qh = QuestionHeight(qw); }
                finally { WinPx.K = 1f; }
                WinRect now = new WinRect(_windowRect.x, _windowRect.y, _windowRect.width, _windowRect.height);
                bool left = _askTitle != askTitle && WindowRects.Undragged(now, _askX, _askY);
                bool fresh = _rects.NeedsPlacing, resized = _askSw != sw || _askSh != sh;
                WinRect z = WindowRects.Question(now, fresh, left || resized, sw, AskBoxLayout.Top(sh, qh), qw, qh,
                                                 askTitle ? AskBoxLayout.TitleMenuRight(sh) : 0f);
                if (fresh || left || resized) { _askX = z.X; _askY = z.Y; }
                _windowRect = new Rect(z.X, z.Y, z.W, z.H);
                _rects.Placed();
                _askTitle = askTitle; _askF = _f; _askSw = sw; _askSh = sh; _askBlocks = QuestionBlocks;
            }

            if (_contentsFn == null) _contentsFn = DrawContentsWatched;
            // Drawn at identity in screen pixels (T-0360): a scaled matrix
            // stretched every glyph. The rect goes in as pixels and comes back
            // (a drag) as units; the contents convert through WinPx.
            GUIStyle frame = WindowStyle();
            WinPx.K = _f;
            Rect px;
            try { px = WinPx.Px(_windowRect); }
            finally { WinPx.K = 1f; }
            // The box's own frame ends on the last pixel its fill lights (Data/BoxLines.Lit); a window
            // a part of a pixel shorter cut the bottom line off at 1024x768 (T-1049).
            if (want == WindowMode.Ask) { px.width = Mathf.Ceil(px.width); px.height = Mathf.Ceil(px.height); }
            Dropdown.TakeKeys();   // an open list's letters, whatever window has the focus (T-0512)
            if (want == WindowMode.Edit)
            {
                // Esc is read here too, as the fullscreen menu does (T-0633): IMGUI hands a key to the
                // window's function only while it has the focus, and at the title the game reads no Esc
                // (T-0877). One level out, the list itself last (ESC DONE: back to the menu).
                EscLeavesBox();
                if (!hudw.Editing) return;   // that Esc was DONE: the menu draws from the next event
                hudw.RenameKeys();   // the profile's new name, whatever window has the focus (T-1138)
            }
            if (want == WindowMode.Normal && _search)
            {
                SearchKeyDown(Event.current);   // its keys too, focused or not (T-1570)
                if (!_search || !PanelOpen) return;   // that key left the search: the next event draws what is there now
            }
            if (_asking && Asking) QuestionKeys();   // the first-start box's ENTER, focused or not
            // Edit HUD's list: no title bar (T-0743), a plain translucent panel with no edge (T-0813)
            // Edit HUD and the question draw their own frame: no title bar (mocks edithud, settings FIRST START)
            bool bare = want == WindowMode.Edit || want == WindowMode.Ask;
            Rect moved = GUI.Window(windowId, px, _contentsFn, bare ? GUIContent.none : _title, want == WindowMode.Edit ? EditFrame() : want == WindowMode.Ask ? GUIStyle.none : frame);
            if (want == WindowMode.Edit) DrawEditKeys();
            if (moved.x != px.x || moved.y != px.y)
            {
                _windowRect.x = moved.x / _f;
                _windowRect.y = moved.y / _f;
            }
        }

        // Edit HUD's list (T-0743; mock docs/mocks/T-0712-edithud.html rev 1b):
        // a narrow list at the left, as tall as its page, the game not
        // darkened; it moves to the right while the picked element is under
        // it (Data/EditHudLayout.ListOnRight). Placed every frame, not dragged.
        // The mock's px over the window unit at 1080p (1.40625): the list at x 40, y 70, 400 wide, 22 px of padding
        // at the sides, 20 at the top, 18 at the bottom (T-0890).
        private const float EditListW = EditHudLayout.ListW, EditMargin = EditHudLayout.MarginX, EditTopY = EditHudLayout.TopY, EditTop = EditHudLayout.PadTop,
                            EditPadX = EditHudLayout.PadX, EditBottom = EditHudLayout.PadBottom;

        private void PlaceEditList(float sw, float sh)
        {
            HudWidgets hudw = Host.Hud.Widgets;
            float w = Mathf.Min(EditListW, sw - 2f * EditMargin);
            float h = EditHudLayout.ListHeight(hudw.EditorContentHeight + EditTop + EditBottom, sh, EditTopY, EditKeyRowH(), 24f);
            UiScale ui = Host.Hud.Settings.Scale();
            Rect p = hudw.PickedRect;
            float k = ui.F / _f;   // the HUD's virtual pixels to the window's units
            bool right = EditHudLayout.ListOnRight(EditMargin, EditTopY, w, h, p.x * k, p.y * k, p.width * k, p.height * k, sw);
            _windowRect = new Rect(right ? sw - w - EditMargin : EditMargin, EditTopY, w, h);
        }

        // Edit HUD's keys (T-0813, mock T-0712-edithud .keys): one row of caps and capitals along
        // the bottom left, the in-world modes' form (Core/KeyRow), not words in the panel.
        // The grip item is not in the mock's row (DRAG, DRAG AN EDGE, RIGHT-CLICK, ALT; T-0932): off here until the
        // mock gets it (held T-0916 / T-0919); the code stays.
        private const bool ShowGripKey = false;
        private KeyRow _editKeys;
        private GUIStyle _editFrame;
        private Texture2D _editBg;

        private KeyRow EditKeys()
        {
            if (_editKeys == null)
            {
                _editKeys = new KeyRow(5);
                _editKeys.Fixed(0, "DRAG", "MOVE");
                _editKeys.Fixed(1, "DRAG AN EDGE", "SIZE");
                _editKeys.Fixed(2, "DRAG THE GRIP", "MOVE THE COLUMN");
                _editKeys.Fixed(3, "RIGHT-CLICK", "BACK TO THE COLUMN");
                _editKeys.Fixed(4, "ALT", "NO SNAPPING");
                _editKeys.Show(2, ShowGripKey);
            }
            return _editKeys;
        }

        // The row's height and its distance from the bottom (lifted over a picked element, T-0862), in window units:
        // the list stops above it wherever it sits (forest-ux I-0266).
        private float EditKeyRowH() { KeyRow k = EditKeys(); k.Measure(); return (k.Height + EditKeysBottom(k)) / _f; }

        private float EditKeysBottom(KeyRow k)
        {
            Rect p = Host.Hud.Widgets.PickedRect;
            float f = Host.Hud.Settings.Scale().F;   // the HUD's virtual pixels to screen pixels
            return EditHudLayout.KeyRowBottom(KeyRow.BottomPx, k.Height, k.Left, k.Right, Screen.height,
                                              p.x * f, p.y * f, p.width * f, p.height * f, Mathf.Round(8f * ModeHud.S));
        }

        // Above the picked element while it reaches into the row (T-0862, the list's way of moving off it).
        private void DrawEditKeys()
        {
            KeyRow k = EditKeys();
            k.Measure();
            k.Draw(EditKeysBottom(k));
        }

        private GUIStyle EditFrame()
        {
            if (_editFrame == null || _editBg == null)
            {
                _editBg = new Texture2D(1, 1);
                _editBg.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.86f));
                _editBg.Apply();
                _editFrame = new GUIStyle();
                _editFrame.normal.background = _editBg;
                _editFrame.onNormal.background = _editBg;
            }
            return _editFrame;
        }

        // The window's frame and title in pixels: IMGUI draws them after
        // DrawPanel has returned, so this copy of the skin's window style is
        // kept at the current scale rather than switched around a call.
        private GUIStyle _frame;
        private GUIStyle _frameFrom;
        private float _frameK;

        private GUIStyle WindowStyle()
        {
            GUIStyle src = GUI.skin.window;
            if (_frame == null || !ReferenceEquals(_frameFrom, src))
            {
                _frame = UiKit.Style(src);
                _frameFrom = src;
                _frameK = 0f;
            }
            if (_frameK != _f)
            {
                _frameK = _f;
                WinPx.ScaleInto(_frame, src, _f);
            }
            return _frame;
        }

        private readonly GUIContent _title = new GUIContent("");
        private bool _titleBuilt;

        private void EnsureStyles()
        {
            if (!_titleBuilt)
            {
                _titleBuilt = true;
                _title.text = Watermark.Word + "  V" + OverlayPlugin.PluginVersion;
            }
            if (_tabStyle != null) return;

            _tabStyle = PlainTab(UiKit.Tab, new Color(1f, 1f, 1f, 0.86f));
            _activeTabStyle = PlainTab(UiKit.TabActive, MenuRows.Yellow);
        }

        // The pause menu's look: no card, capitals, white and yellow (T-0482).
        private static GUIStyle PlainTab(GUIStyle src, Color text)
        {
            GUIStyle s = UiKit.Style(src);
            s.normal.background = null; s.hover.background = null; s.active.background = null;
            s.onNormal.background = null; s.onHover.background = null; s.onActive.background = null;
            s.normal.textColor = text; s.onNormal.textColor = text;
            s.hover.textColor = MenuRows.Yellow; s.onHover.textColor = s.hover.textColor;
            s.active.textColor = new Color(0.5f, 0.5f, 0.5f, 1f); s.onActive.textColor = s.active.textColor;
            return s;
        }

        // A window opened afresh starts with no keyboard focus: IMGUI keeps the
        // last text box's id after the window closes, and that stale id would
        // take the first Esc (T-0576).
        private bool _freshOpen;

        public override void OnPanelToggled(bool open)
        {
            _freshOpen = open;
            ResetSearch();
            if (open && Mode == UiMode.Search) BeginSearch();
            // Closing the window ends the HUD edit (the handles need the cursor).
            if (!open && Host != null && Host.Hud.Widgets != null && Host.Hud.Widgets.Editing)
            {
                Host.Hud.Widgets.StopEditing();
            }
        }

        /// Opens the HUD customiser (Settings, the window's HUD button).
        public void BeginHudEdit()
        {
            if (Host.Hud.Widgets == null) return;
            Host.Hud.Widgets.Editing = true;
            if (!PanelOpen) OpenWindow();
        }

        // IMGUI calls a window's function after the OnGUI that declared it
        // has returned: the stall watch's breadcrumb is set here again.
        private GUI.WindowFunction _contentsFn;

        private void DrawContentsWatched(int id)
        {
            StallWatch.At(StallWatch.Hook.Window, Index);
            WinPx.K = _f;   // every control below draws in pixels (T-0360)
            try { DrawContents(id); }
            finally { WinPx.K = 1f; StallWatch.Leave(); }
        }

        private void DrawContents(int id)
        {
            SyncTabs();   // a key of the first-open box may have ticked a feature since DrawPanel
            if (_fullscreenNow) { DrawMenuContents(); return; }
            HudWidgets hudw = Host.Hud.Widgets;
            bool editing = hudw != null && hudw.Editing;
            ReleaseFocusIfAsked();
            EscLeavesBox();
            // Esc left Edit HUD in this very call: the window is still Edit HUD's, so nothing else
            // is drawn in it; the next OnGUI draws the menu (T-1000).
            if (editing && !hudw.Editing) return;
            EnsureStyles();

            if (hudw != null && hudw.Editing)
            {
                // Edit HUD's list (T-0743): its pages draw their own title.
                Rect editArea = new Rect(EditPadX, EditTop, _windowRect.width - EditPadX * 2f, _windowRect.height - EditTop - EditBottom);
                // the group runs on over the bottom padding: the foot's ESC cap ends on the list's last
                // unit, and a rounded pixel there must not cut its bottom line off (T-0969)
                WinPx.BeginGroup(new Rect(editArea.x, editArea.y, editArea.width, editArea.height + EditBottom));
                bool done = hudw.DrawEditor(new Rect(0f, 0f, editArea.width, editArea.height), Host.Hud.Settings, Host);
                WinPx.EndGroup();
                UiKit.DrawTip(new Rect(0f, 0f, _windowRect.width, _windowRect.height));
                if (done) hudw.StopEditing();
                return;
            }

            // The one-time question (T-0457): nothing goes to the website
            // until it is answered; the tabs come once it is.
            if (_asking && Asking)
            {
                DrawSendQuestion();
                DragStrip();
                return;
            }

            if (_search)
            {
                DrawSearch();
                DrawModeButton(_windowRect.width - 8f);
                UiKit.DrawTip(new Rect(0f, 0f, _windowRect.width, _windowRect.height));
                DragStrip();
                return;
            }

            List<OverlayModule> tabs = Host.Tabs();
            PracticeUnderBox(tabs);
            if (tabs.Count == 0)
            {
                WinPx.Label(new Rect(Pad, 30f, _windowRect.width - Pad * 2f, 40f),
                          "No tabs registered.");
                DragStrip();
                return;
            }

            if (_active >= tabs.Count) _active = 0;

            float stripH = DrawTabStrip(tabs);

            // The body is drawn inside a group so each module can lay out
            // from 0,0 and never has to know where the window is.
            Rect body = new Rect(Pad,
                                 26f + stripH + 4f,
                                 _windowRect.width - Pad * 2f,
                                 _windowRect.height - 26f - stripH - 12f);

            WinPx.BeginGroup(body);
            StallWatch.Tab(tabs[_active].Index);
            if (FeatureBoxOn)   // modal: the page drawn dimmed under it on a repaint only (T-0786, T-0812)
            {
                DrawPageUnderBox(tabs[_active], new Rect(0f, 0f, body.width, body.height), true);
                DrawFeatureBox(new Rect(0f, 0f, body.width, body.height));
            }
            else DrawTabPage(tabs[_active], new Rect(0f, 0f, body.width, body.height));
            WinPx.EndGroup();

            // Before DragWindow, so the click is the button's.
            // Both buttons are sized to their text (at 1280x720 the fixed 78 clipped "EDIT HUD").
            float hudW = WinPx.CalcSize(GUI.skin.button, EditHudText).x + 16f;
            Rect hudBtn = new Rect(_windowRect.width - 8f - hudW, 4f, hudW, 20f);
            DrawModeButton(hudBtn.x - 8f);
            if (WinPx.Button(hudBtn, EditHudText) && hudw != null) hudw.Editing = true;
            UiKit.Hint(hudBtn, EditHudTip);
            UiKit.DrawTip(new Rect(0f, 0f, _windowRect.width, _windowRect.height));

            DragStrip();
        }

        // The drag strip: the question and the HUD editor can be dragged; the
        // normal window fits the screen and stays put.
        private void DragStrip()
        {
            if (_rects.Now == WindowMode.Normal) return;
            WinPx.DragWindow(new Rect(0, 0, _windowRect.width, 22));
        }

        // The first-start box (T-0748, mock docs/mocks/T-0712-settings.html rev 5a, FIRST START):
        // one box, a tick per question still unanswered, all that send something off;
        // the update check as it is (on, it only fetches). ENTER or CONTINUE answers.
        private static readonly GUIContent BoxTitle = new GUIContent("Online");
        // Its rows are the settings declared for it (Core/SettingsRegistry, T-0954): each module
        // names its own question, label and note; nothing here lists them.
        private const string Box = AskBoxes.FirstStart;
        private static readonly GUIContent BoxMore = new GUIContent("MORE IN SETTINGS, GENERAL");
        private static readonly GUIContent BoxEnter = new GUIContent("ENTER");
        private static readonly GUIContent BoxContinue = new GUIContent("CONTINUE");
        private const float BoxRow = AskBoxLayout.RowH;   // the mock's 44 px row (T-0904)
        private static readonly Color AskBg = new Color(0.043f, 0.043f, 0.043f, 1f);   // the mock's #0b0b0b
        private int _askBlocks;

        private bool Asking { get { return Ctx != null && Ctx.Settings.AskCount(Box) > 0; } }
        /// Which rows the dialog shows, as bits, so it is sized again when one is answered.
        private int QuestionBlocks { get { return Ctx.Settings.AskMask(Box); } }

        private bool _asking;
        private float _askF, _askSw, _askSh, _askX, _askY;
        private bool _askTitle;
        private readonly WindowRects _rects = new WindowRects();

        // The title, a row per tick, the footer.
        private float QuestionHeight(float width)
        {
            return AskBoxLayout.Height(Ctx.Settings.AskCount(Box));   // the mock's box (T-0904)
        }

        private void DrawSendQuestion()
        {
            SettingsRegistry asks = Ctx.Settings;
            // the mock's box: its own frame (no title bar), the h4 line, the rows, the foot (AskBoxLayout, T-0904)
            float x = AskBoxLayout.PadX, w = _windowRect.width - x * 2f, right = x + w;
            Rect all = new Rect(0f, 0f, _windowRect.width, _windowRect.height);
            MenuRows.Fill(all, AskBg);
            MenuRows.Frame(all, MenuRows.BoxEdge);
            float y = AskBoxLayout.TitleTop;
            MenuRows.Text(new Rect(x, y, w, AskBoxLayout.TitleH), BoxTitle, 18, TextAnchor.MiddleLeft, MenuRows.White, false);
            y += AskBoxLayout.TitleH + AskBoxLayout.TitleGap;
            bool first = true;
            int rows = asks.AskRows(Box);
            asks.AskCount(Box);   // which rows show now
            for (int k = 0; k < rows; k++)
            {
                if (!asks.AskShown(Box, k)) continue;
                if (BoxTick(ref y, x, right, asks.AskLabel(Box, k), asks.AskNote(Box, k), asks.AskValue(Box, k), first)) asks.AskToggle(Box, k);
                first = false;
            }
            y += AskBoxLayout.FootGap;
            float fh = AskBoxLayout.FootH;
            MenuRows.Text(new Rect(x, y, w, fh), BoxMore, 10, TextAnchor.MiddleLeft, MenuRows.Grey, false);
            float cw = MenuRows.Width(BoxContinue, 13, false), kw = MenuRows.Width(BoxEnter, 10, false) + 12f;
            Rect go = new Rect(right - cw - 12f - kw, y, cw + 12f + kw, fh);
            bool hot = MenuRows.Hot(go);
            Color tint = hot ? MenuRows.Hover : MenuRows.White;
            MenuRows.KeyCap(go.x, y + fh * 0.5f, BoxEnter, tint);
            MenuRows.Text(new Rect(go.x + kw + 12f, y, cw + 2f, fh), BoxContinue, 13, TextAnchor.MiddleLeft, tint, false);
            if (MenuRows.Click(go)) AnswerBox("CONTINUE");
            QuestionKeys();
        }

        // A tick row of the box: the label, its grey note after it, the tick at the right; the row is the click.
        private bool BoxTick(ref float y, float x, float right, GUIContent label, GUIContent note, bool on, bool first)
        {
            Rect r = new Rect(x, y, right - x, BoxRow);
            if (!first) MenuRows.RowLine(x, y, right - x);
            bool hot = MenuRows.Hot(r);
            Color tint = hot ? MenuRows.Hover : MenuRows.White;
            float lw = MenuRows.Width(label, MenuRows.LabelSize, false);
            MenuRows.Text(new Rect(x, y, lw + 2f, BoxRow), label, MenuRows.LabelSize, TextAnchor.MiddleLeft, tint, false);
            if (note != null) MenuRows.Text(new Rect(x + lw + 14f, y + 1f, right - x - lw - 40f, BoxRow), note, 10, TextAnchor.MiddleLeft, MenuRows.Grey, false);
            MenuRows.Tick(right - MenuRows.Inset, y + BoxRow * 0.5f, on, hot);
            y += BoxRow;
            return MenuRows.Click(r);
        }

        // ENTER answers the box, wherever the key event arrives (a window gets keys only while focused).
        private void QuestionKeys()
        {
            Event e = Event.current;
            if (e == null || e.type != EventType.KeyDown) return;
            if (e.keyCode != KeyCode.Return && e.keyCode != KeyCode.KeypadEnter) return;
            e.Use();
            AnswerBox("Enter");
        }

        // Each shown row's tick is written by its own setting (the registry); one line says what was answered.
        private void AnswerBox(string by)
        {
            Ctx.Log.LogInfo("Settings: first-start box answered (" + by + ")" + Ctx.Settings.AskAnswer(Box) + ".");
        }

        /// Every tab is drawn through here, whatever the window's look: it starts clean of the last one.
        private static void DrawTabPage(OverlayModule tab, Rect r)
        {
            MenuRows.NewPage();
            tab.DrawTab(r);
        }

        // The upper-case titles, for both tab rows. Cached: OnGUI runs several times a frame, so a
        // string is built only when a tab's title changes.
        private void SyncTabLabels(List<OverlayModule> tabs)
        {
            for (int i = 0; i < tabs.Count; i++)
            {
                string raw = tabs[i].TabTitle;
                GUIContent label;
                if (_tabLabels.Changed(i, raw, out label)) label.text = raw.ToUpperInvariant();
            }
        }

        private float DrawTabStrip(List<OverlayModule> tabs)
        {
            SyncTabLabels(tabs);

            // The tabs wrap onto further rows instead of scrolling (T-0482:
            // capitals are wider; every tab stays visible and clickable).
            float avail = _windowRect.width - Pad * 2f;
            float x = 0f, row = 0f;
            for (int i = 0; i < tabs.Count; i++)
            {
                float w = WinPx.CalcSize(_tabStyle, _tabLabels[i]).x + 4f;
                if (x > 0f && x + w > avail) { x = 0f; row += TabStripHeight; }
                if (WinPx.Button(new Rect(Pad + x, 26f + row, w, TabStripHeight - 4f), _tabLabels[i],
                               i == _active ? _activeTabStyle : _tabStyle))
                {
                    _active = i;
                }
                x += w;
            }
            return row + TabStripHeight;
        }
    }
}
