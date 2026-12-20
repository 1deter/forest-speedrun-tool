using System;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Closing the inventory without the ~128 ms hitch (T-1020; PC tester,
    // bridge 2026-12-20, tasks/notes/pc-2026-12-20d/findings.md and
    // pc-2026-12-20e/T-1020.md). Opt-in,
    // off by default: it moves frame timing on a machine, so it is for the
    // speedrun.com moderators to rule on, not forced on runners.
    //
    // WHY (measured live): PlayerInventory.Open sets LocalPlayer.MainCam
    // .enabled = false and Close sets it true again. Re-enabling the camera
    // alone cost 217-231 ms in the first read, 127-129 ms in the second: Unity
    // drops the terrain's detail (grass) patches once no camera has drawn the
    // terrain for ~100 frames, and rebuilds them on the next draw. A camera
    // held on with an empty mask only moved that cost; one drawing the
    // terrain layer closes in 10 ms or less.
    //
    // WHAT: a postfix on Open turns the camera back on drawing the terrain
    // layer only (Data/CamHoldRule.HeldMask) and no clearing; the inventory
    // camera (depth 20, clears with a colour) paints over it, and world
    // renderers stay invisible as in vanilla; a postfix on Close
    // puts the mask and clear flags back. The game's state after Close is
    // the game's own (enabled = true, original mask and flags); only which
    // camera draws changes while the inventory is open. Any failure leaves
    // the camera as the game left it.
    //
    // Not touched: Time.timeScale and every pause path (PauseTimeInInventory,
    // Close) - the game's pause on inventory open is separate from the camera.
    // A hold ends on Close, or from Tick if the inventory ended without it
    // (restore, load, death). Mask edits by our own code during the hold go
    // through Mask / SetMask; the game's own writes cannot be caught.
    // ------------------------------------------------------------------
    public static class InventoryCamHold
    {
        public static bool Enabled;

        private static FieldInfo _mainCam;       // static LocalPlayer.MainCam
        private static FieldInfo _inventory;     // static LocalPlayer.Inventory
        private static PropertyInfo _view;       // PlayerInventory.CurrentView (confirmed: BookClose, DeathSequence)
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
                MethodInfo open = inv != null ? FindOpen(inv, any) : null;   // Open(IItemStorage) (PC tester read, 2026-12-20)
                MethodInfo close = inv != null ? inv.GetMethod("Close", any, null, Type.EmptyTypes, null) : null;
                _mainCam = local != null ? local.GetField("MainCam", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) : null;
                _inventory = local != null ? local.GetField("Inventory", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) : null;
                if (inv != null && _inventory != null)
                {
                    _view = inv.GetProperty("CurrentView", any);
                }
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

        // PlayerInventory.Open takes the storage being opened (IItemStorage), so a
        // lookup with no parameters misses it ("not patched", T-1020 round 4).
        private static MethodInfo FindOpen(Type inv, BindingFlags any)
        {
            foreach (MethodInfo m in inv.GetMethods(any))
            {
                if (m.Name != "Open") continue;
                ParameterInfo[] ps = m.GetParameters();
                if (ps.Length == 1 && ps[0].ParameterType.Name == "IItemStorage") return m;
            }
            return null;
        }

        private static void OpenPostfix()
        {
            try
            {
                Camera cam = _mainCam.GetValue(null) as Camera;
                if (!Data.CamHoldRule.ShouldHold(Enabled, _held != null, cam != null, cam != null && cam.enabled)) return;
                _mask = cam.cullingMask;   // whole mask saved and put back; our own writers go through Mask / SetMask
                _flags = cam.clearFlags;
                cam.cullingMask = Data.CamHoldRule.HeldMask(_mask);   // terrain only: keeps the grass built (T-1020 round 5)
                cam.clearFlags = CameraClearFlags.Nothing;
                cam.enabled = true;
                _held = cam;
                if (!_logged)
                {
                    _logged = true;
                    _log.LogInfo("Inventory camera: kept drawing the terrain only while the inventory is open (closing it skips the ~128 ms grass rebuild).");
                }
            }
            catch (Exception e) { Fail("hold", e); Release(); }
        }

        /// The camera's culling mask as the game and our other code should see it:
        /// while held (terrain only), the mask it will get back on Close.
        public static int Mask(Camera cam)
        {
            return _held != null && cam == _held ? _mask : cam.cullingMask;
        }

        /// Writes a culling mask for our own code (CameraTrim, DeathSequence): while the
        /// hold is on this camera the change goes to the saved mask, so Close restores it.
        /// (The game's own code assigning the mask during the hold cannot be caught.)
        public static void SetMask(Camera cam, int mask)
        {
            if (_held != null && cam == _held) _mask = mask;
            else cam.cullingMask = mask;
        }

        /// Safety release, once a frame from the module's Tick: a restore, load or death can
        /// end the inventory without Close, which would leave the world camera drawing nothing.
        public static void Tick()
        {
            if (ReferenceEquals(_held, null)) return;   // not ==: a camera a load destroyed is still a hold to end
            try
            {
                string why = null;
                Camera now = _mainCam != null ? _mainCam.GetValue(null) as Camera : null;
                if (_held == null || now != _held) why = "the camera changed";   // destroyed (load) or replaced
                // the view read boxes and makes a string: every 15 frames is soon enough
                else if (Time.frameCount % 15 == 0 && !InventoryOpen()) why = "the inventory is no longer open";
                if (why == null) return;
                Release();
                if (_log != null) _log.LogInfo("Inventory camera: released without Close (" + why + ").");
            }
            catch (Exception e) { Fail("release", e); _held = null; }
        }

        private static bool InventoryOpen()
        {
            // the inventory is left once the view is one the game-notes confirm outside it
            // (World, Death, Loading, PlaneCrash, WakingUp, Book); any other view counts as still open
            if (_view == null) return true;   // no view: only the camera check applies
            object inv = _inventory != null ? _inventory.GetValue(null) : null;
            if (inv == null) return false;
            string v = Convert.ToString(_view.GetValue(inv, null));
            return !(v == "World" || v == "Death" || v == "Loading" || v == "PlaneCrash" || v == "WakingUp" || v == "Book");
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
