using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // The in-game review's fixes on the run file's Runs tab (T-0545 slice
    // 2, I-0016 .. I-0023): your own run on a board without the site's
    // `you` line, your best only on the board's difficulty, the Compare to
    // words and the way back to your own pick, the singular category count.
    // ------------------------------------------------------------------
    public class RunsTabFixesTests
    {
        private static CategoryRun Run(string attempt, string runner, long ms)
        {
            return new CategoryRun { AttemptId = attempt, RunnerId = runner, TimerMs = ms, Name = runner };
        }

        private static CategoryBoardData Board(CategoryRun you, params CategoryRun[] runs)
        {
            CategoryBoardData d = new CategoryBoardData { You = you };
            d.Runs.AddRange(runs);
            return d;
        }

        // I-0018: Upload off, no `you` line - the runner's own id still finds the run.
        [Fact]
        public void FindYou_SitesLineWins()
        {
            CategoryRun you = Run("a1", "me", 1000);
            Assert.Same(you, RunsBoard.FindYou(Board(you, Run("a2", "me", 900)), "me"));
        }

        [Fact]
        public void FindYou_UploadOff_FastestRunWithMyId()
        {
            CategoryRun slow = Run("a1", "me", 2000), fast = Run("a2", "me", 1500);
            CategoryBoardData d = Board(null, Run("x", "other", 1000), slow, fast);
            Assert.Same(fast, RunsBoard.FindYou(d, "me"));
        }

        [Fact]
        public void FindYou_NoIdOrNoRun_Null()
        {
            CategoryBoardData d = Board(null, Run("x", "other", 1000));
            Assert.Null(RunsBoard.FindYou(d, "me"));
            Assert.Null(RunsBoard.FindYou(d, ""));
            Assert.Null(RunsBoard.FindYou(null, "me"));
        }

        [Fact]
        public void IsOwnRun_ByAttemptOrRunnerId()
        {
            CategoryRun you = Run("a1", "me", 1000);
            Assert.True(RunsBoard.IsOwnRun(you, Run("a1", "", 1000), ""));
            Assert.True(RunsBoard.IsOwnRun(null, Run("a9", "me", 1000), "me"));
            Assert.False(RunsBoard.IsOwnRun(you, Run("a9", "other", 1000), "me"));
            Assert.False(RunsBoard.IsOwnRun(null, Run("a9", "", 1000), ""));
        }

        // I-0019: no other difficulty's best on a board of one difficulty.
        [Fact]
        public void YourSeconds_OnABoard_UsesYourRunThere()
        {
            Assert.Equal(1.5, RunsBoard.YourSeconds(Run("a", "me", 1500), "Hard", 99.0), 6);
        }

        [Fact]
        public void YourSeconds_OneDifficulty_NeverBorrowsTheLocalBest()
        {
            Assert.True(double.IsNaN(RunsBoard.YourSeconds(null, "Hard", 1661.3)));
        }

        [Fact]
        public void YourSeconds_EveryDifficultyBoard_UsesTheLocalBest()
        {
            Assert.Equal(1661.3, RunsBoard.YourSeconds(null, "", 1661.3), 6);
            Assert.True(double.IsNaN(RunsBoard.YourSeconds(null, "", double.NaN)));
        }

        // I-0016 / I-0022: the words, and the way back.
        [Theory]
        [InlineData(Reference.Best, "my best")]
        [InlineData(Reference.Last, "my last")]
        [InlineData(Reference.Average, "my average")]
        [InlineData(Reference.BestSegments, "my best segments")]
        public void CompareName_OwnPicks(Reference kind, string want)
        {
            Assert.Equal(want, RunsBoard.CompareName(kind, null));
        }

        [Fact]
        public void CompareName_Board_IsTheRunnersName()
        {
            Assert.Equal("LIZARD_TTV", RunsBoard.CompareName(Reference.Board, "LIZARD_TTV"));
            Assert.Equal("a board run", RunsBoard.CompareName(Reference.Board, ""));
        }

        [Theory]
        [InlineData(Reference.Best, "VS MY BEST")]
        [InlineData(Reference.Last, "VS MY LAST")]
        [InlineData(Reference.Average, "VS MY AVG")]
        [InlineData(Reference.BestSegments, "VS MY SEGS")]
        public void CompareHead_IsShort(Reference kind, string want)
        {
            Assert.Equal(want, RunsBoard.CompareHead(kind, null));
        }

        [Fact]
        public void RememberOwn_KeepsYourPickAcrossABoardRun()
        {
            Reference mine = RunsBoard.RememberOwn(Reference.Last, Reference.Best);
            Assert.Equal(Reference.Last, mine);
            // while the board run is current the remembered pick stays
            Assert.Equal(Reference.Last, RunsBoard.RememberOwn(Reference.Board, mine));
        }

        // I-0023
        [Theory]
        [InlineData(0, "0 categories")]
        [InlineData(1, "1 category")]
        [InlineData(2, "2 categories")]
        public void CategoryCount_Singular(int n, string want)
        {
            Assert.Equal(want, RunsBoard.CategoryCount(n));
        }

        // The saved Compare to pick: your own four come back, a board run (or junk) never.
        [Theory]
        [InlineData("Best", true, Reference.Best)]
        [InlineData("last", true, Reference.Last)]
        [InlineData(" Average ", true, Reference.Average)]
        [InlineData("BestSegments", true, Reference.BestSegments)]
        [InlineData("Board", false, Reference.Best)]
        [InlineData("Runner", false, Reference.Best)]
        [InlineData("", false, Reference.Best)]
        [InlineData(null, false, Reference.Best)]
        public void ParseOwnKind_KeepsOnlyYourOwnFour(string text, bool ok, Reference want)
        {
            Reference kind;
            Assert.Equal(ok, RunsBoard.ParseOwnKind(text, out kind));
            Assert.Equal(want, kind);
        }
    }
}
