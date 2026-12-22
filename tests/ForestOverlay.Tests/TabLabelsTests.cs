using System.Text;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-1000: the window's tab labels and their titles are one list.
    public class TabLabelsTests
    {
        [Fact]
        public void ALabelIsWrittenOnceAndAgainOnlyWhenItsTitleChanges()
        {
            TabLabels<StringBuilder> labels = new TabLabels<StringBuilder>();
            StringBuilder first, again, renamed;
            Assert.True(labels.Changed(0, "Practice", out first));
            Assert.False(labels.Changed(0, "Practice", out again));
            Assert.True(labels.Changed(0, "Run", out renamed));
            Assert.Same(first, again);
            Assert.Same(first, renamed);
            Assert.Same(first, labels[0]);
        }

        [Fact]
        public void EachTabKeepsItsOwnLabel()
        {
            TabLabels<StringBuilder> labels = new TabLabels<StringBuilder>();
            StringBuilder a, b;
            Assert.True(labels.Changed(0, "A", out a));
            Assert.True(labels.Changed(1, "A", out b));
            Assert.NotSame(a, b);
            Assert.False(labels.Changed(1, "A", out b));
            Assert.Same(b, labels[1]);
        }
    }
}
