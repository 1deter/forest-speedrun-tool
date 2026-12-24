using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class SceneReturnTests
    {
        [Fact]
        public void Back_a_second_after_it_loaded_again()
        {
            SceneReturn w = new SceneReturn(100f);
            Assert.Equal(SceneReturn.Is.Waiting, w.Step(100f, 7));   // the unload has not landed
            Assert.Equal(SceneReturn.Is.Waiting, w.Step(100.5f, 0));
            Assert.Equal(SceneReturn.Is.Waiting, w.Step(102f, 8));
            Assert.Equal(SceneReturn.Is.Waiting, w.Step(102.9f, 8));
            Assert.Equal(SceneReturn.Is.Back, w.Step(103.1f, 8));
            Assert.True(w.SawUnload);
        }

        [Fact]
        public void One_that_goes_again_is_waited_for_anew()
        {
            SceneReturn w = new SceneReturn(0f);
            w.Step(0.2f, 0);
            w.Step(1f, 8);
            Assert.Equal(SceneReturn.Is.Waiting, w.Step(1.6f, 0));
            Assert.Equal(SceneReturn.Is.Waiting, w.Step(11f, 0));    // ten seconds from the second time
            Assert.Equal(SceneReturn.Is.Waiting, w.Step(11.4f, 9));
            Assert.Equal(SceneReturn.Is.Back, w.Step(12.5f, 9));
        }

        [Fact]
        public void Another_load_between_two_frames_starts_the_second_anew()
        {
            SceneReturn w = new SceneReturn(0f);
            w.Step(0.2f, 0);
            w.Step(1f, 8);
            Assert.Equal(SceneReturn.Is.Waiting, w.Step(1.9f, 9));
            Assert.Equal(SceneReturn.Is.Waiting, w.Step(2.5f, 9));
            Assert.Equal(SceneReturn.Is.Back, w.Step(3f, 9));
        }

        [Fact]
        public void Gone_for_ten_seconds_is_not_back()
        {
            SceneReturn w = new SceneReturn(0f);
            w.Step(0.5f, 0);
            Assert.Equal(SceneReturn.Is.Waiting, w.Step(10f, 0));
            Assert.Equal(SceneReturn.Is.NotBack, w.Step(10.6f, 0));
        }

        [Fact]
        public void Never_seen_to_go_is_checked_all_the_same()
        {
            SceneReturn w = new SceneReturn(0f);
            Assert.Equal(SceneReturn.Is.Waiting, w.Step(2.9f, 7));
            Assert.Equal(SceneReturn.Is.Waiting, w.Step(3f, 7));
            Assert.Equal(SceneReturn.Is.Back, w.Step(4.1f, 7));
            Assert.False(w.SawUnload);
        }
    }
}
