using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0911: a Settings page's column against the T-0712 mock (compare.html "Now", first-open.html
    // general), in mock px: the band 660 wide hanging 10 past the rows' 640, 26 between a row and the next band.
    public class PageColumnTests
    {
        [Fact]
        public void TheBandIs660MockPxWide()
        {
            Assert.Equal(660f, MenuFrame.ColW * MenuFrame.PxPerUnit, 0);
        }

        [Fact]
        public void RowsAndTicksSitTenPxInsideTheBand()
        {
            Assert.Equal(10f, MenuFrame.BandHang * MenuFrame.PxPerUnit, 0);
            Assert.Equal(640f, (MenuFrame.ColW - MenuFrame.BandHang * 2f) * MenuFrame.PxPerUnit, 0);
        }

        [Fact]
        public void ABandHasTwentySixPxOfGroundAboveIt()
        {
            Assert.Equal(26f, MenuFrame.SubGap * MenuFrame.PxPerUnit, 0);
        }
    }
}
