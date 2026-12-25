using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class TextInkTests
    {
        [Fact]
        public void TheLettersStandWhereTheAnchorPutsThem()
        {
            Assert.Equal(10f, TextInk.Start(10f, 100f, 40f, 0));
            Assert.Equal(40f, TextInk.Start(10f, 100f, 40f, 1));
            Assert.Equal(70f, TextInk.Start(10f, 100f, 40f, 2));
        }

        [Fact]
        public void ATextWiderThanItsFieldSticksOut()
        {
            Assert.Equal(-10f, TextInk.Start(10f, 100f, 120f, 2));
        }

        [Fact]
        public void ATextStaysOnOneLine()
        {
            Assert.Equal("a b\\nc", TextInk.OneLine("a\tb\r\nc"));
            Assert.Equal("", TextInk.OneLine(null));
        }
    }
}
