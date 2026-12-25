using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class NoticePlaceTests
    {
        // One notice is 44 px at 1080 high, scaled.
        private static float Row(int screenH) { return (float)System.Math.Round(44f * NoticePlace.Scale(screenH)); }

        // T-2544: the run's code at the top centre (6 px down, about 60 high) is never covered
        [Fact]
        public void The_run_code_is_never_covered()
        {
            float row = Row(1080), y = NoticePlace.Y(1080, row, 0f);
            float under = NoticePlace.Clear(1080, 700f, y, 520f, row, 860f, 6f, 200f, 60f, 0f);
            Assert.Equal(74f, under);                                          // below the box, with the 8 px gap
            Assert.Equal(y, NoticePlace.Clear(1080, 700f, y, 520f, row, 0f, 6f, 200f, 60f, 0f));   // box off to the left: unchanged
            Assert.Equal(y, NoticePlace.Clear(1080, 700f, y, 520f, row, 860f, 6f, 0f, 0f, 0f));    // no box now
            // a box at the bottom with no room under it: the stack goes over it, the gap kept
            float over = NoticePlace.Clear(1080, 700f, 1000f, 520f, row, 860f, 1010f, 200f, 60f, 0f);
            Assert.True(over >= 0f && over + row + 8f <= 1010f);
        }

        // T-2552: a notice never runs under the timer's card (top right): beside it it stays, over it it goes under
        [Fact]
        public void The_timer_card_is_never_run_under()
        {
            float row = Row(1080), y = NoticePlace.Y(1080, row, 0f);
            Assert.Equal(y, NoticePlace.Clear(1080, 660f, y, 600f, row, 1600f, 40f, 300f, 260f, 0f));   // a one-line notice: beside it
            float under = NoticePlace.Clear(1080, 290f, y, 1340f, 2f * row, 1600f, 40f, 300f, 260f, 0f);   // two lines reaching it
            Assert.Equal(308f, under);
        }

        // T-2544 checker: the menu open in a run - under the code would lie over the tab names
        [Fact]
        public void The_run_code_and_the_tabs_are_both_kept_clear()
        {
            float row = Row(1080), tabs = MenuFrame.TabsTextTop(1080);
            float y = NoticePlace.Y(1080, row, tabs);
            float got = NoticePlace.Clear(1080, 700f, y, 520f, row, 860f, 6f, 200f, 60f, tabs);
            bool overTabs = got < tabs && got + row > tabs - 8f;
            bool overCode = got < 66f && got + row > 6f;
            Assert.False(overTabs);
            Assert.False(overCode);
            Assert.Equal((float)System.Math.Floor(1080 - 8f - row), got);       // the bottom, as Y does
        }

        [Fact]
        public void No_menu_the_usual_place()
        {
            Assert.Equal(29f, NoticePlace.Y(768, Row(768), 0f));
            Assert.Equal(34f, NoticePlace.Y(1080, Row(1080), 0f));
        }

        [Fact]
        public void At_1366x768_it_keeps_a_gap_to_the_tabs()
        {
            float tabs = MenuFrame.TabsTextTop(768);
            float y = NoticePlace.Y(768, Row(768), tabs);
            Assert.True(y >= 0f && y < 29f);
            Assert.True(y + Row(768) <= tabs - 6f);
        }

        [Fact]
        public void At_1080_one_notice_stays()
        {
            Assert.Equal(34f, NoticePlace.Y(1080, Row(1080), MenuFrame.TabsTextTop(1080)));
        }

        // I-1265: at 1366x768 with the code box at y 50 (a 40 px code, about 44 high) and the F2 menu open, there is
        // no room between the box and the tabs, so the notice goes over the box, at y 6 (over the menu's title row).
        // The tester saw none there once: the place is right, why it did not draw is for a look in game.
        [Fact]
        public void Code_box_at_50_of_768_with_the_menu_sends_the_notice_to_the_bottom()
        {
            float tabs = MenuFrame.TabsTextTop(768), row = Row(768);
            float y = NoticePlace.Y(768, row, tabs);
            y = NoticePlace.Clear(768, 423f, y, 520f, row, 610f, 50f, 146f, 44f, tabs);
            Assert.Equal(6f, y);
        }

        [Fact]
        public void A_stack_too_tall_for_the_room_goes_to_the_bottom()
        {
            float h = Row(768) * 2f + 5f;
            float y = NoticePlace.Y(768, h, MenuFrame.TabsTextTop(768));
            Assert.Equal(768f - 7f - h, y);
        }
    }
}
