using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class CoverFrameTests
    {
        [Fact]
        public void Nothing_is_read_while_the_loading_screen_is_not_shown()
        {
            CoverFrame f = new CoverFrame();
            for (float t = 0f; t < 5f; t += 0.1f) Assert.False(f.Due(false, t));
        }

        [Fact]
        public void The_first_read_waits_for_the_settle()
        {
            CoverFrame f = new CoverFrame();
            Assert.False(f.Due(true, 10f));
            Assert.False(f.Due(true, 10f + CoverFrame.Settle - 0.01f));
            Assert.True(f.Due(true, 10f + CoverFrame.Settle));
        }

        [Fact]
        public void Reads_repeat_every_interval_not_every_frame()
        {
            CoverFrame f = new CoverFrame();
            f.Due(true, 0f);
            Assert.True(f.Due(true, 0.3f));
            Assert.False(f.Due(true, 0.31f));
            Assert.False(f.Due(true, 0.79f));
            Assert.True(f.Due(true, 0.85f));
            Assert.False(f.Due(true, 0.95f));
            Assert.True(f.Due(true, 1.4f));
        }

        [Fact]
        public void A_new_loading_screen_settles_again()
        {
            CoverFrame f = new CoverFrame();
            f.Due(true, 0f);
            Assert.True(f.Due(true, 0.5f));
            Assert.False(f.Due(false, 1f));
            Assert.False(f.Due(true, 20f));
            Assert.False(f.Due(true, 20.2f));
            Assert.True(f.Due(true, 20.35f));
        }
    }
}
