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
    // THE CURSOR: in this menu the player has the system's arrow (the game's own picture is only
    // for the bag and the book, IL), of which no copy can be made: the game's arrow stands for it.
    // ------------------------------------------------------------------
    public sealed class PauseShow
    {
        private readonly CursorStage _cursor = new CursorStage();
        private readonly HudMarks _marks = new HudMarks();
        private List<Behaviour> _blurs = new List<Behaviour>();
        private MenuTrack _menus;
        private ManualLogSource _log;
        private bool _blurred;

        public void Set(MenuTrack menus, Camera view, ManualLogSource log)
        {
            Clear();
            _log = log;
            object hud = UiWatch.Hud();
            if (hud as UnityEngine.Object == null) return;
            Camera eye = UiWatch.EyeOf(hud, UiTrack.Pause);
            if (eye == null) return;   // the cards have said so
            _menus = menus;
            string none;
            try { none = _cursor.Set("GuiCamC", 1f, null); if (none == null) _cursor.Only("Texture InventoryArrowOnly", eye); }
            catch (Exception e) { _cursor.Clear(); none = e.GetType().Name + ": " + e.Message; }
            if (none != null) log.LogWarning("Replay pause menu: no cursor, " + none + ".");
            _blurs = PauseBlur.OfPause(hud, view);
            log.LogInfo("Replay pause menu: ready, " + _blurs.Count + " blur(s).");
        }

        /// The runner's menu is up at t.
        public bool At(float t) { return _menus != null && _menus.ValueAt(MenuTrack.View, t) == "Pause"; }

        public void Show(float t, bool shown)
        {
            if (_menus == null) return;
            bool on = shown && At(t);
            _marks.Hide(on, _log);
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
            _cursor.Clear();
            _menus = null;
        }
    }
}
