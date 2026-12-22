using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0910: the 100% lists word Timmy's drawings and the to-do tasks (mock T-0712-lists).
    // The drawing names are on since each id was read in game (T-1004).
    public class BookWordsTests
    {
        [Theory]
        [InlineData(1, "1 Cannibal")]
        [InlineData(2, "2 Cave barricade")]
        [InlineData(3, "3 Plane taking off")]
        [InlineData(5, "5 Red man")]
        [InlineData(6, "6 Sinkhole")]
        [InlineData(8, "8 Rebreather")]
        [InlineData(9, "9 Vault door")]
        [InlineData(10, "10 Timmy and dad")]
        public void EachDrawingIsNamedAsReadInGame(int id, string want)
        {
            Assert.Equal(want, BookWords.Drawing(id));
        }

        [Theory]
        [InlineData(4)]
        [InlineData(99)]
        public void AnIdOutsideTheListKeepsTheFallbackEvenWhenNamed(int id)
        {
            Assert.Equal("Drawing " + id, BookWords.Drawing(id, true));
        }

        [Fact]
        public void NamedWordsLeadWithTheId()
        {
            string s = BookWords.Drawing(BookWords.DrawingIds[0], true);
            Assert.StartsWith(BookWords.DrawingIds[0] + " ", s);
            Assert.NotEqual("Drawing " + BookWords.DrawingIds[0], s);
        }

        [Theory]
        [InlineData("timmy", 0, "Find Timmy")]
        [InlineData("camp", 0, "Set up camp")]
        [InlineData("cave", 3, "Explore wet cave")]
        [InlineData("cave", 10, "Explore waterfall cave")]
        [InlineData("sacrifice", 0, "Find live sacrifice")]
        [InlineData("FoundBoar", 0, "Found Boar")]
        [InlineData("cave", 0, "Explore a cave")]
        [InlineData("megan", 0, "Find a new sacrifice")]
        [InlineData("", 0, "Unknown")]
        [InlineData(null, 0, "Unknown")]
        public void ATodoKeyReadsAsWords(string key, int n, string want)
        {
            Assert.Equal(want, BookWords.Todo(key, n));
        }

        [Fact]
        public void NamedDrawingsListEightRowsTickedByFoundIdsAndIgnoreOthers()
        {
            HundredGroup g = new HundredGroup { Name = "" };
            HundredLayout.FillDrawings(g, new[] { 2, 9, 4, 99 }, true);
            Assert.Equal(HundredLayout.TimmyDrawingsTotal, g.Items.Count);
            int found = 0;
            for (int i = 0; i < g.Items.Count; i++) if (g.Items[i].Found) found++;
            Assert.Equal(2, found);   // 4 and 99 are not rows
        }

        [Fact]
        public void UnnamedDrawingsShowFoundIdsThenQuestionMarksToEight()
        {
            HundredGroup g = new HundredGroup { Name = "" };
            HundredLayout.FillDrawings(g, new[] { 9, 10 }, false);
            Assert.Equal(HundredLayout.TimmyDrawingsTotal, g.Items.Count);
            Assert.Equal("Drawing 9", g.Items[0].Name);
            Assert.True(g.Items[1].Found);
            Assert.Equal("Drawing ?", g.Items[2].Name);
            Assert.False(g.Items[2].Found);
        }

        [Fact]
        public void MoreFoundIdsThanEightNeverAddARow()
        {
            HundredGroup g = new HundredGroup { Name = "" };
            HundredLayout.FillDrawings(g, new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }, false);
            Assert.Equal(HundredLayout.TimmyDrawingsTotal, g.Items.Count);
        }

        [Fact]
        public void AnUnmatchedTaskNameIsReadAsWords()
        {
            // the key table is tested above; the field -> key match is Game-side (SurvivalBookReader.TaskWords)
            Assert.Equal("Defense Cache", BookWords.Words("DefenseCache"));
            Assert.Equal("Find Climbing Axe", BookWords.Words("FindClimbingAxe"));
        }
    }
}
