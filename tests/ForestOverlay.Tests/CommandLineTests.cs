using System.Collections.Generic;
using System.Linq;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    /// The typed command line (T-1441): reading a line, the session's keys, running it.
    public class CommandLineTests
    {
        private readonly List<string> _ran = new List<string>();
        private bool _god;

        private static CommandDef Def(string name, List<CommandArg> args, System.Func<IList<string>, CommandOutcome> run)
        {
            return new CommandDef { Name = name, Does = name + " does", Args = args == null ? null : w => args, Run = run };
        }

        private CommandReader Make()
        {
            string[] spots = { "Labskip", "Cave 6 skip", "Sinkhole; deep" };
            string[] items = { "rope", "plane axe", "plank" };
            List<CommandDef> l = new List<CommandDef>
            {
                Def("spot", new List<CommandArg> { CommandArg.Words("spot", spots, null) }, a => { _ran.Add("spot " + a[0]); return CommandOutcome.Quiet; }),
                Def("give", new List<CommandArg> { CommandArg.Words("item", items, null), new CommandArg("count", ArgKind.Number) { Optional = true, Min = 1, Max = 99, Whole = true, Hint = "Blank: 1" } },
                    a => { _ran.Add("give " + string.Join(",", a)); return CommandOutcome.Done("ADDED"); }),
                new CommandDef { Name = "god", Does = "Take no damage", Keywords = "godmode invincible", Args = w => new List<CommandArg> { CommandArg.Switch(_god, true) },
                                 Run = a => { _god = CommandArg.Wanted(a, 0, _god); _ran.Add("god " + _god); return CommandOutcome.Done("GOD"); } },
                Def("fail", null, a => CommandOutcome.Not("NOT DONE", "why")),
                Def("bind", new List<CommandArg> { new CommandArg("key", ArgKind.Word), new CommandArg("command", ArgKind.Line) }, a => { _ran.Add("bind " + a[0] + "=" + a[1]); return CommandOutcome.Quiet; }),
                new CommandDef { Name = "kit", Line = "give rope 2; god on" },
                new CommandDef { Name = "loop", Line = "loop" },
                new CommandDef { Name = "wipe", Wipes = "Empties the slot", Run = a => { _ran.Add("wipe"); return CommandOutcome.Quiet; } },
                Def("move", new List<CommandArg> { new CommandArg("x", ArgKind.Coord), new CommandArg("y", ArgKind.Coord) }, a => { _ran.Add("move " + a[0] + " " + a[1]); return CommandOutcome.Quiet; }),
                Def("help", new List<CommandArg> { new CommandArg("command", ArgKind.Word) { Optional = true } }, a => CommandOutcome.Quiet),
                new CommandDef { Name = "gamecmd", Game = true, Does = "the game's", Run = a => CommandOutcome.Quiet },
            };
            return new CommandReader(l, q => CommandReader.FoundRows("spot", false, q, spots.Select(s => new CommandValue(s, "")).ToList(), 3));
        }

        private CommandSession Open()
        {
            CommandSession s = new CommandSession(Make);
            s.Open();
            return s;
        }

        private static CommandSession Typed(CommandSession s, string text) { foreach (char c in text) s.Type(c.ToString()); return s; }

        private string Hint(CommandSession s) { return string.Concat(s.Hint.Select(h => h.Text)); }

        private bool Run(string line, out List<CommandOutcome> o, bool wipes = false)
        {
            o = new List<CommandOutcome>();
            return CommandRunner.Run(line, Make, wipes, o);
        }

        // --- reading --------------------------------------------------------------------------

        [Fact]
        public void WordsKeepQuotesTogether()
        {
            Assert.Equal(new[] { "give", "plane axe", "2" }, CommandReader.Words("  give \"plane axe\"  2").Select(w => w.Text));
            Assert.Equal(new[] { "give", "plane ax" }, CommandReader.Words("give \"plane ax").Select(w => w.Text));
            Assert.Empty(CommandReader.Words("   "));
        }

        [Fact]
        public void SemicolonsSplitOutsideQuotesAndBindTakesTheRest()
        {
            Assert.Equal(2, CommandReader.Split("god;god").Count);
            Assert.Single(CommandReader.Split("spot \"a; b\""));
            Assert.Equal(2, CommandReader.Split("god; bind F6 god; god").Count);
        }

        [Theory]
        [InlineData("give rope", null)]
        [InlineData("GIVE Rope 5", null)]
        [InlineData("give rop", "No item \u201crop\u201d")]
        [InlineData("give rope 0", "count: 1 to 99")]
        [InlineData("give rope 1.5", "count is a whole number")]
        [InlineData("give rope many", "count is a number")]
        [InlineData("give rope 1 2", "Nothing after count")]
        [InlineData("god maybe", "on or off")]
        [InlineData("nope", "No command \u201cnope\u201d")]
        [InlineData("move ~ ~-2.5", null)]
        [InlineData("move ~x 2", "x is a number, or ~ for here")]
        [InlineData("bind F6 give rop", "No item \u201crop\u201d")]
        public void FaultsSayWhatIsWrong(string line, string fault)
        {
            CommandRead r = Make().ReadLine(line)[0];
            Assert.Equal(fault, r.Faults.Count > 0 ? r.Faults[0].Text : null);
        }

        [Fact]
        public void AFaultMarksItsWord()
        {
            CommandFault f = Make().ReadLine("god; give rop")[1].Faults[0];
            Assert.Equal("rop", "god; give rop".Substring(f.Start, f.End - f.Start));
        }

        [Fact]
        public void HalfAWordIsNoFaultWhileItIsTyped()
        {
            Assert.Empty(Make().ReadLine("give rop", 0, true)[0].Faults);
            Assert.Single(Make().ReadLine("give xyz", 0, true)[0].Faults);
        }

        [Theory]
        [InlineData("rope", "rope", 200f)]
        [InlineData("ro", "rope", 119.6f)]
        [InlineData("axe", "plane axe", 90f)]
        [InlineData("lan", "plane axe", 70f)]
        [InlineData("pln", "plank", 39f)]
        [InlineData("zz", "rope", -1f)]
        public void Scores(string q, string s, float score) { Assert.Equal(score, CommandReader.Score(q, s), 3); }

        [Fact]
        public void PlainWordsFindThingsAndKeywordsFindCommands()
        {
            List<CommandRow> rows = Make().FirstRows("cave");
            Assert.Equal("spot \"Cave 6 skip\"", rows.Single(r => r.Group == RowGroup.Found).Full);
            rows = Make().FirstRows("invinc");
            Assert.Equal("god", rows[0].Label);
            Assert.StartsWith("(invincible)", rows[0].Args);
        }

        [Fact]
        public void TheGamesCommandsComeLast()
        {
            List<CommandRow> rows = Make().FirstRows("");
            Assert.Equal(RowGroup.Game, rows[rows.Count - 1].Group);
            Assert.Equal("spot", rows[0].Label);
        }

        // --- running --------------------------------------------------------------------------

        [Fact]
        public void ALineRunsUntilOneIsNotDone()
        {
            List<CommandOutcome> o;
            Assert.False(Run("give rope 2; fail; god", out o));
            Assert.Equal(new[] { "give rope,2" }, _ran);
            Assert.Equal("NOT DONE", o[1].What);
        }

        [Fact]
        public void ValuesArriveAsTheyAreNamed()
        {
            List<CommandOutcome> o;
            Assert.True(Run("give \"PLANE axe\"", out o));
            Assert.Equal(new[] { "give plane axe" }, _ran);
        }

        [Fact]
        public void EachCommandIsReadWhenItsTurnComes()
        {
            List<CommandOutcome> o;
            Assert.True(Run("god; god", out o));
            Assert.Equal(new[] { "god True", "god False" }, _ran);
        }

        [Fact]
        public void ANamedCommandRunsItsLineAndNeverForever()
        {
            List<CommandOutcome> o;
            Assert.True(Run("kit", out o));
            Assert.Equal(new[] { "give rope,2", "god True" }, _ran);
            Assert.False(Run("loop", out o));
            Assert.Equal("it leads back to itself", o[0].Why);
        }

        [Fact]
        public void AWipeNeedsItsConfirmation()
        {
            List<CommandOutcome> o;
            Assert.False(Run("wipe", out o));
            Assert.Empty(_ran);
            Assert.True(Run("wipe", out o, true));
            Assert.Equal("Empties the slot", CommandRunner.Wipes("god; wipe", Make()));
            Assert.Null(CommandRunner.Wipes("god", Make()));
        }

        // --- the session ----------------------------------------------------------------------

        [Fact]
        public void AnEmptyLineShowsWhatWasRunThenTheCommands()
        {
            CommandSession s = Open();
            Assert.Equal("Command or name", Hint(s));
            Assert.Equal(RowGroup.Command, s.Rows[0].Group);
            s.Ran("god on", true, "GOD");
            Assert.Equal("GOD", Hint(s));
            Assert.Equal("god on", s.Rows[0].Label);
            Assert.Equal(RowGroup.Recent, s.Rows[0].Group);
            Assert.False(s.CanRun);
        }

        [Fact]
        public void AFailedLineIsNotRemembered()
        {
            CommandSession s = Open();
            s.Ran("fail", false, "NOT DONE");
            Assert.Empty(s.History);
            Assert.Equal(HintLook.Red, s.Hint[0].Look);
        }

        [Fact]
        public void TypingPicksAndGhostsTheRestAndTabTakesIt()
        {
            CommandSession s = Typed(Open(), "gi");
            Assert.Equal(0, s.Sel);
            Assert.Equal("ve", s.Ghost);
            s.Accept();
            Assert.Equal("give ", s.Edit.Text);
            Assert.Equal("give <item> [count]", Hint(s));
            Assert.Equal(-1, s.Sel);
            Typed(s, "pl");
            Assert.Equal(new[] { "plank", "plane axe" }, s.Rows.Select(r => r.Label));
            s.Move(1);
            s.Accept();
            Assert.Equal("give \"plane axe\" ", s.Edit.Text);
            Assert.Equal("Blank: 1  \u00b7  1 to 99", s.HintRight);
        }

        [Fact]
        public void EnterTakesThePickedRowThenRunsOrSaysWhatIsMissing()
        {
            CommandSession s = Typed(Open(), "gi");
            Assert.Null(s.Enter());
            Assert.Equal("give ", s.Edit.Text);
            Assert.Equal("give needs <item>", Hint(s));
            Typed(s, "ro");
            Assert.True(s.CanRun);
            Assert.Equal("give rope", s.Enter());
        }

        [Fact]
        public void EnterOnAWrongWordRunsNothing()
        {
            CommandSession s = Typed(Open(), "give rope 100");
            Assert.False(s.CanRun);
            Assert.Null(s.Enter());
            Assert.Equal("count: 1 to 99", Hint(s));
            Assert.Equal("give rope 100", s.Edit.Text);
        }

        [Fact]
        public void AWipeAsksOnceMoreAndOnlyForTheSameLine()
        {
            CommandSession s = Typed(Open(), "wipe");
            Assert.Null(s.Enter());
            Assert.Equal("Empties the slot", Hint(s));
            Assert.Equal("ENTER again", s.HintRight);
            Assert.Equal("wipe", s.Enter());
            s = Typed(Open(), "wipe");
            s.Enter();
            Typed(s, " ");
            Assert.Null(s.Enter());
        }

        [Fact]
        public void AFoundThingRunsAtOnce()
        {
            CommandSession s = Typed(Open(), "labs");
            Assert.Equal(0, s.Sel);
            Assert.Equal("", s.Ghost);
            Assert.Equal("spot Labskip", s.Enter());
        }

        [Fact]
        public void AnEndingSemicolonStillRuns()
        {
            CommandSession s = Typed(Open(), "god on;");
            Assert.True(s.CanRun);
            Assert.Equal("god on;", s.Enter());
            s = Typed(Open(), ";");
            Assert.False(s.CanRun);
            Assert.Null(s.Enter());
        }

        [Fact]
        public void EscapeClearsThenCloses()
        {
            CommandSession s = Typed(Open(), "give");
            Assert.True(s.Escape());
            Assert.Equal("", s.Edit.Text);
            Assert.False(s.Escape());
        }

        [Fact]
        public void TheLastLineIsOfferedInGrey()
        {
            CommandSession s = Open();
            s.Ran("give rope 7", true, "");
            Typed(s, "give rope ");
            Assert.Equal("", s.Ghost);          // an argument is being typed: its own words
            s.Escape();
            Typed(s, "gif");                    // nothing starts like it
            Assert.Equal("", s.Ghost);
        }

        [Fact]
        public void TheWheelMovesTheListAndArrowsWrap()
        {
            CommandSession s = Open();
            int n = s.Rows.Count;
            Assert.True(n > CommandSession.RowsShown);
            s.Wheel(true);
            Assert.Equal(CommandSession.WheelRows, s.First);
            Assert.Equal(-1, s.Sel);
            s.Wheel(false);
            Assert.Equal(0, s.First);
            s.Move(1);
            Assert.Equal(0, s.Sel);
            s.Move(-1);
            Assert.Equal(n - 1, s.Sel);
            Assert.Equal(n - CommandSession.RowsShown, s.First);
            Assert.Equal(0, s.Below);
        }

        [Fact]
        public void HelpListsAllAndOneInFull()
        {
            CommandSession s = Typed(Open(), "help");
            Assert.Null(s.Enter());
            Assert.Equal("", s.Edit.Text);
            Assert.Equal(CommandSession.HelpRowsShown, s.Shown);
            s = Typed(Open(), "help give");
            Assert.Null(s.Enter());
            Assert.Equal("<item>", s.HelpArgs[0].Text);
            Assert.Equal("rope, plane axe, plank", s.HelpArgs[0].Info);
            Assert.Equal(RowGroup.Example, s.Rows[0].Group);
            Assert.True(s.Escape());
            Assert.Empty(s.HelpArgs);
        }

        // --- the text -------------------------------------------------------------------------

        [Fact]
        public void TheTextIsEditedAtTheCaret()
        {
            LineEdit e = new LineEdit();
            e.Insert("give rope");
            e.Left(true);
            Assert.Equal(5, e.Caret);
            e.Insert("a\nb\tc ");
            Assert.Equal("give a b c rope", e.Text);
            e.Backspace(true);
            Assert.Equal("give a b rope", e.Text);
            e.Delete(true);
            Assert.Equal("give a b ", e.Text);
            e.SelectAll();
            e.Insert("x");
            Assert.Equal("x", e.Text);
            Assert.False(e.Delete(false));
            e.SelectAll();
            Assert.True(e.Backspace(false));
            Assert.Equal("", e.Text);
            Assert.False(e.Backspace(false));
        }

        [Fact]
        public void TheTextHasAnEnd()
        {
            LineEdit e = new LineEdit();
            e.Insert(new string('a', LineEdit.Max + 20));
            Assert.Equal(LineEdit.Max, e.Text.Length);
            Assert.False(e.Insert("b"));
        }

        // --- set's names ----------------------------------------------------------------------

        [Fact]
        public void SettingNamesAreTheirLabels()
        {
            Assert.Equal("god mode", SettingNames.Of(SettingsPages.Game, "God mode"));
            Assert.Equal("timer opacity", SettingNames.Of(SettingsPages.EditTimer, "Opacity"));
            Assert.False(SettingNames.Offers(SettingsPages.PracticeEditLeft));
            string[] names = { "size", "size", "fov" };
            Assert.Equal("paint size", SettingNames.Apart(names, 0, "PAINT"));
            Assert.Equal("fov", SettingNames.Apart(names, 2, "PAINT"));
        }
    }
}
