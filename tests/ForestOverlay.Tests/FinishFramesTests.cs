using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-2650
    public class FinishFramesTests
    {
        private static FrameShare F(int number, float ms, float update = 1f, float gui = 1f, float card = 0f, int cleanUps = 0)
        {
            return new FrameShare { Number = number, Ms = ms, Scripts = ms - 3f, Drawing = 2f, Waiting = 1f, Update = update, Gui = gui, Card = card, CleanUps = cleanUps };
        }

        [Fact]
        public void The_finish_beside_the_second_before_it_and_the_longest_after_it()
        {
            FinishFrames s = new FinishFrames(16);
            s.Add(F(8, 900f));              // over a second before the finish: not of its measure
            s.Add(F(9, 500f));
            s.Add(F(10, 480f));
            s.Add(F(11, 20f));
            s.Add(F(12, 55f, 13f, 22f, 20f, 1));
            s.Add(F(13, 17f));
            s.Add(F(14, 30f));
            s.Add(F(15, 18f));
            Assert.Equal("55.0 ms (frame 12: scripts 52.0, physics 0.0, drawing 2.0, waiting 1.0; ours 35.0: update 13.0, drawing 22.0 with the finish card 20.0; 1 memory clean-up(s))" +
                         "; before it: 3 frame(s) in 1000.0 ms, 333.3 ms each (ours 2.0), the longest 500.0 ms (frame 9: scripts 497.0, physics 0.0, drawing 2.0, waiting 1.0; ours 2.0: update 1.0, drawing 1.0)" +
                         "; after it: 3 frame(s), the longest 30.0 ms (frame 14: scripts 27.0, physics 0.0, drawing 2.0, waiting 1.0; ours 2.0: update 1.0, drawing 1.0)", s.Describe(12));
        }

        [Fact]
        public void A_full_ring_forgets_the_oldest()
        {
            FinishFrames s = new FinishFrames(3);
            for (int i = 0; i < 7; i++) s.Add(F(i, 10f + i));
            Assert.Equal("not measured", s.Describe(3));
            Assert.StartsWith("14.0 ms (frame 4", s.Describe(4));
            Assert.Contains("before it: no frame", s.Describe(4));
            Assert.Contains("after it: 2 frame(s), the longest 16.0 ms (frame 6", s.Describe(4));
            Assert.EndsWith("after it: no frame", s.Describe(6));
        }
    }
}
