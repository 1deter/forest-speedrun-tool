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
            s.Begin("loading", 10);
            s.Add(10, 10, "a", 20, 0);
            s.Stage = "playing";
            s.Add(11, 11, "bag", 100, 1);
            s.Add(11, 11, "arms", 150, 0);
            s.Add(11, 11, "bag", 50, 0);
            s.Add(11, 11, "tiny", 1.4, 0);
            s.Add(12, 12, "next", 5, 0);      // the frame after it has begun as its length is known
            Assert.True(s.Close(11, 400f, 2));
            s.Phases(11, "scripts 380");
            Assert.Equal("400 ms (frame 11, playing, scripts 380, 2 memory clean-up(s)): bag 150 (memory clean-up), arms 150, small parts 1, not timed 99", s.Describe());
        }

        [Fact]
        public void The_three_longest_are_kept_longest_first()
        {
            SlowFrames s = new SlowFrames();
            s.Begin("loading", 0);
            float[] ms = { 60f, 300f, 49f, 80f, 70f, 200f };
            for (int i = 0; i < ms.Length; i++)
            {
                s.Add(i, i, "p" + i, 10, 0);
                s.Close(i, ms[i], 0);
            }
            Assert.Equal(5, s.Count);
            string d = s.Describe();
            Assert.StartsWith("300 ms (frame 1, loading): p1 10, not timed 290; 200 ms (frame 5", d);
            Assert.EndsWith("80 ms (frame 3, loading): p3 10, not timed 70", d);
            s.Begin("again", 9);
            Assert.Equal("", s.Describe());
        }

        // A step that waited: what ran in the frame it came back in is not its own.
        [Fact]
        public void A_part_that_began_in_an_earlier_frame_is_not_told_of_this_one()
        {
            SlowFrames s = new SlowFrames();
            s.Begin("the start loads", 5);
            s.Add(9, 7, "the loader's frames", 80, 1);
            s.Add(9, 9, "pickups", 30, 0);
            s.Close(9, 120f, 0);
            Assert.Equal("120 ms (frame 9, the start loads): pickups 30, not timed 90", s.Describe());
        }

        [Fact]
        public void A_frame_from_before_the_click_is_not_told_of()
        {
            SlowFrames s = new SlowFrames();
            s.Begin("before the start", 20);
            Assert.False(s.Close(19, 120f, 0));
            Assert.Equal(0, s.Count);
        }

        // T-2633: a WATCH without a start has it all in the click's own frame.
        [Fact]
        public void What_came_before_the_click_does_not_say_what_the_action_was_at()
        {
            SlowFrames s = new SlowFrames();
            s.Begin("before the start", 100);
            s.Before(100, "before the click", 120, 1);
            s.Stage = "the camera goes on";
            s.Add(100, 100, "arms", 34, 0);
            s.Stage = "playing";
            s.Add(100, 100, "the bar", 6, 0);
            Assert.True(s.Close(100, 317f, 1));
            Assert.Equal("317 ms (frame 100, the camera goes on, 1 memory clean-up(s)): before the click 120 (memory clean-up), arms 34, the bar 6, not timed 157", s.Describe());

            s.Begin("before the start", 200);
            s.Before(200, "before the click", 60, 0);
            s.Stage = "the start loads";
            Assert.True(s.Close(200, 80f, 0));
            Assert.StartsWith("80 ms (frame 200, the start loads): before the click 60,", s.Describe());
        }

        [Fact]
        public void A_frame_nothing_was_timed_in_is_told_whole()
        {
            SlowFrames s = new SlowFrames();
            s.Begin("the start loads", 5);
            Assert.True(s.Close(7, 146f, 0));
            Assert.Equal("146 ms (frame 7, the start loads): not timed 146", s.Describe());
        }
    }
}
