using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The one-time question's box at the mock's numbers (T-0904; docs/mocks/T-0712-settings.html FIRST START, `.dlg`,
    // Playwright 1920x1080 Montserrat: x 580, top 500, 760 x 281 with three rows, the h4 line 29 px at +29, rows 44 px
    // from +76, the foot 22 px at +234).
    public class AskBoxLayoutTests
    {
        [Fact]
        public void TheBoxIsTheMocksAt1080p()
        {
            float u = EditHudLayout.Unit1080;
            Assert.InRange(AskBoxLayout.Width * u, 759.5f, 760.5f);
            Assert.InRange(AskBoxLayout.Height(3) * u, 280.5f, 281.5f);
            Assert.InRange((AskBoxLayout.TitleTop + AskBoxLayout.TitleH + AskBoxLayout.TitleGap) * u, 75.5f, 76.5f);   // the first row at +76
            Assert.InRange(AskBoxLayout.RowH * u, 43.8f, 44.2f);
            Assert.InRange((AskBoxLayout.Height(3) - AskBoxLayout.Bottom - AskBoxLayout.FootH) * u, 233.5f, 234.5f);   // the foot at +234
            float screen = 1080f / u;
            Assert.InRange(AskBoxLayout.Top(screen, AskBoxLayout.Height(3)) * u, 499.5f, 500.5f);
        }

        [Fact]
        public void TheBoxStaysOnASmallScreen()
        {
            Assert.Equal(0f, AskBoxLayout.Top(100f, 300f));
            float h = AskBoxLayout.Height(1);
            Assert.True(AskBoxLayout.Top(300f, h) + h <= 300f);
        }
    }
}
