using System;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Closing the inventory without the 220 ms hitch (T-1020; PC tester,
    // bridge 2026-12-20, tasks/notes/pc-2026-12-20d/findings.md). Opt-in,
    // off by default: it moves frame timing on a machine, so it is for the
    // speedrun.com moderators to rule on, not forced on runners.
    //
    // WHY (measured live): PlayerInventory.Open sets LocalPlayer.MainCam
    // .enabled = false and Close sets it true again. Re-enabling the camera
    // alone costs 217-231 ms (10 of 10): Unity rebuilds the terrain's detail
    // (grass) patches for a camera that was disabled. With the camera
    // already enabled Close costs 11 ms.
    //
    // WHAT: a postfix on Open turns the camera back on but with an empty
    // culling mask and no clearing, so it draws nothing; a postfix on Close
    // puts the mask and clear flags back. The game's state after Close is
    // the game's own (enabled = true, original mask and flags); only which
    // camera draws changes while the inventory is open. Any failure leaves
    // the camera as the game left it.
    // ------------------------------------------------------------------
    public static class InventoryCamHold
    {
        public static bool Enabled;

        private static FieldInfo _mainCam;       // static LocalPlayer.MainCam
        private static ManualLogSource _log;
        private static Camera _held;             // the camera we left enabled-but-blind
        private static int _mask;
        private static CameraClearFlags _flags;
        private static bool _logged, _warned;

        public static void Install(ManualLogSource log, string harmonyId)
        {
            _log = log;
            try
            {
                const BindingFlags any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                Type inv = GameBridge.FindGameType("TheForest.Items.Inventory.PlayerInventory");
                Type local = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
                MethodInfo open = inv != null ? inv.GetMethod("Open", any, null, Type.EmptyTypes, null) : null;
                MethodInfo close = inv != null ? inv.GetMethod("Close", any, null, Type.EmptyTypes, null) : null;
                _mainCam = local != null ? local.GetField("MainCam", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) : null;
                if (open == null || close == null || _mainCam == null)
                {
                    log.LogWarning("Inventory camera: not patched - " +
                                   (inv == null ? "PlayerInventory" : open == null ? "PlayerInventory.Open" :
                                    close == null ? "PlayerInventory.Close" : "LocalPlayer.MainCam") + " not found.");
                    return;
                }
                Harmony h = new Harmony(harmonyId + ".invcam");
                h.Patch(open, null, new HarmonyMethod(typeof(InventoryCamHold).GetMethod("OpenPostfix", BindingFlags.Static | BindingFlags.NonPublic)));
                h.Patch(close, null, new HarmonyMethod(typeof(InventoryCamHold).GetMethod("ClosePostfix", BindingFlags.Static | BindingFlags.NonPublic)));
            }
            catch (Exception e)
            {
                log.LogWarning("Inventory camera: not patched - " + e.Message);
            }
        }

        private static void OpenPostfix()
        {
            if (!Enabled || _held != null) return;
            try
            {
                Camera cam = _mainCam.GetValue(null) as Camera;
                if (!Data.CamHoldRule.ShouldHold(Enabled, _held != null, cam != null, cam != null && cam.enabled)) return;
                _mask = cam.cullingMask;
                _flags = cam.clearFlags;
                cam.cullingMask = 0;
                cam.clearFlags = CameraClearFlags.Nothing;
                cam.enabled = true;
                _held = cam;
                if (!_logged)
                {
                    _logged = true;
                    _log.LogInfo("Inventory camera: kept on but not drawing while the inventory is open (closing it skips the camera's 220 ms terrain rebuild).");
                }
            }
            catch (Exception e) { Fail("hold", e); Release(); }
        }

        private static void ClosePostfix()
        {
            if (_held == null) return;
            try { Release(); }
            catch (Exception e) { Fail("restore", e); }
        }

        private static void Release()
        {
            Camera cam = _held;
            _held = null;
            if (cam == null) return;   // destroyed by a load
            cam.cullingMask = _mask;
            cam.clearFlags = _flags;
            cam.enabled = true;        // what Close sets anyway
        }

        private static void Fail(string what, Exception e)
        {
            if (_warned) return;
            _warned = true;
            if (_log != null) _log.LogWarning("Inventory camera: could not " + what + " the camera - " + e.Message);
        }
    }
}
