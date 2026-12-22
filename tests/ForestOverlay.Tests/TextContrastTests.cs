using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-1052 (forest-ux I-0101): the text on a pressed key reads at 4.5:1 or more on each of the
    // input overlay's five colours.
    public class TextContrastTests
    {
        [Theory]
        [InlineData(255, 255, 255)]   // White
        [InlineData(255, 212, 0)]     // a yellow
        [InlineData(60, 200, 90)]     // Green
        [InlineData(235, 80, 60)]     // Red
        [InlineData(90, 160, 255)]    // Blue
        public void APressedKeysTextReads(int r, int g, int b)
        {
            float x = r / 255f, y = g / 255f, z = b / 255f, d = TextContrast.Dark;
            Assert.True(TextContrast.DarkOn(x, y, z));
            Assert.InRange(TextContrast.Ratio(x, y, z, d, d, d), 4.5, 21.0);
        }

        [Fact]
        public void TheRatioIsWcags()
        {
            Assert.Equal(21.0, TextContrast.Ratio(0f, 0f, 0f, 1f, 1f, 1f), 3);
            Assert.Equal(1.0, TextContrast.Ratio(0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f), 3);
            Assert.False(TextContrast.DarkOn(0.1f, 0.1f, 0.3f));   // a dark fill keeps white
        }
    }
}
