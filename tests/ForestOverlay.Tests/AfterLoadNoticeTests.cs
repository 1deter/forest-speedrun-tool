using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class AfterLoadNoticeTests
    {
        [Fact]
        public void SaidOnceWhenTheLoadIsOver()
        {
            AfterLoadNotice n = new AfterLoadNotice();
            n.Set("why", 1f);
            Assert.Null(n.Due(false, 1f));   // the load has not begun yet
            Assert.Null(n.Due(true, 2f));
            Assert.Null(n.Due(true, 60f));
            Assert.Equal("why", n.Due(false, 61f));
            Assert.Null(n.Due(false, 62f));
        }

        [Fact]
        public void SaidAnywayWhenNoLoadIsSeen()
        {
            AfterLoadNotice n = new AfterLoadNotice();
            n.Set("why", 0f);
            Assert.Equal("why", n.Due(false, AfterLoadNotice.NoLoadSeconds));
        }

        [Fact]
        public void DroppedSaysNothing()
        {
            AfterLoadNotice n = new AfterLoadNotice();
            n.Set("why", 0f);
            n.Drop();
            Assert.Null(n.Due(false, 100f));
        }
    }
}
