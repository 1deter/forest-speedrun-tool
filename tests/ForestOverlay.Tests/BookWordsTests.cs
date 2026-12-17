using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0910: the 100% lists name Timmy's drawings and the to-do tasks (mock T-0712-lists).
    public class BookWordsTests
    {
        [Theory]
        [InlineData("_son", "Find Timmy")]
        [InlineData("_camp", "Build a shelter")]
        [InlineData("_food", "Find food")]
        [InlineData("_cave1", "Explore cave 1")]
        [InlineData("_cave3", "Explore cave 3")]
        [InlineData("_cave10", "Explore cave 10")]
        [InlineData("SinkHoleTodoTask", "Explore the sinkhole")]
        [InlineData("PassengersTodoTask", "Find the passengers")]
        [InlineData("FindTimmyTodoTask", "Find Timmy")]
        [InlineData("FindMeganTodoTask", "Find Megan")]
        [InlineData("_megan", "Megan")]
        [InlineData("_cave11", "Cave11")]
        [InlineData("", "Unknown")]
        public void ATodoFieldReadsAsTheTask(string field, string want)
        {
            Assert.Equal(want, BookWords.Todo(field));
        }

        [Fact]
        public void DrawingsAreNamedByTheirId()
        {
            Assert.Equal("3 Cave barricade", BookWords.Drawing(3));
            Assert.Equal("10 Timmy and dad", BookWords.Drawing(10));
            Assert.Equal("Drawing 4", BookWords.Drawing(4));
        }

        [Fact]
        public void AllEightDrawingsListByNameWithTheFoundOnesTicked()
        {
            HundredGroup g = new HundredGroup { Name = "" };
            HundredLayout.FillDrawings(g, new[] { 2, 9, 4 });
            Assert.Equal(9, g.Items.Count);   // eight named + the unnamed id 4
            Assert.Equal("1 Cannibal", g.Items[0].Name);
            Assert.False(g.Items[0].Found);
            Assert.True(g.Items[1].Found);
            Assert.Equal("9 Vault door", g.Items[6].Name);
            Assert.True(g.Items[6].Found);
            Assert.Equal("Drawing 4", g.Items[8].Name);
            for (int i = 0; i < g.Items.Count; i++) Assert.DoesNotContain("?", g.Items[i].Name);
        }

        [Fact]
        public void NothingFoundStillNamesEightRows()
        {
            HundredGroup g = new HundredGroup { Name = "" };
            HundredLayout.FillDrawings(g, new int[0]);
            Assert.Equal(HundredLayout.TimmyDrawingsTotal, g.Items.Count);
        }
    }
}
