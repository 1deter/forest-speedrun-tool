using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ForestOverlay.Game;
using Xunit;

namespace ForestOverlay.Tests
{
    // A replay's rain and the watcher's rain collectors (Game/RainHold,
    // T-2150), on a class shaped like the game's RainCollector. The patch
    // itself can't run here (this Harmony crashes .NET 8): which methods it
    // goes on, and what the prefix answers.
    public class RainHoldTests
    {
        public class Collector
        {
            private void Awake() { }
            private void RainCheck() { }
            private void Update() { }
            private void Update(int other) { }
        }

        public class NoCheck { private void Update() { } }
        public class NoFrame { private void RainCheck() { } }

        private static string Found(Type t, params string[] names)
        {
            List<MethodInfo> steps = new List<MethodInfo>();
            string missing = RainHold.Steps(t, steps);
            Assert.Equal(names, steps.Select(m => m.Name));
            Assert.All(steps, m => Assert.Empty(m.GetParameters()));
            return missing;
        }

        [Fact]
        public void BothStepsAreHeldAndNothingElse()
        {
            Assert.Equal("", Found(typeof(Collector), "RainCheck", "Update"));
        }

        [Fact]
        public void SaysWhatItDidNotFind()
        {
            Assert.Equal(" RainCheck Update", Found(null));
            Assert.Equal(" RainCheck", Found(typeof(NoCheck), "Update"));
            Assert.Equal(" Update", Found(typeof(NoFrame), "RainCheck"));
        }

        [Fact]
        public void TheGamesStepsRunButForAReplay()
        {
            Assert.True(RainHold.Goes());
            RainHold.Held = true;
            Assert.False(RainHold.Goes());
            new RainHold().Uninstall();   // the plugin goes away under a replay
            Assert.True(RainHold.Goes());
        }
    }
}
