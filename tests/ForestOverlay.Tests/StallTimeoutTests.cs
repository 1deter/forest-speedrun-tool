using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class StallTimeoutTests
    {
        [Fact]
        public void A_slow_download_that_keeps_coming_is_not_cut_off()
        {
            StallTimeout t = new StallTimeout(30f, 100f);
            for (int s = 1; s <= 120; s++) Assert.False(t.Expired(100f + s, s / 120f));
        }

        [Fact]
        public void No_answer_ends_after_the_wait()
        {
            StallTimeout t = new StallTimeout(30f, 100f);
            Assert.False(t.Expired(130f, 0f));
            Assert.True(t.Expired(130.1f, 0f));
        }

        [Fact]
        public void A_download_that_stops_ends_a_wait_after_its_last_progress()
        {
            StallTimeout t = new StallTimeout(30f, 0f);
            Assert.False(t.Expired(20f, 0.4f));
            Assert.False(t.Expired(49f, 0.4f));
            Assert.True(t.Expired(51f, 0.4f));
        }

        [Fact]
        public void A_count_that_starts_again_after_a_redirect_is_progress()
        {
            StallTimeout t = new StallTimeout(30f, 0f);
            Assert.False(t.Expired(1f, 1f));
            for (int s = 2; s <= 60; s++) Assert.False(t.Expired(s, s / 100f));
        }
    }
}
