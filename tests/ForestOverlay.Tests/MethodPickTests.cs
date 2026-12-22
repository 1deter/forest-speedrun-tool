using System.Reflection;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class MethodPickTests
    {
        // The game's ItemUtils has the same pair (one effect, or an array).
        private class Effect { }

        private static class Utils
        {
            public static bool Apply(Effect one, bool forward) { return false; }
            public static bool Apply(Effect[] all, bool forward, int times) { return true; }
        }

        private const BindingFlags Stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        [Fact]
        public void PicksTheOverloadWhereAPlainNameIsAmbiguous()
        {
            Assert.Throws<AmbiguousMatchException>(() => typeof(Utils).GetMethod("Apply", Stat));
            MethodInfo m = MethodPick.Find(typeof(Utils), Stat, "Apply", "Effect[]", "Boolean", "Int32");
            Assert.True((bool)m.Invoke(null, new object[] { new Effect[0], false, 1 }));
        }

        [Fact]
        public void AnythingElseIsNull()
        {
            Assert.Null(MethodPick.Find(typeof(Utils), Stat, "Apply", "Effect[]", "Boolean"));
            Assert.Null(MethodPick.Find(typeof(Utils), Stat, "Gone"));
            Assert.Null(MethodPick.Find(null, Stat, "Apply"));
        }
    }
}
