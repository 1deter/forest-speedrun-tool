using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // The run file's Runs tab, its pure part (T-0545 slice 2): times at 3
    // decimals, deltas at the runner's decimals, breakdown rows, the
    // pinned row, the difficulties offered and the board read.
    // ------------------------------------------------------------------
    public class RunsBoardTests
    {
        [Theory]
        [InlineData(1_513_441L, "25:13.441")]
        [InlineData(5_000L, "0:05.000")]
        [InlineData(3_723_004L, "1:02:03.004")]
        [InlineData(-5L, "0:00.000")]
        public void Time_ThreeDecimals(long ms, string want)
        {
            Assert.Equal(want, RunsBoard.Time(ms));
        }

        [Theory]
        [InlineData(-1.234, 2, "-1.23")]
        [InlineData(1.236, 2, "+1.24")]
        [InlineData(62.349, 2, "+1:02.35")]
        [InlineData(-62.349, 0, "-1:02")]
        [InlineData(0.004, 2, "±0.00")]
        [InlineData(-0.0004, 3, "±0.000")]
        [InlineData(0.4, 0, "±0")]
        [InlineData(59.996, 2, "+1:00.00")]   // rounds up into the next minute
        public void Delta_RunnersDecimals(double s, int dec, string want)
        {
            Assert.Equal(want, RunsBoard.Delta(s, dec));
        }

        [Fact]
        public void Delta_UnknownIsEmpty_SignFollowsDecimals()
        {
            Assert.Equal("", RunsBoard.Delta(double.NaN, 2));
            Assert.Equal(0, RunsBoard.Sign(0.004, 2));
            Assert.Equal(-1, RunsBoard.Sign(-0.004, 3));
            Assert.Equal(1, RunsBoard.Sign(0.6, 0));
            Assert.Equal("+0.500", RunsBoard.Delta(0.5, 9));   // decimals clamp to 0-3
        }

        [Fact]
        public void Cumulative_SharedRowsAndTheFinalTime()
        {
            // The board lists the split lines; the final time is always the last row.
            Assert.Equal(new[] { 10.0, 25.5, 40.0 }, RunsBoard.Cumulative(new long[] { 10_000, 25_500 }, 40_000, 3));
            Assert.Equal(new[] { 10.0, 25.5, 40.0 }, RunsBoard.Cumulative(new long[] { 10_000, 25_500, 40_000 }, 40_000, 3));
            double[] unknown = RunsBoard.Cumulative(new long[] { 10_000, -1 }, 40_000, 3);
            Assert.True(double.IsNaN(unknown[1]));
            // Another split count (another route's split points): only the final time.
            double[] other = RunsBoard.Cumulative(new long[] { 1, 2, 3, 4, 5 }, 40_000, 3);
            Assert.True(double.IsNaN(other[0]) && double.IsNaN(other[1]));
            Assert.Equal(40.0, other[2]);
            // A new-game category has no split points yet: the total alone.
            Assert.Equal(new[] { 40.0 }, RunsBoard.Cumulative(new long[0], 40_000, 1));
            Assert.Equal(new[] { 40.0 }, RunsBoard.Cumulative(new long[] { 40_000 }, 40_000, 0));
        }

        [Fact]
        public void PickedRows_AreTheOwnRunsElseTheRunsSplitsAndTotal()
        {
            Assert.Equal(4, RunsBoard.PickedRows(4, new long[] { 1 }, 9));
            Assert.Equal(3, RunsBoard.PickedRows(1, new long[] { 10_000, 25_500 }, 40_000));
            Assert.Equal(1, RunsBoard.PickedRows(1, new long[] { 40_000 }, 40_000));   // its only split is the end
            Assert.Equal(3, RunsBoard.PickedRows(1, new long[] { 10_000, -1 }, 40_000));
            Assert.Equal(1, RunsBoard.PickedRows(0, null, 40_000));
        }

        [Fact]
        public void InRows_AnotherSplitCountGivesTheFinalTimeToTotal()
        {
            // T-2551: own runs without splits beside a run with two.
            double[] c = RunsBoard.InRows(new[] { 42f }, 3);
            Assert.True(double.IsNaN(c[0]) && double.IsNaN(c[1]));
            Assert.Equal(42.0, c[2]);
            Assert.Equal(new[] { 10.0, 42.0 }, RunsBoard.InRows(new[] { 10f, 42f }, 2));
            Assert.True(double.IsNaN(RunsBoard.InRows(new[] { float.NaN, 42f }, 2)[0]));
            Assert.True(double.IsNaN(RunsBoard.InRows(null, 2)[1]));
        }

        [Fact]
        public void Cumulative_FromALocalAttempt()
        {
            Assert.Equal(new[] { 10.0, 40.0 }, RunsBoard.Cumulative(new float[] { 10f, 40f }, 40f, 2));
            Assert.True(double.IsNaN(RunsBoard.Cumulative(new[] { float.NaN }, 40f, 2)[0]));
        }

        [Fact]
        public void Segments_PropagateUnknown()
        {
            double[] s = RunsBoard.Segments(new[] { 10.0, double.NaN, 40.0 });
            Assert.Equal(10.0, s[0]);
            Assert.True(double.IsNaN(s[1]) && double.IsNaN(s[2]));
            Assert.Equal(new[] { 10.0, 15.5, 14.5 }, RunsBoard.Segments(new[] { 10.0, 25.5, 40.0 }));
        }

        [Fact]
        public void Bars_ScaleToTheLargestDelta()
        {
            Assert.Equal(4.0, RunsBoard.BarScale(new[] { -4.0, 2.0, double.NaN }));
            Assert.Equal(1.0, RunsBoard.BarScale(new[] { 0.2 }));
            Assert.Equal(0.5f, RunsBoard.Bar(-2.0, 4.0));
            Assert.Equal(1f, RunsBoard.Bar(9.0, 4.0));
            Assert.Equal(0f, RunsBoard.Bar(double.NaN, 4.0));
        }

        [Theory]
        [InlineData(22, true, 0, 12, true)]     // below the view
        [InlineData(5, true, 0, 12, false)]     // in view
        [InlineData(-1, true, 0, 12, true)]     // not in the 50 loaded
        [InlineData(-1, false, 0, 12, false)]   // no run of yours
        [InlineData(3, true, 10, 22, true)]     // scrolled past it
        public void Pinned_WhenOutOfView(int index, bool have, int first, int last, bool want)
        {
            Assert.Equal(want, RunsBoard.Pinned(index, have, first, last));
        }

        [Fact]
        public void Difficulties_TheCategorysWithoutHardSurvival()
        {
            Assert.Equal(new[] { "Peaceful", "Normal", "Hard", "Creative" }, RunsBoard.Difficulties(new RunCategory { Difficulty = "any" }));
            Assert.Equal(new[] { "Peaceful", "Normal", "Hard" }, RunsBoard.Difficulties(new RunCategory { Difficulty = "any", Creative = "no" }));
            Assert.Equal(new[] { "Hard" }, RunsBoard.Difficulties(new RunCategory { Difficulty = "hard" }));
            Assert.Equal(new[] { "Normal" }, RunsBoard.Difficulties(new RunCategory { Difficulty = "normal" }));
            // One difficulty: the category's whole board; several: the pick's.
            Assert.Equal("", RunsBoard.BoardDifficulty(new RunCategory { Difficulty = "hard" }, "Hard"));
            Assert.Equal("Peaceful", RunsBoard.BoardDifficulty(new RunCategory { Difficulty = "any" }, "Peaceful"));
        }

        // T-0738 (author, 2026-12-13: follow speedrun.com exactly): a category speedrun.com splits
        // by difficulty is seeded one per difficulty (one board each); one it does not split
        // (Any% Bombs, Bathrobe%: src set, any difficulty) is one board whatever is picked;
        // a category with no speedrun.com source stays split by the pick.
        [Fact]
        public void BoardDifficulty_FollowsSpeedrunComsSplit()
        {
            RunCategory normalSeed = new RunCategory { Difficulty = "normal", Source = "xk9jypgd/21g92n6q" };
            Assert.Equal("", RunsBoard.BoardDifficulty(normalSeed, "Normal"));
            RunCategory bombs = new RunCategory { Difficulty = "any", Source = "xk9jypgd/qke8j34q" };
            Assert.Equal("", RunsBoard.BoardDifficulty(bombs, "Normal"));
            Assert.Equal("", RunsBoard.BoardDifficulty(bombs, "Hard"));
            RunCategory bathrobe = new RunCategory { Difficulty = "any", Source = "q25xy8gk" };
            Assert.Equal("", RunsBoard.BoardDifficulty(bathrobe, "Peaceful"));
            RunCategory own = new RunCategory { Difficulty = "any" };
            Assert.Equal("Normal", RunsBoard.BoardDifficulty(own, "Normal"));
            Assert.Equal("Hard", RunsBoard.BoardDifficulty(own, "Hard"));
        }

        [Fact]
        public void Words()
        {
            Assert.Equal("All 214 runs on the website", RunsBoard.LinkText(CategoryBoard.Top, 214));
            Assert.Equal("All these runs on the website", RunsBoard.LinkText(CategoryBoard.Mine, 3));
            Assert.Equal("#23 now, #17 when set", RunsBoard.RankWhenSet(23, 17));
            Assert.Equal("#17 when set", RunsBoard.RankWhenSet(0, 17));
            Assert.Equal("", RunsBoard.VerdictWord("green"));
            Assert.Equal("waiting for a moderator", RunsBoard.VerdictWord("amber"));
            Assert.Equal("Hard Survival", RunsBoard.DifficultyName("HardSurvival"));
        }

        [Fact]
        public void AFailedCheckSaysSoAlsoOnAnEmptyBoard()
        {
            Assert.Equal("CHECK FAILED: no answer from the website.", RunsBoard.CheckFailed("no answer from the website", false));
            Assert.Equal("NO RUNS YET. CHECK FAILED: no answer from the website.", RunsBoard.CheckFailed("no answer from the website", true));
        }

        // T-0867 (audit r3 I-0260): the rows leave room for the CHECK NOW row under the status line.
        [Fact]
        public void TheBoardLeavesRoomForCheckNow()
        {
            // 610 tall: 610 - 153 - 22 = 435 -> 14 rows of 30 (15 without the CHECK NOW row)
            Assert.Equal(14, RunsBoard.MenuRows(610f, 30f, 22f, false));
            Assert.Equal(15, RunsBoard.MenuRows(610f, 30f, 0f, false));
            // the list (rows + 1) and everything under it end inside the column
            int rows = RunsBoard.MenuRows(610f, 30f, 22f, false);
            Assert.True(62f + (rows + 1) * 30f + 1f + 14f + 28f + 18f + 22f <= 610f);
            Assert.Equal(4, RunsBoard.MenuRows(100f, 30f, 22f, true));
        }
    }
}
