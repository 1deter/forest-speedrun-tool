using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-2614
    public class SlowFramesTests
    {
        [Fact]
        public void The_parts_of_a_long_frame_the_dearest_first_and_what_nothing_timed()
        {
            SlowFrames s = new SlowFrames();
            s.Begin("loading");
            s.Add(10, "a", 20, 0);
            s.Stage = "playing";
            s.Add(11, "bag", 100, 1);
            s.Add(11, "arms", 150, 0);
            s.Add(11, "bag", 50, 0);
            s.Add(11, "tiny", 1.4, 0);
            s.Add(12, "next", 5, 0);      // the frame after it has begun as its length is known
            Assert.True(s.Close(11, 400f, 2));
            s.Phases(11, "scripts 380");
            Assert.Equal("400 ms (frame 11, playing, scripts 380, 2 memory clean-up(s)): bag 150 (memory clean-up), arms 150, small parts 1, not timed 99", s.Describe());
        }

        [Fact]
        public void The_three_longest_are_kept_longest_first()
        {
            SlowFrames s = new SlowFrames();
            s.Begin("loading");
            float[] ms = { 60f, 300f, 49f, 80f, 70f, 200f };
            for (int i = 0; i < ms.Length; i++)
            {
                s.Add(i, "p" + i, 10, 0);
                s.Close(i, ms[i], 0);
            }
            Assert.Equal(5, s.Count);
            string d = s.Describe();
            Assert.StartsWith("300 ms (frame 1, loading): p1 10, not timed 290; 200 ms (frame 5", d);
            Assert.EndsWith("80 ms (frame 3, loading): p3 10, not timed 70", d);
            s.Begin("again");
            Assert.Equal("", s.Describe());
        }

        [Fact]
        public void A_frame_nothing_was_timed_in_is_told_whole()
        {
            SlowFrames s = new SlowFrames();
            s.Begin("the start loads");
            Assert.True(s.Close(7, 146f, 0));
            Assert.Equal("146 ms (frame 7, the start loads): not timed 146", s.Describe());
        }
    }
}
