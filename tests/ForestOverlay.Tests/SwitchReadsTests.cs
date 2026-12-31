using System.Collections.Generic;
using System.Reflection;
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

            public void Refresh() { Asked = _all ? 1 : 2; }
            public void Both() { Asked = _all && _count > 0 || !_all ? 3 : 4; }
            public void Sets() { _all = true; Asked = _count; }
        }

        public static bool Off;
        public static bool Own(bool own) { return own && !Off; }

        private static int _found;

        private static IEnumerable<CodeInstruction> Rewrite(IEnumerable<CodeInstruction> code)
        {
            List<CodeInstruction> list = new List<CodeInstruction>(code);
            _found = SwitchReads.Through(list, "_all", typeof(SwitchReadsTests).GetMethod("Own"));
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
        public void AWriteAndOtherFieldsAreLeftAlone()
        {
            Of("Sets");
            Assert.Equal(0, _found);
        }
    }
}
