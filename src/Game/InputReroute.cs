using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Logging;
using HarmonyLib;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The game's delayed / tap button reads through its own statics
    // (T-0474: InputInject's transpiler; it was kept in the run file for
    // the input overlay's "who performed" label, which reads raw keys
    // since T-0746).
    //
    // TheForest.Utils.Input.GetButtonAfterDelay / GetButtonPress /
    // IsPastButtonPress read their button from Rewired directly
    // (Input.player.GetButton*). This transpiler makes them call
    // Input.GetButton / GetButtonDown / GetButtonUp instead, which are
    // exactly player.GetButton*(name) (IL, 2026-12-08) - so it changes
    // nothing by itself; it lets a postfix on those three statics see a
    // hold-to-take too (the Dev practice file's bridge injection,
    // Game/InputInject).
    // ------------------------------------------------------------------
    public static class InputReroute
    {
        private static Harmony _harmony;
        private static string _error;
        private static int _rerouted;

        /// Null when the reads are rerouted, else why not. Once per launch.
        public static string Install(ManualLogSource log, string harmonyId)
        {
            if (_harmony != null) return _error;
            try
            {
                Type input = GameBridge.FindGameType("TheForest.Utils.Input");
                if (input == null) return _error = "TheForest.Utils.Input not found";
                _harmony = new Harmony(harmonyId + ".inputreroute");
                HarmonyMethod tr = new HarmonyMethod(typeof(InputReroute).GetMethod("Transpiler", BindingFlags.Static | BindingFlags.NonPublic));
                _rerouted = 0;
                foreach (string name in new[] { "GetButtonAfterDelay", "GetButtonPress", "IsPastButtonPress" })
                {
                    MethodInfo m = Static(input, name);
                    if (m != null) _harmony.Patch(m, transpiler: tr);
                }
                log.LogInfo("InputReroute: " + _rerouted + " Rewired button read(s) in the delayed / tap reads rerouted through the game's Input statics.");
            }
            catch (Exception ex)
            {
                _error = "could not patch: " + ex.Message;
                log.LogWarning("InputReroute: " + ex);
            }
            return _error;
        }

        private static MethodInfo Static(Type t, string name)
        {
            MethodInfo m = t.GetMethod(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(string) }, null);
            if (m != null) return m;
            foreach (MethodInfo c in t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                if (c.Name == name) return c;
            return null;
        }

        // ldsfld Input::player; ldarg.0; callvirt Player::GetButton[Down|Up](string)
        //   -> nop; ldarg.0; call Input::GetButton[Down|Up](string)   (labels kept)
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
        {
            List<CodeInstruction> list = new List<CodeInstruction>(instructions);
            Type input = __originalMethod.DeclaringType;
            for (int i = 0; i + 2 < list.Count; i++)
            {
                FieldInfo f = list[i].operand as FieldInfo;
                MethodInfo m = list[i + 2].operand as MethodInfo;
                if (list[i].opcode != OpCodes.Ldsfld || f == null || f.Name != "player") continue;
                if (list[i + 1].opcode != OpCodes.Ldarg_0) continue;
                if (list[i + 2].opcode != OpCodes.Callvirt || m == null || m.DeclaringType == null || m.DeclaringType.Name != "Player") continue;
                if (m.Name != "GetButton" && m.Name != "GetButtonDown" && m.Name != "GetButtonUp") continue;
                MethodInfo ours = input.GetMethod(m.Name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(string) }, null);
                if (ours == null) continue;
                list[i].opcode = OpCodes.Nop;
                list[i].operand = null;
                list[i + 2] = new CodeInstruction(OpCodes.Call, ours) { labels = list[i + 2].labels, blocks = list[i + 2].blocks };
                _rerouted++;
            }
            return list;
        }
    }
}
