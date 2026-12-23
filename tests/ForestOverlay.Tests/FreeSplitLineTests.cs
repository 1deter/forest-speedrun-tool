using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class FreeSplitLineTests
    {
        [Fact]
        public void TheSegmentFollowsAfterTheFirst()
        {
            Assert.Equal("1  0:12.40", NoticeRules.FreeSplitLine(1, "0:12.40", ""));
            Assert.Equal("3  0:20.00  (+0:04.10)", NoticeRules.FreeSplitLine(3, "0:20.00", "0:04.10"));
        }
    }
}
