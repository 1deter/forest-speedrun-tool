using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class FixRuleTests
    {
        [Theory]
        // the vault door and the save load's wait: practiceOnly + loadTime
        [InlineData(true, true, true, true, false, true)]      // practice, the default
        [InlineData(true, true, true, true, true, false)]      // practice with the game's loads
        [InlineData(true, true, false, true, false, false)]    // the run file alone, whatever the row's saved value
        [InlineData(true, true, false, true, true, false)]
        // the row leaves every other fix alone
        [InlineData(true, true, true, false, true, true)]
        [InlineData(true, false, false, false, true, true)]
        // its own switch off
        [InlineData(false, false, true, false, false, false)]
        [InlineData(false, true, true, true, false, false)]
        public void On(bool switchedOn, bool practiceOnly, bool loaded, bool loadTime, bool gameLoads, bool want)
        {
            Assert.Equal(want, FixRule.On(switchedOn, practiceOnly, loaded, loadTime, gameLoads));
        }
    }
}
