using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0693: exactly one test bridge runs, whichever files are loaded.
    public class BridgeChoiceTests
    {
        [Fact]
        public void RunFileAloneRegistersItsOwnBridge()
        {
            Assert.True(BridgeChoice.RunFileRegistersBridge(false));
        }

        [Fact]
        public void WithThePracticeFileItsBridgeIsTheOnlyOne()
        {
            Assert.False(BridgeChoice.RunFileRegistersBridge(true));
        }
    }
}
