using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The game's pause blur off behind Edit HUD (T-0818; mock T-0712-edithud:
    // the HUD is edited over the game as it looks in play).
    //
    // WHAT (bridge, PC tester 2026-12-17, tasks/notes/pr-checks-pr61.md on
    // claude/game-tester-pr61): UnityStandardAssets.ImageEffects.Blur on the
    // player's camera player/player_BASE/LookObject/MainCamNew (and its child
    // ParticleCam has its own), enabled while the game is paused; setting
    // enabled = false removed the blur live. The game turns it off itself when
    // the pause ends (HudGui.TogglePauseMenu(false), Game/MenuClose).
    //
    // Hold(true) every frame while Edit HUD shows: the blurs found once under
    // the main camera are switched off. Hold(false): put back as they were, but
    // only while the pause menu is still open (once the game unpaused it has
    // turned them off itself and must not get them back on).
    // ------------------------------------------------------------------
    public static class PauseBlur
    {
        private const string BlurType = "UnityStandardAssets.ImageEffects.Blur";

        private static Behaviour[] _blurs = new Behaviour[0];
        private static bool[] _wasOn = new bool[0];
        private static bool _held, _warned;

        public static void Hold(bool off, ManualLogSource log)
        {
            try
            {
                if (off)
                {
                    if (!_held) { Find(log); _held = true; }
                    for (int i = 0; i < _blurs.Length; i++)
                        if (_blurs[i] != null && _blurs[i].enabled) _blurs[i].enabled = false;
                    return;
                }
                if (!_held) return;
                _held = false;
                if (!MenuClose.PauseMenuOpen()) return;
                for (int i = 0; i < _blurs.Length; i++)
                    if (_blurs[i] != null && _wasOn[i]) _blurs[i].enabled = true;
            }
            catch (Exception ex)
            {
                if (!_warned && log != null) { _warned = true; log.LogWarning("PauseBlur: could not switch the pause blur - " + ex.Message); }
            }
        }

        // Once per Edit HUD open (not per frame): the Blur components under the main camera
        // (Camera.main; by name MainCamNew if that one has none - its tag is not confirmed).
        private static void Find(ManualLogSource log)
        {
            // Searched again at every open: a game load makes a new camera (and a
            // null Camera.main would match a stale list).
            Camera cam = Camera.main;
            GameObject root = cam != null ? cam.gameObject : null;
            if (root == null || Count(root) == 0) { GameObject byName = GameObject.Find("MainCamNew"); if (byName != null) root = byName; }
            if (root == null) { _blurs = new Behaviour[0]; _wasOn = new bool[0]; if (log != null) log.LogInfo("PauseBlur: no camera found - the blur stays."); return; }
            Behaviour[] all = root.GetComponentsInChildren<Behaviour>(true);
            int n = 0;
            for (int i = 0; i < all.Length; i++) if (all[i] != null && all[i].GetType().FullName == BlurType) n++;
            _blurs = new Behaviour[n];
            _wasOn = new bool[n];
            n = 0;
            for (int i = 0; i < all.Length; i++)
                if (all[i] != null && all[i].GetType().FullName == BlurType) { _blurs[n] = all[i]; _wasOn[n] = all[i].enabled; n++; }
            if (log != null) log.LogInfo("PauseBlur: " + n + " blur(s) under " + root.name + " off while Edit HUD shows.");
        }

        /// Those the game itself switches with its pause menu, for a replay (Game/PauseShow): LocalPlayer's
        /// PauseMenuBlur and PauseMenuBlurPsCam (HudGui.TogglePauseMenu; on the player's camera and on its
        /// ParticleCam, live 2026-12-23), else all on the view's camera and below it.
        public static List<Behaviour> OfPause(Camera view)
        {
            List<Behaviour> found = new List<Behaviour>();
            foreach (string name in new[] { "PauseMenuBlur", "PauseMenuBlurPsCam" })
            {
                Behaviour b = GameBridge.ReadStaticField("TheForest.Utils.LocalPlayer", name) as Behaviour;
                if (b != null && b.GetType().FullName == BlurType) found.Add(b);
            }
            if (found.Count > 0 || view == null) return found;
            Behaviour[] all = view.GetComponentsInChildren<Behaviour>(true);
            for (int i = 0; i < all.Length; i++) if (all[i] != null && all[i].GetType().FullName == BlurType) found.Add(all[i]);
            return found;
        }

        private static int Count(GameObject root)
        {
            Behaviour[] all = root.GetComponentsInChildren<Behaviour>(true);
            int n = 0;
            for (int i = 0; i < all.Length; i++) if (all[i] != null && all[i].GetType().FullName == BlurType) n++;
            return n;
        }
    }
}
