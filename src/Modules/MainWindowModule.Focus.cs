using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // Esc and the keyboard focus of the overlay's window, one level per
    // press: a box, a typed value, an open list or a tab's own level goes
    // first, the menu last (T-0576 .. T-0633). And the black behind the
    // question over a running game.
    //
    // The panels mode and the search mode that were here (T-0482) are
    // legacy designs (author, 2026-12-24): docs/legacy/.
    // ------------------------------------------------------------------
    public sealed partial class MainWindowModule
    {
        // --- black behind the window ---
        private static Texture2D _black;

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

        // The text box focus: read where IMGUI knows it (OnGUI), released there too.
        // GUI.FocusControl keeps a NAME that refocuses the box at every layout, so a
        // keyboardControl set to 0 elsewhere is overwritten; clear the name.
        private bool _leaveAsked;

        private bool TextFocused() { return Dropdown.AnyOpen || GUIUtility.keyboardControl != 0 || TabLevelOpen(); }

        // The open tab of the fullscreen menu has a level of its own to step out of first (the Runs tab's
        // rules panel and category page, T-0594): Esc / B leaves it like a focused box.
        private bool TabLevelOpen()
        {
            if (MenuBox != null && MenuBox.BoxOpen) return true;   // a module's box is the first level ESC leaves (T-1010)
            // Edit HUD: a typed value, an open list or a nested page goes before the window does (ESC BACK, T-0773),
            // and the list itself is a level too: ESC DONE leaves Edit HUD for the menu, as DONE does (T-0877)
            HudWidgets hudw = Host.Hud.Widgets;
            if (hudw != null && EditHudLayout.Esc(hudw.Editing, hudw.LevelOpen) != EditEsc.None) return true;
            if (!_fullscreenNow) return false;
            List<OverlayModule> tabs = Host.Tabs();
            // the tab's own level first (it ends its typing too), then a typed value of the kit's (T-0773)
            return (_active < tabs.Count && tabs[_active].MenuLevelOpen) || MenuRows.KitTyping;
        }
        private void AskLeaveFocus() { _leaveAsked = true; }

        private void ReleaseFocusIfAsked()
        {
            if (!_leaveAsked) return;
            _leaveAsked = false;
            if (MenuRows.EscEndedTyping) return;   // that Esc ended a typed value already: one level per press
            MenuRows.NoteEscUsed();   // the game reads this press a frame later (T-0451)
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
                EditEsc step = hudw == null ? EditEsc.None : EditHudLayout.Esc(hudw.Editing, hudw.LevelOpen);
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
        }

        // A real Esc while a tab's text box has focus, the overlay opened by F2
        // (not from the pause list): the game's Esc read does not run while
        // a box has the keyboard, so the box is let go here - the first Esc
        // leaves it, the next closes the overlay (T-0578). The pause path is in
        // Game/PauseMenuEntry.
        private void EscLeavesBox()
        {
            Event e = Event.current;
            if (e == null || e.type != EventType.KeyDown || e.keyCode != KeyCode.Escape) return;
            if (_pauseEntry != null && _pauseEntry.OverlayOpen) return;
            bool level = GUIUtility.keyboardControl != 0 || Dropdown.AnyOpen || TabLevelOpen();
            if (!level)
            {
                // The question with a mode on (a replay, the freecam): the game's Esc read did not close the window (T-0903); it does here.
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
    }
}
