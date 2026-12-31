using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using ForestOverlay.Game;
using HarmonyLib;
using Xunit;

namespace ForestOverlay.Tests
{
    // A setting read as off without being written (Game/SwitchReads, T-2846),
    // on a class shaped as LOD_GroupToggle is described.
    public class SwitchReadsTests
    {
        public class Toggle
        {
            public bool _all;
            public int _count;
            public int Asked;

            public void Both() { Asked = _all && _count > 0 || !_all ? 3 : 4; }
            public void Sets() { _all = true; Asked = _count; }
        }

        public static bool Own(bool own) { return own; }
        public static bool Mine(bool own, object self) { return own && self != null; }

        private static int _found;

        private static IEnumerable<CodeInstruction> Rewrite(IEnumerable<CodeInstruction> code)
        {
            List<CodeInstruction> list = new List<CodeInstruction>(code);
            _found = SwitchReads.Through(list, "_all", typeof(SwitchReadsTests).GetMethod("Own"), false);
            return list;
        }

        private static List<CodeInstruction> Of(string method)
        {
            return new List<CodeInstruction>(Rewrite(PatchProcessor.GetOriginalInstructions(typeof(Toggle).GetMethod(method))));
        }

        [Fact]
        public void EachReadGoesThroughOursRightBehindIt()
        {
            List<CodeInstruction> list = Of("Both");
            Assert.Equal(2, _found);
            for (int i = 0; i < list.Count; i++)
                if (list[i].operand is FieldInfo f && f.Name == "_all") Assert.Equal("Own", ((MethodInfo)list[++i].operand).Name);
        }

        [Fact]
        public void TheObjectGoesAlongWhereItIsAskedFor()
        {
            List<CodeInstruction> list = new List<CodeInstruction>(PatchProcessor.GetOriginalInstructions(typeof(Toggle).GetMethod("Both")));
            Assert.Equal(2, SwitchReads.Through(list, "_all", typeof(SwitchReadsTests).GetMethod("Mine"), true));
            for (int i = 0; i < list.Count; i++)
            {
                if (!(list[i].operand is FieldInfo f) || f.Name != "_all") continue;
                Assert.Equal(OpCodes.Ldarg_0, list[++i].opcode);
                Assert.Equal("Mine", ((MethodInfo)list[++i].operand).Name);
            }
        }

        [Fact]
        public void AWriteAndOtherFieldsAreLeftAlone()
        {
            Of("Sets");
            Assert.Equal(0, _found);
        }
    }
}
