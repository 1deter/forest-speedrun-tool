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

        // T-0813: the list stops above the key row along the bottom.
        [Fact]
        public void TheListStopsAboveTheKeyRow()
        {
            Assert.Equal(400f, EditHudLayout.ListHeight(400f, 800f, 56f, 60f, 24f));
            Assert.Equal(800f - 56f - 60f - 24f, EditHudLayout.ListHeight(2000f, 800f, 56f, 60f, 24f));
            Assert.Equal(120f, EditHudLayout.ListHeight(50f, 800f, 56f, 60f, 24f));
            Assert.Equal(120f, EditHudLayout.ListHeight(400f, 200f, 56f, 60f, 24f));   // a tiny screen keeps the minimum
        }
    }
}
