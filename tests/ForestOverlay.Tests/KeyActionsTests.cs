using System.Collections.Generic;
using System.Linq;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    /// The command line's `do` (T-2192): which keys it offers, and their names there.
    public class KeyActionsTests
    {
        private static readonly string[] Offered =
        {
            "run.startNewGame", "run.abort", "run.manualSplit", "run.cycleComparison", "run.showTimer", "run.restartCheckpoint", "run.replayCamera",
            "run.resultsWatch", "run.resultsSrc", "run.resultsWebsite", "run.resultsToggle",
            "timer.free.startStop", "timer.free.reset", "timer.free.split", "timer.free.undoSplit", "ui.toggleAll", "ui.toggleInfo", "paint.undo",
        };

        [Fact]
        public void AKeyThatActsIsOffered()
        {
            foreach (string id in Offered) Assert.True(KeyActions.Offers(id, false), id);
        }

        [Theory]
        [InlineData("paint.paint")]        // held
        [InlineData("collectibles.peek")]
        [InlineData("run.resultsUp")]      // the wheel's
        [InlineData("practice.goToSpot")]  // restart
        [InlineData("practice.saveSpot")]  // savespot
        [InlineData("debug.noclip")]
        [InlineData("tab.settings")]       // open
        [InlineData("panel.main")]
        [InlineData("cmd.1")]              // the runner's own line
        [InlineData("replay.pause")]       // a mode's
        [InlineData("fly.up")]
        [InlineData(null)]
        public void AKeyThatIsHeldOrHasACommandIsNot(string id)
        {
            Assert.False(KeyActions.Offers(id, true));
        }

        [Fact]
        public void ACutKeyIsThereOnlyWithAKey()
        {
            Assert.False(KeyActions.Offers("rec.toggle", false));
            Assert.True(KeyActions.Offers("rec.toggle", true));
        }

        [Fact]
        public void EachNameIsItsOwnAndIsTypedWithoutQuotes()
        {
            List<string> names = Offered.Select(id => KeyActions.Name(id, "x")).ToList();
            Assert.Equal(names.Count, names.Distinct().Count());
            Assert.DoesNotContain("x", names);
            string did = null;
            CommandDef def = new CommandDef
            {
                Name = "do", Args = w => new List<CommandArg> { CommandArg.Words("action", names.ToArray(), null) },
                Run = a => { did = a[0]; return CommandOutcome.Quiet; },
            };
            CommandReader r = new CommandReader(new List<CommandDef> { def }, null);
            foreach (string n in names)
            {
                Assert.True(CommandRunner.Run("do " + n, () => r, true, new List<CommandOutcome>()), n);
                Assert.Equal(n, did);
            }
        }

        [Theory]
        [InlineData("abort", "abort run")]
        [InlineData("next comp", "next comparison")]
        [InlineData("reset", "reset free timer")]
        [InlineData("website", "open run on website")]
        [InlineData("hide hud", "show or hide hud")]
        public void APlainWordFindsIt(string typed, string name)
        {
            List<CommandValue> all = Offered.Select(id => new CommandValue(KeyActions.Name(id, ""), "F9")).ToList();
            CommandRow row = CommandReader.FoundRows("do", false, typed, all, 3)[0];
            Assert.Equal("do \"" + name + "\"", row.Full);
            Assert.Equal("F9", row.Info);
        }

        [Fact]
        public void AnotherKeyGoesByItsDescription()
        {
            Assert.Equal("write dump files", KeyActions.Name("dump.write", "Write dump files"));
            Assert.Equal("answer the current live step with its first button", KeyActions.Name("live.done", "Answer the current live step with its first button (Done)"));
            Assert.Equal("a c", KeyActions.Name("z", "A (b) c"));
            Assert.Equal("", KeyActions.Name("z", null));
        }

        [Fact]
        public void WhatTakesTheScreenClosesTheMenu()
        {
            Assert.True(KeyActions.TakesScreen("run.restartCheckpoint"));
            Assert.False(KeyActions.TakesScreen("run.manualSplit"));
            Assert.False(KeyActions.TakesScreen("run.replayCamera"));   // closes it itself, and only when it starts
        }
    }
}
