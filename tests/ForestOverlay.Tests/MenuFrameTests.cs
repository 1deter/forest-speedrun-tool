using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The fullscreen menu's pure parts (T-0622; docs/mocks/T-0622.html rev 10).
    public class MenuFrameTests
    {
        // T-0880: the rows at the T-0712 mocks' heights (1080 stage, 1.35 px a unit: the glyphs'
        // centres 41 / 84 / 757 units, the body to 970 px)
        [Fact]
        public void TheRowsSitAtTheMocksHeights()
        {
            Assert.Equal(41.5f, MenuFrame.TitleTop + 9f, 1);      // an 18-unit line, centred
            Assert.Equal(84.5f, MenuFrame.TabCentre, 1);
            Assert.Equal(757f, MenuFrame.BackTop + 13f, 1);       // a 26-unit line, centred
            Assert.InRange(MenuFrame.ContentBottom, 970f / 1.35f - 0.5f, 970f / 1.35f + 0.5f);
            Assert.True(MenuFrame.BackTop - MenuFrame.ContentBottom >= 24f);   // BACK clear of the body
        }

        // T-0881: each tab's body top from its mock (px at 1080 / 1.35), as the offset from ContentTop
        [Fact]
        public void EachTabsBodyStartsAtItsMocksTop()
        {
            Assert.Equal(200f, (MenuFrame.ContentTop + MenuFrame.BodyPlain) * 1.35f, 0);   // Updates (Updates, Practice)
            Assert.Equal(226f, (MenuFrame.ContentTop + MenuFrame.BodyList) * 1.35f, 0);    // 100%
            Assert.Equal(250f, (MenuFrame.ContentTop + MenuFrame.BodyPaged) * 1.35f, 0);   // Settings, Views pages
            Assert.True(MenuFrame.BodyPlain < MenuFrame.BodyList && MenuFrame.BodyList < MenuFrame.BodyPaged);
        }

        // T-0883: the sub-page words and the page groups are the mocks' 26 px apart (19.3 units)
        [Fact]
        public void TheMocksGapsAre26Px()
        {
            Assert.InRange(MenuFrame.SubGap * 1.35f, 25.9f, 26.1f);
        }

        // T-0899: the 100% tab's ALL / MISSING / FOUND are the mocks' 22 px and 13 px, as the other pages' sub row
        [Fact]
        public void TheHundredPercentRowIsTheSubRowsSize()
        {
            Assert.InRange(MenuFrame.SubSize * 1.35f, 21f, 22.5f);
            Assert.InRange(MenuFrame.TotalWordSize * 1.35f, 12.5f, 14f);
            Assert.InRange(MenuFrame.TotalWordGap * 1.35f, 11.9f, 12.1f);
        }

        // T-0882: a band hangs 10 px past its rows on both sides (660 over 640; Views 520 over 500; PREVIEW 492 over a 472
        // frame), the columns' pitch stays the mocks' (724 px; Views 584), the slider track ends 52 units before the row's edge
        [Fact]
        public void TheBandsHangPastTheirRows()
        {
            Assert.InRange(MenuFrame.BandHang * 1.35f, 9.9f, 10.1f);
            Assert.InRange(MenuFrame.ColW * 1.35f, 659.5f, 660.5f);
            Assert.InRange((MenuFrame.ColW - 2f * MenuFrame.BandHang) * 1.35f, 639.5f, 640.5f);
            Assert.InRange((MenuFrame.ColW + MenuFrame.ColGap) * 1.35f, 723.5f, 724.5f);
            Assert.InRange(ViewsLayout.ColW * 1.35f, 519.5f, 520.5f);
            Assert.InRange((ViewsLayout.ColW - 2f * MenuFrame.BandHang) * 1.35f, 499.5f, 500.5f);
            Assert.InRange((ViewsLayout.ColW + ViewsLayout.Gap) * 1.35f, 583.5f, 584.5f);
            Assert.InRange(ViewsLayout.PreviewBandW * 1.35f, 491.5f, 492.5f);
            Assert.InRange(ViewsLayout.PreviewW * 1.35f, 471.5f, 472.5f);
            Assert.Equal(ViewsLayout.PreviewBandW, ViewsLayout.FrameWidth(ViewsLayout.PreviewBandW), 2);   // the mock's .pvb is its band wide (492)
            Assert.Equal(ViewsLayout.PreviewW, ViewsLayout.PictureWidth(ViewsLayout.PreviewBandW), 2);   // the 472 px svg inside it
            Assert.InRange(44f + MenuFrame.SliderNumGap, 51.5f, 52.5f);   // the number (44) and the gap to the track
        }

        // T-0880: the pages that draw the mocks' 120 px track give it 89 units; the rest keep 148
        [Fact]
        public void TheSliderWidthIsThePagesOwn()
        {
            Assert.Equal(120f, MenuFrame.SliderMockW * 1.35f, 0);
            float w;   // the mock's track clears "Skip bigger than (m)" (about 130 units at 15) in a 474-unit column
            float right = 474f - 6f - 44f - 12f;
            float left = SliderFit.Left(right, MenuFrame.SliderMockW, 130f + 6f, 16f, MenuFrame.SliderMockW * 0.4f, out w);
            Assert.Equal(MenuFrame.SliderMockW, w, 1);
        }

        // T-0880: a slider's track never runs under its label
        [Fact]
        public void ASliderTrackStopsShortOfItsLabel()
        {
            float w;
            Assert.Equal(152f, SliderFit.Left(300f, 148f, 100f, 16f, 60f, out w), 1);   // fits: in place
            Assert.Equal(148f, w, 1);
            Assert.Equal(186f, SliderFit.Left(300f, 148f, 170f, 16f, 60f, out w), 1);   // long label: pushed right
            Assert.Equal(114f, w, 1);
            Assert.Equal(240f, SliderFit.Left(300f, 148f, 280f, 16f, 60f, out w), 1);   // no room: the minimum
            Assert.Equal(60f, w, 1);
        }

        [Fact]
        public void UnitsFollowTheScreenHeight()
        {
            Assert.Equal(1.35f, MenuFrame.Scale(1080), 3);
            Assert.Equal(0.9f, MenuFrame.Scale(720), 3);
            Assert.Equal(1067f, MenuFrame.Width(1024, 768), 0);     // 4:3
            Assert.Equal(1422f, MenuFrame.Width(1920, 1080), 0);    // 16:9
            Assert.Equal(1278f, MenuFrame.ContentWidth(1422f), 0);
            Assert.True(MenuFrame.Narrow(MenuFrame.ContentWidth(MenuFrame.Width(1024, 768))));
            Assert.False(MenuFrame.Narrow(MenuFrame.ContentWidth(MenuFrame.Width(1920, 1080))));
        }

        [Fact]
        public void TheTabRowKeepsTheGamesSizeWhenItFitsAndStepsDownWhenItDoesNot()
        {
            // 9 tabs (the practice file), 100 units each at 30, scaling with the size.
            float[][] w = new float[4][];
            for (int s = 0; s < 4; s++)
            {
                w[s] = new float[9];
                for (int t = 0; t < 9; t++) w[s][t] = 100f * MenuTabs.Sizes[s] / 30f;
            }
            Assert.Equal(0, MenuTabs.Pick(w, 9, 2000f));            // 900 + 8 x 44 = 1252 fits
            Assert.Equal(1, MenuTabs.Pick(w, 9, 1200f));            // 26: 780 + 272 = 1052
            Assert.Equal(2, MenuTabs.Pick(w, 9, 900f));             // 22: 660 + 208 = 868
            Assert.Equal(3, MenuTabs.Pick(w, 9, 100f));             // none fits: the smallest
            Assert.Equal(3, MenuTabs.Pick(w, 9, 700f));             // 19: 570 + 160 = 730 > 700, still the smallest
        }

        [Fact]
        public void ElevenTabsAtFourByThreeFitAtTheSmallerSteps()
        {
            // T-0755: the Dev build's 11 tabs, 100 units each at 30; every step measured.
            int n = MenuTabs.Sizes.Length;
            Assert.Equal(n, MenuTabs.Gaps.Length);
            float[][] w = new float[n][];
            for (int s = 0; s < n; s++)
            {
                w[s] = new float[11];
                for (int t = 0; t < 11; t++) w[s][t] = 100f * MenuTabs.Sizes[s] / 30f;
            }
            // 19: 697 + 200 = 897 > 880; 17: 623 + 160 = 783 fits
            Assert.Equal(4, MenuTabs.Pick(w, 11, 880f));
            // 15: 550 + 130 = 680 fits 700
            Assert.Equal(5, MenuTabs.Pick(w, 11, 700f));
            Assert.Equal(n - 1, MenuTabs.Pick(w, 11, 100f));   // none fits: the smallest
            for (int s = 1; s < n; s++)
            {
                Assert.True(MenuTabs.Sizes[s] < MenuTabs.Sizes[s - 1]);
                Assert.True(MenuTabs.Gaps[s] < MenuTabs.Gaps[s - 1]);
            }
        }

        [Fact]
        public void TheWheelMovesOneRowAndTheListNeverLeavesItsEnds()
        {
            Assert.Equal(1, RowScroll.WheelRows(3f));
            Assert.Equal(-1, RowScroll.WheelRows(-3f));
            Assert.Equal(2, RowScroll.WheelRows(6f));      // two notches in one frame
            Assert.Equal(1, RowScroll.WheelRows(1f));      // never zero for a real notch
            Assert.Equal(0, RowScroll.WheelRows(0f));
            Assert.Equal(3, RowScroll.Wheel(2, 3f, 50, 13));
            Assert.Equal(0, RowScroll.Wheel(0, -3f, 50, 13));
            Assert.Equal(37, RowScroll.Wheel(37, 3f, 50, 13));   // 50 rows, 13 shown: the last first row is 37
            Assert.Equal(0, RowScroll.Clamp(5, 10, 13));          // a short list does not scroll
        }

        [Fact]
        public void EnterTakesTheFirstRowOnScreen()
        {
            Assert.Equal(-1, RowScroll.EnterRow(0, 0, 8));
            Assert.Equal(0, RowScroll.EnterRow(0, 3, 8));
            Assert.Equal(5, RowScroll.EnterRow(5, 20, 8));    // scrolled: not the hidden first match
            Assert.Equal(12, RowScroll.EnterRow(19, 20, 8));  // past the end: the last page's first
        }

        [Fact]
        public void TheBarsBlockFollowsTheListAndTheDragGoesBack()
        {
            float off, len;
            RowScroll.Thumb(300f, 50, 10, 0, 20f, out off, out len);
            Assert.Equal(60f, len, 3);
            Assert.Equal(0f, off, 3);
            RowScroll.Thumb(300f, 50, 10, 40, 20f, out off, out len);
            Assert.Equal(240f, off, 3);      // the bottom of the track
            RowScroll.Thumb(300f, 5, 10, 0, 20f, out off, out len);
            Assert.Equal(300f, len, 3);      // nothing to scroll: the block fills the track
            RowScroll.Thumb(300f, 1000, 10, 0, 20f, out off, out len);
            Assert.Equal(20f, len, 3);       // never thinner than the minimum
            Assert.Equal(40, RowScroll.FirstAt(300f, 60f, 240f, 50, 10));
            Assert.Equal(0, RowScroll.FirstAt(300f, 60f, 0f, 50, 10));
            Assert.Equal(20, RowScroll.FirstAt(300f, 60f, 120f, 50, 10));
        }

        [Fact]
        public void YouIsOneRowStickyToTheBottomInPlaceThenStickyToTheTop()
        {
            StickyPlace p;
            Assert.Equal(12, RowScroll.StickySlot(22, 0, 13, out p));   // below the view: the bottom row's slot
            Assert.Equal(StickyPlace.Bottom, p);
            Assert.Equal(10, RowScroll.StickySlot(22, 12, 13, out p));  // in view: in its place
            Assert.Equal(StickyPlace.InPlace, p);
            Assert.Equal(0, RowScroll.StickySlot(22, 12 + 11, 13, out p));  // first = 23: scrolled past, stuck to the top
            Assert.Equal(StickyPlace.Top, p);
            Assert.Equal(-1, RowScroll.StickySlot(-1, 0, 13, out p));       // no row of yours
            Assert.Equal(StickyPlace.None, p);
            Assert.Equal(0, RowScroll.StickySlot(22, 22, 13, out p));       // exactly at the top: in place, slot 0
            Assert.Equal(StickyPlace.InPlace, p);
            Assert.Equal(12, RowScroll.StickySlot(22, 10, 13, out p));      // exactly the last visible: in place
            Assert.Equal(StickyPlace.InPlace, p);
        }

        [Fact]
        public void NoTableLineIsDrawnTwiceAtAnyScrollPosition()
        {
            Assert.False(TableLines.Top(TableLines.Kind.Heading));
            Assert.False(TableLines.Bottom(TableLines.Kind.Heading));
            Assert.True(TableLines.Top(TableLines.Kind.Row));
            Assert.False(TableLines.Bottom(TableLines.Kind.Row));
            Assert.True(TableLines.Bottom(TableLines.Kind.ListFrame));
            Assert.False(TableLines.Top(TableLines.Kind.Total));
            Assert.True(TableLines.Bottom(TableLines.Kind.Total));
            float[] ys = new float[40];
            int n = TableLines.Ys(13, 30f, 1f, ys);
            Assert.Equal(14, n);                         // 13 row tops and the frame's one line
            for (int i = 1; i < n; i++) Assert.True(ys[i] > ys[i - 1]);
            Assert.Equal(13 * 30f + 1f, TableLines.ListHeight(13, 30f, 1f));
        }

        [Fact]
        public void DeltasReadFromTheRunnersSide()
        {
            Assert.Equal(5.0, MenuColumns.YourSide(100.0, 105.0), 6);    // you are behind them: + (red)
            Assert.Equal(-5.0, MenuColumns.YourSide(105.0, 100.0), 6);   // you are ahead: - (green)
            Assert.True(double.IsNaN(MenuColumns.YourSide(double.NaN, 100.0)));
        }

        [Fact]
        public void TheColumnsDependOnTheWidth()
        {
            Assert.Equal(4, MenuColumns.Own(false).Length);
            Assert.Equal(3, MenuColumns.Own(true).Length);       // 4:3 drops BEST SEGMENT
            Assert.False(MenuColumns.ShowBestSegment(true));
            Assert.True(MenuColumns.ShowBestSegment(false));
            Assert.Equal("VS BEST", MenuColumns.VsHead("My best"));
            Assert.Equal("VS AVERAGE", MenuColumns.VsHead("MY AVERAGE"));
            Assert.Equal("VS BEST SEGMENTS", MenuColumns.VsHead("my best segments"));
            Assert.Equal("VS TIMMY", MenuColumns.VsHead("timmy"));
            Assert.Equal("VS BEST", MenuColumns.VsHead("best"));   // the words as they are now (no my, T-0773)
        }

        [Fact]
        public void TheOpenListHoldsThePickOnTopAndNeverRepeatsIt()
        {
            DropdownItem[] items =
            {
                DropdownItem.Option("Best"), DropdownItem.Option("Last"), DropdownItem.Option("Average"),
                DropdownItem.Group("From the board"), DropdownItem.Option("Mia 25:00.000"),
            };
            int[] rows = new int[8];
            int n = DropdownMath.OverRows(items, 1, rows);
            Assert.Equal(new[] { 0, 2, 3, 4 }, new[] { rows[0], rows[1], rows[2], rows[3] });
            Assert.Equal(4, n);
            // The board run is the pick: its heading has nothing left under it, so it goes too.
            n = DropdownMath.OverRows(items, 4, rows);
            Assert.Equal(3, n);
            Assert.Equal(2, rows[2]);
            // A click: the pick's row closes, an option picks, a heading does nothing, outside is nothing.
            float left = 100f, top = 50f, w = 200f;
            Assert.Equal(-2, DropdownMath.HitOver(items, rows, n, 0, n, left, top, w, 30f, 30f, 22f, left + 5f, top + 10f));
            Assert.Equal(0, DropdownMath.HitOver(items, rows, n, 0, n, left, top, w, 30f, 30f, 22f, left + 5f, top + 1f + 30f + 5f));
            Assert.Equal(1, DropdownMath.HitOver(items, rows, n, 0, n, left, top, w, 30f, 30f, 22f, left + 5f, top + 1f + 60f + 5f));
            Assert.Equal(-1, DropdownMath.HitOver(items, rows, n, 0, n, left, top, w, 30f, 30f, 22f, left + 300f, top + 40f));
            n = DropdownMath.OverRows(items, 1, rows);
            Assert.Equal(-1, DropdownMath.HitOver(items, rows, n, 0, n, left, top, w, 30f, 30f, 22f, left + 5f, top + 1f + 60f + 5f + 30f - 20f + 25f));   // the heading
        }

        [Fact]
        public void ALongListShowsWhatFitsAndScrolls()
        {
            DropdownItem[] items = new DropdownItem[20];
            for (int i = 0; i < items.Length; i++) items[i] = DropdownItem.Option("Spawn " + i);
            int[] rows = new int[20];
            int n = DropdownMath.OverRows(items, 0, rows);
            Assert.Equal(19, n);
            int shown = DropdownMath.OverFit(items, rows, n, 0, 340f, 30f, 30f, 22f);
            Assert.Equal(10, shown);   // 32 + 10 x 30 = 332 <= 340
            Assert.Equal(332f, DropdownMath.OverHeight(items, rows, n, 0, shown, 30f, 30f, 22f), 3);
        }
    }

    public class TextCutTests
    {
        [Fact]
        public void ANoteGoesBesideTheRowOnlyWhenItsWidthFits()
        {
            Assert.True(TextCut.FitsBeside(150f, 200f, 12f));
            Assert.False(TextCut.FitsBeside(300f, 250f, 12f));   // 200-300 free units, a ~300 unit reason
            Assert.False(TextCut.FitsBeside(190f, 200f, 12f));
            Assert.False(TextCut.FitsBeside(10f, 0f, 12f));
        }

        [Fact]
        public void ALongNameEndsInDotsAndLeavesTheRoom()
        {
            System.Func<string, float> w = delegate(string s) { return s.Length * 10f; };
            Assert.Equal("SHORT", TextCut.Ellipsis("SHORT", 100f, w));
            string cut = TextCut.Ellipsis("KELVINWOODMAINTTV", 100f, w);
            Assert.EndsWith("...", cut);
            Assert.True(w(cut) <= 100f);
            Assert.Equal("KELVINW...", cut);   // 10 characters at 10 units: the most that fits 100 with the dots
        }

        [Fact]
        public void ACutNameKeepsTheNumberItEndsIn()
        {
            Assert.Equal(" 1", TextCut.NumberTail("Checkpoint 1"));
            Assert.Equal(" 12", TextCut.NumberTail("Checkpoint 12"));
            Assert.Equal("", TextCut.NumberTail("End"));
            Assert.Equal("", TextCut.NumberTail("Cave2"));   // no space before it: part of the word
            Assert.Equal("", TextCut.NumberTail("42"));
            Assert.Equal("", TextCut.NumberTail(""));
            Assert.Equal("", TextCut.NumberTail(null));
        }

        [Fact]
        public void ACutNumberedNameNeverPassesItsRoom()
        {
            System.Func<string, float> w = delegate(string s) { return s.Length * 10f; };
            Assert.Equal("Checkpoint 1", TextCut.NumberedEllipsis("Checkpoint 1", 120f, w));
            Assert.Equal("Chec... 1", TextCut.NumberedEllipsis("Checkpoint 1", 90f, w));
            Assert.Equal("C... 12", TextCut.NumberedEllipsis("Checkpoint 12", 70f, w));
            Assert.Equal("... 12", TextCut.NumberedEllipsis("Checkpoint 12", 60f, w));  // no letter fits: the number wins (T-1136)
            Assert.Equal("12", TextCut.NumberedEllipsis("Checkpoint 12", 50f, w));
            Assert.Equal("", TextCut.NumberedEllipsis("Checkpoint 12", 10f, w));       // not even the number
            Assert.Equal("Lak...", TextCut.NumberedEllipsis("Lake skip", 60f, w));
            for (float room = 0f; room <= 140f; room += 10f)
                Assert.True(w(TextCut.NumberedEllipsis("Checkpoint 12", room, w)) <= room);
        }
    }

    public class PauseBackF2Tests
    {
        [Fact]
        public void F2sPauseIsEndedByBackNotListedBack()
        {
            PauseBack b = new PauseBack();
            b.OpenPaused();
            Assert.True(b.OverlayOpen);
            Assert.True(b.PausedByUs);
            Assert.Equal(PauseBackStep.CloseOverlay, b.Press(false));
            Assert.True(b.TakePausedByUs());       // the caller unpauses
            Assert.False(b.TakePausedByUs());      // once
        }

        [Fact]
        public void ATextBoxTakesTheFirstEscAfterF2Too()
        {
            PauseBack b = new PauseBack();
            b.OpenPaused();
            Assert.Equal(PauseBackStep.LeaveTextBox, b.Press(true));
            Assert.True(b.OverlayOpen);
            Assert.Equal(PauseBackStep.CloseOverlay, b.Press(false));
        }

        [Fact]
        public void TheEntrysOwnOpenStillGoesBackToTheList()
        {
            PauseBack b = new PauseBack();
            b.Open();
            Assert.False(b.PausedByUs);
            Assert.Equal(PauseBackStep.CloseOverlay, b.Press(false));
            Assert.False(b.TakePausedByUs());
        }

        [Fact]
        public void IfTheMenuGoesAwayUnderF2sPauseNothingReopens()
        {
            PauseBack b = new PauseBack();
            b.OpenPaused();
            Assert.False(b.MenuClosed());          // no list to bring back
            Assert.False(b.ReopenPending);         // and the next pause does not open in the overlay
            Assert.False(b.MenuOpened());
        }
    }
}
