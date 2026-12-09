using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class HudSnapCornerTests
    {
        [Fact]
        public void TopLeftIsTheMarginAndTopRightEndsAtTheMargin()
        {
            Assert.Equal(8f, HudSnap.CornerX(false, 300f, 1366f, 8f));
            Assert.Equal(1058f, HudSnap.CornerX(true, 300f, 1366f, 8f));
        }

        [Fact]
        public void AColumnWiderThanTheScreenStaysAtTheMargin()
        {
            Assert.Equal(8f, HudSnap.CornerX(true, 2000f, 1366f, 8f));
        }
    }
}
