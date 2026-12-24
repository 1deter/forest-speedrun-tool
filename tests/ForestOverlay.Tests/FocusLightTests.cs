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
            Assert.Equal(FocusLight.Pointer, l.Step(-1, 500f, 300f));
            Assert.Equal(2, l.Step(2, 500f, 300f));
            Assert.Equal(2, l.Step(2, 501f, 301f));      // a bump
            Assert.Equal(3, l.Step(3, 501f, 301f));
            Assert.Equal(FocusLight.Pointer, l.Step(3, 520f, 300f));
            Assert.Equal(FocusLight.Pointer, l.Step(3, 520f, 300f));
            Assert.Equal(4, l.Step(4, 521f, 300f));      // a step and a bump at once
        }

        [Fact]
        public void TheFocusThatFollowsTheMouseIsTheMouses()
        {
            FocusLight l = new FocusLight();
            l.Step(-1, 0f, 0f);
            Assert.Equal(FocusLight.Pointer, l.Step(1, 10f, 0f));
            Assert.Equal(FocusLight.Pointer, l.Step(2, 20f, 0f));
        }

        [Fact]
        public void WithNoFocusThePointerHasIt()
        {
            FocusLight l = new FocusLight();
            l.Step(-1, 0f, 0f);
            Assert.Equal(1, l.Step(1, 0f, 0f));
            Assert.Equal(FocusLight.Pointer, l.Step(-1, 0f, 0f));
        }
    }
}
