using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using ForestOverlay.Game;
using HarmonyLib;
using Xunit;

namespace ForestOverlay.Tests
{
    // An array's copy read only for its length (Game/LengthCalls, T-1711),
    // on a routine shaped like the game's CaveMapDrawer.RevealMapRoutine.
    public class LengthCallsTests
    {
        public class Sheet
        {
            public int Colours = 0;
            public int[] colors { get { return new int[Colours]; } }
            public int[] vertices { get { return new int[4]; } }
        }

        public static class Drawer
        {
            public static int[] Kept;

            public static void Step(Sheet s)
            {
                if (s.colors.Length != s.vertices.Length) Kept = new int[s.vertices.Length];
            }

            public static int Uses(Sheet s) { int[] c = s.colors; return c.Length + c[0]; }
        }

        public static int Colours(Sheet s) { return s.Colours; }
        public static int Vertices(Sheet s) { return 4; }

        private static int _found;

        private static IEnumerable<CodeInstruction> Rewrite(IEnumerable<CodeInstruction> code)
        {
            List<CodeInstruction> list = code.ToList();
            _found = LengthCalls.Replace(list, typeof(Sheet).GetProperty("colors").GetGetMethod(), typeof(LengthCallsTests).GetMethod("Colours")) +
                     LengthCalls.Replace(list, typeof(Sheet).GetProperty("vertices").GetGetMethod(), typeof(LengthCallsTests).GetMethod("Vertices"));
            return list;
        }

        [Fact]
        public void TheLengthsAreTheSameAndNothingIsCopied()
        {
            MethodInfo step = typeof(Drawer).GetMethod("Step");
            List<CodeInstruction> list = Rewrite(PatchProcessor.GetOriginalInstructions(step)).ToList();
            Assert.Equal(3, _found);
            Assert.DoesNotContain(list, c => c.operand is MethodInfo m && m.DeclaringType == typeof(Sheet));

            // Each length read is one call on the object, in the same order; no array is left to measure.
            Assert.Equal(new[] { "Colours", "Vertices", "Vertices" },
                         list.Where(c => c.operand is MethodInfo m && m.DeclaringType == typeof(LengthCallsTests)).Select(c => ((MethodInfo)c.operand).Name));
            Assert.DoesNotContain(list, c => c.opcode == OpCodes.Ldlen);
        }

        [Fact]
        public void AnArrayThatIsUsedIsLeftAlone()
        {
            Rewrite(PatchProcessor.GetOriginalInstructions(typeof(Drawer).GetMethod("Uses")));
            Assert.Equal(0, _found);
        }
    }
}
