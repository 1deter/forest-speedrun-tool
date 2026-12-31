using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // A setting of the game that one method reads as something else,
    // without being written (T-2846, Game/FarCells). In a file of its own for the tests.
    // ------------------------------------------------------------------
    public static class SwitchReads
    {
        /// Each read of the switch `field` goes through `ours`, which takes and gives a bool; `self` = it also takes the object whose method it is.
        /// How many there were.
        public static int Through(List<CodeInstruction> code, string field, MethodInfo ours, bool self)
        {
            int found = 0;
            for (int i = 0; i < code.Count; i++)
            {
                FieldInfo f = code[i].opcode == OpCodes.Ldfld ? code[i].operand as FieldInfo : null;
                if (f == null || f.Name != field || f.FieldType != typeof(bool)) continue;
                if (self) code.Insert(++i, new CodeInstruction(OpCodes.Ldarg_0));
                code.Insert(++i, new CodeInstruction(OpCodes.Call, ours));
                found++;
            }
            return found;
        }
    }
}
