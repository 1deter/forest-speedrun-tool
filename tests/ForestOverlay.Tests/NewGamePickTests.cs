using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The Runs tab's new-game picks (T-0539): no default spawn, remembered
    // per category, the difficulty list from the category.
    public class NewGamePickTests
    {
        private static RunCategory Cat(string id, string difficulty)
        {
            return new RunCategory { Id = id, Difficulty = difficulty, Start = RunCategory.StartNewGame };
        }

        [Fact]
        public void NothingStored_NoSpawn_DifficultyDefaultsToNormal()
        {
            string d, s;
            NewGamePick.Get("", Cat("any", "any"), out d, out s);
            Assert.Equal("Normal", d);
            Assert.Equal("", s);
            Assert.Equal(NewGamePick.PickSpawnFirst, NewGamePick.BlockedReason(Cat("any", "any"), d, s));
        }

        [Fact]
        public void Remembered_PerCategory_OthersKept()
        {
            string stored = NewGamePick.Set("", "a", "Hard", "planecrashPos14");
            stored = NewGamePick.Set(stored, "b", "Normal", "planecrashPos2");
            stored = NewGamePick.Set(stored, "a", "HardSurvival", "planecrashPos3");
            string d, s;
            NewGamePick.Get(stored, Cat("a", "hard"), out d, out s);
            Assert.Equal(("HardSurvival", "planecrashPos3"), (d, s));
            NewGamePick.Get(stored, Cat("b", "normal"), out d, out s);
            Assert.Equal(("Normal", "planecrashPos2"), (d, s));
            Assert.Null(NewGamePick.BlockedReason(Cat("b", "normal"), d, s));
        }

        [Fact]
        public void StaleOrForeignValues_FallBack()
        {
            string stored = NewGamePick.Set("", "a", "Peaceful", "planecrashPos99");
            string d, s;
            NewGamePick.Get(stored, Cat("a", "hard"), out d, out s);   // Peaceful is not a Hard category's; the spawn is not a site
            Assert.Equal("Hard", d);
            Assert.Equal("", s);
            Assert.Equal("Peaceful", NewGamePick.Difficulty(Cat("p", "peaceful"), "Hard"));
        }

        [Fact]
        public void ForRestart_TakesTheSitesNewVersion_WhileTheSameStartFits()
        {
            const string head = "[category]\nid = any\nname = Any%\nstart = newgame\n";
            RunCategory played = RunCategory.Parse(head + "version = 1\n")[0];
            System.Collections.Generic.List<RunCategory> now = RunCategory.Parse(
                "[category]\nid = other\nname = Any%\nversion = 9\nstart = newgame\n\n" + head + "version = 2\n");
            Assert.Equal(2, NewGamePick.ForRestart(now, played, "Normal", "planecrashPos1").Version);
            // The new version does not take this difficulty, cannot be read, or the category is gone: the one played.
            Assert.Same(played, NewGamePick.ForRestart(RunCategory.Parse(head + "version = 2\ndifficulty = hard\n"), played, "Normal", "planecrashPos1"));
            Assert.Same(played, NewGamePick.ForRestart(RunCategory.Parse(head + "version = 2\nend = event nope\n"), played, "Normal", "planecrashPos1"));
            Assert.Same(played, NewGamePick.ForRestart(RunCategory.Parse(""), played, "Normal", "planecrashPos1"));
        }

        [Fact]
        public void ACategoryThisVersionCannotRead_IsBlocked_UntilAnUpdate()
        {
            // A newer site names an end event this version does not record
            // (T-0536): the run would end by the wrong rule, so it does not start.
            RunCategory newer = RunCategory.Parse("[category]\nid = shark\nstart = newgame\nclock = control\nend = event shark-eaten\n")[0];
            Assert.Single(newer.Refused);
            Assert.Equal(NewGamePick.NeedsUpdate, NewGamePick.BlockedReason(newer, "Normal", "planecrashPos1"));
            RunCategory oddClock = RunCategory.Parse("[category]\nid = odd\nstart = newgame\nclock = first-jump\n")[0];
            Assert.Equal(NewGamePick.NeedsUpdate, NewGamePick.BlockedReason(oddClock, "Normal", "planecrashPos1"));
            // One it reads starts as before.
            RunCategory ok = RunCategory.Parse("[category]\nid = ok\nstart = newgame\nclock = control\nend = event clothing-30\n")[0];
            Assert.Null(NewGamePick.BlockedReason(ok, "Normal", "planecrashPos1"));
        }

        [Fact]
        public void ByHandCategory_IsBlocked_AndLabelsAreStable()
        {
            Assert.NotNull(NewGamePick.BlockedReason(new RunCategory { Id = "x" }, "Normal", "planecrashPos1"));
            Assert.Equal("Main Village South", NewGamePick.SpawnLabel(0));                  // planecrashPos1
            Assert.Equal("Main Village Southwest", NewGamePick.SpawnLabel(PlaneSites.All.Length - 1));   // planecrashPos9
            Assert.Equal("newgame Normal planecrashPos2", NewGamePick.ChainSpot("Normal", "planecrashPos2"));
        }

        [Theory]
        [InlineData("", "", "", "")]
        [InlineData("Any%", "Any%", "", "")]
        [InlineData("Any% Hard", "Any%", "Hard", "")]
        [InlineData("bathrobe creative planecrashPos2", "bathrobe", "Creative", "planecrashPos2")]
        [InlineData("Any% Yacht Peaceful", "Any%", "Peaceful", "planecrashPos8")]
        [InlineData("100% Main Village South", "100%", "", "planecrashPos1")]
        // the first word peeled from the end (Normal) wins, the second difficulty stays in the name
        [InlineData("Shark% Hard planecrashPos9 Normal", "Shark% Hard", "Normal", "planecrashPos9")]
        [InlineData("Any% Hard Survival", "Any%", "HardSurvival", "")]
        [InlineData("Nothing Like It", "Nothing Like It", "", "")]
        public void BridgeArgs_PeelTheDifficultyAndSpawn_OffTheEnd(string args, string cat, string diff, string spawn)
        {
            string c, d, s;
            NewGamePick.ParseBridgeArgs(args, out c, out d, out s);
            Assert.Equal(cat, c);
            Assert.Equal(diff, d);
            Assert.Equal(spawn, s);
        }

        [Fact]
        public void Creative_IsTheOnlyAndDefaultPick_OfACreativeCategory()
        {
            RunCategory c = new RunCategory { Id = "bathrobe", Creative = "yes", Start = RunCategory.StartNewGame };
            Assert.Equal("Creative", NewGamePick.Difficulty(c, ""));
            Assert.Equal("Creative", NewGamePick.Difficulty(c, "Normal"));
            Assert.Null(NewGamePick.BlockedReason(c, "Creative", "planecrashPos3"));
            Assert.Equal(new[] { "Creative" }, RunsBoard.Difficulties(c));
        }

        [Fact]
        public void DefaultDifficulty_ParsesAndRoundTrips_AndIsRefusedWhenUnknown()
        {
            RunCategory c = RunCategory.Parse("[category]\nid = b\nname = B\ndifficulty default = creative\n")[0];
            Assert.Equal("creative", c.DefaultDifficulty);
            Assert.Contains("difficulty default = creative\n", c.Format());
            Assert.Equal("creative", RunCategory.Parse(c.Format())[0].DefaultDifficulty);
            Assert.DoesNotContain("difficulty default", new RunCategory().Format());
            RunCategory bad = RunCategory.Parse("[category]\nid = b\nname = B\ndifficulty default = easy\n")[0];
            Assert.Equal("", bad.DefaultDifficulty);
            Assert.Single(bad.Refused);
        }

        [Fact]
        public void DefaultDifficulty_IsOfferedFirst_OthersStayAllowed_RememberedPickWins()
        {
            RunCategory c = new RunCategory { Id = "bathrobe", Creative = "any", Start = RunCategory.StartNewGame, DefaultDifficulty = "creative" };
            Assert.Equal("Creative", NewGamePick.Difficulty(c, ""));
            Assert.Equal("Normal", NewGamePick.Difficulty(c, "Normal"));
            string d, s;
            NewGamePick.Get("", c, out d, out s);
            Assert.Equal("Creative", d);
            NewGamePick.Get(NewGamePick.Set("", "bathrobe", "Hard", "planecrashPos3"), c, out d, out s);
            Assert.Equal("Hard", d);
            Assert.Contains("Normal", c.NewGameDifficulties());
            Assert.Null(NewGamePick.BlockedReason(c, "Normal", "planecrashPos3"));
        }

        [Fact]
        public void DefaultDifficulty_NotAllowedByTheCategory_IsIgnored()
        {
            RunCategory c = new RunCategory { Id = "x", Creative = "no", Start = RunCategory.StartNewGame, DefaultDifficulty = "creative" };
            Assert.Equal("Normal", NewGamePick.Difficulty(c, ""));
        }

        [Fact]
        public void Creative_OnNormal_CannotStart()
        {
            RunCategory c = new RunCategory { Id = "x", Creative = "yes", Difficulty = "normal", Start = RunCategory.StartNewGame };
            Assert.Contains("no start can match", NewGamePick.BlockedReason(c, "Normal", "planecrashPos3"));
        }

        [Fact]
        public void Creative_AnyCategory_OffersItAndTheBridgeNamesIt()
        {
            RunCategory c = new RunCategory { Id = "x", Start = RunCategory.StartNewGame };
            Assert.Contains("Creative", RunsBoard.Difficulties(c));
            Assert.Null(NewGamePick.BlockedReason(c, "Creative", "planecrashPos3"));
            string cat, d, s;
            NewGamePick.ParseBridgeArgs("bathrobe Creative planecrashPos3", out cat, out d, out s);
            Assert.Equal("bathrobe", cat);
            Assert.Equal("Creative", d);
            Assert.Equal("planecrashPos3", s);
            Assert.Equal("", RunsBoard.BoardDifficulty(c, "Creative"));
        }
    }
}
