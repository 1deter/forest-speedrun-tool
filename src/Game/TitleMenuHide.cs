using System;
using BepInEx.Logging;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The title screen's own menu off behind Edit HUD (T-0877; mock
    // T-0712-edithud: the HUD is edited over the game as it looks in play,
    // nothing of a menu under the list).
    //
    // WHY: in a game the pause list is slid out while the overlay is open,
    // so Edit HUD shows the world alone; at the title nothing moved the
    // title's SINGLE PLAYER / MULTIPLAYER / OPTIONS / EXIT TO WINDOWS, the
    // logo, the flag and the build line, and they showed through the list
    // (PC tester, v0.24.477, uisweep-05 / -10).
    //
    // WHAT: every NGUI piece of the title is drawn by one camera,
    // TitleSceneMain/TitleScreen/Camera (a UICamera, depth 10; docs/
    // game-notes.md *The title screen's build number*). Hold(true) each
    // frame while Edit HUD shows at the title: that Camera component is
    // switched off (Behaviour.enabled: rendering only; the cave behind is
    // the scene's own camera). Hold(false): back on, if this switched it
    // off and it is still there. The game's menu input is shut meanwhile
    // anyway (Game/MenuShield: an overlay window is open).
    // Not found (a game update): nothing changes, logged once.
    // ------------------------------------------------------------------
    public static class TitleMenuHide
    {
        public const string CameraPath = "TitleSceneMain/TitleScreen/Camera";

        private static Camera _cam;
        private static bool _held, _warned;

        public static void Hold(bool off, ManualLogSource log)
        {
            try
            {
                if (off)
                {
                    if (!_held)
                    {
                        _held = true;
                        GameObject go = GameObject.Find(CameraPath);
                        _cam = go == null ? null : go.GetComponent<Camera>();
                        if (_cam == null) { Warn(log, "the title's UI camera (" + CameraPath + ") was not found - the title menu stays under Edit HUD."); return; }
                        if (!_cam.enabled) { _cam = null; return; }   // off already: not ours to put back
                        if (log != null) log.LogInfo("TitleMenuHide: the title's menu is hidden while Edit HUD shows.");
                    }
                    if (_cam != null && _cam.enabled) _cam.enabled = false;
                    return;
                }
                if (!_held) return;
                _held = false;
                if (_cam != null) _cam.enabled = true;   // a destroyed camera (a load began) compares null
                _cam = null;
            }
            catch (Exception ex) { Warn(log, "could not switch the title's menu - " + ex.Message); }
        }

        private static void Warn(ManualLogSource log, string what)
        {
            if (_warned || log == null) return;
            _warned = true;
            log.LogWarning("TitleMenuHide: " + what);
        }
    }
}
