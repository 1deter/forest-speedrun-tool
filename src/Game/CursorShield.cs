using System;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The mouse for an overlay window, whatever the game does under it.
    //
    // WHY (IL, 2026-12-22, T-1110; docs/game-notes.md *Cursor*): in those two
    // views VirtualCursor.LateUpdate locks and hides the real pointer though
    // Input.IsMouseLocked is false, and moves a sprite of its own. The window
    // got no clicks. Any write that shows the pointer is undone in the next
    // LateUpdate, so that method is skipped there while the window wants the
    // mouse, and the pointer is freed in its place. Afterwards the game finds
    // the pointer visible and takes it back by itself, sprite and all.
    //
    // In every other view (T-1016): the window frees the game's lock flag
    // from Update, but the game can lock again later in the same frame
    // (UnLockView calls LockMouse; the author's death behind the window),
    // and one LateUpdate with the flag on warps the pointer to the screen's
    // centre. That LateUpdate is skipped too; the next Update clears the flag.
    // ------------------------------------------------------------------
    public static class CursorShield
    {
        private static Harmony _harmony;
        private static int _wantedFrame = -10;
        private static Func<bool> _gameLocked;   // TheForest.Utils.Input.IsMouseLocked, no boxing

        /// The overlay wants the mouse this frame (Core/CursorController.Acquire, from Update).
        public static void Want() { _wantedFrame = Time.frameCount; }

        /// Once per launch. A miss is logged; the overlay then takes no clicks over the inventory, as before.
        public static void Install(ManualLogSource log, string harmonyId)
        {
            if (_harmony != null) return;
            try
            {
                Type cursor = GameBridge.FindGameType("TheForest.UI.VirtualCursor");
                MethodInfo late = cursor == null ? null : cursor.GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
                if (late == null) { log.LogWarning("CursorShield: VirtualCursor.LateUpdate not found - the overlay takes no clicks over the inventory."); return; }
                Type input = GameBridge.FindGameType("TheForest.Utils.Input");
                PropertyInfo locked = input == null ? null : input.GetProperty("IsMouseLocked", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                MethodInfo getLocked = locked == null ? null : locked.GetGetMethod(true);
                if (getLocked != null) _gameLocked = (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), getLocked, false);
                if (_gameLocked == null) log.LogWarning("CursorShield: Input.IsMouseLocked not found - the game can move the pointer to the centre under a window.");
                _harmony = new Harmony(harmonyId + ".cursorshield");
                _harmony.Patch(late, prefix: new HarmonyMethod(typeof(CursorShield).GetMethod("LatePrefix", BindingFlags.Static | BindingFlags.NonPublic)));
            }
            catch (Exception ex) { log.LogWarning("CursorShield: could not patch the game's cursor: " + ex.Message); }
        }

        private static bool LatePrefix()
        {
            if (_wantedFrame != Time.frameCount) return true;   // no window: the game's own way, the usual frame
            if (!CursorHandback.ShutOut(true, _gameLocked != null && _gameLocked(), MenuClose.InventoryOrBookOpen())) return true;
            if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
            if (!Cursor.visible) Cursor.visible = true;
            return false;
        }
    }
}
