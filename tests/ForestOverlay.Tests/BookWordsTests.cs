using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0910: the 100% lists word Timmy's drawings and the to-do tasks (mock T-0712-lists).
    // The drawing names are off until read in game (BookWords.DrawingsNamed), so these test the behaviour
    // (fallback, unknown ids, consistent count), not the mock's table.
    public class BookWordsTests
    {
        [Fact]
        public void DrawingNamesAreOffUntilConfirmed()
        {
            Assert.False(BookWords.DrawingsNamed);
            Assert.Equal("Drawing 3", BookWords.Drawing(3));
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

        [Theory]
        [InlineData("FindTimmyTodoTask", "Find Timmy")]
        [InlineData("_son", "Find Timmy")]
        [InlineData("BuildAShelterTodoTask", "Set up camp")]
        [InlineData("_camp", "Set up camp")]
        [InlineData("FindFood", "Find and cook food")]
        [InlineData("Defenses", "Set up defenses")]
        [InlineData("Redman", "Find the red man")]
        [InlineData("ExploreCave3", "Explore wet cave")]
        [InlineData("_cave10", "Explore waterfall cave")]
        [InlineData("FindClimbingAxe", "Find way to climb rock walls")]
        [InlineData("FindRebreather", "Find way to stay underwater longer")]
        [InlineData("SinkHoleTodoTask", "Find a way into the sinkhole")]
        [InlineData("PassengersTodoTask", "Find the missing plane passengers")]
        [InlineData("Megan", "Find a new sacrifice")]
        [InlineData("Sacrifice", "Find live sacrifice")]
        public void ATaskFieldIsMatchedWhole(string field, string words)
        {
            Assert.Equal(words, BookWords.FieldWords(field));
        }

        [Fact]
        public void AFragmentIsNotATaskAndTheSuffixStripIsOrdinal()
        {
            // a name that only contains a fragment is read as words, not taken for a known task
            Assert.Equal("Defense Cache", BookWords.FieldWords("DefenseCache"));
            Assert.Equal("Rebreather Tank", BookWords.FieldWords("RebreatherTank"));
            // the suffix is dropped by an ordinal compare (a Turkish culture's I does not break "TodoTask")
            var old = System.Threading.Thread.CurrentThread.CurrentCulture;
            try
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("tr-TR");
                Assert.Equal("Find Timmy", BookWords.FieldWords("FindTimmyTodoTask"));
                Assert.Equal("Find a way into the sinkhole", BookWords.FieldWords("SinkHoleTodoTask"));
            }
            finally { System.Threading.Thread.CurrentThread.CurrentCulture = old; }
        }
    }
}
