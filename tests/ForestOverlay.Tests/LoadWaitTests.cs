using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0793: the save load's 0.5 s wait is sped up only from the load's own
    // 0.1 scale, and never in multiplayer.
    public class LoadWaitTests
    {
        [Fact]
        public void TheLoadsScaleInSinglePlayerIsRaised()
        {
            Assert.True(LoadWait.ShouldRaise(0.1f, false));
        }

        [Theory]
        [InlineData(0f)]     // paused
        [InlineData(1f)]     // already normal
        [InlineData(0.5f)]   // a slow motion
        [InlineData(10f)]    // a fast-forward
        [InlineData(0.11f)]
        public void AnyOtherScaleIsLeftAlone(float scale)
        {
            Assert.False(LoadWait.ShouldRaise(scale, false));
        }

        [Fact]
        public void MultiplayerIsLeftAlone()
        {
            Assert.False(LoadWait.ShouldRaise(0.1f, true));
        }
    }
}
