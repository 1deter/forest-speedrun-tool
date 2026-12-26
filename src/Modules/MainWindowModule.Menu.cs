using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The one window as a fullscreen menu (T-0622; the okayed mock rev 10,
    // docs/mocks/T-0622.html; decisions.md *The fullscreen menu as built*).
    //
    // Opaque black over the whole screen, laid out in the game's menu units
    // (800 high at every resolution, Data/MenuFrame): a small title row
    // (OVERLAY + version at the left, EDIT HUD at the right), the tab
    // row at the game's tab size (stepping down when it does not fit, always
    // centred on one line), the tab's area, BACK with its ESC key at the
    // bottom left and the tab's footer (the Runs tab's two switches) on the
    // same line at the right. One left edge, 72 units in, for all of it.
    //
    // The HUD editor and the one-time question keep their own looks (a
    // window over the game). F2 pauses the game first (Game/PauseMenuEntry.OpenByHotkey)
    // so no click reaches the game; BACK / Esc / F2 close the menu and
    // unpause, or - opened from the pause menu's OVERLAY entry - go
    // back to its list.
    // ------------------------------------------------------------------
    public sealed partial class MainWindowModule
    {
        private bool _fullscreenNow;
        private bool _multiplayer;
        private int _mpFrame;

        // Opening: F2 and the per-feature hotkeys pause the game first, so the menu is a real pause
        // (single player; multiplayer keeps time running and the title row says so).
        private void OpenWindow()
        {
            if (_pauseEntry != null && _pauseEntry.OpenByHotkey()) return;
            TogglePanel();
        }

        private void F2Pressed()
        {
            if (PanelOpen)
            {
                if (_pauseEntry != null && _pauseEntry.OverlayOpen) _pauseEntry.BackClicked("F2");
                else TogglePanel();
                return;
            }
            // A notice with this key's cap shows: the key goes straight to its tab (T-0761).
            OverlayModule go = NoticeTab();
            if (go != null)
            {
                // ...at the setting it names, that row lit a moment (T-0784)
                string row = Ctx.Notice.GoRow;
                Ctx.Log.LogInfo("UiMode: opened on the " + go.TabTitle + " tab (the notice's key" + (row.Length > 0 ? ", at " + row : "") + ")");
                go.ShowTarget(Ctx.Notice.GoPage, row);
                OpenAt(go);
                return;
            }
            OpenWindow();
        }

        private OverlayModule NoticeTab()
        {
            string id = Ctx.Notice != null ? Ctx.Notice.GoTab : "";
            if (id.Length == 0) return null;
            List<OverlayModule> tabs = Host.Tabs();
            for (int i = 0; i < tabs.Count; i++)
                if (tabs[i].Id == id) return tabs[i];
            return null;
        }

        // BACK's click: the same one level back as Esc.
        private void MenuBack(string by)
        {
            if (_pauseEntry != null) _pauseEntry.BackClicked(by);
            else if (PanelOpen) TogglePanel();
        }

        private void TickMenu()
        {
            if (!PanelOpen) return;
            if (++_mpFrame >= 30) { _mpFrame = 0; _multiplayer = MenuClose.Multiplayer(); }
        }

        // The gamepad (T-0700): B is Esc's one level back, an open list has Up / Down / A, else the open tab.
        private void TickPad()
        {
            if (!PanelOpen || !_fullscreenNow || !Host.UiVisible) return;   // hidden by the show / hide key: nothing moves unseen
            Game.PadInput.Poll(Ctx.Log);
            PadKey k = Game.PadInput.Take();
            if (k == PadKey.None) return;
            if (Ctx.Commands.LineOpen()) { if (k == PadKey.Back) Ctx.Commands.CloseLine(); return; }   // nothing behind the line moves
            if (k == PadKey.Back) { if (_pauseEntry != null) _pauseEntry.PadBack(); return; }
            if (Dropdown.PadStep(k) || ModalOn) return;
            List<OverlayModule> tabs = Host.Tabs();
            if (_active < tabs.Count) tabs[_active].MenuPad(k);
        }

        // --- the window: the whole screen, a black backdrop ---

        private GUIStyle _menuFrame;
        private Texture2D _menuBlack;

        private void DrawFullscreen(int windowId)
        {
            _f = MenuFrame.Scale(Screen.height);
            if (_freshOpen) { _freshOpen = false; GUI.FocusControl(""); GUIUtility.keyboardControl = 0; }
            float sw = MenuFrame.Width(Screen.width, Screen.height);
            _windowRect = new Rect(0f, 0f, sw, MenuFrame.Height);
            if (_menuFrame == null)
            {
                _menuBlack = new Texture2D(1, 1);
                _menuBlack.SetPixel(0, 0, Color.black);
                _menuBlack.Apply();
                _menuFrame = new GUIStyle();
                _menuFrame.normal.background = _menuBlack;
                _menuFrame.border = new RectOffset(0, 0, 0, 0);
                _menuFrame.padding = new RectOffset(0, 0, 0, 0);
            }
            // Esc is read here too, not only in the window's function: IMGUI hands a key event to a
            // GUI.Window's function only while that window has its focus (a click inside gives it), and
            // a menu just opened by F2 has none - the press then reaches this OnGUI alone (T-0633).
            EscLeavesBox();
            EscGoesBack();
            FeatureKeys();   // ENTER / A while the box is on, the practice file only (T-0786)
            Dropdown.TakeKeys();   // an open list's letters, whatever window has the focus (T-0512)
            if (MenuBox != null && MenuBox.BoxOpen) MenuBox.BoxKeys();   // a module's box: ENTER / CTRL V, focused or not (T-1010)
            if (!ModalOn)   // the open tab's own keys too, whatever window has the focus (T-0696); not under the first-open box, which is modal (T-0786, T-0911)
            {
                List<OverlayModule> tabs = Host.Tabs();
                if (_active < tabs.Count) tabs[_active].MenuKeysOutsideWindow();
            }
            if (_contentsFn == null) _contentsFn = DrawContentsWatched;
            GUI.Window(windowId, new Rect(0f, 0f, Screen.width, Screen.height), _contentsFn, GUIContent.none, _menuFrame);
        }

        // Esc where the game does not read it through the patched Input.GetButtonDown (the title screen,
        // which has no Esc of its own: docs/game-notes.md *Esc at the title screen*): read as IMGUI sees
        // it, it goes one level back. A focused box or an open dropdown list took the press before this
        // (EscLeavesBox: it is Used then); in the pause menu Game/PauseMenuEntry owns the key. Called
        // from the window's function and from the OnGUI that declares it - whichever gets the event
        // uses it, so one press acts once.
        private void EscGoesBack()
        {
            Event esc = Event.current;
            if (esc == null || esc.type != EventType.KeyDown || esc.keyCode != KeyCode.Escape) return;
            if (_pauseEntry != null && _pauseEntry.OverlayOpen)
            {
                // In the pause menu the game's Esc read closes the window - unless the game never read it (a replay is on, T-0903)
                PauseBackStep step = TakesEscStep(TextFocused());
                if (step == PauseBackStep.Pass) return;
                esc.Use();
                if (step == PauseBackStep.LeaveTextBox) { AskLeaveFocus(); ReleaseFocusIfAsked(); return; }   // a level goes first, as the game's ladder does
                MenuRows.NoteEscUsed();   // read by the game a frame later, it would close the pause list too (T-0451)
                MenuBack("Esc");
                return;
            }
            esc.Use();
            MenuBack("Esc");   // the one log line is PauseEntry's "<key> closed the overlay" when Tick acts on it
        }

        // --- text styles: white, tinted by GUI.color ---

        private readonly Dictionary<int, GUIStyle> _mStyles = new Dictionary<int, GUIStyle>();
        private GUIStyle _mFlat;
        private object _mStylesFor;
        private static readonly Color MDim = new Color(1f, 1f, 1f, 0.86f);
        private static readonly Color MGrey = new Color(1f, 1f, 1f, 0.45f);
        private static readonly Color MYellow = MenuRows.Yellow;
        private static readonly Color MHover = MenuRows.Hover;

        private GUIStyle MStyle(int size, TextAnchor a)
        {
            if (!ReferenceEquals(_mStylesFor, UiKit.Palette) || _mFlat == null)
            {
                _mStylesFor = UiKit.Palette;
                _mStyles.Clear();
                _mFlat = UiKit.Style(GUI.skin.button);
                _mFlat.normal.background = null; _mFlat.hover.background = null; _mFlat.active.background = null;
                _mFlat.onNormal.background = null; _mFlat.onHover.background = null; _mFlat.onActive.background = null;
                _mFlat.focused.background = null; _mFlat.onFocused.background = null;
            }
            int key = size * 16 + (int)a;
            GUIStyle s;
            if (_mStyles.TryGetValue(key, out s)) return s;
            s = UiKit.Style(GUI.skin.label);
            s.fontSize = size;
            s.alignment = a;
            s.wordWrap = false;
            s.clipping = TextClipping.Overflow;
            s.padding = new RectOffset(0, 0, 0, 0);
            s.normal.background = null; s.hover.background = null; s.active.background = null;
            s.normal.textColor = Color.white; s.hover.textColor = Color.white; s.active.textColor = Color.white;
            _mStyles[key] = s;
            return s;
        }

        private void MLabel(Rect r, GUIContent c, int size, TextAnchor a, Color tint)
        {
            Color was = GUI.color;
            GUI.color = tint;
            WinPx.Label(r, c, MStyle(size, a));
            GUI.color = was;
        }

        // A text that is its own click: tinted, yellow on hover.
        private bool MText(Rect r, GUIContent c, int size, TextAnchor a, Color tint)
        {
            bool hot = r.Contains(WinPx.Mouse) && !Dropdown.AnyOpen;
            MLabel(r, c, size, a, hot ? MHover : tint);
            return WinPx.Button(r, GUIContent.none, _mFlat);
        }

        private static void MFrameRect(Rect r, Color c)
        {
            Color was = GUI.color;
            GUI.color = c;
            WinPx.Frame(r, 1f, Texture2D.whiteTexture);   // no corner drawn twice (T-0962)
            GUI.color = was;
        }

        // --- the tab row: sizes and places, measured when anything they depend on changes ---

        private float[][] _tabW = new float[MenuTabs.Sizes.Length][];
        private float[] _tabX = new float[0];
        private int _tabStep, _tabCount = -1;
        private float _tabK = -1f, _tabAvail = -1f, _tabSig = -1f;

        private void MeasureTabs(int count, float avail)
        {
            float sig = 0f;
            for (int i = 0; i < count; i++) sig += _tabLabels[i].text.Length * (i + 1);
            if (_tabCount == count && _tabK == WinPx.K && _tabAvail == avail && _tabSig == sig) return;
            _tabCount = count; _tabK = WinPx.K; _tabAvail = avail; _tabSig = sig;
            for (int s = 0; s < MenuTabs.Sizes.Length; s++)
            {
                _tabW[s] = new float[count];
                GUIStyle st = MStyle(MenuTabs.Sizes[s], TextAnchor.MiddleLeft);
                for (int i = 0; i < count; i++) _tabW[s][i] = WinPx.CalcSize(st, _tabLabels[i]).x + 2f;
            }
            _tabStep = MenuTabs.Pick(_tabW, count, avail);
            _tabX = new float[count];
            float x = 0f;
            for (int i = 0; i < count; i++) { _tabX[i] = x; x += _tabW[_tabStep][i] + MenuTabs.Gaps[_tabStep]; }
        }

        private static readonly GUIContent MTitle = new GUIContent(Watermark.Word);
        private static readonly GUIContent MVersion = new GUIContent("V" + OverlayPlugin.PluginVersion);
        // The practice file's title says PRACTICE in yellow at the title's size (T-0760); it loads once, at start.
        private static readonly GUIContent MPractice = new GUIContent(Watermark.Practice);
        private float _mPracticeW;
        private static readonly GUIContent MMultiplayer = new GUIContent("MULTIPLAYER: THE GAME IS ");
        private static readonly GUIContent MNotPaused = new GUIContent("NOT PAUSED");
        private float _mMpW = -1f, _mMpK = -1f;
        private static readonly GUIContent MEsc = new GUIContent("ESC");
        private static readonly GUIContent MBack = new GUIContent("BACK");
        private float _mTitleW = -1f, _mVersionW, _mEditW, _mEscW, _mBackW, _mTitleK = -1f;
        private int _mEscSize = MenuRows.CapSize;

        // --- a module's box (IMenuBox, T-1010: the speedrun.com send box) ---

        /// Set by the module whose box the window draws (SrcSendModule).
        public IMenuBox MenuBox;

        /// A box is modal over the menu: the first-open features box or a module's.
        private bool ModalOn { get { return FeatureBoxOn || (MenuBox != null && MenuBox.BoxOpen); } }

        private bool BoxAloneNow { get { return MenuBox != null && MenuBox.BoxAlone; } }

        /// A box opened by a key in play: the window opens (F2's way: paused), showing the box alone.
        public void OpenForBox()
        {
            if (!PanelOpen) OpenWindow();
        }

        /// The box alone was left: the window closes with it (F2's pause too).
        public void CloseForBox(string by)
        {
            if (PanelOpen) MenuBack(by);
        }

        /// The menu on a tab, at a setting (its row lit), open or already open.
        public void OpenTabAt(string tabId, int page, string row)
        {
            List<OverlayModule> tabs = Host.Tabs();
            for (int i = 0; i < tabs.Count; i++)
            {
                if (tabs[i].Id != tabId) continue;
                tabs[i].ShowTarget(page, row);
                OpenAt(tabs[i]);
                return;
            }
        }

        private GUI.WindowFunction _boxFn;

        // The box alone over the game: no menu, no black backdrop; the menu's units, so it is the same box as over the menu.
        private void DrawBoxAlone(int windowId)
        {
            _f = MenuFrame.Scale(Screen.height);
            if (_freshOpen) { _freshOpen = false; GUI.FocusControl(""); GUIUtility.keyboardControl = 0; }
            _windowRect = new Rect(0f, 0f, MenuFrame.Width(Screen.width, Screen.height), MenuFrame.Height);
            EscLeavesBox();
            EscGoesBack();
            if (MenuBox != null && MenuBox.BoxOpen) MenuBox.BoxKeys();
            if (_boxFn == null) _boxFn = DrawBoxAloneContents;
            GUI.Window(windowId, new Rect(0f, 0f, Screen.width, Screen.height), _boxFn, GUIContent.none, GUIStyle.none);
        }

        private void DrawBoxAloneContents(int id)
        {
            if (Host.InputTaken()) return;
            WinPx.K = _f;
            try
            {
                ReleaseFocusIfAsked();
                EscLeavesBox();
                EscGoesBack();
                if (MenuBox == null || !MenuBox.BoxOpen) return;
                MenuBox.BoxKeys();
                MenuBox.DrawBox(_windowRect.width, _windowRect.height);
            }
            finally { WinPx.K = 1f; }
        }

        private void DrawMenuContents()
        {
            ReleaseFocusIfAsked();
            if (MenuBox != null && MenuBox.BoxOpen) MenuBox.BoxKeys();
            EscLeavesBox();
            EscGoesBack();
            float sw = MenuFrame.Width(Screen.width, Screen.height);
            float L = MenuFrame.Margin, R = sw - L, cw = R - L;
            MStyle(15, TextAnchor.MiddleLeft);   // (re)builds the styles

            if (_mTitleK != WinPx.K)
            {
                _mTitleK = WinPx.K;
                _mTitleW = WinPx.CalcSize(MStyle(15, TextAnchor.MiddleLeft), MTitle).x;
                _mVersionW = WinPx.CalcSize(MStyle(13, TextAnchor.MiddleLeft), MVersion).x;
                _mPracticeW = PracticePack.Loaded ? WinPx.CalcSize(MStyle(15, TextAnchor.MiddleLeft), MPractice).x + 12f : 0f;
                _mEditW = WinPx.CalcSize(MStyle(15, TextAnchor.MiddleLeft), EditHudText).x;
                // the kit's cap size, the mock's 12 px ESC at 1080 (it was 11 units, 14.9 px, and BACK stood 4 px right
                // of the mock, round 49 step 3); never under the hint's 11 px on the screen (768: 12 units, ux check 50)
                _mEscSize = UiScale.AtLeastPx(MenuRows.CapSize, WinPx.K, 11);
                _mEscW = WinPx.CalcSize(MStyle(_mEscSize, TextAnchor.MiddleCenter), MEsc).x;
                _mBackW = WinPx.CalcSize(MStyle(18, TextAnchor.MiddleLeft), MBack).x;
            }

            // --- title row: FOREST OVERLAY + version at the left, EDIT HUD at the right, one baseline ---
            float ty = MenuFrame.TitleTop;
            MLabel(new Rect(L, ty, _mTitleW + 4f, 18f), MTitle, 15, TextAnchor.MiddleLeft, Color.white);
            MLabel(new Rect(L + _mTitleW + 12f, ty + 1f, _mVersionW + 4f, 18f), MVersion, 13, TextAnchor.MiddleLeft, MGrey);
            if (_mPracticeW > 0f)
                MLabel(new Rect(L + _mTitleW + 12f + _mVersionW + 12f, ty, _mPracticeW, 18f), MPractice, 15, TextAnchor.MiddleLeft, MYellow);
            if (_multiplayer)
            {
                float mx = L + _mTitleW + _mVersionW + _mPracticeW + 28f;
                MLabel(new Rect(mx, ty + 1f, 300f, 18f), MMultiplayer, 13, TextAnchor.MiddleLeft, MGrey);
                if (_mMpW < 0f || _mTitleK != _mMpK) { _mMpK = _mTitleK; _mMpW = WinPx.CalcSize(MStyle(13, TextAnchor.MiddleLeft), MMultiplayer).x; }
                MLabel(new Rect(mx + _mMpW, ty + 1f, 200f, 18f), MNotPaused, 13, TextAnchor.MiddleLeft, Color.white);
            }
            HudWidgets hudw = Host.Hud.Widgets;
            Rect hudBtn = new Rect(R - _mEditW - 4f, ty, _mEditW + 4f, 18f);
            if (MText(hudBtn, EditHudText, 15, TextAnchor.MiddleRight, Color.white) && hudw != null && !ModalOn) hudw.Editing = true;
            UiKit.Hint(hudBtn, EditHudTip);

            // --- tabs ---
            List<OverlayModule> tabs = Host.Tabs();
            PracticeUnderBox(tabs);
            if (tabs.Count == 0)
            {
                WinPx.Label(new Rect(L, 126f, cw, 40f), "No tabs registered.", MStyle(14, TextAnchor.UpperLeft));
            }
            else
            {
                if (_active >= tabs.Count) _active = 0;
                SyncTabLabels(tabs);
                MeasureTabs(tabs.Count, cw);
                int size = MenuTabs.Sizes[_tabStep];
                float top = MenuFrame.TabCentre - 24.5f;
                for (int i = 0; i < tabs.Count; i++)
                {
                    Rect r = new Rect(L + _tabX[i], top, _tabW[_tabStep][i], 49f);
                    if (MText(r, _tabLabels[i], size, TextAnchor.MiddleLeft, i == _active ? MYellow : MDim) && !ModalOn) _active = i;   // the box is modal (T-0786)
                }

                // --- the tab's area; a tab taller than it scrolls inside it (the tabs' own scroll views) ---
                // A tab that insets its own content is pulled onto the one left edge (T-0628).
                float inset = tabs[_active].MenuInset;
                float bodyTop = tabs[_active].MenuBodyTop;
                Rect body = new Rect(L - inset, MenuFrame.ContentTop + bodyTop, cw + inset, MenuFrame.ContentHeight - bodyTop);
                WinPx.BeginGroup(body);
                StallWatch.Tab(tabs[_active].Index);
                Dropdown.BeginFrame();
                // The first-open box is modal (T-0786): the page under it is drawn dimmed on a repaint
                // only (T-0812: no click, wheel or key reaches it), the tabs are dead and BACK is hidden.
                bool boxOn = FeatureBoxOn, moduleBox = !boxOn && MenuBox != null && MenuBox.BoxOpen;
                if (boxOn || moduleBox) DrawPageUnderBox(tabs[_active], new Rect(0f, 0f, body.width, body.height));
                else DrawTabPage(tabs[_active], new Rect(0f, 0f, body.width, body.height));
                WinPx.EndGroup();
                if (moduleBox) MenuBox.DrawBox(sw, MenuFrame.Height);   // a module's box over the whole frame, its shade its own (T-1010)
                if (boxOn)
                {
                    // the shade over the whole frame (tabs and title too, the mock's), then the box over it
                    DrawFeatureShade(new Rect(0f, 0f, sw, MenuFrame.Height));
                    WinPx.BeginGroup(body);
                    DrawFeatureBox(new Rect(0f, 0f, body.width, body.height));
                    WinPx.EndGroup();
                }
            }

            // --- BACK with its key, bottom left; the tab's footer on the same line at the right ---
            // The first-open box hides BACK; Esc still closes the menu and the box asks again (T-0786).
            if (!ModalOn)
            {
            float by = MenuFrame.BackTop;
            Rect back = new Rect(L, by, _mEscW + 12f + 12f + _mBackW + 4f, 26f);
            bool hot = back.Contains(WinPx.Mouse) && !Dropdown.AnyOpen;
            Color keyTint = MenuRows.Hint(true, hot);
            Rect key = new Rect(L, by + 3f, _mEscW + 12f, 20f);
            Color was = GUI.color;
            GUI.color = new Color(keyTint.r, keyTint.g, keyTint.b, hot ? 0.86f : 0.28f);
            MFrameRect(key, GUI.color);
            GUI.color = was;
            MLabel(key, MEsc, _mEscSize, TextAnchor.MiddleCenter, keyTint);
            MLabel(new Rect(key.xMax + 12f, by, _mBackW + 4f, 26f), MBack, 18, TextAnchor.MiddleLeft, keyTint);
            if (WinPx.Button(back, GUIContent.none, _mFlat)) MenuBack("BACK");
            if (tabs.Count > 0) tabs[_active].DrawMenuFooter(new Rect(L, by, cw, 26f));
            }

            UiKit.DrawTip(new Rect(0f, 0f, sw, MenuFrame.Height));
        }
    }
}
