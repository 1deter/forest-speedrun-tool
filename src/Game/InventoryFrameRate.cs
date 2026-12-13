using System;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The inventory at the runner's own frame rate (T-0517; author
    // 2026-12-12: the run file, so with and without the practice file, on
    // with no switch - a patch proved not to change the runner's game needs
    // none).
    //
    // WHY (IL + bridge, tasks/notes/T-0517.md): PlayerInventory
    // .PauseTimeInInventory (invoked by name 0.05 s after Open, 0.25 s after
    // the book) sets Application.targetFrameRate = 60 outside VR, so the
    // inventory and its sprite cursor (VirtualCursor moves it once a drawn
    // frame) run at 60 fps; PlayerInventory.Close puts the runner's own
    // setting back with PlayerPreferences.ApplyMaxFrameRate (targetFrameRate
    // = MaxFrameRate, default -1). Measured: 60 -> 306 fps. The game itself
    // already runs the inventory uncapped with VSync on (Unity ignores
    // targetFrameRate then: 308 fps), on Normal time is stopped there, and
    // on Hard the world runs at the rate it has with the inventory closed.
    //
    // WHAT: a postfix on PauseTimeInInventory calls the game's own
    // ApplyMaxFrameRate - the value Close sets anyway, so a runner with a
    // cap of their own keeps it. The book has no cap; the title screen's
    // is left alone.
    // ------------------------------------------------------------------
    public static class InventoryFrameRate
    {
        private static MethodInfo _apply;   // static PlayerPreferences.ApplyMaxFrameRate()
        private static bool _warned;
        private static ManualLogSource _log;

        public static void Install(ManualLogSource log, string harmonyId)
        {
            _log = log;
            try
            {
                const BindingFlags any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                Type inv = GameBridge.FindGameType("TheForest.Items.Inventory.PlayerInventory");
                Type prefs = GameBridge.FindGameType("PlayerPreferences");
                MethodInfo pause = inv != null ? inv.GetMethod("PauseTimeInInventory", any, null, Type.EmptyTypes, null) : null;
                MethodInfo apply = prefs != null ? prefs.GetMethod("ApplyMaxFrameRate", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null) : null;
                if (pause == null || apply == null)
                {
                    log.LogWarning("Inventory frame rate: not patched - " +
                                   (inv == null ? "PlayerInventory" : pause == null ? "PlayerInventory.PauseTimeInInventory" :
                                    prefs == null ? "PlayerPreferences" : "PlayerPreferences.ApplyMaxFrameRate") +
                                   " not found; the inventory keeps the game's 60 fps cap.");
                    return;
                }
                _apply = apply;
                new Harmony(harmonyId + ".inventoryfps").Patch(pause, null,
                    new HarmonyMethod(typeof(InventoryFrameRate).GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic)));
                log.LogInfo("Inventory frame rate: the inventory runs at the runner's own frame rate setting, not the game's 60 fps cap.");
            }
            catch (Exception e)
            {
                log.LogWarning("Inventory frame rate: not patched - " + e.Message);
            }
        }

        private static void Postfix()
        {
            try { _apply.Invoke(null, null); }
            catch (Exception e)
            {
                if (_warned) return;
                _warned = true;
                if (_log != null) _log.LogWarning("Inventory frame rate: the runner's setting could not be put back - " + e.Message);
            }
        }
    }
}
