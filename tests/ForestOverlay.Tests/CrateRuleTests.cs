using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class CrateRuleTests
    {
        [Fact]
        public void A_capture_from_before_the_break_has_it_whole_one_from_after_it_broken()
        {
            Assert.True(CrateRule.WholeAt(10, 20, null));
            Assert.False(CrateRule.WholeAt(20, 20, null));
            Assert.False(CrateRule.WholeAt(30, 20, null));
        }

        [Fact]
        public void A_capture_of_another_world_has_it_whole()
        {
            Assert.True(CrateRule.WholeAt(-1, 20, null));
        }

        [Fact]
        public void Broken_put_back_and_broken_again_each_capture_finds_its_own()
        {
            TakenSpans gone = new TakenSpans();
            gone.Add(20, 40);                              // broken at 20, back at 40, broken again at 60
            Assert.True(CrateRule.WholeAt(10, 60, gone));
            Assert.False(CrateRule.WholeAt(30, 60, gone));
            Assert.True(CrateRule.WholeAt(50, 60, gone));
            Assert.False(CrateRule.WholeAt(70, 60, gone));
        }
    }
}
