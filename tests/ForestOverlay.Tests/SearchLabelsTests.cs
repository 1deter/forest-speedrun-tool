using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class SearchLabelsTests
    {
        [Fact]
        public void CamelCaseIsSplit()
        {
            Assert.Equal("Show Total Speed", SearchLabels.SplitCamel("ShowTotalSpeed"));
            Assert.Equal("Text Size", SearchLabels.SplitCamel("TextSize"));
            Assert.Equal("", SearchLabels.SplitCamel(null));
        }

        [Fact]
        public void ParenthesesGoWithTheirText()
        {
            Assert.Equal("Restart the selected spot", SearchLabels.StripParentheses("Restart the selected spot (restores its start state)"));
            Assert.Equal("Save spot here", SearchLabels.StripParentheses("Save spot here"));
        }
    }
}
