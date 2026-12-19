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
            Assert.True(f.Due(true, CoverFrame.Settle));
            float t = CoverFrame.Settle;
            Assert.False(f.Due(true, t + 0.01f));
            Assert.False(f.Due(true, t + 0.49f));
            Assert.True(f.Due(true, t + 0.55f));
            Assert.False(f.Due(true, t + 0.65f));
            Assert.True(f.Due(true, t + 1.1f));
        }

        [Fact]
        public void A_new_loading_screen_settles_again()
        {
            CoverFrame f = new CoverFrame();
            f.Due(true, 0f);
            Assert.True(f.Due(true, CoverFrame.Settle + 0.05f));
            Assert.False(f.Due(false, 10f));
            Assert.False(f.Due(true, 20f));
            Assert.False(f.Due(true, 20f + CoverFrame.Settle - 0.1f));
            Assert.True(f.Due(true, 20f + CoverFrame.Settle + 0.05f));
        }
        [Fact]
        public void The_brightest_read_is_kept_never_a_black_one()
        {
            Assert.False(CoverFrame.Keeps(0f, -1f));                 // black, nothing kept: stays black
            Assert.True(CoverFrame.Keeps(0.2f, -1f));                // the first lit read
            Assert.False(CoverFrame.Keeps(0.1f, 0.2f));              // a dimmer one (mid-sweep, a fade)
            Assert.False(CoverFrame.Keeps(0.2f, 0.2f));
            Assert.True(CoverFrame.Keeps(0.35f, 0.2f));              // the logo further revealed
            Assert.False(CoverFrame.Keeps(0f, 0.35f));
        }

        [Fact]
        public void A_new_start_lets_a_nearly_as_bright_read_replace_the_kept_one()
        {
            float kept = CoverFrame.NewStart(0.5f);
            Assert.True(CoverFrame.Keeps(0.45f, kept));    // this start's loading screen
            Assert.False(CoverFrame.Keeps(0.2f, kept));    // its fade-in
            Assert.False(CoverFrame.Keeps(0f, kept));      // its black start
        }

        [Fact]
        public void Samples_cover_the_screen_inside_its_bounds()
        {
            int minX = int.MaxValue, maxX = -1, minY = int.MaxValue, maxY = -1;
            for (int i = 0; i < CoverFrame.Samples; i++)
            {
                int x = CoverFrame.SampleX(i, 1920), y = CoverFrame.SampleY(i, 1080);
                if (x < minX) minX = x; if (x > maxX) maxX = x;
                if (y < minY) minY = y; if (y > maxY) maxY = y;
            }
            Assert.Equal(30, minX); Assert.Equal(1890, maxX);
            Assert.Equal(30, minY); Assert.Equal(1050, maxY);
        }

        [Fact]
        public void Mean_of_samples()
        {
            Assert.Equal(0f, CoverFrame.Mean(new float[0]));
            Assert.Equal(1.5f, CoverFrame.Mean(new[] { 1f, 2f }));
        }
    }
}
