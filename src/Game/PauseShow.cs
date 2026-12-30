using System;
using System.Collections.Generic;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // What goes with the runner's pause menu in FIRST PERSON of their replay (T-1670): the
    // game's own blur of the world behind it and the runner's cursor. The menu itself is a
    // card (Game/UiStage). Nothing is paused: the watcher's view, time and controls stay.
    //
    // THE BLUR is an effect on the player's camera, which a replay flies, and the game switches
    // it off with its menu; here it is on while the runner's menu was up. With the watcher's own
    // pause menu open it is the game's.
    //
    // THE CURSOR: in this menu the player has the system's, a small pointing hand (Game/HandPointer);
    // without its picture the game's arrow of the bag stands for it.
    // ------------------------------------------------------------------
    public sealed class PauseShow
    {
        private readonly HandPointer _hand = new HandPointer();
        private readonly CursorStage _cursor = new CursorStage();   // when there is no hand
        private readonly HudMarks _marks = new HudMarks();
        private List<Behaviour> _blurs = new List<Behaviour>();
        private MenuTrack _menus;
        private ManualLogSource _log;
        private bool _blurred, _failed;

        public void Set(MenuTrack menus, Camera view, ManualLogSource log)
        {
            Clear();
            _log = log;
            try { Make(menus, view, log); }
            catch (Exception e) { Off("setting it up", e); }
        }

        // The menu itself, the counts and the keys go on without it.
        private void Off(string what, Exception e)
        {
            _log.LogWarning("Replay pause menu: no blur and no cursor, " + what + " failed: " + e.GetType().Name + ": " + e.Message);
            MenuTrack menus = _menus;
            Clear();
            _menus = menus;
            _failed = true;
        }

        private void Make(MenuTrack menus, Camera view, ManualLogSource log)
        {
            _menus = menus;
            object hud = UiWatch.Hud();
            if (hud as UnityEngine.Object == null) return;
            Camera eye = UiWatch.EyeOf(hud, UiTrack.Pause);
            if (eye == null) return;   // the cards have said so
            string none, hand;
            try { hand = _hand.Set(hud, eye); }
            catch (Exception e) { _hand.Clear(); hand = e.GetType().Name + ": " + e.Message; }
            if (hand != null) log.LogWarning("Replay pause menu: the arrow for the pointing hand, " + hand + ".");
            try { none = hand == null ? null : _cursor.Set("GuiCamC", 1f, null); if (hand != null && none == null) _cursor.Only("Texture InventoryArrowOnly", eye); }
            catch (Exception e) { _cursor.Clear(); none = e.GetType().Name + ": " + e.Message; }
            if (none != null) log.LogWarning("Replay pause menu: no cursor, " + none + ".");
            _blurs = PauseBlur.OfPause(view);
            log.LogInfo("Replay pause menu: ready, " + _blurs.Count + " blur(s).");
        }

        /// The overlay's own rows are drawn over the menu's picture this frame (T-2256): the hand is then drawn by Over, after them.
        public bool RowsOver { set { _hand.Above = value; } }
        public void Over() { _hand.Over(); }

        /// The runner's menu is up at t.
        public bool At(float t) { return _menus != null && _menus.ValueAt(MenuTrack.View, t) == "Pause"; }

        public void Show(float t, bool shown)
        {
            if (_menus == null || _failed) return;
            try { Frame(t, shown && At(t)); }
            catch (Exception e) { Off("a frame", e); }
        }

        private void Frame(float t, bool on)
        {
            _marks.Hide(on, _log);
            _hand.Show(_menus, t, on);
            _cursor.Show(_menus, t, on);
            if (!on) { Sharp(); return; }
            _blurred = true;
            for (int i = 0; i < _blurs.Count; i++) if (_blurs[i] != null && !_blurs[i].enabled) _blurs[i].enabled = true;
        }

        private void Sharp()
        {
            if (!_blurred) return;
            _blurred = false;
            if (MenuClose.PauseMenuOpen()) return;
            for (int i = 0; i < _blurs.Count; i++) if (_blurs[i] != null) _blurs[i].enabled = false;
        }

        public void Clear()
        {
            Sharp();
            _blurs.Clear();
            _marks.Hide(false, _log);
            _hand.Clear();
            _cursor.Clear();
            _failed = false;
            _menus = null;
        }
    }
}
