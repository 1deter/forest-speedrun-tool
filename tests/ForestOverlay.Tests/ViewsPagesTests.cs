using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class ViewsPagesTests
    {
        [Fact]
        public void WorldIsAlwaysOn_OthersNeedTheirPart()
        {
            Assert.True(ViewsPages.PageOn(ViewsPages.World, false, false));
            Assert.False(ViewsPages.PageOn(ViewsPages.RunLines, false, true));
            Assert.True(ViewsPages.PageOn(ViewsPages.RunLines, true, false));
            Assert.False(ViewsPages.PageOn(ViewsPages.Replay, true, false));
            Assert.True(ViewsPages.PageOn(ViewsPages.Replay, false, true));
        }

        [Fact]
        public void TheRowNeedsTwoPages()
        {
            Assert.False(ViewsPages.RowShown(false, false));
            Assert.True(ViewsPages.RowShown(true, false));
            Assert.True(ViewsPages.RowShown(false, true));
        }

        [Fact]
        public void Resolve_FallsBackToWorld()
        {
            Assert.Equal(ViewsPages.World, ViewsPages.Resolve(ViewsPages.Replay, true, false));
            Assert.Equal(ViewsPages.Replay, ViewsPages.Resolve(ViewsPages.Replay, true, true));
            Assert.Equal(ViewsPages.World, ViewsPages.Resolve(9, true, true));
            Assert.Equal(ViewsPages.World, ViewsPages.Resolve(-1, true, true));
        }

        [Fact]
        public void LargestReason_SaysWhy()
        {
            Assert.Equal("", ViewsPages.LargestReason(false, false, 2, 0, 0));
            Assert.Equal("Colliders and triggers off: nothing drawn.", ViewsPages.LargestReason(false, false, 0, 3, 0));
            Assert.Equal("Nothing drawn here: 5 hidden by size or name.", ViewsPages.LargestReason(true, false, 0, 3, 2));
            Assert.Equal("Nothing drawn near here.", ViewsPages.LargestReason(false, true, 0, 0, 0));
        }

        [Fact]
        public void HiddenReason_SaysWhy()
        {
            Assert.Equal("", ViewsPages.HiddenReason(true, true, 1));
            Assert.Equal("", ViewsPages.HiddenReason(false, false, 2));
            Assert.Equal("Colliders and triggers off: nothing to hide.", ViewsPages.HiddenReason(false, false, 0));
            Assert.Equal("Nothing hidden.", ViewsPages.HiddenReason(true, false, 0));
        }
    }
}
