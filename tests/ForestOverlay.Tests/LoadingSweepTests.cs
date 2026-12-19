using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class LoadingSweepTests
    {
        [Fact]
        public void Stages_share_the_bar_by_last_times_lengths()
        {
            // hop 2 s, load 4 s, rest 4 s: the hop owns 0-0.2, the load 0.2-0.6, the rest 0.6-1.
            Assert.Equal(0f, LoadingSweep.Target(LoadingSweep.Hop, 0f, 2f, 4f, 4f), 4);
            Assert.Equal(0.2f, LoadingSweep.Target(LoadingSweep.Hop, 1f, 2f, 4f, 4f), 4);
            Assert.Equal(0.4f, LoadingSweep.Target(LoadingSweep.Load, 0.5f, 2f, 4f, 4f), 4);
            Assert.Equal(0.6f, LoadingSweep.Target(LoadingSweep.Rest, 0f, 2f, 4f, 4f), 4);
            Assert.Equal(1f, LoadingSweep.Target(LoadingSweep.Rest, 1f, 2f, 4f, 4f), 4);
        }

        [Fact]
        public void From_the_title_there_is_no_hop_share()
        {
            Assert.Equal(0f, LoadingSweep.Target(LoadingSweep.Load, 0f, 0f, 5f, 5f), 4);
            Assert.Equal(0.5f, LoadingSweep.Target(LoadingSweep.Load, 1f, 0f, 5f, 5f), 4);
        }

        [Fact]
        public void Unmeasured_lengths_use_the_defaults()
        {
            float total = LoadingSweep.DefaultLoad + LoadingSweep.DefaultRest;
            Assert.Equal(LoadingSweep.DefaultLoad / total, LoadingSweep.Target(LoadingSweep.Rest, 0f, 0f, 0f, -1f), 4);
        }

        [Fact]
        public void Time_stages_hold_short_of_full_until_they_end()
        {
            Assert.Equal(0.5f, LoadingSweep.TimeFraction(2f, 4f), 4);
            Assert.Equal(LoadingSweep.Hold, LoadingSweep.TimeFraction(9f, 4f), 4);
            Assert.Equal(0f, LoadingSweep.TimeFraction(-1f, 4f), 4);
        }

        [Fact]
        public void The_bar_never_moves_back_and_eases_forward()
        {
            Assert.Equal(0.5f, LoadingSweep.Step(0.5f, 0.2f, 0.1f), 4);   // the game's Progress reset to 0 after its load
            float v = LoadingSweep.Step(0f, 1f, 0.05f);
            Assert.True(v > 0f && v < 1f);
            Assert.Equal(1f, LoadingSweep.Step(0f, 1f, 10f), 4);
        }

        [Fact]
        public void At_zero_the_Fs_stem_is_lit_as_in_the_game()
        {
            Assert.Equal(24f / 386f, LoadingSweep.Lit(0f), 4);
            Assert.Equal(1f, LoadingSweep.Lit(1f), 4);
            Assert.Equal(1f, LoadingSweep.Lit(3f), 4);
        }
    
        [Fact]
        public void A_far_too_long_stage_is_not_learned()
        {
            Assert.Equal(8f, LoadingSweep.Learn(-1f, 8f, 7f), 4);
            Assert.Equal(8f, LoadingSweep.Learn(8f, 81f, 7f), 4);    // a start paused under the cover
            Assert.Equal(-1f, LoadingSweep.Learn(-1f, 81f, 7f), 4);  // none kept yet: the default is used
            Assert.Equal(8f, LoadingSweep.Learn(8f, 0f, 7f), 4);
        }
    }
}
