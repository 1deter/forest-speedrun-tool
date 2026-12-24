using System;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Keeps the game's own menus from reading input under an open overlay
    // window (T-0634; docs/game-notes.md *The game's menus read the mouse
    // under an overlay window*).
    //
    // WHY (IL + bridge, 2026-12-12): the title screen and the pause menu
    // are NGUI. UICamera.Update -> ProcessMouse reads UnityEngine.Input
    // .GetMouseButtonDown / Up itself and raycasts its own colliders; an
    // IMGUI window drawn over them stops nothing. A click in the overlay's
    // fullscreen menu at the title was also a click on the title button
    // under that spot: BACK sits on EXIT TO WINDOWS (the game quit), a
    // list row on SINGLE PLAYER / a difficulty (a new game started).
    //
    // WHAT: a prefix on UICamera.Update skips it - mouse, keys, pad, hover,
    // tooltips are all read there - while a window is open, and after it
    // closes until every mouse button is up and the release's frame is over
    // (Data/ClickShield). In a game the pause list is slid out while the
    // overlay is open, so nothing was under it there; the shield holds all
    // the same. The host says every tick whether a window is open and the
    // shield is worked out there (the pause menu's UICamera does not run
    // at all in play, so its own Update can not keep the state); if the
    // host stops ticking, the block lapses after a few frames - the game's
    // menus never stay dead.
    // ------------------------------------------------------------------
    public static class MenuShield
    {
        private const int LapseFrames = 3;

        private static readonly ClickShield Shield = new ClickShield();
        private static Harmony _harmony;
        private static ManualLogSource _log;
        private static int _tickFrame = -1000;
        private static bool _blocked, _said;

        /// Frames of the game's menu input skipped this launch (the bridge reads it).
        public static int Skipped;

        /// True while the game's menus read nothing (as of the host's last tick).
        public static bool Blocked { get { return _blocked; } }

        /// Once per launch. A miss is logged; the game's menus then read clicks under the window as before.
        public static void Install(ManualLogSource log, string harmonyId)
        {
            if (_harmony != null) return;
            _log = log;
            try
            {
                Type cam = GameBridge.FindGameType("UICamera");
                MethodInfo update = cam == null ? null : cam.GetMethod("Update", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
                if (update == null) { log.LogWarning("MenuShield: UICamera.Update not found - a click in the overlay's window also reaches the game's menu under it."); return; }
                _harmony = new Harmony(harmonyId + ".menushield");
                _harmony.Patch(update, prefix: new HarmonyMethod(typeof(MenuShield).GetMethod("UpdatePrefix", BindingFlags.Static | BindingFlags.NonPublic)));
            }
            catch (Exception ex) { log.LogWarning("MenuShield: could not patch the game's menu input: " + ex.Message); }
        }

        /// Every tick of the host: whether an overlay window is open now, or a module shuts the
        /// menus out without one (the freecam at the title), which leaves the option rows drawn.
        public static void WindowOpen(bool open, bool shield)
        {
            _tickFrame = Time.frameCount;
            OptionMenus.OverlayWindow = open;
            OptionMenus.ShutOut = shield;
            if (shield || OptionMenus.ListOpen) open = true;   // an option menu's dropdown is open (T-0588)
            if (!open && !Shield.Armed) { _blocked = false; return; }   // the usual frame
            bool held = UnityEngine.Input.GetMouseButton(0) || UnityEngine.Input.GetMouseButton(1) || UnityEngine.Input.GetMouseButton(2);
            bool released = UnityEngine.Input.GetMouseButtonUp(0) || UnityEngine.Input.GetMouseButtonUp(1) || UnityEngine.Input.GetMouseButtonUp(2);
            // an Enter that closed a window (the command line's) is not the menu's either (T-2199)
            held |= UnityEngine.Input.GetKey(KeyCode.Return) || UnityEngine.Input.GetKey(KeyCode.KeypadEnter);
            released |= UnityEngine.Input.GetKeyUp(KeyCode.Return) || UnityEngine.Input.GetKeyUp(KeyCode.KeypadEnter);
            _blocked = Shield.Frame(open, held, released);
            if (_blocked && !_said)
            {
                _said = true;
                if (_log != null) _log.LogInfo("MenuShield: the game's menus read no input while an overlay window is open (first time this launch).");
            }
        }

        // The game's menu input for this frame: skipped while shielded.
        private static bool UpdatePrefix()
        {
            if (!_blocked && OptionMenus.PressBeforeUi())
            {
                // this frame's press / Enter opened an option row: the game never sees it, nor the
                // release after it (the shield holds until the buttons are up)
                _tickFrame = Time.frameCount;
                _blocked = Shield.Frame(true, true, false);
                Skipped++;
                return false;
            }
            if (!_blocked) return true;
            if (Time.frameCount - _tickFrame > LapseFrames) return true;   // the host stopped ticking: let go
            Skipped++;
            return false;
        }
    }
}
