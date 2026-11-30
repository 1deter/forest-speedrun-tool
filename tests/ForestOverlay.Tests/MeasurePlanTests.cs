using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class MeasurePlanTests
    {
        [Theory]
        [InlineData(false, false, false)]
        [InlineData(true, false, true)]
        [InlineData(false, true, true)]
        [InlineData(true, true, true)]
        public void PerModule_is_switch_or_tracker(bool sw, bool tracker, bool expected)
        {
            Assert.Equal(expected, MeasurePlan.PerModule(sw, tracker));
        }

        [Fact]
        public void Reports_follow_the_switch_only()
        {
            Assert.False(MeasurePlan.Reports(false));
            Assert.True(MeasurePlan.Reports(true));
        }
    }
}
