using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0740: the not-valid reason in a runner's few words (code box, PLAY
    // warning box, results panel).
    public class NotValidWordsTests
    {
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
            Assert.Equal("Test bridge on", NotValidWords.Words("the test bridge is on"));
            Assert.Equal("Game cheat on", NotValidWords.Words("a game cheat is on: god mode"));
            Assert.Equal("Practice tool used", NotValidWords.Words("practice action during the run: teleport"));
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
                                         "the test bridge is on", "a game cheat is on: x", "practice action during the run: x",
                                         "other code changed during the attempt: x", RunStartCheck.StartStateFlag("a", "", "b") })
                Assert.True(NotValidWords.Box(f, NotValidWords.BoxChars).Length <= NotValidWords.BoxChars, f);
            string cut = NotValidWords.Box("a very long reason nobody planned for", NotValidWords.BoxChars);
            Assert.Equal(NotValidWords.BoxChars, cut.Length);
            Assert.EndsWith("..", cut);
            Assert.Equal("RUN 3", NotValidWords.Sub(3, false));
            Assert.Equal("RUN 3 - NOT VALID", NotValidWords.Sub(3, true));
        }

        [Fact]
        public void TheResultsSayWhatAndWhen()
        {
            Assert.Equal("Mods loaded: UltimateCheatmenu", NotValidWords.Detail(ExternalMods.Flag("UltimateCheatmenu")));
            Assert.Equal("Game cheat on: god mode", NotValidWords.Detail("a game cheat is on: god mode"));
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
    }
}
