using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class HudGateTests
    {
        [Theory]
        [InlineData(false, false, false)]
        [InlineData(true, false, true)]
        [InlineData(false, true, true)]
        [InlineData(true, true, true)]
        public void HiddenWhileLoadingOrCovered(bool loading, bool cover, bool hidden)
        {
            Assert.Equal(hidden, HudGate.WorldHidden(loading, cover));
        }
    }
}
