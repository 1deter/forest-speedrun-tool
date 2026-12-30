using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // The timer and the finish screen (T-0742, mock T-0712-timer rev 3c):
    // the row window follows the current split with the last one pinned,
    // the finish screen caps its rows and scrolls, a held arrow repeats,
    // a new profile is lean, and the three colours make the palette.
    // ------------------------------------------------------------------
    public class TimerLayoutTests
    {
        [Fact]
        public void TheFinishScreenWidensToHoldItsColumnsAndANamesRoom()
        {
            // the default two columns at 3 decimals (130 + 110) fit the saved 640
            Assert.Equal(640f, TimerLayout.ResultWidth(640f, 240f, 0f, 30f, 1904f));
            // all five (130 + 110 + 130 + 130 + 150): the names keep their 180 (T-0861)
            Assert.Equal(650f + 180f + 60f, TimerLayout.ResultWidth(640f, 650f, 0f, 30f, 1904f));
            // the scroll bar's room too
            Assert.Equal(650f + 14f + 180f + 60f, TimerLayout.ResultWidth(640f, 650f, 14f, 30f, 1904f));
            // a wider saved width stays
            Assert.Equal(1000f, TimerLayout.ResultWidth(1000f, 650f, 0f, 30f, 1904f));
            // never wider than the screen
            Assert.Equal(800f, TimerLayout.ResultWidth(640f, 650f, 0f, 30f, 800f));
            // no table (one row, no comparison): the saved width
            Assert.Equal(640f, TimerLayout.ResultWidth(640f, 0f, 0f, 30f, 1904f));
        }

        // checker on T-0861: sizing a widened panel must not save the widened width
        [Fact]
        public void SizingAWidenedFinishScreenKeepsTheSavedWidth()
        {
            Assert.Equal(640f, TimerLayout.ResultWidthSaved(640f, 890f, 890f));    // grabbed at the columns' width: 640 stays
            Assert.Equal(950f, TimerLayout.ResultWidthSaved(640f, 950f, 890f));    // dragged wider: kept
            Assert.Equal(700f, TimerLayout.ResultWidthSaved(1000f, 700f, 640f));   // narrowed, two columns
            Assert.Equal(890f, TimerLayout.ResultWidthSaved(1000f, 890f, 890f));   // narrowed to the columns from wider
        }

        [Fact]
        public void SampleNumbersFollowTheDecimalsChoice()
        {
            // T-0836: the Edit HUD finish-screen sample is written with 3 decimals
            Assert.Equal("10:52.31", TimerLayout.SampleDecimals("10:52.310", 2));
            Assert.Equal("10:52.3", TimerLayout.SampleDecimals("10:52.310", 1));
            Assert.Equal("10:52", TimerLayout.SampleDecimals("10:52.310", 0));
            Assert.Equal("10:52.310", TimerLayout.SampleDecimals("10:52.310", 3));
            Assert.Equal("-1.2", TimerLayout.SampleDecimals("-1.200", 1));
            Assert.Equal("1 SAVED", TimerLayout.SampleDecimals("1.200 SAVED", 0));
            Assert.Equal("4 (2 FINISHED)", TimerLayout.SampleDecimals("4 (2 FINISHED)", 2));   // no decimals: as written
            Assert.Equal("38%", TimerLayout.SampleDecimals("38%", 1));
        }

        [Fact]
        public void AttemptsCountStartedRunsWithTheFinishedInBrackets()
        {
            Assert.Equal("0", TimerLayout.AttemptsText(0, 0));
            Assert.Equal("4", TimerLayout.AttemptsText(4, 4));
            Assert.Equal("7 (4 finished)", TimerLayout.AttemptsText(7, 4));
            Assert.Equal("4", TimerLayout.AttemptsText(2, 4));   // never fewer started than finished
        }

        [Fact]
        public void AShortRunShowsEveryRow()
        {
            Assert.Equal(5, TimerLayout.Shown(8, 5));
            Assert.Equal(0, TimerLayout.WindowStart(3, 5, 5));
            for (int k = 0; k < 5; k++) Assert.Equal(k, TimerLayout.RowAt(k, 0, 5, 5));
        }

        [Fact]
        public void TheWindowFollowsTheCurrentSplitWithOneToComeAndTheLastPinned()
        {
            // The mock's 100%: 23 splits, 8 shown, the current one the 6th
            // shown row, one split to come under it, the end last.
            int shown = TimerLayout.Shown(8, 23);
            Assert.Equal(8, shown);
            int start = TimerLayout.WindowStart(10, shown, 23);
            Assert.Equal(5, start);
            Assert.Equal(10, TimerLayout.RowAt(5, start, shown, 23));
            Assert.Equal(11, TimerLayout.RowAt(6, start, shown, 23));
            Assert.Equal(22, TimerLayout.RowAt(7, start, shown, 23));
        }

        [Fact]
        public void TheWindowStopsAtBothEnds()
        {
            Assert.Equal(0, TimerLayout.WindowStart(0, 8, 23));
            Assert.Equal(0, TimerLayout.WindowStart(4, 8, 23));
            // Near the end the free rows run up to the split before the last.
            int start = TimerLayout.WindowStart(21, 8, 23);
            Assert.Equal(15, start);
            Assert.Equal(21, TimerLayout.RowAt(6, start, 8, 23));
            Assert.Equal(22, TimerLayout.RowAt(7, start, 8, 23));
            Assert.Equal(15, TimerLayout.WindowStart(22, 8, 23));
        }

        [Fact]
        public void TwoRowsAreTheCurrentSplitAndTheLast()
        {
            Assert.Equal(2, TimerLayout.Shown(1, 23));
            int start = TimerLayout.WindowStart(7, 2, 23);
            Assert.Equal(7, TimerLayout.RowAt(0, start, 2, 23));
            Assert.Equal(22, TimerLayout.RowAt(1, start, 2, 23));
        }

        [Fact]
        public void TheFinishScreenCapsItsRowsAndScrolls()
        {
            Assert.Equal(5, TimerLayout.ResultRowsShown(5, 10));
            Assert.Equal(0, TimerLayout.MaxScroll(5, 10));
            Assert.Equal(10, TimerLayout.ResultRowsShown(23, 10));
            Assert.Equal(13, TimerLayout.MaxScroll(23, 10));
            Assert.Equal(0, TimerLayout.ClampScroll(-1, 23, 10));
            Assert.Equal(13, TimerLayout.ClampScroll(40, 23, 10));
            Assert.Equal(4, TimerLayout.ClampScroll(4, 23, 10));
            Assert.Equal(0, TimerLayout.ClampScroll(3, 5, 10));
        }

        [Fact]
        public void ThePositionBarShowsWhereTheListIs()
        {
            float top, h;
            TimerLayout.ScrollBar(230f, 5, 10, 0, out top, out h);
            Assert.Equal(0f, h);
            TimerLayout.ScrollBar(230f, 23, 10, 0, out top, out h);
            Assert.Equal(100f, h, 3);
            Assert.Equal(0f, top);
            TimerLayout.ScrollBar(230f, 23, 10, 13, out top, out h);
            Assert.Equal(130f, top, 3);
        }

        [Fact]
        public void AHeldArrowRepeatsAfterADelay()
        {
            HoldRepeat r = new HoldRepeat();
            Assert.Equal(0, r.Step(true, 0.016f));   // the press stepped already
            Assert.Equal(0, r.Step(true, 0.3f));
            Assert.Equal(1, r.Step(true, 0.05f));    // 0.366 s: past 0.35
            Assert.Equal(2, r.Step(true, 0.12f));    // 0.41, 0.47
            Assert.Equal(0, r.Step(false, 0.016f));
            Assert.Equal(0, r.Step(true, 0.2f));     // a new press waits again
        }

        [Fact]
        public void OnlyTheMocksColumnsAreOffered()
        {
            // T-0782: the possible time save column goes (the line of the same name stays);
            // T-0849: the mock's Delta, Split time and Segment time only, the rest kept for after 1.0
            Assert.False(TimerLayout.ColumnOffered(TimerLayout.TimeSaveColumn));
            Assert.Equal(5, TimerLayout.TimeSaveColumn);
            for (int c = 0; c < TimerLayout.ColumnDefaults.Length; c++)
                Assert.Equal(c <= 2, TimerLayout.ColumnOffered(c));
        }

        [Fact]
        public void TheFinishHeadlineKeepsTwoDecimalsAtLeast()
        {
            // T-0859: the real headline and the Edit HUD sample agree
            Assert.Equal(2, TimerLayout.HeadlineDecimals(0));
            Assert.Equal(2, TimerLayout.HeadlineDecimals(1));
            Assert.Equal(2, TimerLayout.HeadlineDecimals(2));
            Assert.Equal(3, TimerLayout.HeadlineDecimals(3));
            Assert.Equal("11:08.49", TimerLayout.SampleDecimals("11:08.497", TimerLayout.HeadlineDecimals(1)));
        }

        [Fact]
        public void WhatTheMockHasNoRowForIsCutButKept()
        {
            // T-0849 (author, 2026-12-17: match the mock, review the rest after 1.0)
            Assert.False(TimerLayout.ClockOnItsOwnOffered);
            Assert.False(TimerLayout.ClockColouredOffered);
            Assert.False(TimerLayout.DeltaDecimalsOffered);
            Assert.False(TimerLayout.ResultLineOffered(TimerLayout.ResultGoldsLine));
            for (int i = 0; i < 4; i++) Assert.True(TimerLayout.ResultLineOffered(i));
        }

        [Fact]
        public void ANewProfileIsLean()
        {
            // The timer: delta and split time, no summary lines, 8 rows, 86% (62% before T-0893).
            Assert.Equal(new[] { true, true, false, false, false, false, false }, TimerLayout.ColumnDefaults);
            Assert.All(TimerLayout.LineDefaults, on => Assert.False(on));
            Assert.Equal(9, TimerLayout.LineDefaults.Length);
            Assert.Equal(8, TimerLayout.DefaultShown);
            Assert.Equal(0.86f, TimerLayout.DefaultOpacity);
            Assert.Equal(0f, TimerLayout.DefaultCompactOpacity);   // compact stays bare until its slider is moved (T-1073)
            // The finish screen: split time and delta; best possible time and attempts; 10 rows.
            Assert.Equal(new[] { true, true, false, false, false }, TimerLayout.ResultColumnDefaults);
            Assert.Equal(new[] { true, true, false, false, false }, TimerLayout.ResultLineDefaults);
            Assert.Equal(10, TimerLayout.DefaultResultRows);
        }

        [Fact]
        public void ALookIsReadByNameAndFallsBackToThePanel()
        {
            Assert.Equal(TimerLook.Compact, TimerLayout.ParseLook("Compact"));
            Assert.Equal(TimerLook.ClockOnly, TimerLayout.ParseLook("clockonly"));
            Assert.Equal(TimerLook.Panel, TimerLayout.ParseLook("nonsense"));
            Assert.Equal(TimerLook.Panel, TimerLayout.ParseLook(null));
        }

        [Fact]
        public void ATransparentProfileBecomesThePanelWithNoBackdrop()
        {
            // T-1073: the slider at 0 is the same look
            HudProfile p = HudProfile.Parse("@Splits.PanelOpacity = 0.86\n@Splits.Look = transparent\n@Splits.PanelRows = 12\n");
            Assert.True(TimerLayout.MoveTransparentLook(p));
            Assert.Equal("Panel", p.Get("Splits.Look"));
            Assert.Equal("0", p.Get("Splits.PanelOpacity"));
            Assert.Equal("12", p.Get("Splits.PanelRows"));
            Assert.False(TimerLayout.MoveTransparentLook(p));   // once

            HudProfile bare = HudProfile.Parse("@Splits.Look = Transparent\n");   // no backdrop stored: not the 86% default
            Assert.True(TimerLayout.MoveTransparentLook(bare));
            Assert.Equal("0", bare.Get("Splits.PanelOpacity"));

            HudProfile compact = HudProfile.Parse("@Splits.PanelOpacity = 0.5\n@Splits.Look = Compact\n");
            Assert.False(TimerLayout.MoveTransparentLook(compact));
            Assert.Equal("0.5", compact.Get("Splits.PanelOpacity"));
            Assert.False(TimerLayout.MoveTransparentLook(new HudProfile()));
        }

        [Fact]
        public void TheThreeColoursMakeThePalette()
        {
            uint[] p = SplitColours.Palette(SplitColours.DefaultAhead, SplitColours.DefaultBehind, SplitColours.DefaultGold);
            Assert.Equal(6, p.Length);
            Assert.Equal(0xFFFFFFFFu, p[(int)SplitColour.None]);
            Assert.Equal(SplitColours.DefaultAhead, p[(int)SplitColour.AheadGaining]);
            Assert.Equal(SplitColours.DefaultBehind, p[(int)SplitColour.BehindLosing]);
            Assert.Equal(SplitColours.DefaultGold, p[(int)SplitColour.Gold]);
            // Half way to white: 0x40 -> 0xA0, 0xD9 -> 0xEC, 0x59 -> 0xAC.
            Assert.Equal(0xA0ECACFFu, p[(int)SplitColour.AheadLosing]);
            Assert.Equal(SplitColours.Lighter(SplitColours.DefaultBehind), p[(int)SplitColour.BehindGaining]);
        }
    
        [Theory]
        [InlineData(true, false, false, true)]    // aborted: the clock stands, grey
        [InlineData(true, true, false, false)]    // the next run goes
        [InlineData(true, false, true, false)]    // WATCH aborted the run: the clock is the watched run's
        [InlineData(false, false, false, false)]
        public void ClockIsStoppedOnlyForAnAbortedRunOnScreen(bool aborted, bool running, bool watching, bool stopped)
        {
            Assert.Equal(stopped, TimerLayout.ClockStopped(aborted, running, watching));
        }

        [Fact]
        public void TheComparisonIsNamedUnderTheCategory()
        {
            Assert.Equal("VS PB", TimerLayout.VsLine("Personal best", false));
            Assert.Equal("VS PREVIOUS PB", TimerLayout.VsLine("Personal best", true));
            Assert.Equal("VS LAST RUN", TimerLayout.VsLine("Last run", false));
            Assert.Equal("VS BEST SEGMENTS", TimerLayout.VsLine("Best segments", true));
            Assert.Equal("VS MAKS 1:02:03", TimerLayout.VsLine("maks 1:02:03", false));
            Assert.Equal("VS PB", TimerLayout.VsLine(null, false));
        }

        [Fact]
        public void ASavedProfileKeepsItsTimerSettingsOverTheNewDefaults()
        {
            // A profile saved before the lean defaults (12 rows, 82%, the old
            // summary lines on): HudWidgets.ApplyProfile takes the stored text
            // and a key's default only when the profile has no line for it.
            HudProfile old = new HudProfile();
            old.Set("Splits.PanelRows", "12");
            old.Set("Splits.PanelOpacity", "0.82");
            old.Set("Splits.ShowSumOfBest", "true");
            old.Set("Splits.ShowAttempts", "true");
            HudProfile p = HudProfile.Parse(old.Format());
            Assert.Equal("12", p.Get("Splits.PanelRows").Trim());
            Assert.Equal("0.82", p.Get("Splits.PanelOpacity").Trim());
            Assert.Equal("true", p.Get("Splits.ShowSumOfBest").Trim());
            Assert.Equal("true", p.Get("Splits.ShowAttempts").Trim());
            // The settings it never had (the look, headings, colours) take their defaults.
            Assert.Null(p.Get("Splits.Look"));
            Assert.Null(p.Get("Splits.ColumnHeadings"));
            Assert.Equal(TimerLook.Panel, TimerLayout.ParseLook(p.Get("Splits.Look")));
        }

        [Fact]
        public void TheOldBackdropDefaultMovesOnceAndAPickedOneStays()
        {
            // T-0893: 62% was the default, 86% is (author, 2026-12-16)
            Assert.Equal(0.86f, TimerLayout.MoveOldOpacity(0.62f, false));
            Assert.Equal(0.62f, TimerLayout.MoveOldOpacity(0.62f, true));    // moved once; a later hand pick of 62 stays
            Assert.Equal(0.7f, TimerLayout.MoveOldOpacity(0.7f, false));     // a value the runner set stays
            Assert.Equal(0f, TimerLayout.MoveOldOpacity(0f, false));
        }

        [Fact]
        public void AProfileFileMovesBeforeItIsPutIn()
        {
            // T-0893: every profile save wrote 0.62; the files move first, so loading one does not bring 62 back
            HudProfile old = HudProfile.Parse("@Splits.PanelOpacity = 0.62\n@Splits.Look = Panel\n");
            Assert.True(old.Rewrite("Splits.PanelOpacity", TimerLayout.MoveOldOpacityText));
            float loaded = float.Parse(old.Get("Splits.PanelOpacity"), System.Globalization.CultureInfo.InvariantCulture);
            Assert.Equal(0.86f, loaded);
            Assert.Equal("Panel", old.Get("Splits.Look"));
            // a picked value, a missing key and an odd text stay
            HudProfile mine = HudProfile.Parse("@Splits.PanelOpacity = 0.7\n");
            Assert.False(mine.Rewrite("Splits.PanelOpacity", TimerLayout.MoveOldOpacityText));
            Assert.Equal("0.7", mine.Get("Splits.PanelOpacity"));
            Assert.False(mine.Rewrite("Splits.Nope", TimerLayout.MoveOldOpacityText));
            Assert.Equal("x", TimerLayout.MoveOldOpacityText("x"));
        }
    }
}
