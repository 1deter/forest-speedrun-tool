using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The OVERLAY entry in the game's pause menu list, under
    // OPTIONS (T-0482; docs/game-notes.md *How the pause menu is built*
    // > Live, proved over the bridge 2026-12-09).
    //
    // WHAT: a copy of Button - Options under Panel - Main, relabelled,
    // with its own click: the game's list slides out like for OPTIONS (the
    // copy keeps Options' first UIPlayTween, the one on Panel - Main), and
    // the overlay window opens over it. The entries below OPTIONS move
    // down a row (Data/PauseMenuLayout), the key navigation is re-chained.
    // A new HudGui comes with every game load, so the copy is made again
    // then (once per scene).
    //
    // ESC: the game's own Esc closes the whole menu (PlayerInventory
    // .Update), so while the overlay is open a postfix on
    // TheForest.Utils.Input.GetButtonDown hides "Esc" (and the gamepad's
    // "Back") from the game and Data/PauseBack decides: leave a focused
    // text box, else close the overlay and bring the list back
    // (UIPlayTween.Play(false)). The press is acted on in Tick, not inside
    // the game's input read.
    //
    // ESC ON THE GAME'S OWN OPTIONS PAGE (T-0894): the game's Esc there closes the whole
    // menu and the next one reopens on Options (read live, game-notes). With the overlay
    // closed, Panel - Options up and Panel - Main off, the Esc is hidden and Tick clicks
    // the page's Icons/Button - Back (SendMessage OnClick, as NGUI's own click does): the
    // list comes back as the page's BACK does.
    //
    // All NGUI / game names are read by reflection (hard rule 1).
    // ------------------------------------------------------------------
    public sealed class PauseMenuEntry
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const string PanelMainName = "Panel - Main";
        private const string PanelOptionsName = "Panel - Options";

        private static PauseMenuEntry _active;
        private static int _handledFrame = -1;
        private static int _modeOnFrame = -100;
        /// The frame the game last asked for Esc / Back and nobody before this patch hid it (DownPostfix runs after the others, so an earlier hide counts as no read): the window takes an Esc the game never read (T-0903).
        public static int GameReadFrame { get; private set; }

        /// An in-world mode is on (ModuleHost.AnyModeOn), noted every frame: its Esc is
        /// hidden from the game while it is on and just after (Data/ModeEsc, T-0817).
        public static Func<bool> ModeOn;
        public static void NoteModes(bool on) { if (on) _modeOnFrame = Time.frameCount; }

        private readonly ManualLogSource _log;
        private readonly Action _open, _close, _leave;
        private readonly Func<bool> _shown, _textFocused;
        private readonly PauseBack _back = new PauseBack();
        private readonly PauseEndGrace _grace = new PauseEndGrace();
        private readonly List<string> _names = new List<string>();
        private readonly List<float> _ys = new List<float>();
        private readonly List<float> _newYs = new List<float>();

        private object _hud;
        private GameObject _pause, _panelMain, _panelOptions, _entry;
        private string _closeBy = "Esc";   // what asked the close: Esc (default, the game's key), BACK, F2
        private bool _pendingOptionsBack;
        private bool _optionsBackWaiting;   // the BACK click was sent; its effect is checked each frame
        private bool _optionsThenOut;       // that BACK was F2's pause leaving a page the game reopened on: the list slides out after
        private int _optionsBackFrames;
        private bool _tried, _menuWasOn, _pendingBack, _pendingLeave, _pendingCloseShown, _pendingLeaveShown, _slidePending;
        // The game's list was already out when the overlay opened (the pause menu was on its
        // OPTIONS page: opened there by F2, or reopened there after an Esc out of it). The
        // overlay then neither slides it out nor back: sliding it back in drew it over that
        // page (T-0744).
        private bool _listWasOut;
        private bool _listKept;   // F2 in place of a pending reopen: _listWasOut still stands from that opening
        private Component _tween;
        private Harmony _harmony;

        /// open / close: the overlay window; shown: whether it is open.
        public PauseMenuEntry(ManualLogSource log, Action open, Action close, Func<bool> shown, Func<bool> textFocused, Action leave)
        {
            _textFocused = textFocused;
            _leave = leave;
            _log = log;
            _open = open;
            _close = close;
            _shown = shown;
            _active = this;
        }

        public bool OverlayOpen { get { return _back.OverlayOpen; } }

        /// The overlay's next close goes to the game: the pause menu closes and the
        /// game unpauses (an in-world mode took the screen, T-0809).
        public void ToGameOnClose()
        {
            if (!_back.OverlayOpen) return;
            _back.ToGame();
            _log.LogInfo("PauseEntry: a mode takes the screen - the close goes to the game");
        }

        /// F2 in a game (T-0622): pauses it the way Esc does (PlayerInventory.TogglePauseMenu),
        /// slides the pause list out as the entry's click does and opens the overlay's menu over
        /// it. BACK / Esc then close the menu AND unpause. With the pause menu already up it acts
        /// as a click on the entry (BACK goes back to the list). False when the game cannot be
        /// paused from here (title screen, inventory, book): the caller opens the menu plainly.
        public bool OpenByHotkey()
        {
            if (MenuClose.PauseMenuOpen())
            {
                _back.Open();
                _listWasOut = ListIsOut();
                if (!_listWasOut) ListOut();
                _log.LogInfo("PauseEntry: opened by F2 over the pause menu");
                _open();
                return true;
            }
            if (!MenuClose.CanPause() || !MenuClose.TogglePause()) return false;
            _listKept = _back.OpenPaused();
            _slidePending = true;
            _log.LogInfo("PauseEntry: F2 paused the game" + (MenuClose.Multiplayer() ? " (multiplayer: time keeps running)" : ""));
            _open();
            return true;
        }

        /// BACK was clicked or F2 pressed while the menu is open: one level back, as Esc.
        public void BackClicked(string by)
        {
            _closeBy = by;
            if (_back.OverlayOpen)
            {
                if (_back.Press(false) == PauseBackStep.CloseOverlay) _pendingBack = true;
            }
            else if (_shown()) _pendingCloseShown = true;
        }

        // F2's pause ends: the list slides back (so the next pause does not open with it out) and the game unpauses.
        // The pause menu went but the game's view is still Pause (time stopped, the blur on; a
        // resolution change, tester run 40): the pause is ended as the game's own Esc would.
        private void UnstickPause()
        {
            if (!MenuClose.PauseMenuOpen()) return;
            MenuClose.TogglePause();
            _log.LogInfo("PauseEntry: the pause menu went with the game still paused - unpaused it.");
        }

        private void EndHotkeyPause(string by)
        {
            ListBackIfOurs();
            MenuClose.TogglePause();
            _log.LogInfo("PauseEntry: " + by + " - back to the game");
        }

        public void Install(string harmonyId)
        {
            try
            {
                Type input = GameBridge.FindGameType("TheForest.Utils.Input");
                MethodInfo down = input == null ? null : input.GetMethod("GetButtonDown", Any, null, new[] { typeof(string) }, null);
                if (down == null) { _log.LogWarning("PauseEntry: Input.GetButtonDown not found - Esc closes the whole menu."); return; }
                _harmony = new Harmony(harmonyId + ".pauseentry");
                HarmonyMethod hm = new HarmonyMethod(typeof(PauseMenuEntry).GetMethod("DownPostfix", BindingFlags.Static | BindingFlags.NonPublic));
                hm.priority = Priority.Last;
                _harmony.Patch(down, postfix: hm);
            }
            catch (Exception ex) { _log.LogWarning("PauseEntry: could not patch Esc: " + ex.Message); }
        }

        public void Shutdown()
        {
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            if (_active == this) _active = null;
        }

        // The game's read of a button, after every other patch.
        private static void DownPostfix(string button, ref bool __result)
        {
            PauseMenuEntry e = _active;
            if (__result && (button == "Esc" || button == "Back"))
            {
                GameReadFrame = Time.frameCount;
#if DEV
                if (e != null && (e._back.OverlayOpen || e._shown()) && ModeOn != null && ModeOn())
                    e._log.LogInfo("EscTrace: the game read " + button + " (frame " + Time.frameCount + ", overlay in the pause menu " + e._back.OverlayOpen + ", text focused " + e._textFocused() + ")");
#endif
            }
            if (__result && (button == "Esc" || button == "Back") && OptionMenus.EscTaken()) { __result = false; return; }   // an option dropdown closes first (T-0588)
            if (__result && (button == "Esc" || button == "Back") && Core.MenuRows.EscEndedTyping) { __result = false; return; }   // it gave a typed value its old text back (T-0451)
            if (__result && (button == "Esc" || button == "Back"))
            {
                bool on = ModeOn != null && ModeOn();
                if (on) _modeOnFrame = Time.frameCount;
                // The mode's ESC DONE, not the pause menu (T-0817). Dev build: while the aerial
                // capture flies the freecam it ignores Esc, so Esc does nothing until it ends.
                bool up = e != null && (e._back.OverlayOpen || e._shown());
                if (ModeEsc.Hides(up, MenuClose.PauseMenuOpen(), on, _modeOnFrame, Time.frameCount)) { __result = false; return; }
            }
            if (!__result || e == null || (button != "Esc" && button != "Back")) return;
            int f = Time.frameCount;
            if (button == "Back" && f - e._padFrame <= 1) { __result = false; return; }   // PadBack took this press
            if (button == "Esc" && !e._back.OverlayOpen && !e._shown() && e.OnOptionsPage())
            {
                // The game's own Options page: Esc is BACK, not "close the whole menu" (T-0894).
                if (f != _handledFrame) { _handledFrame = f; e._pendingOptionsBack = true; }
                __result = false;
                return;
            }
            if (f != _handledFrame && !e.StepBack("Esc")) return;
            __result = false;   // the game never sees it (the rest of this frame too)
        }

        // One level back for one press; false when the overlay is not up (the press is the game's).
        private bool StepBack(string by)
        {
            if (!_back.OverlayOpen)
            {
                // The overlay opened by F2 or / (not from the pause list): Esc
                // backs out one level too and the pause menu does not open (T-0578).
                if (!_shown()) return false;
                _handledFrame = Time.frameCount;
                _closeBy = by;
                if (_textFocused()) _pendingLeaveShown = true; else _pendingCloseShown = true;
                return true;
            }
            _handledFrame = Time.frameCount;
            PauseBackStep step = _back.Press(_textFocused());
            _closeBy = by;
            if (step == PauseBackStep.CloseOverlay) _pendingBack = true;
            else if (step == PauseBackStep.LeaveTextBox) _pendingLeave = true;
            return true;
        }

        /// The gamepad's B while the overlay is open (T-0700): Esc's step. The game may read the same
        /// press as its "Back", this frame or the next: one press steps once.
        public void PadBack()
        {
            if (Time.frameCount - _handledFrame <= 1) return;
            if (!StepBack("B")) return;
            _padFrame = Time.frameCount;
            _log.LogInfo("PauseEntry: gamepad B, one level back (the lines after it say Esc).");
        }
        private int _padFrame = -100;

        /// Every frame.
        public void Tick()
        {
            // The overlay opened by F2 or / (T-0578): acted on first, as it needs
            // no pause menu - a scene without one must not leave a press pending.
            if (_pendingLeaveShown)
            {
                _pendingLeaveShown = false;
                if (_shown()) { _leave(); _log.LogInfo("PauseEntry: Esc left the text box"); }
            }
            if (_pendingCloseShown)
            {
                _pendingCloseShown = false;
                if (_shown() && !_back.OverlayOpen) { _close(); _log.LogInfo("PauseEntry: " + _closeBy + " closed the overlay"); }
                _closeBy = "Esc";
            }

            object hud = GameBridge.ReadStaticField("TheForest.Utils.Scene", "HudGui");
            UnityEngine.Object hudObj = hud as UnityEngine.Object;
            if (hud == null || hudObj == null) { Forget(); return; }
            if (!ReferenceEquals(hud, _hud))
            {
                Forget();
                _hud = hud;
                _pause = ReadMember(hud, "PauseMenu") as GameObject;
            }
            if (_pause == null) return;

            float now = Time.unscaledTime;
            _grace.Screen(Screen.width, Screen.height, now);
            bool on = _pause.activeInHierarchy;
            if (!on)
            {
                if (_menuWasOn)
                {
                    // A resolution change hides the menu for a moment: wait before acting on it (T-0755).
                    if (!_grace.Settled(Time.frameCount, now)) return;
                    _grace.On();
                    if (_grace.ResizedWithin(now, 1f)) _log.LogInfo("PauseEntry: the pause menu stayed off after a resolution change.");
                    _menuWasOn = false;
                    _optionsBackWaiting = false;   // a BACK check still waiting must not run on the next pause (T-0894)
                    _optionsThenOut = false;
                    if (_back.TakePausedByUs())
                    {
                        // F2's pause ended some other way (a cutscene, a death): the menu goes with it.
                        _back.Closed();
                        _close();
                        if (MenuClose.PauseMenuOpen())
                        {
                            // The menu went but the game's pause did not (a resolution change, tester runs 39-40:
                            // time stopped and the blur left on): F2's pause is ended as BACK would end it
                            // (before the list flag is reset: it slides the list back only if it was ours).
                            EndHotkeyPause("the pause menu went with the game still paused");
                        }
                        else
                        {
                            // the list F2 slid out comes back too, or the next Esc shows an empty pause menu
                            // (Panel - Main left off: F7 / RESTART / WATCH close to the game this way, PR 93 check)
                            bool ours = !_listWasOut;
                            ListBackIfOurs();
                            // the menu is already off, so the tween may only finish on the next pause: the panel is
                            // switched on here so that pause is never empty
                            try { if (ours && _panelMain != null) _panelMain.SetActive(true); }
                            catch (Exception ex) { _log.LogWarning("PauseEntry: the list did not come back: " + ex.Message); }
                            _log.LogInfo("PauseEntry: the pause ended under the menu - closed it, the list is back.");
                        }
                        _listWasOut = false;
                    }
                    else if (_back.MenuClosed())
                    {
                        _close();
                        _log.LogInfo("PauseEntry: menu closed with the overlay open - the list comes back.");
                        ListBackIfOurs();
                        UnstickPause();
                    }
                    else if (_back.ReopenPending)
                    {
                        _close();   // the window goes with the menu; the next open brings it back
                        UnstickPause();
                    }
                    _pendingBack = false;
                    _closeBy = "Esc";
                }
                return;
            }
            if (_grace.On() && _menuWasOn && _back.OverlayOpen) _log.LogInfo("PauseEntry: the pause menu came back after a moment - the window stays.");
            bool opening = !_menuWasOn;
            _menuWasOn = true;

            if (_entry == null && !_tried) Build();
            if (_slidePending)
            {
                // Only a list that is in is slid out (and later back): the game may reopen its
                // pause menu on the OPTIONS page, its list already out (T-0744).
                _slidePending = false;
                if (!_listKept && OnOptionsPage())
                {
                    // ...but a page left open there showed under Edit HUD (round 41, 5l): F2 / Edit HUD's
                    // pause backs out of it as its BACK does, then slides the list out as for a fresh pause
                    _log.LogInfo("PauseEntry: the game reopened on its Options page under F2's pause - backing out of it");
                    _listWasOut = false;
                    _optionsThenOut = true;
                    OptionsBack();
                    return;
                }
                if (!_listKept) _listWasOut = ListIsOut();
                if (!_listWasOut) ListOut();
            }

            if (opening && _back.MenuOpened())
            {
                // Closed in the overlay: back in it, the list slid out as for OPTIONS.
                if (!_listWasOut) ListOut();
                _open();
                _log.LogInfo("PauseEntry: reopened in the overlay");
                return;
            }

            if (_pendingOptionsBack)
            {
                _pendingOptionsBack = false;
                OptionsBack();
                return;
            }
            if (_optionsBackWaiting)
            {
                // The build proves its own click: Panel - Main active again, else the game's close (T-0894).
                OptionsBackStep st = ForestOverlay.Data.OptionsBack.Decide(true, _panelMain != null && _panelMain.activeSelf, _optionsBackFrames++);
                if (st == OptionsBackStep.Wait) return;
                _optionsBackWaiting = false;
                bool thenOut = _optionsThenOut;
                _optionsThenOut = false;
                if (st == OptionsBackStep.Done)
                {
                    _log.LogInfo("PauseEntry: the Options page's BACK took effect (" + _optionsBackFrames + " frames)");
                    if (thenOut && _back.PausedByUs) ListOut();
                }
                else CloseFallback("the BACK click had no effect");
                return;
            }

            if (_pendingLeave)
            {
                // The first Esc only leaves the box (the focus is let go here: an
                // injected Esc never reaches IMGUI's own handling of the key).
                _pendingLeave = false;
                _leave();   // the overlay lets go of the focus inside OnGUI (a key set here is overwritten there)
                _log.LogInfo("PauseEntry: Esc left the text box");
            }
            else if (_pendingBack)
            {
                _pendingBack = false;
                string by = _closeBy;
                _closeBy = "Esc";   // a later close the game's own Esc asks for never reads BACK / F2
#if DEV
                if (ModeOn != null && ModeOn()) _log.LogInfo("EscTrace: Tick closes the window (back by " + by + ", paused by us " + _back.PausedByUs + ")");
#endif
                _close();
                if (_back.TakePausedByUs()) EndHotkeyPause(by);
                else
                {
                    _log.LogInfo("PauseEntry: back");
                    ListBackIfOurs();
                }
            }
            else if (_back.OverlayOpen && !_shown())
            {
                // Closed from the window itself (its close button, F2).
                _back.Closed();
                if (_back.TakePausedByUs()) EndHotkeyPause("the window");
                else
                {
                    _log.LogInfo("PauseEntry: back");
                    ListBackIfOurs();
                }
            }
        }

        // The game's Options page is up with the list out (Panel - Options on, Panel - Main off, as read live).
        private bool OnOptionsPage()
        {
            return _panelOptions != null && _panelMain != null && _panelOptions.activeInHierarchy && !_panelMain.activeSelf;
        }

        // Esc on the Options page: a click on its BACK button (the active tab's clone name varies, so it is
        // found by its path under Panel - Options: Icons/Button - Back). A page without one: the game's own Esc.
        private void OptionsBack()
        {
            try
            {
                Transform back = _panelOptions == null ? null : FindBack(_panelOptions.transform);
                if (back != null)
                {
                    back.gameObject.SendMessage("OnClick", SendMessageOptions.DontRequireReceiver);
                    _log.LogInfo("PauseEntry: Esc on the game's Options page - clicked its BACK (" + back.parent.parent.name + ")");
                    _optionsBackWaiting = true; _optionsBackFrames = 0;
                    return;
                }
                CloseFallback("no BACK button found");
            }
            catch (Exception ex) { _log.LogWarning("PauseEntry: Esc on the Options page failed: " + ex.Message); }
        }

        private void CloseFallback(string why)
        {
            _log.LogWarning("PauseEntry: Esc on the game's Options page - " + why + ", the menu closes as the game does");
            MenuClose.TogglePause();
        }

        private static Transform FindBack(Transform t)
        {
            if (!t.gameObject.activeInHierarchy) return null;
            if (t.name == "Button - Back" && t.parent != null && t.parent.name == "Icons" && t.parent.parent != null) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                Transform r = FindBack(t.GetChild(i));
                if (r != null) return r;
            }
            return null;
        }

        private void Forget()
        {
            _hud = null; _pause = null; _panelMain = null; _panelOptions = null; _entry = null; _tween = null;
            _tried = false; _listWasOut = false; _pendingBack = false; _pendingOptionsBack = false; _optionsBackWaiting = false; _optionsThenOut = false; _pendingLeave = false; _pendingLeaveShown = false; _pendingCloseShown = false;
            _back.Closed();
            _grace.On();
        }

        private void Build()
        {
            _tried = true;
            try
            {
                _panelMain = FindDeep(_pause.transform, PanelMainName) == null ? null : FindDeep(_pause.transform, PanelMainName).gameObject;
                if (_panelMain == null) { _log.LogWarning("PauseEntry: " + PanelMainName + " not found."); return; }
                Transform opt = FindDeep(_pause.transform, PanelOptionsName);
                _panelOptions = opt == null ? null : opt.gameObject;
                Transform root = _panelMain.transform;

                _names.Clear(); _ys.Clear();
                Transform options = null;
                for (int i = 0; i < root.childCount; i++)
                {
                    Transform c = root.GetChild(i);
                    if (!c.name.StartsWith("Button - ") || !c.gameObject.activeSelf) continue;
                    _names.Add(c.name);
                    _ys.Add(c.localPosition.y);
                    if (c.name == PauseMenuLayout.Options) options = c;
                }
                float entryY; string why;
                int moved = PauseMenuLayout.Plan(_names, _ys, out entryY, _newYs, out why);
                if (moved < 0)
                {
                    if (why != "already there") _log.LogWarning("PauseEntry: " + why + " - no entry.");
                    else _entry = root.Find(PauseMenuLayout.EntryName) == null ? null : root.Find(PauseMenuLayout.EntryName).gameObject;
                    return;
                }

                GameObject go = (GameObject)UnityEngine.Object.Instantiate(options.gameObject, root);
                go.name = PauseMenuLayout.EntryName;

                Type buttonT = GameBridge.FindGameType("UIButton");
                Type tweenT = GameBridge.FindGameType("UIPlayTween");
                Type labelT = GameBridge.FindGameType("UILabel");
                Type transT = GameBridge.FindGameType("UiTranslationLabel");
                Type navT = GameBridge.FindGameType("UIKeyNavigation");
                if (buttonT == null || tweenT == null || labelT == null || navT == null) { _log.LogWarning("PauseEntry: an NGUI type is missing - no entry."); UnityEngine.Object.Destroy(go); return; }

                // Its own click only: the copied one is MenuMain's or none.
                Component button = go.GetComponent(buttonT);
                IList onClick = ReadMember(button, "onClick") as IList;
                if (onClick != null) onClick.Clear();

                // Keep the tween that slides Panel - Main out, drop the one that opens OPTIONS.
                Component[] tweens = go.GetComponents(tweenT);
                for (int i = 0; i < tweens.Length; i++)
                {
                    GameObject target = ReadMember(tweens[i], "tweenTarget") as GameObject;
                    if (_tween == null && target != null && target.name == PanelMainName) _tween = tweens[i];
                    else UnityEngine.Object.Destroy(tweens[i]);
                }
                if (_tween != null)
                {
                    FieldInfo cond = tweenT.GetField("ifDisabledOnPlay", Any);
                    if (cond != null) cond.SetValue(_tween, Enum.Parse(cond.FieldType, "EnableThenPlay"));
                }

                Component label = go.GetComponentInChildren(labelT);
                if (transT != null && label != null)
                {
                    Component[] tr = label.gameObject.GetComponents(transT);
                    for (int i = 0; i < tr.Length; i++) UnityEngine.Object.Destroy(tr[i]);
                }
                float printed = 0f;
                if (label != null)
                {
                    PropertyInfo text = labelT.GetProperty("text", Any);
                    if (text != null) text.SetValue(label, "OVERLAY", null);
                    object ps = ReadMember(label, "printedSize");
                    if (ps is Vector2) printed = ((Vector2)ps).x;
                }
                BoxCollider box = go.GetComponent<BoxCollider>();
                if (box != null)
                {
                    float w = PauseMenuLayout.ColliderWidth(printed);
                    box.size = new Vector3(w, 50f, box.size.z);
                    box.center = new Vector3(w * 0.5f, 0f, box.center.z);
                }
                go.AddComponent<PauseEntryClick>();

                // Places: y only (x is anchor-driven every frame).
                SetY(go.transform, entryY);
                for (int i = 0; i < _names.Count; i++)
                {
                    if (_newYs[i] == _ys[i]) continue;
                    Transform t = root.Find(_names[i]);
                    if (t != null) SetY(t, _newYs[i]);
                }

                // Keys / gamepad: Options -> entry -> what Options led to.
                Component optNav = options.GetComponent(navT);
                Component entNav = go.GetComponent(navT);
                GameObject oldDown = ReadMember(optNav, "onDown") as GameObject;
                SetMember(optNav, "onDown", go);
                SetMember(entNav, "onUp", options.gameObject);
                SetMember(entNav, "onDown", oldDown);
                if (oldDown != null)
                {
                    Component downNav = oldDown.GetComponent(navT);
                    if (downNav != null) SetMember(downNav, "onUp", go);
                }

                _entry = go;
                _log.LogInfo("PauseEntry: added under OPTIONS (" + moved + " moved)");
            }
            catch (Exception ex) { _log.LogWarning("PauseEntry: could not build the entry: " + ex.Message); }
        }

        // The entry's click (PauseEntryClick).
        internal static void Clicked()
        {
            PauseMenuEntry e = _active;
            if (e == null) return;
            e._back.Open();
            e._listWasOut = false;   // clicked in the list: its own tween slides it out
            e._log.LogInfo("PauseEntry: opened");
            e._open();
        }

        // Out, or on its way out: OPTIONS' click turns Panel - Options on at once but Panel - Main
        // off only when its slide ends (proved over the bridge, run 22), so an F2 in that moment
        // must not count the list as in (T-0744).
        private bool ListIsOut()
        {
            return (_panelMain != null && !_panelMain.activeSelf) || (_panelOptions != null && _panelOptions.activeSelf);
        }

        // Back from the overlay: the list comes back only if the overlay slid it out (T-0744).
        private void ListBackIfOurs()
        {
            if (!_listWasOut) ListBack();
            _listWasOut = false;
        }

        // The list slides back in, as OPTIONS' BACK does.
        private void ListBack()
        {
            try
            {
                if (_tween != null)
                {
                    MethodInfo play = _tween.GetType().GetMethod("Play", Any, null, new[] { typeof(bool) }, null);
                    if (play != null) { play.Invoke(_tween, new object[] { false }); return; }
                }
                if (_panelMain != null) _panelMain.SetActive(true);
            }
            catch (Exception ex) { _log.LogWarning("PauseEntry: the list did not come back: " + ex.Message); }
        }

        // The list slides out, as a click on the entry does.
        private void ListOut()
        {
            try
            {
                if (_tween == null) return;
                MethodInfo play = _tween.GetType().GetMethod("Play", Any, null, new[] { typeof(bool) }, null);
                if (play != null) play.Invoke(_tween, new object[] { true });
            }
            catch (Exception ex) { _log.LogWarning("PauseEntry: the list did not slide out: " + ex.Message); }
        }

        private static void SetY(Transform t, float y)
        {
            Vector3 p = t.localPosition;
            p.y = y;
            t.localPosition = p;
        }

        private static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                Transform r = FindDeep(t.GetChild(i), name);
                if (r != null) return r;
            }
            return null;
        }

        private static object ReadMember(object o, string name)
        {
            if (o == null) return null;
            Type t = o.GetType();
            FieldInfo f = t.GetField(name, Any);
            if (f != null) return f.GetValue(o);
            PropertyInfo p = t.GetProperty(name, Any);
            return p == null ? null : p.GetValue(o, null);
        }

        private static void SetMember(object o, string name, object value)
        {
            if (o == null) return;
            FieldInfo f = o.GetType().GetField(name, Any);
            if (f != null) f.SetValue(o, value);
        }
    }

    /// On the entry's GameObject: NGUI's UICamera.Notify SendMessages OnClick.
    public sealed class PauseEntryClick : MonoBehaviour
    {
        private void OnClick() { PauseMenuEntry.Clicked(); }
    }
}
