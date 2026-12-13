using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0709: the HUD's top-left title line, a fixed look at the menu title's size.
    public class WatermarkTests
    {
        [Fact]
        public void NamesTheToolInFull()
        {
            Assert.Equal("FOREST OVERLAY", Watermark.Word);
            Assert.Equal("V0.24.1", Watermark.Version("0.24.1"));
        }

        // The menu's title is 15 / 13 window units: the same pixel sizes here.
        [Theory]
        [InlineData(720, 15, 13)]
        [InlineData(768, 15, 13)]
        [InlineData(1080, 21, 18)]
        [InlineData(1440, 28, 24)]
        [InlineData(2160, 42, 36)]
        public void SizesAreTheMenuTitlesInPixels(int screenH, int word, int version)
        {
            Assert.Equal(word, Watermark.WordPx(screenH));
            Assert.Equal(version, Watermark.VersionPx(screenH));
            float k = UiScale.WindowFactor(screenH);
            Assert.Equal(UiScale.WindowFontPx(15, k), Watermark.WordPx(screenH));
            Assert.Equal(UiScale.WindowFontPx(13, k), Watermark.VersionPx(screenH));
        }

        [Theory]
        [InlineData(600, 1)]
        [InlineData(720, 1)]
        [InlineData(768, 1)]
        [InlineData(1080, 2)]    // 1.5 px rounds up
        [InlineData(1440, 2)]
        [InlineData(2160, 3)]
        public void TheRingIsWholePixelsNeverUnderOne(int screenH, int ring)
        {
            Assert.Equal(ring, Watermark.OutlinePx(screenH));
        }

        [Fact]
        public void GapFollowsTheMenu()
        {
            Assert.Equal(12, Watermark.GapPx(768));
            Assert.Equal(17, Watermark.GapPx(1080));
        }

        [Fact]
        public void SnapLandsOnWholePixels()
        {
            Assert.Equal(10f, Watermark.Snap(10.4f));
            Assert.Equal(11f, Watermark.Snap(10.5f));
            Assert.Equal(0f, Watermark.Snap(0.2f));
        }
    }
}
