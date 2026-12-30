using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class ShineHoldTests
    {
        private static float Frames(ShineHold h, ref float raw, int n, float rate)
        {
            float shown = 0f;
            for (int i = 0; i < n; i++) shown = h.Show(raw += 0.001f, rate);
            return shown;
        }

        [Fact]
        public void It_stands_in_a_pause_and_goes_on_from_there()
        {
            ShineHold h = new ShineHold();
            float raw = 23f;
            float before = Frames(h, ref raw, 100, 1f);
            Assert.Equal(raw, before, 4);
            Assert.Equal(before, Frames(h, ref raw, 5000, 0f), 4);
            Assert.Equal(before + 0.001f, Frames(h, ref raw, 1, 1f), 4);
            Assert.Equal(before + 0.1f, Frames(h, ref raw, 99, 1f), 3);
        }

        [Fact]
        public void It_runs_at_the_replays_speed()
        {
            ShineHold h = new ShineHold();
            float raw = 5f;
            float from = h.Show(raw, 0.1f);
            Assert.Equal(from + 0.1f, Frames(h, ref raw, 1000, 0.1f), 3);
        }

        [Fact]
        public void A_second_camera_in_one_frame_changes_nothing()
        {
            ShineHold h = new ShineHold();
            h.Show(1f, 1f);
            float shown = h.Show(1.5f, 0f);
            Assert.Equal(1f, shown);
            Assert.Equal(shown, h.Show(shown, 0f));
            Assert.Equal(shown, h.Show(shown, 2f));
        }

        [Fact]
        public void A_new_replay_starts_from_the_games_own()
        {
            ShineHold h = new ShineHold();
            h.Show(1f, 1f);
            h.Show(2f, 0f);
            h.Begin();
            Assert.Equal(3f, h.Show(3f, 0f));
        }
    }
}
