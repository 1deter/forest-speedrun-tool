using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0969: a key cap's text is lifted to its frame's centre; Edit HUD's foot cap fits the foot.
    public class CapTextTests
    {
        [Theory]
        [InlineData(0, 0f)]
        [InlineData(-3, 0f)]
        [InlineData(4, 0f)]       // too small to be off by a pixel
        [InlineData(11, 1f)]      // the author's small-window screenshots: 1 px low
        [InlineData(12, 1f)]
        [InlineData(14, 1f)]      // 1080p's mode caps
        [InlineData(15, 2f)]
        [InlineData(19, 2f)]      // 1440p
        [InlineData(25, 3f)]      // 4K
        public void TheLiftIsATenthOfTheFontInWholePixels(int fontPx, float lift)
        {
            Assert.Equal(lift, CapText.LiftPx(fontPx));
        }

        [Fact]
        public void TheLiftGrowsWithTheFontAndNeverShrinks()
        {
            float last = 0f;
            for (int px = 1; px <= 80; px++)
            {
                float l = CapText.LiftPx(px);
                Assert.True(l >= last);
                Assert.True(l < px * 0.5f + 1f);
                last = l;
            }
        }

        [Fact]
        public void EditHudsFootCapIsTheMocksAndFitsTheFoot()
        {
            // T-0712-edithud .foot i: 20 px tall, 11 px text, 6 px each side at 1080p
            Assert.True(EditHudLayout.FootCapH <= EditHudLayout.FootH);
            Assert.Equal(20f, EditHudLayout.FootCapH * EditHudLayout.Unit1080, 0);
            Assert.Equal(11, UiScale.WindowFontPx(EditHudLayout.FootCapSize, EditHudLayout.Unit1080));
            Assert.Equal(12f, EditHudLayout.FootCapPad * EditHudLayout.Unit1080, 0);
        }
    }
}
