using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class LoadingLayoutTests
    {
        [Fact]
        public void At_1080p_the_logo_sits_where_the_game_draws_it()
        {
            float x, y, w, h;
            LoadingLayout.Logo(1920f, 1080f, out x, out y, out w, out h);
            Assert.Equal(767f, x, 3);
            Assert.Equal(459f, y, 3);
            Assert.Equal(1153f, x + w, 3);
            Assert.Equal(621f, y + h, 3);
        }

        [Fact]
        public void Sizes_follow_the_height_and_stay_centred_across()
        {
            float x, y, w, h;
            LoadingLayout.Logo(2560f, 1440f, out x, out y, out w, out h);
            Assert.Equal(386f * 1440f / 1080f, w, 2);
            Assert.Equal(1280f, x + w / 2f, 2);
            LoadingLayout.Logo(1280f, 1080f, out x, out y, out w, out h);   // a narrow window: same size
            Assert.Equal(386f, w, 3);
            Assert.Equal(640f, x + w / 2f, 3);
        }

        [Fact]
        public void The_label_is_centred_under_the_logo()
        {
            float x, y, w, h;
            LoadingLayout.Label(1920f, 1080f, out x, out y, out w, out h);
            Assert.Equal(960f, x + w / 2f, 3);
            Assert.Equal(678f, y, 3);
            Assert.Equal(23, LoadingLayout.LabelFontSize(1080f));
            Assert.Equal(45, LoadingLayout.LabelFontSize(2160f));
        }

        [Fact]
        public void The_label_pulses_from_full_to_faint_each_second()
        {
            Assert.Equal(1f, LoadingLayout.LabelAlpha(0f), 4);
            Assert.Equal(1f - 0.922f * 0.5f, LoadingLayout.LabelAlpha(0.5f), 4);
            Assert.Equal(1f, LoadingLayout.LabelAlpha(3f), 4);
            Assert.True(LoadingLayout.LabelAlpha(0.999f) < 0.1f);
            Assert.Equal(1f, LoadingLayout.LabelAlpha(-2f), 4);
        }
    }
}
