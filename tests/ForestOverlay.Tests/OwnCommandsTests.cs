using System;
using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The command line's own names and keys, and their file (T-1442).
    public class OwnCommandsTests
    {
        [Fact]
        public void TheFileComesBackAsItWas()
        {
            OwnCommands o = new OwnCommands();
            OwnCommands.Put(o.Names, "kit", "give rope 2; give \"plane axe\"");
            OwnCommands.Put(o.Keys, "LeftShift + F6", "spot \"Lab skip\"; restart");
            OwnCommands.Put(o.Keys, "F7", "kit");
            string text = o.Format();
            Assert.Contains("\nalias kit give rope 2; give \"plane axe\"\n", text);
            Assert.Contains("\nbind \"LeftShift + F6\" spot \"Lab skip\"; restart\n", text);
            int bad;
            OwnCommands back = OwnCommands.Parse(text.Replace("\n", "\r\n"), out bad);
            Assert.Equal(0, bad);
            Assert.Equal(text, back.Format());
            Assert.Equal("LeftShift + F6", back.Keys[0].Key);
        }

        [Fact]
        public void TwoLinesOnOneKeyAreBothKept()   // Settings > KEYS allows it, both in red
        {
            string text = "bind F6 help\nbind F6 restart\n";
            int bad;
            OwnCommands o = OwnCommands.Parse(text, out bad);
            Assert.Equal(2, o.Keys.Count);
            Assert.EndsWith(text, o.Format());
        }

        [Fact]
        public void ALineItCannotReadIsCountedAndKept()
        {
            int bad;
            OwnCommands o = OwnCommands.Parse("# mine\nalias 2x help\nbind F6\nALIAS kit help\n\n", out bad);
            Assert.Equal(2, bad);
            Assert.Equal("kit", Assert.Single(o.Names).Key);
            string text = o.Format();
            Assert.Contains("# mine\nalias 2x help\nbind F6\n", text);
            Assert.Equal(text, OwnCommands.Parse(text, out bad).Format());
        }

        [Fact]
        public void PuttingReplacesAndDroppingSaysIfItWasThere()
        {
            List<OwnCommands.Pair> l = new List<OwnCommands.Pair>();
            OwnCommands.Put(l, "kit", "help");
            OwnCommands.Put(l, "KIT", "restart");
            Assert.Equal("restart", Assert.Single(l).Line);
            Assert.True(OwnCommands.Drop(l, "Kit"));
            Assert.False(OwnCommands.Drop(l, "Kit"));
        }

        [Theory]
        [InlineData("kit", true)]
        [InlineData("Kit2", true)]
        [InlineData("2kit", false)]
        [InlineData("my kit", false)]
        [InlineData("?", false)]
        [InlineData("", false)]
        public void ANameIsOneWord(string name, bool fine)
        {
            Assert.Equal(fine, OwnCommands.NameFault(name) == null);
        }

        private static readonly KeyWords Keys = new KeyWords(
            new[] { "F6", "Alpha1", "Keypad1", "KeypadPlus", "LeftBracket", "Plus", "LeftShift", "RightShift", "LeftControl", "LeftAlt", "G", "Mouse3" },
            new[] { 287, 49, 257, 270, 91, 43, 304, 303, 306, 308, 103, 326 });

        [Theory]
        [InlineData("f6", 0, 287)]
        [InlineData("1", 0, 49)]            // the digit's key, not the enum's first value
        [InlineData("Alpha1", 0, 49)]
        [InlineData("keypad 1", 0, 257)]
        [InlineData("keypad +", 0, 270)]
        [InlineData("[", 0, 91)]
        [InlineData("shift+g", 304, 103)]
        [InlineData("Shift + G", 304, 103)]
        [InlineData("RightShift+G", 304, 103)]
        [InlineData("ctrl+f6", 306, 287)]
        [InlineData("alt+f6", 308, 287)]
        [InlineData("g+f6", 103, 287)]
        public void AKeyIsReadAsARunnerTypesIt(string text, int held, int key)
        {
            int h, k;
            Assert.True(Keys.TryRead(text, out h, out k));
            Assert.Equal(held, h);
            Assert.Equal(key, k);
        }

        [Theory]
        [InlineData("")]
        [InlineData("f66")]
        [InlineData("shift+")]
        [InlineData("+f6")]
        [InlineData("spot+f6")]
        [InlineData("287")]
        public void NoKey(string text)
        {
            int h, k;
            Assert.False(Keys.TryRead(text, out h, out k));
        }

        [Fact]
        public void ANamedLineRunsAndNeverShadowsACommand()
        {
            List<string> ran = new List<string>();
            CommandDef say = new CommandDef { Name = "say", Args = delegate { return new List<CommandArg> { new CommandArg("word", ArgKind.Word) }; },
                Run = delegate(IList<string> a) { ran.Add(a[0]); return CommandOutcome.Quiet; } };
            Func<CommandReader> make = delegate
            {
                return new CommandReader(new List<CommandDef> { say, new CommandDef { Name = "two", Line = "say a; say b" }, new CommandDef { Name = "say", Line = "two" } }, null);
            };
            Assert.True(CommandRunner.Run("two; say c", make, false, new List<CommandOutcome>()));
            Assert.Equal(new[] { "a", "b", "c" }, ran);
            Assert.Equal(2, make().Commands.Count);
        }

        [Fact]
        public void HelpFromAKeyOpensOnTheCommand()
        {
            CommandDef set = new CommandDef { Name = "set", Does = "Change a setting", Args = delegate { return new List<CommandArg> { new CommandArg("name", ArgKind.Word) }; } };
            CommandSession s = new CommandSession(delegate { return new CommandReader(new List<CommandDef> { set }, null); });
            s.Open();
            s.ShowHelp("set");
            Assert.Single(s.HelpArgs);
            s.ShowHelp("");
            Assert.Empty(s.HelpArgs);
            Assert.Equal(CommandSession.HelpRowsShown, s.Shown);
        }

        [Fact]
        public void ABoundCommandWaitsForTheWindowAndTheReplay()
        {
            Assert.True(HotkeyGate.Restarts("cmd.3"));
            Assert.False(HotkeyGate.WorksWhileOpen("cmd.3"));
            Assert.Equal(KeyPage.Commands, KeyPage.Of("cmd.3", true));
            Assert.Equal(KeyPage.Commands, KeyPage.Of("cmd.3", false));
        }
    }
}
