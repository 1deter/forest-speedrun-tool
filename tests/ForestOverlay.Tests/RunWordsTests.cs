using System.Collections.Generic;
using System.Linq;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    /// The command line's run <category> [difficulty] [plane spawn] (T-2194).
    public class RunWordsTests
    {
        private static RunCategory Cat(string difficulty) { return new RunCategory { Id = "a", Name = "Any%", Difficulty = difficulty, Start = RunCategory.StartNewGame }; }

        [Fact]
        public void TheListsAreThePages()
        {
            List<CommandValue> d = RunWords.Difficulties(Cat("any"), "Normal");
            Assert.Equal(RunsBoard.Difficulties(Cat("any")).Length, d.Count);
            Assert.Equal("NOW", d.Single(v => v.Text == "Normal").Info);
            Assert.DoesNotContain(d, v => v.Text == "Hard Survival");
            Assert.Empty(RunWords.Difficulties(Cat("normal"), "Normal"));   // one: nothing to pick, as on the page

            List<CommandValue> s = RunWords.Spawns(PlaneSites.All[0].Marker, PlaneSites.All[1].Marker);
            Assert.Equal(PlaneSites.All.Length, s.Count);
            Assert.Equal("NOW", s.Single(v => v.Text == PlaneSites.All[0].Name).Info);
            Assert.Equal("SUGGESTED", s.Single(v => v.Text == PlaneSites.All[1].Name).Info);
        }

        [Fact]
        public void EitherMayBeLeftOutOrComeFirst()
        {
            List<CommandValue> d = RunWords.Difficulties(Cat("any"), "");
            Assert.False(RunWords.SpawnFirst("", d));
            Assert.False(RunWords.SpawnFirst("hard", d));
            Assert.False(RunWords.SpawnFirst("nothing like it", d));
            Assert.True(RunWords.SpawnFirst("Yacht", d));
            Assert.True(RunWords.SpawnFirst("vill", d));
            Assert.True(RunWords.SpawnFirst("", RunWords.Difficulties(Cat("normal"), "")));
        }

        [Fact]
        public void NamesAreReadBack()
        {
            foreach (string all in RunsBoard.Difficulties(Cat("any"))) Assert.Equal(all, RunWords.DifficultyOf(Cat("any"), RunsBoard.DifficultyName(all).ToLowerInvariant()));
            Assert.Null(RunWords.DifficultyOf(Cat("normal"), "hard"));
            foreach (PlaneSites.Site site in PlaneSites.All)
            {
                Assert.Equal(site.Marker, RunWords.MarkerOf(site.Name.ToUpperInvariant()));
                Assert.Null(RunWords.DifficultyOf(Cat("any"), site.Name));
            }
            Assert.Null(RunWords.MarkerOf("hard"));
        }

        [Fact]
        public void ACategoryFromASavedSpotHasNeither()
        {
            Assert.True(RunWords.Picks(Cat("any")));
            Assert.False(RunWords.Picks(new RunCategory { Id = "b", Start = "spot" }));
            Assert.False(RunWords.Picks(null));
        }
    }
}
