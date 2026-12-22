using System;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The mouse for an overlay window over the inventory or the book.
    //
    // WHY (IL, 2026-12-22, T-1104; docs/game-notes.md *Cursor*): in those two
    // views VirtualCursor.LateUpdate locks and hides the real pointer though
    // Input.IsMouseLocked is false, and moves a sprite of its own. The window
    // got no clicks. Any write that shows the pointer is undone in the next
    // LateUpdate, so that method is skipped there while the window wants the
    // mouse, and the pointer is freed in its place. Afterwards the game finds
    // the pointer visible and takes it back by itself, sprite and all.
    // ------------------------------------------------------------------
    public static class CursorShield
    {
        private static Harmony _harmony;
        private static int _wantedFrame = -10;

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
                _harmony = new Harmony(harmonyId + ".cursorshield");
                _harmony.Patch(late, prefix: new HarmonyMethod(typeof(CursorShield).GetMethod("LatePrefix", BindingFlags.Static | BindingFlags.NonPublic)));
            }
            catch (Exception ex) { log.LogWarning("CursorShield: could not patch the game's cursor: " + ex.Message); }
        }

        private static bool LatePrefix()
        {
            if (_wantedFrame != Time.frameCount || !MenuClose.InventoryOrBookOpen()) return true;
            if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
            if (!Cursor.visible) Cursor.visible = true;
            return false;
        }
    }
}
