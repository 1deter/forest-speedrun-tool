using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class ReplayBarTuckTests
    {
        [Fact]
        public void Up_until_first_seen_then_for_the_first_seconds_then_fades_away()
        {
            ReplayBarTuck t = new ReplayBarTuck();
            Assert.Equal(1f, t.Alpha(100f, true, false));   // the load: not seen yet
            t.Seen(100f);
            Assert.Equal(1f, t.Alpha(100f + ReplayBarTuck.First, true, false));
            float half = t.Alpha(100f + ReplayBarTuck.First + ReplayBarTuck.Fade * 0.5f, true, false);
            Assert.InRange(half, 0.45f, 0.55f);
            Assert.Equal(0f, t.Alpha(100f + ReplayBarTuck.First + ReplayBarTuck.Fade + 0.01f, true, false));
        }

        [Fact]
        public void A_key_brings_it_back_at_once_for_the_shorter_time()
        {
            ReplayBarTuck t = new ReplayBarTuck();
            t.Seen(0f);
            Assert.Equal(0f, t.Alpha(20f, true, false));
            t.Touch(20f);
            Assert.Equal(1f, t.Alpha(20f, true, false));
            Assert.Equal(1f, t.Alpha(20f + ReplayBarTuck.After, true, false));
            Assert.Equal(0f, t.Alpha(20f + ReplayBarTuck.After + ReplayBarTuck.Fade + 0.01f, true, false));
        }

        [Fact]
        public void A_key_early_never_shortens_the_first_showing()
        {
            ReplayBarTuck t = new ReplayBarTuck();
            t.Seen(0f);
            t.Touch(0.5f);
            Assert.Equal(1f, t.Alpha(ReplayBarTuck.First, true, false));
        }

        [Fact]
        public void A_key_before_the_replay_is_seen_starts_no_count()
        {
            ReplayBarTuck t = new ReplayBarTuck();
            t.Touch(0f);
            t.Seen(10f);
            Assert.Equal(1f, t.Alpha(10f + ReplayBarTuck.First, true, false));
        }

        [Fact]
        public void Held_stays_up_and_leaves_the_shorter_time_after()
        {
            ReplayBarTuck t = new ReplayBarTuck();
            t.Seen(0f);
            Assert.Equal(1f, t.Alpha(50f, true, true));   // the cursor free, a drag, the end
            Assert.Equal(1f, t.Alpha(50f + ReplayBarTuck.After, true, false));
            Assert.Equal(0f, t.Alpha(50f + ReplayBarTuck.After + 1f, true, false));
        }

        [Fact]
        public void The_runners_lines_make_way_for_the_bar()
        {
            Assert.Equal(0f, ReplayBarTuck.Lines(1f, true));
            Assert.Equal(1f, ReplayBarTuck.Lines(0f, true));
            Assert.Equal(0.75f, ReplayBarTuck.Lines(0.25f, true));   // as fast as it fades
            Assert.Equal(1f, ReplayBarTuck.Lines(1f, false));        // no bar on the screen
        }

        [Fact]
        public void Auto_hide_off_is_always_up()
        {
            ReplayBarTuck t = new ReplayBarTuck();
            t.Seen(0f);
            Assert.Equal(1f, t.Alpha(500f, false, false));
            Assert.Equal(1f, t.Alpha(500f + ReplayBarTuck.After, true, false));   // switched on: the shorter time first
        }

        [Fact]
        public void Seen_again_after_a_window_takes_the_shorter_time_and_a_new_replay_the_first()
        {
            ReplayBarTuck t = new ReplayBarTuck();
            t.Seen(0f);
            t.Seen(30f);
            Assert.Equal(0f, t.Alpha(30f + ReplayBarTuck.After + 1f, true, false));
            t.Reset();
            t.Seen(60f);
            Assert.Equal(1f, t.Alpha(60f + ReplayBarTuck.First, true, false));
        }
    }
}
