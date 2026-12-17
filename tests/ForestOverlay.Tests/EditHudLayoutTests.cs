using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // Edit HUD as a list beside the live element (T-0743, mock
    // T-0712-edithud rev 1b): a layout hides the options it does not use,
    // the order under the clock (summary lines and the values placed in
    // the timer) is one list that survives a profile's round trip, and the
    // list moves to the other side when the picked element is under it.
    // ------------------------------------------------------------------
    public class EditHudLayoutTests
    {
        // The list's pitch and frame in mock px at 1080p (measured on docs/mocks/T-0712-edithud.html, 1920x1080:
        // side x 40, y 70, 400 wide, padding 22 / 20 / 18, h1 to first row 43, list rows 40, Values rows 34, foot 20 + 20).
        [Fact]
        public void TheListsGeometryIsTheMocksAt1080p()
        {
            float u = EditHudLayout.Unit1080;
            Assert.InRange(EditHudLayout.ListRowH * u, 39.6f, 40.4f);
            Assert.InRange(EditHudLayout.ValueRowH * u, 33.6f, 34.4f);
            Assert.InRange(EditHudLayout.TitleH * u, 42.6f, 43.4f);
            Assert.InRange(EditHudLayout.ListW * u, 399.5f, 400.5f);
            Assert.InRange(EditHudLayout.MarginX * u, 39.6f, 40.4f);
            Assert.InRange(EditHudLayout.TopY * u, 69.6f, 70.4f);
            Assert.InRange(EditHudLayout.PadX * u, 21.6f, 22.4f);
            Assert.InRange(EditHudLayout.PadTop * u, 19.6f, 20.4f);
            Assert.InRange(EditHudLayout.PadBottom * u, 17.6f, 18.4f);
            Assert.InRange(EditHudLayout.FootGap * u, 19.6f, 20.4f);
            Assert.InRange(EditHudLayout.FootH * u, 19.6f, 20.4f);
            Assert.Equal(1080f / 768f, UiScale.WindowFactor(1080));
        }

        // The title's box is the h1's 29 px line (mock box y 90-119, centre 104.5 at 1080p: 70 + 20 pad + 14.5), and the
        // row fonts floor to the mock's 18 px (list rows) and 16 px (Values / option rows) at 1080p.
        [Fact]
        public void TheTitleAndRowFontsAreTheMocks()
        {
            float u = EditHudLayout.Unit1080;
            Assert.InRange(EditHudLayout.TitleBoxH * u, 28.6f, 29.4f);
            float centre = EditHudLayout.TopY * u + EditHudLayout.PadTop * u + EditHudLayout.TitleBoxH * u / 2f;
            Assert.InRange(centre, 104f, 105f);
            Assert.True(EditHudLayout.TitleBoxH <= EditHudLayout.TitleH);
            Assert.Equal(18, UiScale.WindowFontPx(EditHudLayout.ListLabelUnits, UiScale.WindowFactor(1080)));
            Assert.Equal(16, UiScale.WindowFontPx(EditHudLayout.ValueLabelUnits, UiScale.WindowFactor(1080)));
        }

        // The Timer page's 100% LINES chooser has no row in any T-0712 mock: cut behind one switch; the lines are in the
        // lists mock under the clock, so the saved choice still parses and draws (T-0920).
        [Fact]
        public void TheHundredLinesChooserIsCutToTheMockButItsLinesStay()
        {
            Assert.True(HundredTimerLines.ChooserCutToMock);
            Assert.Equal(new[] { HundredTimerLines.Total }, HundredTimerLines.Parse(HundredTimerLines.Format(new List<string> { HundredTimerLines.Total })));
        }

        private static readonly string[] Lines = { "Previous", "SumOfBest", "BestPossible", "Attempts" };

        [Fact]
        public void ALayoutHidesWhatItDoesNotDraw()
        {
            Assert.True(EditHudLayout.Uses(TimerLook.Panel, TimerOption.Backdrop));
            Assert.False(EditHudLayout.Uses(TimerLook.Transparent, TimerOption.Backdrop));
            Assert.False(EditHudLayout.Uses(TimerLook.Compact, TimerOption.Backdrop));
            Assert.True(EditHudLayout.Uses(TimerLook.ClockOnly, TimerOption.Backdrop));
            foreach (TimerOption o in new[] { TimerOption.SplitsShown, TimerOption.Columns, TimerOption.Headings, TimerOption.UnderTheClock })
            {
                Assert.False(EditHudLayout.Uses(TimerLook.ClockOnly, o));
                Assert.True(EditHudLayout.Uses(TimerLook.Compact, o));
            }
            Assert.True(EditHudLayout.Uses(TimerLook.ClockOnly, TimerOption.Colours));
        }

        [Fact]
        public void AnEmptyOrderIsTheLinesThenTheValues()
        {
            List<string> o = EditHudLayout.ClockOrder("", Lines, new[] { "ShowSpeed", "ShowRunTimer" });
            Assert.Equal(new[] { "L:Previous", "L:SumOfBest", "L:BestPossible", "L:Attempts", "V:ShowSpeed", "V:ShowRunTimer" }, o);
        }

        [Fact]
        public void TheOrderRoundTripsThroughItsText()
        {
            List<string> o = EditHudLayout.ClockOrder("", Lines, new[] { "ShowSpeed" });
            Assert.True(EditHudLayout.Move(o, 4, 0));   // Speed to the top
            string saved = EditHudLayout.Format(o);
            Assert.Equal("V:ShowSpeed,L:Previous,L:SumOfBest,L:BestPossible,L:Attempts", saved);
            Assert.Equal(o, EditHudLayout.ClockOrder(saved, Lines, new[] { "ShowSpeed" }));
        }

        [Fact]
        public void TheOrderRoundTripsInAProfile()
        {
            // The order is a profile entry like any other setting (T-0019).
            HudProfile p = new HudProfile();
            p.Set("Splits.UnderTheClock", "L:Attempts,V:ShowSpeed,L:Previous");
            HudProfile back = HudProfile.Parse(p.Format());
            List<string> o = EditHudLayout.ClockOrder(back.Get("Splits.UnderTheClock"), Lines, new[] { "ShowSpeed" });
            Assert.Equal(new[] { "L:Attempts", "V:ShowSpeed", "L:Previous", "L:SumOfBest", "L:BestPossible" }, o);
        }

        [Fact]
        public void AValueNoLongerInTheTimerLeavesAndANewOneJoinsAtTheEnd()
        {
            List<string> o = EditHudLayout.ClockOrder("V:ShowSpeed,L:Previous,V:Gone,L:Nope,L:Previous", Lines, new[] { "ShowRunTimer" });
            Assert.Equal(new[] { "L:Previous", "L:SumOfBest", "L:BestPossible", "L:Attempts", "V:ShowRunTimer" }, o);
        }

        [Fact]
        public void AMissingLineLandsAfterItsNeighbour()
        {
            List<string> o = EditHudLayout.ClockOrder("L:Attempts,L:Previous", Lines, new string[0]);
            Assert.Equal(new[] { "L:Attempts", "L:Previous", "L:SumOfBest", "L:BestPossible" }, o);
        }

        [Fact]
        public void TheValuesTurnedOffRoundTripInAProfile()
        {
            string kept = EditHudLayout.FormatKept(new[] { "ShowTitle", "ShowSpeed" });
            HudProfile p = new HudProfile();
            p.Set("HUD.ValuesTurnedOff", kept);
            string back = HudProfile.Parse(p.Format()).Get("HUD.ValuesTurnedOff");
            Assert.True(EditHudLayout.KeptHas(back, "ShowSpeed"));
            Assert.True(EditHudLayout.KeptHas(back, "ShowTitle"));
            Assert.False(EditHudLayout.KeptHas(back, "ShowPosition"));
            Assert.False(EditHudLayout.KeptHas("", "ShowSpeed"));
            Assert.False(EditHudLayout.KeptHas(back, null));
        }

        [Fact]
        public void MoveIgnoresADropOnItself()
        {
            List<string> o = new List<string> { "a", "b", "c" };
            Assert.False(EditHudLayout.Move(o, 1, 1));
            Assert.False(EditHudLayout.Move(o, 1, 2));
            Assert.True(EditHudLayout.Move(o, 0, 3));
            Assert.Equal(new[] { "b", "c", "a" }, o);
            Assert.True(EditHudLayout.Move(o, 2, 0));
            Assert.Equal(new[] { "a", "b", "c" }, o);
            Assert.False(EditHudLayout.Move(o, 5, 0));
        }

        [Fact]
        public void SlotAtRoundsToTheNearestGap()
        {
            Assert.Equal(0, EditHudLayout.SlotAt(100f, 100f, 28f, 4));
            Assert.Equal(1, EditHudLayout.SlotAt(120f, 100f, 28f, 4));
            Assert.Equal(4, EditHudLayout.SlotAt(900f, 100f, 28f, 4));
            Assert.Equal(0, EditHudLayout.SlotAt(0f, 100f, 28f, 4));
        }

        [Fact]
        public void TheListMovesRightOnlyWhenThePickedElementIsUnderIt()
        {
            // The list at the left (24, 56, 330 x 600) on a 1920 screen.
            Assert.False(EditHudLayout.ListOnRight(24, 56, 330, 600, 0, 0, 0, 0, 1920));             // nothing picked
            Assert.False(EditHudLayout.ListOnRight(24, 56, 330, 600, 1500, 40, 400, 300, 1920));     // the timer at the right
            Assert.True(EditHudLayout.ListOnRight(24, 56, 330, 600, 10, 40, 200, 80, 1920));         // the column at the top left
            Assert.True(EditHudLayout.ListOnRight(24, 56, 330, 600, 300, 150, 640, 400, 1920));      // a finish screen moved left
        }

        // T-0862: the key row lifts above a picked element that reaches into it.
        [Fact]
        public void TheKeyRowLiftsAboveAPickedElementInItsBand()
        {
            // 1080 screen, the row 28 above the bottom, 24 tall, from x 40 to 800; 8 clear.
            Assert.Equal(28f, EditHudLayout.KeyRowBottom(28f, 24f, 40f, 800f, 1080f, 0f, 0f, 0f, 0f, 8f));            // nothing picked
            Assert.Equal(28f, EditHudLayout.KeyRowBottom(28f, 24f, 40f, 800f, 1080f, 1500f, 40f, 400f, 300f, 8f));    // the timer, top right
            Assert.Equal(28f, EditHudLayout.KeyRowBottom(28f, 24f, 40f, 800f, 1080f, 900f, 880f, 250f, 170f, 8f));    // right of the row's end
            // the Inputs block at bottom centre (top 880): the row sits 8 above it
            Assert.Equal(1080f - 880f + 8f, EditHudLayout.KeyRowBottom(28f, 24f, 40f, 800f, 1080f, 700f, 880f, 250f, 170f, 8f));
            // an element as tall as the screen: the row stays at the bottom
            Assert.Equal(28f, EditHudLayout.KeyRowBottom(28f, 24f, 40f, 800f, 1080f, 100f, 10f, 300f, 1060f, 8f));
        }

        // T-0813: the list stops above the key row along the bottom.
        [Fact]
        public void TheListStopsAboveTheKeyRow()
        {
            Assert.Equal(400f, EditHudLayout.ListHeight(400f, 800f, 56f, 60f, 24f));
            Assert.Equal(800f - 56f - 60f - 24f, EditHudLayout.ListHeight(2000f, 800f, 56f, 60f, 24f));
            Assert.Equal(120f, EditHudLayout.ListHeight(50f, 800f, 56f, 60f, 24f));
            Assert.Equal(120f, EditHudLayout.ListHeight(400f, 200f, 56f, 60f, 24f));   // a tiny screen keeps the minimum
        }

        // T-0877: Esc steps out one level, and at the list it is DONE (back to the menu)
        [Fact]
        public void EscLeavesALevelThenIsDone()
        {
            Assert.Equal(EditEsc.LeaveLevel, EditHudLayout.Esc(true, false, true));
            Assert.Equal(EditEsc.Done, EditHudLayout.Esc(true, false, false));
            Assert.Equal(EditEsc.None, EditHudLayout.Esc(false, false, false));
            Assert.Equal(EditEsc.None, EditHudLayout.Esc(true, true, true));   // the search view has its own Esc
        }

        // T-0877: the title's menu goes only while the edit look shows at the title
        [Fact]
        public void TheTitleMenuHidesOnlyUnderEditHudAtTheTitle()
        {
            Assert.True(EditHudLayout.HidesTitleMenu(true, true));
            Assert.False(EditHudLayout.HidesTitleMenu(true, false));
            Assert.False(EditHudLayout.HidesTitleMenu(false, true));
        }
    }
}
