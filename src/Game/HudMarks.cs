using BepInEx.Logging;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The game's marks in the world (the watcher's shelter) out of the way of
    // what a replay draws over it all (Game/BagStage, Game/PauseShow): old-style
    // screen pictures, drawn by a layer of the HUD's camera, which is held off.
    // The marks themselves are the game's: it switches them on again in every
    // frame (seen on the PC). The bag and the pause menu can change places in one
    // frame, so the layer is back only when nobody holds it.
    // ------------------------------------------------------------------
    public sealed class HudMarks
    {
        private static Behaviour _marks;    // held off by us
        private static int _holders;
        private bool _hidden;               // this one holds it, whether there were any marks or not

        public void Hide(bool hide, ManualLogSource log)
        {
            if (hide == _hidden) return;
            _hidden = hide;
            _holders += hide ? 1 : -1;
            if (hide && _holders > 1) return;
            if (!hide)
            {
                if (_holders > 0) return;
                if (_marks != null) _marks.enabled = true;
                _marks = null;
                return;
            }
            Camera hud = UiWatch.HudCamera();
            Behaviour marks = hud != null ? hud.GetComponent("GUILayer") as Behaviour : null;
            if (marks == null) log.LogWarning("Replay inventory: the watcher's shelter marks may show over it, the HUD's camera has no layer for them.");
            if (marks == null || !marks.enabled) return;
            marks.enabled = false;
            _marks = marks;
        }
    }
}
