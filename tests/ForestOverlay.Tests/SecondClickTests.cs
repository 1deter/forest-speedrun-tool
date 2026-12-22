using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class SecondClickTests
    {
        [Fact]
        public void TheFirstClickArmsAndTheSecondActs()
        {
            SecondClick c = new SecondClick();
            Assert.False(c.Armed(10f));
            Assert.False(c.Click(10f));
            Assert.True(c.Armed(10f));
            Assert.True(c.Click(11.5f));
            Assert.False(c.Armed(11.5f));
        }

        [Fact]
        public void ItLapsesAfterThreeSecondsAndTheNextClickArmsAgain()
        {
            SecondClick c = new SecondClick();
            c.Click(10f);
            Assert.True(c.Armed(10f + SecondClick.Seconds));
            Assert.False(c.Armed(10.01f + SecondClick.Seconds));
            Assert.False(c.Click(14f));   // lapsed: arms, does not act
            Assert.True(c.Armed(14f));
            Assert.True(c.Click(16f));
        }

        [Fact]
        public void DisarmTakesTheArmBack()
        {
            SecondClick c = new SecondClick();
            c.Click(5f);
            c.Disarm();
            Assert.False(c.Armed(5f));
            Assert.False(c.Click(6f));
        }
    }
}
