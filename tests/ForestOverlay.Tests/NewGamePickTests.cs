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
        public void ByHandCategory_IsBlocked_AndLabelsAreStable()
        {
            Assert.NotNull(NewGamePick.BlockedReason(new RunCategory { Id = "x" }, "Normal", "planecrashPos1"));
            Assert.Equal("Main Village South", NewGamePick.SpawnLabel(0));                  // planecrashPos1
            Assert.Equal("Main Village Southwest", NewGamePick.SpawnLabel(PlaneSites.All.Length - 1));   // planecrashPos9
            Assert.Equal("newgame Normal planecrashPos2", NewGamePick.ChainSpot("Normal", "planecrashPos2"));
        }
    }
}
