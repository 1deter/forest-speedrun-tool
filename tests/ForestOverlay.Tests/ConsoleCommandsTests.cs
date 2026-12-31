using System;
using System.Collections.Generic;
using System.Linq;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The game's console commands as the command line knows them (T-1443).
    public class ConsoleCommandsTests
    {
        private static readonly Func<string, string[]> Enum = delegate { return new[] { "Fire", "Raft", "Shelter", "Wall" }; };

        [Fact]
        public void EveryCommandIsListedOrLeftOutForAReason()
        {
            List<string> all = ConsoleCommands.Rows.Select(ConsoleCommands.MethodOf).Concat(ConsoleCommands.Never).ToList();
            Assert.Equal(185, all.Count);   // the game's (IL, 2026-12-22)
            Assert.Equal(185, all.Select(ConsoleCommands.NameOf).Distinct().Count());
            Assert.All(ConsoleCommands.Proven, m => Assert.Contains(m, ConsoleCommands.Rows.Select(ConsoleCommands.MethodOf)));
            foreach (string wipes in new[] { "save", "clearsaveslot", "clearallsettings", "resetstatsandachievements" }) Assert.NotNull(ConsoleCommands.Wipes(wipes));
            Assert.Null(ConsoleCommands.Wipes("cavelight"));
            Assert.Contains("_terrainPixelError", ConsoleCommands.Never);   // the game writes its own value over it each frame (T-2204)
        }

        [Fact]
        public void EveryRowReadsAsAnArgument()
        {
            foreach (string row in ConsoleCommands.Rows)
            {
                CommandArg a = ConsoleCommands.ArgOf(row, Enum);
                Assert.Equal(row.IndexOf('|') >= 0, a != null);
                if (a == null) continue;
                Assert.True(a.Name.Length > 0, row);
                if (a.Kind == ArgKind.Pick) Assert.True(a.Values().Count > 0 && a.Values().All(v => v.Text.Length > 0), row);
            }
        }

        [Theory]
        [InlineData("_caveLight|=on off", "cavelight ON", "on")]
        [InlineData("_setShadowLevel|#0-5!", "setshadowlevel 6", null)]
        [InlineData("_setShadowLevel|#0-5!", "setshadowlevel", null)]
        [InlineData("_selectBlueprint|@Some.Type", "selectblueprint raft", "Raft")]
        [InlineData("_goto|?Object name, or x y z", "goto Player Loc 2", "Player Loc 2")]
        [InlineData("_checkDay", "checkday", "")]
        [InlineData("_checkDay", "checkday now", null)]
        public void ALineBecomesTheGamesWords(string row, string line, string arg)
        {
            CommandArg a = ConsoleCommands.ArgOf(row, Enum);
            CommandDef d = new CommandDef { Name = ConsoleCommands.NameOf(ConsoleCommands.MethodOf(row)), Args = delegate { return a == null ? null : new List<CommandArg> { a }; } };
            CommandRead r = new CommandReader(new List<CommandDef> { d }, null).Read(line, 0, false);
            Assert.Equal(arg != null, r.Complete);
            if (arg != null) Assert.Equal(arg, string.Join(",", r.Args));
        }

        [Fact]
        public void OnlyWhatAConsoleThatNeverWokeCanDoIsOffered()
        {
            Assert.Null(ConsoleCommands.Fault("_save", new ConsoleCommands.Facts()));
            Assert.NotNull(ConsoleCommands.Fault("_save", new ConsoleCommands.Facts { Later = true }));
            Assert.Equal("needs _logs", ConsoleCommands.Fault("_save", new ConsoleCommands.Facts { Field = "_logs" }));
            Assert.NotNull(ConsoleCommands.Fault("_save", new ConsoleCommands.Facts { Unread = "x" }));
            Assert.Null(ConsoleCommands.Fault("_caveLight", new ConsoleCommands.Facts { Field = "_light" }));   // seen working
        }

        [Fact]
        public void TheAnswerIsTheFirstLine()
        {
            bool usage;
            Assert.Equal("Day 3", ConsoleCommands.Answer("cavelight", new[] { "$> ", "$> Day 3\nmore", "$> x" }, out usage));
            Assert.False(usage);
            Assert.Equal("usage: cavelight <on|off>", ConsoleCommands.Answer("cavelight", new[] { "$> usage: cavelight <on|off>" }, out usage));
            Assert.True(usage);
            Assert.Equal("", ConsoleCommands.Answer("cavelight", new string[0], out usage));
        }

        [Theory]
        [InlineData("goto", "$> 'Armsy' not found, cancelling goto", true)]
        [InlineData("allowasync", "$> allowAsync <on|off>", true)]
        [InlineData("setskill", "$> setSkill <runTime/lungTime/ath> <amount>", true)]
        [InlineData("scioneyeadaption", "$> Usage: scioneyeadaption <on|off>", true)]
        [InlineData("toggleocclusionculling", "$> Disabled occlusion culling", false)]
        [InlineData("listitems", "$> <b>12 items</b>", false)]
        [InlineData("listitems", "$> 2 items|$> <b>rope</b> | 3|$> not found: 0", false)]
        [InlineData("goto", "$> goto what?|$> usage: goto <name>", true)]
        [InlineData("listitems", "$> 12 items\n", false)]
        public void AnAnswerThatNothingWasDoneIsNotDone(string name, string line, bool not)
        {
            bool refused;
            ConsoleCommands.Answer(name, line.Replace("|$>", "\n$>").Split('\n'), out refused);
            Assert.Equal(not, refused);
        }

        [Theory]
        [InlineData("noon", 0f)]
        [InlineData("18", 90f)]
        [InlineData("0", 180f)]
        [InlineData("24", 180f)]
        [InlineData("6", 271f)]        // not 270: a day would be counted
        [InlineData("5.8", 271f)]
        [InlineData("5", 255f)]
        [InlineData("morning", 300f)]
        [InlineData("evening", 75f)]
        [InlineData("night", 150f)]
        public void AnHourOnTheGamesClock(string when, float degrees)
        {
            Assert.Equal(degrees, ConsoleCommands.Degrees(ConsoleCommands.Hour(when)), 3);
        }

        [Fact]
        public void SpawnsWordsAreTheGames()
        {
            Assert.Contains("armsy", ConsoleCommands.WordsOf("spawnenemy"));
            Assert.Contains("deer", ConsoleCommands.WordsOf("spawnanimal"));
            Assert.Empty(ConsoleCommands.WordsOf("spawnenemy").Intersect(ConsoleCommands.WordsOf("spawnanimal")));
            Assert.Empty(ConsoleCommands.WordsOf("checkday"));
        }
    }
}
