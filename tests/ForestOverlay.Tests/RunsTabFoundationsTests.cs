using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // The foundations of the run file's Runs tab (T-0545 slice 2, part A):
    // the dropdown's pure part, the window fitting the screen, the
    // suggested spawn, the strip's difficulty, the board run as the
    // comparison and the runner's own numbers.
    // ------------------------------------------------------------------
    public class DropdownMathTests
    {
        private static readonly DropdownItem[] Items =
        {
            DropdownItem.Option("Yacht", "SUGGESTED"),
            DropdownItem.Option("Main Village Southwest"),
            DropdownItem.Group("From the board"),
            DropdownItem.Option("Mia"),
        };

        // Measured widths a caller would pass: text and mark per row.
        private static readonly float[] Text = { 40f, 150f, 90f, 24f };
        private static readonly float[] Mark = { 70f, 0f, 0f, 0f };

        [Fact]
        public void BoxWidth_IsTheLongestOption_NotTheHeader()
        {
            // Yacht + gap + mark = 120 < 150: the long name rules. Headers do not count.
            float w = DropdownMath.BoxWidth(Items, Text, Mark);
            Assert.Equal(150f + DropdownMath.PadX + DropdownMath.CaretW, w);
            float[] wideHeader = { 40f, 150f, 400f, 24f };
            Assert.Equal(w, DropdownMath.BoxWidth(Items, wideHeader, Mark));
        }

        [Fact]
        public void BoxWidth_CountsTheMark()
        {
            float[] text = { 100f, 50f, 10f, 24f };
            float[] mark = { 70f, 0f, 0f, 0f };
            Assert.Equal(100f + DropdownMath.Gap + 70f + DropdownMath.PadX + DropdownMath.CaretW, DropdownMath.BoxWidth(Items, text, mark));
        }

        [Fact]
        public void MenuWidth_FitsAHeaderWiderThanTheBox()
        {
            float box = DropdownMath.BoxWidth(Items, Text, Mark);
            float[] wideHeader = { 40f, 150f, 400f, 24f };
            Assert.Equal(box, DropdownMath.MenuWidth(Items, Text, Mark, box));
            Assert.Equal(400f + DropdownMath.PadX * 2f, DropdownMath.MenuWidth(Items, wideHeader, Mark, box));
        }

        [Fact]
        public void MenuHeight_HeadersAreShorter()
        {
            Assert.Equal(DropdownMath.RowH * 3 + DropdownMath.HeaderH + 2f, DropdownMath.MenuHeight(Items));
        }

        [Fact]
        public void HitRow_FindsTheOptionUnderTheClick_NeverAHeaderOrOutside()
        {
            float left = 100f, top = 50f, w = 200f;
            float row0 = top + 1f + DropdownMath.RowH * 0.5f;
            Assert.Equal(0, DropdownMath.HitRow(Items, left, top, w, left + 10f, row0));
            Assert.Equal(1, DropdownMath.HitRow(Items, left, top, w, left + 10f, row0 + DropdownMath.RowH));
            float header = top + 1f + DropdownMath.RowH * 2f + DropdownMath.HeaderH * 0.5f;
            Assert.Equal(-1, DropdownMath.HitRow(Items, left, top, w, left + 10f, header));
            Assert.Equal(3, DropdownMath.HitRow(Items, left, top, w, left + 10f, header + DropdownMath.HeaderH));
            Assert.Equal(-1, DropdownMath.HitRow(Items, left, top, w, left - 1f, row0));          // left of it
            Assert.Equal(-1, DropdownMath.HitRow(Items, left, top, w, left + w, row0));           // right of it
            Assert.Equal(-1, DropdownMath.HitRow(Items, left, top, w, left + 10f, top - 5f));     // above
            Assert.Equal(-1, DropdownMath.HitRow(Items, left, top, w, left + 10f, top + 1000f));  // below
        }

        [Fact]
        public void RowTop_MatchesHitRow()
        {
            Assert.Equal(1f, DropdownMath.RowTop(Items, 0));
            Assert.Equal(1f + DropdownMath.RowH * 2f + DropdownMath.HeaderH, DropdownMath.RowTop(Items, 3));
        }

        [Fact]
        public void MenuTop_OpensBelow_ThenAbove_ThenAsLowAsItFits()
        {
            // Room below: right under the box (sharing its bottom border).
            Assert.Equal(100f + 24f - 1f, DropdownMath.MenuTop(100f, 24f, 200f, 0f, 500f));
            // No room below, room above: over the box.
            Assert.Equal(400f - 200f + 1f, DropdownMath.MenuTop(400f, 24f, 200f, 0f, 500f));
            // Neither: as low as the view allows, never above its top.
            Assert.Equal(40f, DropdownMath.MenuTop(100f, 24f, 460f, 40f, 500f));
            Assert.Equal(40f, DropdownMath.MenuTop(100f, 24f, 900f, 40f, 500f));
        }

        [Fact]
        public void IndexOf_SkipsHeaders_AnyCase()
        {
            Assert.Equal(3, DropdownMath.IndexOf(Items, "MIA"));
            Assert.Equal(-1, DropdownMath.IndexOf(Items, "From the board"));
            Assert.Equal(-1, DropdownMath.IndexOf(Items, "nobody"));
        }

        [Fact]
        public void Options_CarryTheirMark()
        {
            Assert.Equal("SUGGESTED", Items[0].Mark);
            Assert.Equal("", Items[1].Mark);
            Assert.True(Items[2].Header);
        }
    }

    public class WindowFitTests
    {
        [Fact]
        public void Fit_LeavesAMarginAllRound()
        {
            WinRect r = WindowRects.Fit(1366f, 768f);
            Assert.Equal(WindowRects.FitMargin, r.X);
            Assert.Equal(WindowRects.FitMargin, r.Y);
            Assert.Equal(1366f - WindowRects.FitMargin * 2f, r.W);
            Assert.Equal(768f - WindowRects.FitMargin * 2f, r.H);
        }

        [Fact]
        public void Fit_NeverBelowAUsableMinimum()
        {
            WinRect r = WindowRects.Fit(200f, 150f);
            Assert.True(r.W >= 320f);
            Assert.True(r.H >= 240f);
        }

        [Fact]
        public void SideBySide_OnlyWhenTheBodyIsWideEnough()
        {
            // A 16:9 screen (1366 wide) has room; a 4:3 one (1024) stacks the picked run under the board.
            Assert.True(WindowRects.SideBySide(WindowRects.Fit(1366f, 768f).W - 24f));
            Assert.False(WindowRects.SideBySide(WindowRects.Fit(1024f, 768f).W - 24f));
        }
    }

    public class SuggestedSpawnTests
    {
        private static RunCategory Cat(string difficulty, string spawn)
        {
            return new RunCategory { Id = "any", Difficulty = difficulty, Start = RunCategory.StartNewGame, Spawn = spawn };
        }

        [Fact]
        public void NothingStored_TheCategorysSuggestedSpawn()
        {
            string d, s;
            NewGamePick.Get("", Cat("any", "planecrashPos5"), out d, out s);
            Assert.Equal("planecrashPos5", s);
            Assert.Null(NewGamePick.BlockedReason(Cat("any", "planecrashPos5"), d, s));
        }

        [Fact]
        public void TheRunnersOwnPick_Wins()
        {
            string stored = NewGamePick.Set("", "any", "Normal", "planecrashPos2");
            string d, s;
            NewGamePick.Get(stored, Cat("any", "planecrashPos5"), out d, out s);
            Assert.Equal("planecrashPos2", s);
        }

        [Fact]
        public void NoSuggestionNoPick_StillBlocksOnTheSpawn()
        {
            string d, s;
            NewGamePick.Get("", Cat("any", ""), out d, out s);
            Assert.Equal("", s);
            Assert.Equal(NewGamePick.PickSpawnFirst, NewGamePick.BlockedReason(Cat("any", ""), d, s));
        }

        [Fact]
        public void AStaleSuggestion_IsIgnored()
        {
            string d, s;
            NewGamePick.Get("", Cat("any", "nowhere"), out d, out s);
            Assert.Equal("", s);
        }

        [Fact]
        public void StoredHardSurvival_ReadsAsHardInTheStrip()
        {
            string stored = NewGamePick.Set("", "any", "HardSurvival", "planecrashPos3");
            string d, s;
            NewGamePick.Get(stored, Cat("hard", ""), out d, out s);
            Assert.Equal("Hard", RunsBoard.StripDifficulty(Cat("hard", ""), d));
            Assert.Equal("Hard", RunsBoard.StripDifficulty(Cat("any", ""), "HardSurvival"));
            Assert.Equal("Normal", RunsBoard.StripDifficulty(Cat("any", ""), "Normal"));
            Assert.Equal("Hard", RunsBoard.StripDifficulty(Cat("any", ""), "Hard"));
        }
    }

    public class BoardComparisonTests
    {
        private static CategoryRun Run()
        {
            return new CategoryRun { AttemptId = "a1", Name = "Mia", TimerMs = 100_000, SplitsMs = new long[] { 30_000, 60_000 } };
        }

        [Fact]
        public void Splits_AreSizedToTheRows_TheLastIsTheTotal()
        {
            BoardComparison c = BoardComparison.From("any", Run());
            float[] three = c.Splits(3);
            Assert.Equal(new float[] { 30f, 60f, 100f }, three);
            Assert.Same(three, c.Splits(3));   // cached for the same rows
        }

        [Fact]
        public void ARunWithAnotherSplitCount_KeepsOnlyItsTotal()
        {
            BoardComparison c = BoardComparison.From("any", Run());
            float[] five = c.Splits(5);
            Assert.True(float.IsNaN(five[0]));
            Assert.True(float.IsNaN(five[3]));
            Assert.Equal(100f, five[4]);
            Assert.Equal(new float[] { 100f }, c.Splits(1));   // a new-game category has one row until T-0536
        }

        [Fact]
        public void BelongsToACategory_AndHasAName()
        {
            BoardComparison c = BoardComparison.From("any-normal", Run());
            Assert.Equal("any-normal", c.CategoryId);
            Assert.Equal("Mia", c.Name);
            Assert.Equal("a1", c.AttemptId);
            Assert.Equal("Another runner", new BoardComparison("x", "", "", null, 1000).Name);
            Assert.Null(BoardComparison.From("x", null));
        }
    }

    public class OwnRunDataTests
    {
        private static Attempt Done(float duration, params float[] splits)
        {
            return new Attempt { Completed = true, Duration = duration, Splits = splits };
        }

        [Fact]
        public void NoAttempts_NothingKnown()
        {
            OwnRunData d = OwnRunData.Build(new List<Attempt>());
            Assert.False(d.Any);
            Assert.True(float.IsNaN(d.Best));
            Assert.True(float.IsNaN(d.Last));
            Assert.True(float.IsNaN(d.Average));
            Assert.True(float.IsNaN(d.SumOfBest));
        }

        [Fact]
        public void OneRow_BestLastAverage()
        {
            // No split points yet (T-0536): the total is the one row. Attempts are in time order.
            List<Attempt> a = new List<Attempt> { Done(100f), Done(80f), Done(120f) };
            OwnRunData d = OwnRunData.Build(a);
            Assert.Equal(3, d.Completed);
            Assert.Equal(1, d.Rows);
            Assert.Equal(80f, d.Best);
            Assert.Equal(120f, d.Last);
            Assert.Equal(100f, d.Average, 3);
            Assert.Equal(80f, d.SumOfBest);
        }

        [Fact]
        public void WithSplits_RowsAndBestSegments()
        {
            List<Attempt> a = new List<Attempt>
            {
                Done(100f, 40f, 70f),     // segments 40, 30, 30
                Done(95f, 50f, 60f),      // segments 50, 10, 35
            };
            OwnRunData d = OwnRunData.Build(a);
            Assert.Equal(3, d.Rows);
            Assert.Equal(95f, d.Best);
            Assert.Equal(new float[] { 50f, 60f, 95f }, d.LastSplits);
            // Best segments: 40, 10, 30 -> cumulative 40, 50, 80.
            Assert.Equal(new float[] { 40f, 50f, 80f }, d.BestSegmentSplits);
            Assert.Equal(80f, d.SumOfBest);
        }

        [Fact]
        public void Unfinished_AreIgnored()
        {
            List<Attempt> a = new List<Attempt> { Done(100f), new Attempt { Completed = false, Duration = 10f } };
            OwnRunData d = OwnRunData.Build(a);
            Assert.Equal(1, d.Completed);
            Assert.Equal(100f, d.Best);
        }

        [Fact]
        public void FromStats_IsTheSameAsBuild()
        {
            List<Attempt> a = new List<Attempt> { Done(100f, 40f), Done(90f, 45f) };
            OwnRunData built = OwnRunData.Build(a);
            OwnRunData from = OwnRunData.From(SplitStats.Build(a, 1));
            Assert.Equal(built.Best, from.Best);
            Assert.Equal(built.Last, from.Last);
            Assert.Equal(built.Average, from.Average);
            Assert.Equal(built.Rows, from.Rows);
            Assert.False(OwnRunData.From(null).Any);
        }

        [Fact]
        public void SegmentId_IsTheNewGameSegment()
        {
            Assert.Equal("newgame-any-normal", OwnRunData.SegmentId("any-normal"));
        }
    }
}
