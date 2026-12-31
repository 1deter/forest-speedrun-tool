using System;
using System.IO;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // Run mode's report (phase 1): plain-words findings a verifier reads,
    // a verdict that is clean only when every check passed.
    // ------------------------------------------------------------------
    public class RunReportTests
    {
        private static RunReport Clean()
        {
            RunReport r = new RunReport();
            r.Attempt = 2;
            r.Started = "Normal";
            r.GameHash = RunReport.KnownGameHashes[0];
            return r;
        }

        [Theory]   // the speedrun.com box's Difficulty row (T-1033)
        [InlineData("hard", "Normal", "", false, "Hard")]          // the category's own wins
        [InlineData("any", "Normal", "", false, "Normal")]
        [InlineData("any", "HardSurvival", "", false, "Hard Survival")]
        [InlineData("any", "Peaceful", "Creative", true, "Creative")]
        [InlineData("any", "Peaceful", "", true, "Creative")]
        [InlineData("any", "", "", false, "")]
        [InlineData("", "Hard", "", false, "Hard")]
        [InlineData("normal, hard", "Normal", "", false, "Normal")]   // either of two: what was played (T-2805)
        public void DifficultyOfARun(string category, string played, string newGame, bool creative, string shown)
        {
            RunReport r = Clean();
            r.Difficulty = played;
            r.NewGameDifficulty = newGame;
            r.Creative = creative;
            Assert.Equal(shown, RunReportFiles.DifficultyWord(category, r));
        }

        [Fact]
        public void NoReportShowsOnlyTheCategorysDifficulty()
        {
            Assert.Equal("Hard", RunReportFiles.DifficultyWord("hard", null));
            Assert.Equal("", RunReportFiles.DifficultyWord("any", null));
        }

        [Fact]
        public void AnAttemptsReportIsFoundByItsId()
        {
            string dir = Path.Combine(Path.GetTempPath(), "fo-reports-" + Guid.NewGuid().ToString("N"));
            long ended = (long)(new DateTime(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc) - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;
            Assert.Null(RunReportFiles.Find(dir, "aaaa", ended));   // no folder yet
            Directory.CreateDirectory(dir);
            try
            {
                Save(dir, "20261219_100000", "aaaa", "Hard");
                Save(dir, "20261220_110000", "aaaabbbb", "Normal");   // an id that only starts the same
                Save(dir, "20261225_110000", "cccc", "Normal");       // started long after the run ended
                Assert.Equal("Hard", RunReportFiles.Find(dir, "aaaa", ended).Difficulty);
                Assert.Equal("Normal", RunReportFiles.Find(dir, "aaaabbbb", ended).Difficulty);
                Assert.Null(RunReportFiles.Find(dir, "cccc", ended));
                Assert.Null(RunReportFiles.Find(dir, "dddd", ended));
                Assert.Null(RunReportFiles.Find(dir, "", ended));
            }
            finally { Directory.Delete(dir, true); }
        }

        private static void Save(string dir, string stamp, string id, string difficulty)
        {
            RunReport r = Clean();
            r.AttemptId = id;
            r.Difficulty = difficulty;
            File.WriteAllText(Path.Combine(dir, "attempt-" + stamp + ".txt"), r.Format());
        }

        [Fact]
        public void KnownGameAndNothingElseIsClean()
        {
            RunReport r = Clean();
            Assert.True(r.Clean);
            Assert.Equal("clean (Steam game, no other mods, no cheats)", r.Summary());
            foreach (string line in r.Findings()) Assert.StartsWith("OK  ", line);
        }

        [Fact]
        public void CreativeSaysItsOwnSwitchesAreOn()   // T-0697
        {
            RunReport r = Clean();
            r.Creative = true;
            Assert.Contains("OK  The game's own cheats are off, apart from the ones Creative mode turns on itself.", r.Findings());
            r.Creative = false;
            Assert.Contains("OK  The game's own cheats are off.", r.Findings());
        }

        [Fact]
        public void CreativeEnemiesIsRecordedNotJudged()   // T-0708
        {
            const string Note = "Note  Enemies were on in Creative (the game's own option).";
            RunReport r = Clean();
            r.Difficulty = "Peaceful";
            r.Creative = true;
            r.CreativeEnemies = "yes";
            Assert.Contains("creativeenemies = yes\n", r.Format());
            Assert.Contains(Note, r.Findings());
            Assert.True(r.Clean);
            Assert.Equal("clean (Steam game, no other mods, no cheats)", r.Summary());
            Assert.Equal("yes", RunReport.Parse(r.Format()).CreativeEnemies);

            r.CreativeEnemies = "no";
            Assert.Contains("creativeenemies = no\n", r.Format());
            Assert.DoesNotContain(Note, r.Findings());
            Assert.Equal("no", RunReport.Parse(r.Format()).CreativeEnemies);

            r.CreativeEnemies = "";   // unread: no line
            Assert.DoesNotContain("creativeenemies", r.Format());

            r.CreativeEnemies = "yes";   // not Creative: no line, no note
            r.Creative = false;
            Assert.DoesNotContain("creativeenemies", r.Format());
            Assert.DoesNotContain(Note, r.Findings());
        }

        [Fact]
        public void HashMatchIgnoresCase()
        {
            Assert.True(RunReport.IsKnownGame(RunReport.KnownGameHashes[0].ToUpperInvariant()));
            Assert.False(RunReport.IsKnownGame(""));
            Assert.False(RunReport.IsKnownGame(null));
        }

        [Fact]
        public void ChangedGameIsNamedInPlainWords()
        {
            RunReport r = Clean();
            r.GameHash = "0123456789abcdef0123";
            Assert.False(r.Clean);
            Assert.Contains("NOT OK  The game's code is not the Steam game's - it was changed or is another version (0123456789ab).", r.Findings());
            Assert.StartsWith("NOT VALID: The game's code is not the Steam game's", r.Summary());
        }

        [Fact]
        public void PendingHashIsNotAVerdict()
        {
            RunReport r = Clean();
            r.GameHash = "";
            Assert.False(r.Clean);
            Assert.Equal("checks pending", r.Summary());
            Assert.Contains("Note  The game's files are still being checked.", r.Findings());
        }

        [Fact]
        public void EachProblemIsItsOwnLine()
        {
            RunReport r = Clean();
            r.OtherPlugins.Add("Megan Helper 1.0 (megan.dll)");
            r.ForeignPatches.Add("BossAttacks.Choose (by someone.megan)");
            r.Cheats.Add("GodMode");
            r.Flags.Add("the test bridge is on");
            var f = r.Findings();
            Assert.Contains("NOT OK  Another mod is loaded: Megan Helper 1.0 (megan.dll).", f);
            Assert.Contains("NOT OK  Another mod changes the game's code: BossAttacks.Choose (by someone.megan).", f);
            Assert.Contains("NOT OK  A game cheat is on: GodMode.", f);
            Assert.Contains("NOT OK  The test bridge is on.", f);
            Assert.DoesNotContain("OK  No other mods loaded.", f);
            Assert.Equal("NOT VALID: Another mod is loaded: Megan Helper 1.0 (megan.dll); Another mod changes the game's code: " +
                         "BossAttacks.Choose (by someone.megan); A game cheat is on: GodMode; The test bridge is on", r.Summary());
        }

        [Fact]
        public void ACheatThatIsAlsoAFlagIsSaidOnce()
        {
            RunReport r = Clean();
            r.Cheats.Add("GodMode");
            r.Flags.Add("a game cheat is on: GodMode");
            int n = 0;
            foreach (string line in r.Findings()) if (line == "NOT OK  A game cheat is on: GodMode.") n++;
            Assert.Equal(1, n);
        }

        [Fact]
        public void PracticeBeforeIsANoteNotAProblem()
        {
            RunReport r = Clean();
            r.PracticeBefore = "savestate restore (in place)";
            Assert.True(r.Clean);
            Assert.Contains("Note  Practice was used before this attempt (savestate restore (in place)); the attempt started clean.", r.Findings());
        }

        [Fact]
        public void FileHasKeysVerdictAndFindings()
        {
            RunReport r = Clean();
            r.OtherPatchers.Add("Cheat.Patcher.dll");
            string text = r.Format();
            Assert.StartsWith("[runreport]\nattempt = 2\nstarted = Normal\n", text);
            Assert.Contains("verdict = not valid\n", text);
            Assert.Contains("otherpatcher = Cheat.Patcher.dll\n", text);
            Assert.Contains("# NOT OK  Another BepInEx patcher is installed: Cheat.Patcher.dll.\n", text);
        }

        [Fact]
        public void ParseReadsFormatBack()
        {
            RunReport r = Clean();
            r.AttemptId = "a-0123456789abcdef";
            r.PluginVersion = "0.24.217";
            r.OtherPlugins.Add("Other 1.0 (other.dll)");
            r.ForeignPatches.Add("PlayerStats.Update (by other.mod)");
            r.Cheats.Add("GodMode");
            r.Flags.Add("the test bridge is on");
            r.PracticeBefore = "Go";
            r.OwnPatchedMethods = 12;
            r.GameHash = "0123456789abcdef";
            r.TypeHashes.Add("PlayerStats 0123456789abcdef");
            r.TypeHashes.Add("TheForest.Utils.LocalPlayer fedcba9876543210");
            RunReport back = RunReport.Parse(r.Format());
            Assert.Equal(r.Format(), back.Format());
            Assert.Equal(r.Findings(), back.Findings());
            Assert.Equal(r.TypeHashes, back.TypeHashes);
        }

        // T-0295: a ModAPI session's flag goes through the report's flag lines.
        [Fact]
        public void ModApiFlagIsAFlagLineReadBack()
        {
            RunReport r = Clean();
            Assert.False(r.ModApi);
            r.Flags.Add(RunReport.ModApiFlag);
            Assert.True(r.ModApi);
            Assert.False(r.Clean);
            string text = r.Format();
            Assert.Contains("flag = ModAPI Detected\n", text);
            Assert.Contains("# NOT OK  ModAPI Detected.\n", text);
            Assert.True(RunReport.Parse(text).ModApi);
        }

        [Fact]
        public void HasModApiIsTheExactFlag()
        {
            Assert.True(RunReport.HasModApi(new[] { "the test bridge is on", "ModAPI Detected" }));
            Assert.False(RunReport.HasModApi(new[] { "practice action during the run: ModAPI Detected" }));
            Assert.False(RunReport.HasModApi(new string[0]));
            Assert.False(RunReport.HasModApi(null));
        }

        [Fact]
        public void LoadedKnownButFileDifferentIsOkWithANote()
        {
            RunReport r = Clean();
            r.GameFileHash = new string('a', 64);
            Assert.True(r.Clean);
            string text = r.Format();
            Assert.Contains("gamefile = " + r.GameFileHash + "\n", text);
            Assert.Contains("# Note  The game's file on disk is not the code that was loaded (aaaaaaaaaaaa).\n", text);
            Assert.Contains("# OK  The game's code is the unmodified Steam game.\n", text);
            RunReport back = RunReport.Parse(text);
            Assert.Equal(r.GameFileHash, back.GameFileHash);
            Assert.Equal("", back.GameFrom);
        }

        [Fact]
        public void LoadedUnknownIsNotOkEvenIfTheFileIsKnown()
        {
            RunReport r = Clean();
            r.GameHash = new string('b', 64);
            r.GameFileHash = RunReport.KnownGameHashes[0];
            Assert.False(r.Clean);
            Assert.StartsWith("NOT OK  The game's code is not the Steam game's", r.Findings()[0]);
        }

        [Fact]
        public void FallbackToTheFileIsANote()
        {
            RunReport r = Clean();
            r.GameFrom = "32-bit game";
            Assert.True(r.Clean);
            string text = r.Format();
            Assert.Contains("gamefrom = 32-bit game\n", text);
            Assert.DoesNotContain("gamefile =", text);
            Assert.Contains("# Note  The game's code was checked from its file, not from memory (32-bit game).\n", text);
            Assert.Equal("32-bit game", RunReport.Parse(text).GameFrom);
        }

        [Fact]
        public void OneLineKeepsAMessageOnOneLine()
        {
            Assert.Equal("a b  c", RunReport.OneLine("a b\r\nc\n"));
            Assert.Equal(120, RunReport.OneLine(new string('x', 500)).Length);
            Assert.Equal("", RunReport.OneLine(null));
            RunReport r = Clean();
            r.GameFrom = RunReport.OneLine("bad\nthing\n[runreport]");
            Assert.Equal("bad thing [runreport]", RunReport.Parse(r.Format()).GameFrom);
        }

        [Fact]
        public void OldReportsHaveNoNotes()
        {
            RunReport r = RunReport.Parse(Clean().Format());
            Assert.Equal("", r.GameFileHash);
            Assert.Equal("", r.GameFrom);
            foreach (string line in r.Findings()) Assert.StartsWith("OK  ", line);
        }

        private static byte[] Head(int lfanew)
        {
            byte[] h = new byte[64];
            h[0] = (byte)'M'; h[1] = (byte)'Z';
            h[60] = (byte)lfanew; h[61] = (byte)(lfanew >> 8); h[62] = (byte)(lfanew >> 16);
            return h;
        }

        [Fact]
        public void LoadedImagePlausibility()
        {
            byte[] pe = { (byte)'P', (byte)'E', 0, 0 };
            long len = 8231936;
            Assert.True(RunReport.PlausibleImage(Head(128), len, pe));
            Assert.False(RunReport.PlausibleImage(Head(128), 1000, pe));
            Assert.False(RunReport.PlausibleImage(Head(128), 300L * 1024 * 1024, pe));
            byte[] noMz = Head(128); noMz[0] = 0;
            Assert.False(RunReport.PlausibleImage(noMz, len, pe));
            Assert.False(RunReport.PlausibleImage(Head(128), len, new byte[] { (byte)'P', (byte)'E', 1, 0 }));
            Assert.False(RunReport.PlausibleImage(Head(0), len, pe));
            Assert.False(RunReport.PlausibleImage(Head(9000000), len, pe));
            Assert.False(RunReport.PlausibleImage(new byte[10], len, pe));
        }

        [Fact]
        public void ParseOfNothingIsPending()
        {
            RunReport r = RunReport.Parse("");
            Assert.Equal("", r.GameHash);
            Assert.Equal("Note  The game's files are still being checked.", r.Findings()[0]);
        }
    }
}
