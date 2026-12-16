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
            "Show / hide each HUD value, add your own text around it, drag it out of the column to place it anywhere.");

        private readonly List<GUIContent> _tabLabels = new List<GUIContent>();

        // The OVERLAY entry in the game's pause list (T-0482): it
        // opens this window over the menu and Esc backs out of it.
        private Game.PauseMenuEntry _pauseEntry;

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            UiFont.Resolve(ctx.Log);
            _modeCfg = ctx.Config.Bind("UI", "Mode", UiMode.Window,
                "How the overlay shows itself: Window (one window with tabs), Panels (a list, each tab its own panel) or Search (a search menu; / opens it in any mode).");
            _pauseEntry = new Game.PauseMenuEntry(ctx.Log, OpenFromPause, CloseFromPause, WindowShown, TextFocused, AskLeaveFocus);
            _pauseEntry.Install(OverlayPlugin.PluginGuid);
            Game.MenuShield.Install(ctx.Log, OverlayPlugin.PluginGuid);
        }

        public override void Tick() { if (_pauseEntry != null) _pauseEntry.Tick(); TickMenu(); }

        public override void Shutdown() { if (_pauseEntry != null) _pauseEntry.Shutdown(); }

        // Each open starts from the mode as it is now; a close leaves no search behind.
        private void OpenFromPause() { ResetSearch(); if (!PanelOpen) TogglePanel(); else if (Mode == UiMode.Search) BeginSearch(); }
        private void CloseFromPause() { ResetSearch(); if (PanelOpen) TogglePanel(); }
        private bool WindowShown() { return PanelOpen; }

        public override void RegisterHotkeys(HotkeyMap map)
        {
            map.Add("panel.search", KeyCode.Slash, "Search every setting, tab and key", SlashPressed);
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
            List<OverlayModule> tabs = Host.Tabs();
            return _active < tabs.Count && ReferenceEquals(tabs[_active], module);
        }

        /// Opens the window focused on a given module's tab. Used by the
        /// optional per-feature hotkeys.
        public void OpenAt(OverlayModule module)
        {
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
            LookForQuestions();
            bool asking = Asking;
            WindowMode want = WindowRects.Pick(editing, asking);
            WinRect cur = new WinRect(_windowRect.x, _windowRect.y, _windowRect.width, _windowRect.height), next;
            if (_rects.Switch(want, cur, out next)) _windowRect = new Rect(next.X, next.Y, next.W, next.H);
            _asking = want == WindowMode.Ask;
            _fullscreenNow = want == WindowMode.Normal && Mode == UiMode.Window && !_search;
            if (_fullscreenNow) { DrawFullscreen(windowId); return; }
            if (_pauseEntry != null && _pauseEntry.OverlayOpen) DrawBacking();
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
            // the screen or its scale changes, keeping where it was dragged.
            if (_asking && (_rects.NeedsPlacing || _askF != _f || _askSw != sw || _askSh != sh || _askBlocks != QuestionBlocks))
            {
                float qw = Mathf.Min(QuestionWidth, sw - 40f);
                float qh;
                WinPx.K = _f;
                try { qh = QuestionHeight(qw); }
                finally { WinPx.K = 1f; }
                if (_rects.NeedsPlacing) _windowRect = new Rect((sw - qw) * 0.5f, Mathf.Max(0f, (sh - qh) * 0.4f), qw, qh);
                else { WinRect z = WindowRects.Resized(new WinRect(_windowRect.x, _windowRect.y, _windowRect.width, _windowRect.height), qw, qh); _windowRect = new Rect(z.X, z.Y, z.W, z.H); }
                _rects.Placed();
                _askF = _f; _askSw = sw; _askSh = sh; _askBlocks = QuestionBlocks;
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
            Dropdown.TakeKeys();   // an open list's letters, whatever window has the focus (T-0512)
            Rect moved = GUI.Window(windowId, px, _contentsFn, want == WindowMode.Edit ? GUIContent.none : _title, frame);   // Edit HUD's list has no title bar (T-0743)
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
        private const float EditListW = 330f, EditMargin = 24f, EditTopY = 56f, EditTop = 16f;

        private void PlaceEditList(float sw, float sh)
        {
            HudWidgets hudw = Host.Hud.Widgets;
            float w = Mathf.Min(EditListW, sw - 2f * EditMargin);
            float h = Mathf.Clamp(hudw.EditorContentHeight + EditTop + 14f, 120f, Mathf.Max(120f, sh - EditTopY - 24f));
            UiScale ui = Host.Hud.Settings.Scale();
            Rect p = hudw.PickedRect;
            float k = ui.F / _f;   // the HUD's virtual pixels to the window's units
            bool right = EditHudLayout.ListOnRight(EditMargin, EditTopY, w, h, p.x * k, p.y * k, p.width * k, p.height * k, sw);
            _windowRect = new Rect(right ? sw - w - EditMargin : EditMargin, EditTopY, w, h);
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
            _activeTabStyle = PlainTab(UiKit.TabActive, new Color(0.89f, 0.765f, 0f, 1f));
        }

        // The pause menu's look: no card, capitals, white and yellow (T-0482).
        private static GUIStyle PlainTab(GUIStyle src, Color text)
        {
            GUIStyle s = UiKit.Style(src);
            s.normal.background = null; s.hover.background = null; s.active.background = null;
            s.onNormal.background = null; s.onHover.background = null; s.onActive.background = null;
            s.normal.textColor = text; s.onNormal.textColor = text;
            s.hover.textColor = new Color(0.89f, 0.765f, 0f, 1f); s.onHover.textColor = s.hover.textColor;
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
            if (_fullscreenNow) { DrawMenuContents(); return; }
            ReleaseFocusIfAsked();
            EscLeavesBox();
            EnsureStyles();

            HudWidgets hudw = Host.Hud.Widgets;
            if (hudw != null && hudw.Editing)
            {
                // Edit HUD's list (T-0743): its pages draw their own title.
                Rect editArea = new Rect(Pad + 4f, EditTop, _windowRect.width - Pad * 2f - 8f, _windowRect.height - EditTop - 12f);
                WinPx.BeginGroup(editArea);
                bool done = hudw.DrawEditor(new Rect(0f, 0f, editArea.width, editArea.height), Host.Hud.Settings, Host);
                WinPx.EndGroup();
                UiKit.DrawTip(new Rect(0f, 0f, _windowRect.width, _windowRect.height));
                if (done) hudw.StopEditing();
                return;
            }

            // The one-time question (T-0457): nothing goes to the website
            // until it is answered; the tabs come once it is.
            LookForQuestions();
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
            tabs[_active].DrawTab(new Rect(0f, 0f, body.width, body.height));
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

        // The author's words (2026-11-24, T-0457).
        private static readonly GUIContent SendQuestion = new GUIContent(
            "Send your timed runs and run attempts to forest.deter.cloud? Other people can see your runner name, " +
            "times and route. You can change this in the Runs tab.");
        private static readonly GUIContent SendTitle = new GUIContent("Send runs to the website?");
        private static readonly GUIContent SendYes = new GUIContent("Yes, send them");
        private static readonly GUIContent SendNo = new GUIContent("No");
        private static readonly GUIContent ProblemQuestion = new GUIContent(
            "Send a report to forest.deter.cloud when the tool hits a problem, so it can be fixed? " +
            "It holds your logs, settings and runner name - no save files. You can change this in the Runs tab, Problem reports.");
        private static readonly GUIContent NewInVersion = new GUIContent("New in this version.");
        private static readonly GUIContent ProblemTitle = new GUIContent("Send problem reports?");
        private static readonly GUIContent ProblemYes = new GUIContent("Yes, send reports");
        private RunUploadModule _upload;
        private ProblemReportModule _problems;
        private bool _uploadLooked;
        private int _askBlocks;

        private void LookForQuestions()
        {
            if (_uploadLooked) return;
            _upload = Host.Find<RunUploadModule>();
            _problems = Host.Find<ProblemReportModule>();
            _uploadLooked = true;
        }

        private bool AskRuns { get { return _upload != null && _upload.NeedsAnswer; } }
        private bool AskProblems { get { return _problems != null && _problems.NeedsAnswer; } }
        private bool Asking { get { return AskRuns || AskProblems; } }
        /// Which questions the dialog shows (1 = runs, 2 = problems, 3 = both), so it is sized again when one is answered.
        private int QuestionBlocks { get { return (AskRuns ? 1 : 0) + (AskProblems ? 2 : 0); } }

        private const float QuestionWidth = 440f;
        private const float QuestionButtons = 30f;
        private bool _asking;
        private float _askF, _askSw, _askSh;
        private readonly WindowRects _rects = new WindowRects();

        // Title, the question, a row of buttons; the text sets the height.
        private float QuestionHeight(float width)
        {
            float h = 34f + Pad * 2f;
            if (AskRuns) h += 24f + UiText.Height(width - Pad * 4f, SendQuestion, UiText.Plain) + 6f + QuestionButtons;
            if (AskRuns && AskProblems) h += Pad;
            if (!AskRuns && AskProblems) h += 24f;
            if (AskProblems) h += 24f + UiText.Height(width - Pad * 4f, ProblemQuestion, UiText.Plain) + 6f + QuestionButtons;
            return h;
        }

        private void DrawSendQuestion()
        {
            float x = Pad * 2f, w = _windowRect.width - x * 2f;
            float y = 30f;
            float bw = (w - Pad) * 0.5f;
            if (AskRuns)
            {
                WinPx.Label(new Rect(x, y, w, 22f), SendTitle, UiKit.Title);
                y += 28f;
                y += UiText.Draw(x, y, w, SendQuestion) + 6f;
                if (UiKit.PrimaryButton(new Rect(x, y, bw, QuestionButtons - 4f), SendYes)) _upload.Answer(true);
                if (WinPx.Button(new Rect(x + bw + Pad, y, bw, QuestionButtons - 4f), SendNo)) _upload.Answer(false);
                y += QuestionButtons + Pad;
            }
            if (AskProblems)
            {
                if (!AskRuns) { WinPx.Label(new Rect(x, y, w, 22f), NewInVersion); y += 24f; }
                WinPx.Label(new Rect(x, y, w, 22f), ProblemTitle, UiKit.Title);
                y += 28f;
                y += UiText.Draw(x, y, w, ProblemQuestion) + 6f;
                if (UiKit.PrimaryButton(new Rect(x, y, bw, QuestionButtons - 4f), ProblemYes)) _problems.Answer(true);
                if (WinPx.Button(new Rect(x + bw + Pad, y, bw, QuestionButtons - 4f), SendNo)) _problems.Answer(false);
            }
        }

        private float DrawTabStrip(List<OverlayModule> tabs)
        {
            // Labels are cached: this runs on every OnGUI pass and OnGUI
            // runs several times a frame.
            for (int i = 0; i < tabs.Count; i++)
            {
                if (i < _tabLabels.Count) _tabLabels[i].text = tabs[i].TabTitle.ToUpperInvariant();
                else _tabLabels.Add(new GUIContent(tabs[i].TabTitle.ToUpperInvariant()));
            }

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
