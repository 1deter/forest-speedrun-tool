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

        [Fact]
        public void APracticeFileWithoutABridgeLeavesTheRunFilesOwn()
        {
            // A Dev run file next to a Release practice file: the pack says it brings none.
            bool packLoaded = true, packBringsBridge = false;
            Assert.True(BridgeChoice.RunFileRegistersBridge(packLoaded && packBringsBridge));
        }
    }
}
