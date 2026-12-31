using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class CrateRuleTests
    {
        [Fact]
        public void A_capture_from_before_the_break_has_it_whole_one_from_after_it_broken()
        {
            Assert.True(CrateRule.WholeAt(10, 20, null));
            Assert.False(CrateRule.WholeAt(20, 20, null));
            Assert.False(CrateRule.WholeAt(30, 20, null));
        }

        [Fact]
        public void A_capture_of_another_world_has_it_whole()
        {
            Assert.True(CrateRule.WholeAt(-1, 20, null));
        }

        [Fact]
        public void Broken_put_back_and_broken_again_each_capture_finds_its_own()
        {
            TakenSpans gone = new TakenSpans();
            gone.Add(20, 40);                              // broken at 20, back at 40, broken again at 60
            Assert.True(CrateRule.WholeAt(10, 60, gone));
            Assert.False(CrateRule.WholeAt(30, 60, gone));
            Assert.True(CrateRule.WholeAt(50, 60, gone));
            Assert.False(CrateRule.WholeAt(70, 60, gone));
        }

        [Fact]
        public void Each_break_has_its_own_loot()
        {
            BreakSpans s = new BreakSpans();
            Assert.Equal(-1, s.At(5));
            s.Broke(20);
            Assert.Equal(0, s.At(30));
            Assert.Equal(-1, s.Whole(40, 30));             // a capture has it
            s.Broke(60);                                   // by hand again
            int[] marks = { -1, 10, 20, 39, 40, 59, 60, 1000 };
            int[] lies = { -1, -1, 0, 0, -1, -1, 1, 1 };
            for (int i = 0; i < marks.Length; i++) Assert.Equal(lies[i], s.At(marks[i]));
        }

        [Fact]
        public void Whole_or_not_and_the_loot_that_lies_there_agree()
        {
            TakenSpans gone = new TakenSpans();
            BreakSpans s = new BreakSpans();
            s.Broke(20); gone.Add(20, 40); s.Whole(40, 30);
            s.Broke(60);
            for (int mark = -1; mark < 80; mark++) Assert.Equal(CrateRule.WholeAt(mark, 60, gone), s.At(mark) < 0);
        }

        [Fact]
        public void An_older_breaks_loot_shown_again_is_the_one_from_then_on()
        {
            BreakSpans s = new BreakSpans();
            s.Broke(20);
            s.Whole(40, 30);
            s.Broke(60);
            s.BrokenAgain(65, 66);                         // the later one's own capture: nothing changes
            Assert.Equal(1, s.At(68));
            s.BrokenAgain(30, 70);                         // the first one's, while broken by the later one
            Assert.Equal(1, s.At(69));
            Assert.Equal(0, s.At(75));
            Assert.Equal(-1, s.Whole(80, 75));
            Assert.Equal(-1, s.At(85));
            s.BrokenAgain(65, 90);                         // it stood whole
            Assert.Equal(1, s.At(95));
            Assert.Equal(0, s.At(75));
            Assert.Equal(-1, s.Whole(100, 65));            // an earlier capture has that one
            s.BrokenAgain(50, 110);                        // whole at that capture: nothing lies there
            Assert.Equal(-1, s.At(115));
            s.Broke(120);
            Assert.Equal(2, s.At(125));
        }

        [Fact]
        public void What_no_capture_has_can_go()
        {
            BreakSpans s = new BreakSpans();
            Assert.Equal(-1, s.Whole(5, 1));
            s.Broke(20);
            Assert.Equal(0, s.Whole(40, 10));
            s.Broke(60);
            Assert.Equal(-1, s.Whole(80, 60));
        }

        [Fact]
        public void A_break_without_a_number_says_nothing()
        {
            BreakSpans s = new BreakSpans();
            s.Broke(-1);
            Assert.Equal(-1, s.At(30));
        }
    }
}
