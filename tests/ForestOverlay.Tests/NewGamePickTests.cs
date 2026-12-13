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
        [InlineData("Shark% Hard planecrashPos9 Normal", "", "", "")]
        [InlineData("Any% Hard Survival", "Any%", "HardSurvival", "")]
        [InlineData("Nothing Like It", "Nothing Like It", "", "")]
        public void BridgeArgs_PeelTheDifficultyAndSpawn_OffTheEnd(string args, string cat, string diff, string spawn)
        {
            string c, d, s;
            NewGamePick.ParseBridgeArgs(args, out c, out d, out s);
            // "Shark% Hard planecrashPos9 Normal": the first word peeled from the end (Normal) wins, the second difficulty stays in the name
            if (args.StartsWith("Shark%"))
            {
                Assert.Equal("Normal", d);
                Assert.Equal("planecrashPos9", s);
                Assert.Equal("Shark% Hard", c);
                return;
            }
            Assert.Equal(cat, c);
            Assert.Equal(diff, d);
            Assert.Equal(spawn, s);
        }
    }
}
