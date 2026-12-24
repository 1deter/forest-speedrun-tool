using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ForestOverlay.Game;
using Xunit;

namespace ForestOverlay.Tests
{
    // What stands still under a replay (Game/HeldSteps, T-2150, T-2151), on
    // classes shaped like the game's. The patch itself can't run here (this
    // Harmony crashes .NET 8): which methods it goes on, and what the prefix answers.
    public class HeldStepsTests
    {
        public class RainCollector
        {
            private void Awake() { }
            private void RainCheck() { }
            private void Update() { }
            private void Update(int other) { }
        }

        public class FireDamage { private void Update() { } }
        public class FireDamageTree : FireDamage { }

        private static string Found(Type t, string[] row, params string[] names)
        {
            List<MethodInfo> steps = new List<MethodInfo>();
            string missing = HeldSteps.Steps(t, row, steps);
            Assert.Equal(names, steps.Select(m => m.Name));
            Assert.All(steps, m => Assert.Empty(m.GetParameters()));
            return missing;
        }

        private static string[] Row(string type) { return HeldSteps.All.Single(r => r[0] == type); }

        [Fact]
        public void TheNamedStepsAndNothingElse()
        {
            Assert.Equal("", Found(typeof(RainCollector), Row("RainCollector"), "RainCheck", "Update"));
            Assert.Equal("", Found(typeof(FireDamage), Row("FireDamage"), "Update"));
            Assert.Equal("", Found(typeof(FireDamageTree), Row("FireDamageTree")));   // its base's, held already
        }

        [Fact]
        public void SaysWhatItDidNotFind()
        {
            Assert.Equal(" RainCollector.RainCheck RainCollector.Update", Found(null, Row("RainCollector")));
            Assert.Equal(" RainCollector.RainCheck", Found(typeof(FireDamage), Row("RainCollector"), "Update"));
        }

        [Fact]
        public void TheGamesStepsRunButForAReplay()
        {
            Assert.True(HeldSteps.Goes());
            HeldSteps.Held = true;
            Assert.False(HeldSteps.Goes());
            new HeldSteps().Uninstall();   // the plugin goes away under a replay
            Assert.True(HeldSteps.Goes());
        }
    }
}
