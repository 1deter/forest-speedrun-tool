using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0740: the not-valid reason in a runner's few words (code box, PLAY
    // warning box, results panel).
    public class NotValidWordsTests
    {
        // audit r3 I-0263: between attempts the line says what the key does, not RUN MODE.
        [Fact]
        public void BetweenAttemptsTheLineNamesTheKeyAndWhatItDoes()
        {
            Assert.Equal("F7 STARTS A NEW RUN", NotValidWords.NextRun("F7", true));
            Assert.Equal("SHIFT + F7 RESTARTS THE RUN", NotValidWords.NextRun("Shift + F7", false));
            Assert.Equal("", NotValidWords.NextRun("", true));
            // the run file's F7 (new game or run spot) in an official run; the practice file's restart else
            Assert.Equal("run.startNewGame", NotValidWords.NextRunKey(true));
            Assert.Equal("practice.goToSpot", NotValidWords.NextRunKey(false));
        }

        [Fact]
        public void EveryFlagRunModeRaisesHasShortWords()
        {
            Assert.Equal("Game speed changed", NotValidWords.Words(SpeedCheck.FlagText(2f)));
            Assert.Equal("Game clock sped up", NotValidWords.Words(SpeedCheck.ClockFlagText(1.5f, 1f)));
            Assert.Equal("Game clock locked", NotValidWords.Words(SpeedCheck.CaptureRateFlag(30)));
            Assert.Equal("Run speed changed", NotValidWords.Words(SpeedCheck.RunSpeedFlag(60f, 20f)));
            Assert.Equal("Movement changed", NotValidWords.Words(SpeedCheck.MovementFlag(9f, 0f, 0f, 0f, 0f, 0f, -9.81f, 0f, 1f / 60f, false)));
            Assert.Equal("Wrong start save", NotValidWords.Words(RunStartCheck.StartStateFlag("a", "", "b")));
            Assert.Equal("ModAPI loaded", NotValidWords.Words(AttemptFormat.ModApiFlag));
            Assert.Equal("Mods loaded", NotValidWords.Words(ExternalMods.Flag("UltimateCheatmenu")));
            Assert.Equal("Test bridge on", NotValidWords.Words(NotValidWords.BridgeFlag));
            Assert.Equal("Game cheat on", NotValidWords.Words(NotValidWords.CheatFlag("god mode")));
            Assert.Equal("Practice tool used", NotValidWords.Words(NotValidWords.PracticeFlag("teleport")));
            Assert.Equal("", NotValidWords.Words(null));
            // Unknown: its own short form, capital first.
            Assert.Equal("Something odd", NotValidWords.Words("something odd (detail)"));
        }

        [Fact]
        public void TheCodeBoxLineFitsTheBox()
        {
            Assert.Equal("GAME SPEED CHANGED", NotValidWords.Box(SpeedCheck.FlagText(2f), NotValidWords.BoxChars));
            foreach (string f in new[] { SpeedCheck.FlagText(2f), SpeedCheck.ClockFlagText(1.5f, 1f), SpeedCheck.CaptureRateFlag(30),
                                         SpeedCheck.RunSpeedFlag(60f, 20f), AttemptFormat.ModApiFlag, ExternalMods.Flag("A, B"),
                                         NotValidWords.BridgeFlag, NotValidWords.CheatFlag("x"), NotValidWords.PracticeFlag("x"),
                                         "other code changed during the attempt: x", RunStartCheck.StartStateFlag("a", "", "b") })
                Assert.True(NotValidWords.Box(f, NotValidWords.BoxChars).Length <= NotValidWords.BoxChars, f);
            string cut = NotValidWords.Box("a very long reason nobody planned for", NotValidWords.BoxChars);
            Assert.Equal(NotValidWords.BoxChars, cut.Length);
            Assert.EndsWith("..", cut);
            // No run number in the code box (T-0779): nothing while valid, NOT VALID once flagged.
            Assert.Equal("", NotValidWords.Sub(false));
            Assert.Equal("NOT VALID", NotValidWords.Sub(true));
        }

        [Fact]
        public void TheResultsSayWhatAndWhen()
        {
            Assert.Equal("Mods loaded: UltimateCheatmenu", NotValidWords.Detail(ExternalMods.Flag("UltimateCheatmenu")));
            Assert.Equal("Game cheat on: god mode", NotValidWords.Detail(NotValidWords.CheatFlag("god mode")));
            Assert.Equal("Game speed changed", NotValidWords.Detail(SpeedCheck.FlagText(2f)));
            Assert.Equal("FROM THE START", NotValidWords.When(true, 87000));
            Assert.Equal("FROM THE START", NotValidWords.When(false, -1));
            Assert.Equal("AT 1:27", NotValidWords.When(false, 87400));
            Assert.Equal("AT 0:05", NotValidWords.When(false, 5000));
            Assert.Equal("AT 1:02:03", NotValidWords.When(false, 3723000));
        }

        [Fact]
        public void PlayWarnsOfWhatIsKnownBeforeTheRun()
        {
            Assert.Empty(NotValidWords.BeforeRun(false, "", false));
            List<string> f = NotValidWords.BeforeRun(true, "UltimateCheatmenu", true);
            Assert.Equal(3, f.Count);
            Assert.Equal(AttemptFormat.ModApiFlag, f[0]);
            Assert.Equal(ExternalMods.Flag("UltimateCheatmenu"), f[1]);
            // Each has what fixes it.
            foreach (string flag in f) Assert.NotEqual("", NotValidWords.Fix(flag));
            Assert.Equal("", NotValidWords.Fix(SpeedCheck.FlagText(2f)));
        }

        [Fact]
        public void AModTurningUpMidRunSaysSoAndTheGamesCodeIsAReason()
        {
            List<string> r = NotValidWords.Reasons(new[] { ExternalMods.Flag("A"), SpeedCheck.FlagText(2f), ExternalMods.Flag("A, B") });
            Assert.Equal(new[] { "Mods loaded: A", "Game speed changed", "Mods loaded mid-run: A, B" }, r.ToArray());
            Assert.Empty(NotValidWords.Reasons(null));

            // The report's findings: only the game's own code is no flag.
            RunReport rep = new RunReport();
            rep.GameHash = "deadbeef";
            rep.OtherPlugins.Add("X");
            rep.Cheats.Add("god mode");
            List<string> notOk = new List<string>();
            foreach (string f in rep.Findings()) if (f.StartsWith("NOT OK  ")) notOk.Add(f.Substring(8));
            Assert.Equal(new[] { "Game code changed" }, NotValidWords.FromReport(notOk).ToArray());
            Assert.Empty(NotValidWords.FromReport(null));
        }

        [Fact]
        public void PlayWarnsOfACheatThatIsOn()
        {
            List<string> f = NotValidWords.BeforeRun(false, "", false, new[] { "god mode" });
            Assert.Equal(new[] { NotValidWords.CheatFlag("god mode") }, f.ToArray());
            Assert.Equal("Game cheat on: god mode", NotValidWords.Detail(f[0]));
            Assert.NotEqual("", NotValidWords.Fix(f[0]));
        }
    }
}
