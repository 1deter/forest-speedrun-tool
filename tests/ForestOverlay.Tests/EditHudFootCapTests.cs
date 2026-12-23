using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0969: Edit HUD's foot ESC cap is the mock's and fits the foot (it was cut off below).
    public class EditHudFootCapTests
    {
        [Fact]
        public void EditHudsFootCapIsTheMocksAndFitsTheFoot()
        {
            // T-0712-edithud .foot i: 20 px tall, 11 px text, 6 px each side at 1080p
            Assert.True(EditHudLayout.FootCapH <= EditHudLayout.FootH);
            Assert.Equal(20f, EditHudLayout.FootCapH * EditHudLayout.Unit1080, 0);
            Assert.Equal(11, UiScale.WindowFontPx(EditHudLayout.FootCapSize, EditHudLayout.Unit1080));
            Assert.Equal(14f, EditHudLayout.FootCapPad * EditHudLayout.Unit1080, 0);
            Assert.Equal(10f, EditHudLayout.FootWordGap * EditHudLayout.Unit1080, 0);
            Assert.Equal(16, UiScale.WindowFontPx(EditHudLayout.FootSize, EditHudLayout.Unit1080));
        }
    }
}
