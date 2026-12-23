using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // `x.Items.Length` where Items is a property that hands out a new copy
    // of an array: the copy is garbage, made for a number. Replaces the
    // read and its `ldlen` by a call that returns the number (T-1711). A
    // read whose array is used for anything else is left alone.
    // ------------------------------------------------------------------
    public static class LengthCalls
    {
        /// Every `callvirt getter; ldlen` becomes `call count; nop`; how
        /// many there were. `count` is static, takes the object, returns int.
        public static int Replace(List<CodeInstruction> code, MethodInfo getter, MethodInfo count)
        {
            int found = 0;
            for (int i = 0; i + 1 < code.Count; i++)
            {
                if (code[i].opcode != OpCodes.Callvirt && code[i].opcode != OpCodes.Call) continue;
                if (!Equals(code[i].operand, getter) || code[i + 1].opcode != OpCodes.Ldlen) continue;
                // Labels stay on the instructions.
                code[i].opcode = OpCodes.Call;
                code[i].operand = count;
                code[i + 1].opcode = OpCodes.Nop;
                found++;
            }
            return found;
        }
    }
}
