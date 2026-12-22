using System;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The game's actions do nothing while a replay plays (T-1102).
    //
    // The replay already holds the Menu key map (Game/GameInput), but that
    // map keeps Space = Jump, and a read that does not come from a key map
    // (the bridge's injected input) went through: the inventory opened over
    // the replay and the next WATCH found no camera. So the game's own
    // reads, TheForest.Utils.Input.GetButton / GetButtonDown /
    // GetButtonUp, answer false while the replay holds them (Data/
    // ReplayBlock); Game/InputReroute sends the delayed / tap reads
    // through the same three. The replay's own keys are UnityEngine.Input
    // and are not touched.
    // ------------------------------------------------------------------
    public static class ReplayButtons
    {
        private static readonly ReplayBlock Block = new ReplayBlock();
        private static bool _installed;

        /// Call every frame while the game's actions should do nothing.
        public static void Hold(ManualLogSource log, string harmonyId)
        {
            if (!_installed) Install(log, harmonyId);
            Block.Hold(Time.frameCount);
        }

        private static void Install(ManualLogSource log, string harmonyId)
        {
            _installed = true;   // one try a launch
            try
            {
                Type input = GameBridge.FindGameType("TheForest.Utils.Input");
                if (input == null) { log.LogWarning("ReplayButtons: TheForest.Utils.Input not found - only the menu key map holds the game's actions in a replay."); return; }
                InputReroute.Install(log, harmonyId);
                Harmony h = new Harmony(harmonyId + ".replaybuttons");
                HarmonyMethod post = new HarmonyMethod(typeof(ReplayButtons).GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic));
                post.priority = Priority.Last;   // after any other postfix (the bridge's injection), so "no" holds
                int n = 0;
                foreach (string name in new[] { "GetButton", "GetButtonDown", "GetButtonUp" })
                {
                    MethodInfo m = input.GetMethod(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(string) }, null);
                    if (m == null) continue;
                    h.Patch(m, postfix: post);
                    n++;
                }
                log.LogInfo("ReplayButtons: " + n + " of 3 game button reads held during a replay.");
            }
            catch (Exception ex) { log.LogWarning("ReplayButtons: could not patch: " + ex.Message); }
        }

        // The parameter name is the game's: GetButton*(string button).
        private static void Postfix(string button, ref bool __result)
        {
            if (__result && Block.Blocks(button, Time.frameCount)) __result = false;
        }
    }
}
