using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class ReplayPaceTests
    {
        [Theory]
        [InlineData(0.1f)]
        [InlineData(1f)]
        [InlineData(2f)]
        public void The_world_runs_at_the_replays_speed(float speed)
        {
            Assert.Equal(speed, ReplayPace.Scale(false, speed, false, false, 1f));
        }

        [Fact]
        public void The_world_stands_while_the_replay_stands()
        {
            Assert.Equal(0f, ReplayPace.Scale(true, 2f, false, false, 1f));
        }

        [Fact]
        public void What_the_game_is_still_placing_gets_its_time()
        {
            Assert.Equal(1f, ReplayPace.Scale(true, 1f, true, false, 0f));
            Assert.Equal(1f, ReplayPace.Scale(false, 0.1f, true, false, 0.1f));
        }

        [Fact]
        public void A_restores_own_fast_forward_is_left_alone()
        {
            Assert.Equal(ReplayPace.Leave, ReplayPace.Scale(false, 1f, true, false, 8f));
        }

        [Fact]
        public void The_pause_menu_keeps_its_own_time_scale()
        {
            Assert.Equal(ReplayPace.Leave, ReplayPace.Scale(true, 1f, true, true, 0f));
            Assert.Equal(ReplayPace.Leave, ReplayPace.Scale(false, 0.5f, false, true, 0f));
        }

        [Fact]
        public void A_standing_replay_is_silent_also_while_something_settles()
        {
            Assert.Equal(ReplayPace.Sound.Paused, ReplayPace.Sounds(true, false, 0f));
            Assert.Equal(ReplayPace.Sound.Muted, ReplayPace.Sounds(true, false, 1f));
            Assert.Equal(ReplayPace.Sound.Muted, ReplayPace.Sounds(true, false, ReplayPace.Leave));
            Assert.Equal(ReplayPace.Sound.On, ReplayPace.Sounds(true, true, ReplayPace.Leave));   // the pause menu's buttons click
            Assert.Equal(ReplayPace.Sound.On, ReplayPace.Sounds(false, false, 0.1f));
            Assert.Equal(ReplayPace.Sound.On, ReplayPace.Sounds(false, false, ReplayPace.Leave));
        }

        [Fact]
        public void A_caves_light_fades_fast_in_a_standing_replay_after_the_rest()
        {
            Assert.Equal(10f, ReplayPace.Scale(true, 1f, false, false, 0f, true));
            Assert.Equal(1f, ReplayPace.Scale(true, 1f, true, false, 0f, true));                    // the switch itself first
            Assert.Equal(ReplayPace.Leave, ReplayPace.Scale(true, 1f, false, true, 0f, true));      // the pause menu
            Assert.Equal(0.5f, ReplayPace.Scale(false, 0.5f, false, false, 1f, true));              // it plays: as it goes
            Assert.Equal(ReplayPace.Sound.Muted, ReplayPace.Sounds(true, false, 10f));
        }

        [Theory]
        [InlineData(1f / 60f, 1f / 60f)]
        [InlineData(1f / 30f, 1f / 30f)]
        [InlineData(0.005f, 0.01f)]
        public void A_long_frame_moves_little_of_a_fast_fade(float step, float cap) { Assert.Equal(cap, ReplayPace.FastCap(step), 5); }

        [Fact]
        public void The_physics_step_is_finer_in_slow_motion_only()
        {
            Assert.Equal(0.002f, ReplayPace.FixedStep(0.02f, 0.1f), 5);
            Assert.Equal(0.02f, ReplayPace.FixedStep(0.02f, 1f));
            Assert.Equal(0.02f, ReplayPace.FixedStep(0.02f, 2f));
            Assert.Equal(0.02f, ReplayPace.FixedStep(0.02f, 0f));
        }
    }
}
