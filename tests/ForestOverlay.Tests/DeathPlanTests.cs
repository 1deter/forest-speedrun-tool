using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class DeathPlanTests
    {
        // A loaded game, both extra reload toggles on (the defaults), no
        // spot, practice mode off, no run.
        private static DeathSituation Base()
        {
            DeathSituation s = new DeathSituation();
            s.Kind = DeathCase.Real;
            s.ReloadOnCapture = true;
            s.ReloadInBoss = true;
            s.SlotKnown = true;
            return s;
        }

        private static DeathSituation WithSpot(bool startState, bool full = false)
        {
            DeathSituation s = Base();
            s.HasSpot = true;
            s.SpotName = "Cave 6 drop";
            s.HasStartState = startState;
            s.FullLoad = full;
            return s;
        }

        private static DeathOutcome Out(DeathChoice c, DeathSituation s) { return DeathPlan.Decide(c, s).Outcome; }

        [Theory]
        [InlineData("death", true)]
        [InlineData("reset", true)]
        [InlineData("title screen", true)]
        [InlineData("finished", false)]
        [InlineData("aborted", false)]
        [InlineData("game closed", false)]
        [InlineData(DeathPlan.OtherGameLoaded, false)]   // run mode goes off and stops it (T-2550)
        public void AnOfficialAttemptsDeathOrResetStopsItsClock(string reason, bool stops)
        {
            Assert.Equal(stops, DeathPlan.AttemptEndStopsClock(reason));   // T-1561
        }

        [Theory]   // open, was in a game, loaded, reload on death, run start
        [InlineData(true, true, false, false, false, true)]
        [InlineData(true, true, true, false, false, false)]    // playing
        [InlineData(true, false, false, false, false, false)]  // the attempt's first load
        [InlineData(true, true, false, true, false, false)]    // the same attempt goes on after it
        [InlineData(true, true, false, false, true, false)]
        [InlineData(false, true, false, false, false, false)]
        public void AnotherGamesLoadIsNotTheAttempts(bool open, bool was, bool loaded, bool reload, bool start, bool other)
        {
            Assert.Equal(other, DeathPlan.OtherGameLoading(open, was, loaded, reload, start));   // T-2550
        }

        // ---- the default, and the dropped Automatic ----

        [Fact]
        public void TheDefaultIsTheGamesOwnDeathAndAStoredAutomaticReadsAsIt()
        {
            Assert.Equal(DeathChoice.GameDeath, default(DeathChoice));
            string c;
            Assert.Equal(DeathChoice.GameDeath, DeathPlan.ParseStored("Automatic", out c));
            Assert.Equal("GameDeath", c);
            Assert.Equal(DeathChoice.GameDeath, DeathPlan.ParseStored("automatic", out c));
            Assert.Equal("GameDeath", c);
            Assert.Equal(DeathChoice.GameDeath, DeathPlan.ParseStored("banana", out c));
            Assert.Equal("GameDeath", c);
            Assert.Equal(DeathChoice.GameDeath, DeathPlan.ParseStored(null, out c));
            Assert.Equal(DeathChoice.ReloadSave, DeathPlan.ParseStored(" reloadsave ", out c));
            Assert.Equal("ReloadSave", c);
            Assert.Equal(DeathChoice.RestartSpot, DeathPlan.ParseStored("RestartSpot", out c));
            Assert.Equal(DeathOutcome.GameDeath, Out(DeathChoice.GameDeath, WithSpot(true)));
        }

        [Fact]
        public void ReloadKeepsTheFirstDeathBossAndPermadeathRules()
        {
            DeathSituation s = Base();
            s.Kind = DeathCase.Capture;
            Assert.Equal(DeathOutcome.ReloadSave, Out(DeathChoice.ReloadSave, s));
            s.ReloadOnCapture = false;
            DeathDecision d = DeathPlan.Decide(DeathChoice.ReloadSave, s);
            Assert.Equal(DeathOutcome.GameDeath, d.Outcome);
            Assert.StartsWith("the game's own death: you are captured", d.Text);

            s = Base();
            s.Kind = DeathCase.BossWake;
            s.ReloadInBoss = false;
            Assert.Equal(DeathOutcome.GameDeath, Out(DeathChoice.ReloadSave, s));

            s = Base();
            s.Kind = DeathCase.PermaDeath;
            Assert.Equal(DeathOutcome.GameDeath, Out(DeathChoice.ReloadSave, s));

            s = Base();
            s.SlotKnown = false;
            Assert.Contains("no save slot", DeathPlan.Decide(DeathChoice.ReloadSave, s).Text);
        }

        // T-0554: the Race profile has no practice half - a spot choice is a
        // reload, the boss fight always reloads, the capture follows
        // "Reset on the second death instead of the first".
        [Fact]
        public void RaceReadsSpotChoicesAsAReloadAndAlwaysReloadsInTheBossFight()
        {
            Assert.Equal(DeathChoice.ReloadSave, DeathPlan.InEffect(DeathChoice.RestartSpot, false));
            Assert.Equal(DeathChoice.ReloadSave, DeathPlan.InEffect(DeathChoice.ReviveAtSpot, false));
            Assert.Equal(DeathChoice.ReloadSave, DeathPlan.InEffect(DeathChoice.ReloadSave, false));
            Assert.Equal(DeathChoice.GameDeath, DeathPlan.InEffect(DeathChoice.GameDeath, false));
            // The Practice profile keeps the stored choice.
            Assert.Equal(DeathChoice.RestartSpot, DeathPlan.InEffect(DeathChoice.RestartSpot, true));
            Assert.Equal(DeathChoice.ReviveAtSpot, DeathPlan.InEffect(DeathChoice.ReviveAtSpot, true));

            Assert.True(DeathPlan.ReloadInBoss(false, false));
            Assert.True(DeathPlan.ReloadInBoss(false, true));
            Assert.False(DeathPlan.ReloadInBoss(true, false));
            Assert.True(DeathPlan.ReloadInBoss(true, true));

            // A boss-fight death in Race with the practice toggle stored off: reloads.
            DeathSituation s = Base();
            s.Kind = DeathCase.BossWake;
            s.ReloadInBoss = DeathPlan.ReloadInBoss(false, false);
            Assert.Equal(DeathOutcome.ReloadSave, Out(DeathPlan.InEffect(DeathChoice.RestartSpot, false), s));

            // "Reset on the second death instead of the first" on: the capture stays.
            s = Base();
            s.Kind = DeathCase.Capture;
            s.ReloadOnCapture = false;
            Assert.Equal(DeathOutcome.GameDeath, Out(DeathPlan.InEffect(DeathChoice.ReloadSave, false), s));
        }

        // T-0554: Race's Reset run on death ends the attempt at the death and
        // the load is a new game.
        [Fact]
        public void RaceResetEndsTheAttemptAtTheDeath()
        {
            Assert.True(DeathPlan.EndsAttempt());

            Assert.True(DeathPlan.EndAttemptAtDeath(true, true, true));
            Assert.False(DeathPlan.EndAttemptAtDeath(true, true, false));   // already ended: once
            Assert.False(DeathPlan.EndAttemptAtDeath(true, false, true));   // not an ending reload
            Assert.False(DeathPlan.EndAttemptAtDeath(false, true, true));   // no reload under way

            Assert.True(DeathPlan.AttemptGoesOn(true, false));
            Assert.False(DeathPlan.AttemptGoesOn(true, true));              // Race: the next attempt starts
            Assert.False(DeathPlan.AttemptGoesOn(false, false));            // no run
        }

        // T-0552: GameSetup.Slot 0 is "none" (a run spot's load sets it).
        [Fact]
        public void SlotNoneIsNeverASlotToReload()
        {
            Assert.False(DeathPlan.IsSlot(0));
            Assert.False(DeathPlan.IsSlot(-1));
            Assert.True(DeathPlan.IsSlot(1));
            Assert.True(DeathPlan.IsSlot(5));

            DeathSituation s = Base();
            s.SlotKnown = DeathPlan.IsSlot(0);
            Assert.Equal(DeathOutcome.GameDeath, Out(DeathChoice.ReloadSave, s));
            // A run spot outside a run is still no slot.
            s = WithSpot(true, true);
            s.SlotKnown = false;
            s.RunSpotCurrent = true;
            Assert.Equal(DeathOutcome.GameDeath, Out(DeathChoice.ReloadSave, s));
        }

        // Author 2026-12-03: in a run from a run spot, Reload save on death
        // ends the attempt - the run spot's Restart, a new attempt.
        [Fact]
        public void ReloadInARunFromARunSpotRestartsTheRun()
        {
            DeathSituation s = WithSpot(true, true);
            s.SlotKnown = false;
            s.RunActive = true;
            s.RunSpotCurrent = true;
            DeathDecision d = DeathPlan.Decide(DeathChoice.ReloadSave, s);
            Assert.Equal(DeathOutcome.RestartSpot, d.Outcome);
            Assert.Contains("a new attempt", d.Text);

            // The game's own death stays the game's (no category forces a reload, T-0759).
            Assert.Equal(DeathOutcome.GameDeath, Out(DeathChoice.GameDeath, s));

            // A run from a real slot reloads the slot as before.
            s = WithSpot(true, true);
            s.RunActive = true;
            s.RunSpotCurrent = true;
            Assert.Equal(DeathOutcome.ReloadSave, Out(DeathChoice.ReloadSave, s));
        }

        // Author 2026-12-10 (T-0617): a death in a run restarts the attempt
        // through the run's own start - a new-game run starts the same new
        // game, never a reload of a save.
        [Fact]
        public void ADeathInANewGameRunRestartsThroughItsStart()
        {
            DeathSituation s = Base();
            s.RunActive = true;
            s.RunRestart = "a new game (Normal, Yacht)";
            DeathDecision d = DeathPlan.Decide(DeathChoice.ReloadSave, s);
            Assert.Equal(DeathOutcome.RestartRun, d.Outcome);
            Assert.Contains("starts the next from a new game (Normal, Yacht)", d.Text);

            // No slot needed, and permadeath restarts too (nothing is reloaded).
            s.SlotKnown = false;
            Assert.Equal(DeathOutcome.RestartRun, Out(DeathChoice.ReloadSave, s));
            s.Kind = DeathCase.PermaDeath;
            Assert.Equal(DeathOutcome.RestartRun, Out(DeathChoice.ReloadSave, s));

            // The second-death option and the boss fight rule are unchanged.
            s = Base(); s.RunActive = true; s.RunRestart = "a new game (Hard, Cliffs)";
            s.Kind = DeathCase.Capture; s.ReloadOnCapture = false;
            Assert.Equal(DeathOutcome.GameDeath, Out(DeathChoice.ReloadSave, s));
            s.Kind = DeathCase.BossWake; s.ReloadInBoss = false;
            Assert.Equal(DeathOutcome.GameDeath, Out(DeathChoice.ReloadSave, s));
            s.ReloadInBoss = DeathPlan.ReloadInBoss(false, false);   // the run file: always
            Assert.Equal(DeathOutcome.RestartRun, Out(DeathChoice.ReloadSave, s));

            // Off: the game's own death.
            s = Base(); s.RunActive = true; s.RunRestart = "a new game (Normal, Yacht)";
            Assert.Equal(DeathOutcome.GameDeath, Out(DeathChoice.GameDeath, s));
        }

        [Fact]
        public void ARunWithNoStartOfItsOwnStillReloadsTheSave()
        {
            // A run with no start of its own (no run spot restart): RunRestart is null.
            DeathSituation s = Base();
            s.RunActive = true;
            Assert.Equal(DeathOutcome.ReloadSave, Out(DeathChoice.ReloadSave, s));
            // Outside a run a leftover name changes nothing.
            s = Base();
            s.RunRestart = "a new game (Normal, Yacht)";
            Assert.Equal(DeathOutcome.ReloadSave, Out(DeathChoice.ReloadSave, s));
        }

        [Fact]
        public void MultiplayerIsNeverTouched()
        {
            DeathSituation s = WithSpot(true);
            s.Kind = DeathCase.Multiplayer;
            foreach (DeathChoice c in new[] { DeathChoice.GameDeath, DeathChoice.ReloadSave, DeathChoice.RestartSpot, DeathChoice.ReviveAtSpot })
                Assert.Equal(DeathOutcome.GameDeath, Out(c, s));
        }

        // ---- explicit choices ----

        [Fact]
        public void ReloadTheSaveIgnoresTheMainToggleAndAnySpot()
        {
            DeathSituation s = WithSpot(true);
            s.PracticeOn = true;
            DeathDecision d = DeathPlan.Decide(DeathChoice.ReloadSave, s);
            Assert.Equal(DeathOutcome.ReloadSave, d.Outcome);
            Assert.EndsWith("you chose Reload the save", d.Text);
        }

        [Fact]
        public void ReloadSpotOnDeathRestoresASpotWithAStartStateAndReloadsTheSaveOtherwise()
        {
            DeathDecision d = DeathPlan.Decide(DeathChoice.RestartSpot, WithSpot(true, true));
            Assert.Equal(DeathOutcome.RestartSpot, d.Outcome);
            Assert.Contains("Full load", DeathPlan.LogText(d));
            Assert.DoesNotContain("load of its", d.Text);   // T-0597: the mechanism is for the log
            Assert.Equal("Full load of its start state", d.Detail);
            Assert.Equal(DeathOutcome.RestartSpot, Out(DeathChoice.RestartSpot, WithSpot(true, false)));

            d = DeathPlan.Decide(DeathChoice.RestartSpot, WithSpot(false));
            Assert.Equal(DeathOutcome.ReloadSave, d.Outcome);
            Assert.Contains("no start state", d.Text);

            Assert.Equal(DeathOutcome.ReloadSave, Out(DeathChoice.RestartSpot, Base()));
        }

        [Fact]
        public void AReloadOnDeathEndsTheAttemptOfARunModeRun()
        {
            Assert.True(DeathPlan.EndAttemptAtDeath(true, DeathPlan.EndsAttempt(), true));
            Assert.False(DeathPlan.AttemptGoesOn(true, DeathPlan.EndsAttempt()));
        }

        // T-0558 (author 2026-12-12): a reload on death, spot or save, ends
        // the practice run timer's open attempt (the save reload here; the spot restore ends it at Restarting (OnRestartStarting), the revive through PlaceAtSpot).
        [Fact]
        public void AReloadOnDeathEndsThePracticeTimersAttempt()
        {
            Assert.True(DeathPlan.SaveReloadEndsPracticeAttempt(true, false, true));
            Assert.False(DeathPlan.SaveReloadEndsPracticeAttempt(true, false, false));   // nothing timed
            Assert.False(DeathPlan.SaveReloadEndsPracticeAttempt(true, true, true));     // an official run mode run: run mode ends it
            Assert.False(DeathPlan.SaveReloadEndsPracticeAttempt(false, false, true));   // the Race profile's timer: not the practice timer
            // A spot's restore ends it at Restarting (OnRestartStarting); the revive by placing the player (RunTimerModule.PlaceAtSpot).
        }

        // A run spot without a start state reloads the save, never a teleport.
        [Fact]
        public void ASpotWithoutAStartStateReloadsTheSaveEvenForARunSpot()
        {
            DeathSituation s = WithSpot(false);
            s.RunSpotCurrent = true;
            DeathDecision d = DeathPlan.Decide(DeathChoice.RestartSpot, s);
            Assert.Equal(DeathOutcome.ReloadSave, d.Outcome);
            Assert.Contains("no start state", d.Text);
        }

        [Fact]
        public void ReviveAtTheSpotNeverRestoresAndSaysSo()
        {
            DeathDecision d = DeathPlan.Decide(DeathChoice.ReviveAtSpot, WithSpot(true));
            Assert.Equal(DeathOutcome.ReviveAtSpot, d.Outcome);
            Assert.Equal("revives you at 'Cave 6 drop' (health back, teleport only, start state not restored) - you chose Revive at the current spot", d.Text);
        }

        [Fact]
        public void ASpotChoiceWithNoSpotSaysWhatHappensInstead()
        {
            DeathSituation s = Base();
            DeathDecision d = DeathPlan.Decide(DeathChoice.RestartSpot, s);
            Assert.Equal(DeathOutcome.ReloadSave, d.Outcome);
            Assert.Equal("reloads the save - no current spot to restart (Go to or save one in Practice)", d.Text);

            d = DeathPlan.Decide(DeathChoice.ReviveAtSpot, s);
            Assert.Equal(DeathOutcome.ReloadSave, d.Outcome);
            Assert.Contains("no current spot to revive at", d.Text);
        }

        [Fact]
        public void TheGamesOwnDeathDoesNothing()
        {
            DeathSituation s = WithSpot(true);
            s.PracticeOn = true;
            DeathDecision d = DeathPlan.Decide(DeathChoice.GameDeath, s);
            Assert.Equal(DeathOutcome.GameDeath, d.Outcome);
            Assert.Equal("the game's own death (dead cam, then the menu) - you chose The game's own death", d.Text);
        }

        // ---- run mode ----

        [Fact]
        public void RunModeLocksTheReviveAndFallsBackToTheReload()
        {
            DeathSituation s = WithSpot(true);
            s.PracticeOn = true;
            s.ReviveLocked = true;
            s.RestartLocked = true;
            s.GoLocked = true;

            Assert.Equal(DeathOutcome.ReloadSave, Out(DeathChoice.RestartSpot, s));
            Assert.Contains("run mode locks restarting", DeathPlan.Decide(DeathChoice.RestartSpot, s).Text);
            Assert.Equal(DeathOutcome.ReloadSave, Out(DeathChoice.ReviveAtSpot, s));
        }

        [Fact]
        public void ACategoryAllowingTheReviveStillNeedsRestartOrGo()
        {
            DeathSituation s = WithSpot(true);
            s.RestartLocked = true;   // not the run's own spot
            Assert.Equal(DeathOutcome.ReloadSave, Out(DeathChoice.RestartSpot, s));
            Assert.Equal(DeathOutcome.ReviveAtSpot, Out(DeathChoice.ReviveAtSpot, s));
            s.GoLocked = true;
            Assert.Equal(DeathOutcome.ReloadSave, Out(DeathChoice.ReviveAtSpot, s));
        }

        [Fact]
        public void NoCategorySetsOrForbidsTheReload()
        {
            // T-0759 (author, 2026-12-13): a run reloads as the runner picked.
            DeathSituation s = Base();
            s.RunActive = true;
            Assert.Equal(DeathOutcome.ReloadSave, Out(DeathChoice.ReloadSave, s));
            Assert.Equal(DeathOutcome.GameDeath, Out(DeathChoice.GameDeath, s));
            Assert.DoesNotContain("category", DeathPlan.Decide(DeathChoice.ReloadSave, s).Text);
        }

        [Fact]
        public void ReloadInPlaceSaysSoExceptInARun()
        {
            DeathSituation s = Base();
            s.ReloadInPlace = true;
            DeathDecision d = DeathPlan.Decide(DeathChoice.ReloadSave, s);
            Assert.Equal("reloads the save (marks practice) - you chose Reload the save", d.Text);
            Assert.Contains("a Quick load of the slot's save, in place", DeathPlan.LogText(d));
            s.RunActive = true;
            d = DeathPlan.Decide(DeathChoice.ReloadSave, s);
            Assert.Equal(DeathOutcome.ReloadSave, d.Outcome);
            Assert.StartsWith("reloads the save (a run never reloads in place) - ", d.Text);
            Assert.Contains("[the game's own load - run mode never reloads in place]", DeathPlan.LogText(d));
        }

        // T-0597: the next-death line names what happens, never how it loads;
        // the load stays in the log's form.
        [Fact]
        public void RunnerTextNamesNoLoadTheLogDoes()
        {
            DeathSituation s = Base();
            s.HasSpot = true; s.HasStartState = true; s.SpotName = "c6 drop"; s.FullLoad = true;
            DeathDecision d = DeathPlan.Decide(DeathChoice.RestartSpot, s);
            Assert.Equal(DeathOutcome.RestartSpot, d.Outcome);
            Assert.Equal("restarts 'c6 drop' - you chose Reload spot on death", d.Text);
            Assert.DoesNotContain("load of", d.Text);
            Assert.Equal(d.Text + " [Full load of its start state]", DeathPlan.LogText(d));
            s.FullLoad = false;
            Assert.Contains("[Quick load of its start state]", DeathPlan.LogText(DeathPlan.Decide(DeathChoice.RestartSpot, s)));
            Assert.Equal(DeathPlan.Decide(DeathChoice.GameDeath, s).Text, DeathPlan.LogText(DeathPlan.Decide(DeathChoice.GameDeath, s)));
        }

        // Slot 1's case (2026-10-04): saved in the lab, reloaded in the lab.
        private static InPlaceCheck InLab()
        {
            InPlaceCheck c = new InPlaceCheck();
            c.SlotRead = true;
            c.FlagsKnown = true;
            c.SaveInEndgame = true;
            c.LiveInEndgame = true;
            c.EndgameLoaded = true;
            return c;
        }

        [Fact]
        public void InPlaceAppliesOnTheSameSideOfTheVaultDoor()
        {
            Assert.Null(DeathPlan.InPlaceRefusal(InLab()));
            InPlaceCheck c = new InPlaceCheck();
            c.SlotRead = true;
            c.FlagsKnown = true;
            Assert.Null(DeathPlan.InPlaceRefusal(c));   // surface save, surface death, no lab loaded
            c.EndgameLoaded = true;
            Assert.Null(DeathPlan.InPlaceRefusal(c));   // a lab left loaded does not matter outside
        }

        [Fact]
        public void InPlaceRefusesTheEndgameOnOneSideOnly()
        {
            // The bridge test: a tp out of the lab, then the lab's save in
            // place - the lab was unloaded and IsInEndgame stayed false.
            InPlaceCheck c = InLab();
            c.LiveInEndgame = false;
            c.EndgameLoaded = false;
            Assert.Contains("the save is in the endgame and you are not", DeathPlan.InPlaceRefusal(c));
            c = InLab();
            c.EndgameLoaded = false;
            Assert.Contains("the lab is not loaded", DeathPlan.InPlaceRefusal(c));
            c = InLab();
            c.SaveInEndgame = false;
            Assert.Contains("you are in the endgame and the save is not", DeathPlan.InPlaceRefusal(c));
        }

        // A Full load of a Hard spot in a Normal slot's game: the slot's save
        // in place would go on in a Hard game.
        [Fact]
        public void InPlaceRefusesASaveOfAnotherDifficultyOrMode()
        {
            InPlaceCheck c = InLab();
            c.SaveMode = "Normal"; c.LiveMode = "Hard"; c.LiveBase = "Hard";
            Assert.Equal("the save is Normal, this game is Hard - the load sets it", DeathPlan.InPlaceRefusal(c));
            c.SaveMode = "Creative"; c.LiveMode = "Peaceful"; c.LiveBase = "Peaceful";
            Assert.Contains("the save is Creative", DeathPlan.InPlaceRefusal(c));
            c.SaveMode = "Peaceful"; c.LiveMode = "Creative";
            Assert.Contains("this game is Creative", DeathPlan.InPlaceRefusal(c));
            // The same one, Creative's Peaceful underneath, or unknown: in place.
            c.SaveMode = "Creative";
            Assert.Null(DeathPlan.InPlaceRefusal(c));
            c.SaveMode = "Normal"; c.LiveMode = "Normal"; c.LiveBase = "Normal";
            Assert.Null(DeathPlan.InPlaceRefusal(c));
            c.SaveMode = "";
            c.LiveMode = "Hard";
            Assert.Null(DeathPlan.InPlaceRefusal(c));
        }

        [Fact]
        public void InPlaceRefusesRunModeFirstThenWhatItCannotRead()
        {
            InPlaceCheck c = InLab();
            c.RunActive = true;
            c.SlotRead = false;
            Assert.Equal("run mode: a run reloads only with the game's own load", DeathPlan.InPlaceRefusal(c));
            c = InLab();
            c.Busy = true;
            Assert.Equal("a savestate action is still running", DeathPlan.InPlaceRefusal(c));
            c = InLab();
            c.SlotRead = false;
            c.ReadError = "the slot has no save";
            Assert.Equal("the slot has no save", DeathPlan.InPlaceRefusal(c));
            c = InLab();
            c.FlagsKnown = false;
            Assert.Contains("could not be read", DeathPlan.InPlaceRefusal(c));
        }

        [Fact]
        public void RunModeReloadFollowsTheSkipSetting()
        {
            Assert.True(DeathPlan.SkipMenu(true, true));
            Assert.False(DeathPlan.SkipMenu(true, false));
            Assert.True(DeathPlan.StartsInGame(true, true, false));
            Assert.False(DeathPlan.StartsInGame(true, false, true));
            Assert.True(DeathPlan.SkipMenu(false, true));
            Assert.True(DeathPlan.StartsInGame(false, false, true));
            Assert.False(DeathPlan.StartsInGame(false, false, false));
        }
    }
}
