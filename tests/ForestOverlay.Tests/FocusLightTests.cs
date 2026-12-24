using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The one lit row of the game's Options (T-1970).
    public class FocusLightTests
    {
        [Fact]
        public void AStepOfThePadLightsItsRowAloneUntilTheMouseMoves()
        {
            FocusLight l = new FocusLight();
            Assert.Equal(FocusLight.Pointer, l.Step(-1, 500f, 300f, false, 1f));
            Assert.Equal(2, l.Step(2, 500f, 300f, false, 2f));
            Assert.Equal(2, l.Step(2, 501f, 301f, false, 3f));      // a bump
            Assert.Equal(3, l.Step(3, 501f, 301f, false, 4f));
            Assert.Equal(FocusLight.Pointer, l.Step(3, 520f, 300f, false, 5f));
            Assert.Equal(FocusLight.Pointer, l.Step(3, 520f, 300f, false, 6f));
            Assert.Equal(4, l.Step(4, 521f, 300f, false, 7f));      // a step and a bump at once
        }

        [Fact]
        public void TheFocusThatFollowsTheMouseIsTheMouses()
        {
            FocusLight l = new FocusLight();
            l.Step(-1, 0f, 0f, false, 0f);
            Assert.Equal(FocusLight.Pointer, l.Step(1, 10f, 0f, false, 0f));
            Assert.Equal(FocusLight.Pointer, l.Step(2, 20f, 0f, false, 0f));
        }

        [Fact]
        public void WithNoFocusThePointerHasIt()
        {
            FocusLight l = new FocusLight();
            l.Step(-1, 0f, 0f, false, 0f);
            Assert.Equal(1, l.Step(1, 0f, 0f, false, 0f));
            Assert.Equal(FocusLight.Pointer, l.Step(-1, 0f, 0f, false, 0f));
        }

        // I-1192: the pointer rests on a row (5), the pad's first step (to 4) takes it to the middle of the screen,
        // in the same repaint, just before or just after.
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        public void APointerTheGameMovesWithAStepIsNoHandOnTheMouse(int jump)
        {
            FocusLight l = new FocusLight();
            l.Step(-1, 100f, 100f, false, 0f);
            Assert.Equal(FocusLight.Pointer, l.Step(5, 660f, 540f, false, 1f));
            if (jump == 1) l.Step(5, 960f, 540f, true, 2f);
            Assert.Equal(4, l.Step(4, jump == 2 ? 660f : 960f, 540f, true, 2.02f));
            Assert.Equal(4, l.Step(4, 960f, 540f, true, 2.04f));
            Assert.Equal(4, l.Step(4, 960f, 540f, true, 3f));
            Assert.Equal(FocusLight.Pointer, l.Step(4, 1000f, 540f, true, 3.02f));   // a hand on the mouse, whatever the game says
        }

        [Fact]
        public void AClickThatMovesTheFocusLeavesTheMouseInCharge()
        {
            FocusLight l = new FocusLight();
            l.Step(1000, 100f, 100f, false, 0f);
            l.Step(1000, 300f, 100f, false, 1f);
            l.Step(1001, 300f, 100f, false, 2f);          // slider B clicked, the mouse still
            Assert.Equal(FocusLight.Pointer, l.Step(1001, 320f, 100f, false, 2.1f));
            Assert.Equal(FocusLight.Pointer, l.Step(1001, 320f, 100f, false, 7f));
        }

        [Fact]
        public void AHandOnTheMouseRightAfterAPadsStepHasItOnceSettled()
        {
            FocusLight l = new FocusLight();
            l.Step(-1, 100f, 100f, false, 0f);
            Assert.Equal(4, l.Step(4, 100f, 100f, true, 1f));
            l.Step(4, 200f, 100f, false, 1.1f);            // moved by hand, then still
            Assert.Equal(FocusLight.Pointer, l.Step(4, 200f, 100f, false, 1.3f));
        }

        [Fact]
        public void TheGameMaySayPadARepaintLate()
        {
            FocusLight l = new FocusLight();
            l.Step(5, 660f, 540f, false, 0f);
            l.Step(4, 960f, 540f, false, 1f);
            Assert.Equal(4, l.Step(4, 960f, 540f, true, 1.02f));
            Assert.Equal(4, l.Step(4, 960f, 540f, true, 5f));
            Assert.Equal(FocusLight.Pointer, l.Step(4, 980f, 540f, true, 5.02f));
        }
    }
}
