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
            float under = NoticePlace.Clear(1080, 700f, y, 520f, row, 860f, 6f, 200f, 60f);
            Assert.True(under >= 66f);                                         // below the box, with the gap
            Assert.Equal(74f, under);
            Assert.Equal(y, NoticePlace.Clear(1080, 700f, y, 520f, row, 0f, 6f, 200f, 60f));   // box off to the left: unchanged
            Assert.Equal(y, NoticePlace.Clear(1080, 700f, y, 520f, row, 860f, 6f, 0f, 0f));    // no box now
            // a box at the bottom with no room under it: the stack goes over it
            float over = NoticePlace.Clear(1080, 700f, 1000f, 520f, row, 860f, 1010f, 200f, 60f);
            Assert.True(over + row <= 1010f);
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

        [Fact]
        public void A_stack_too_tall_for_the_room_goes_to_the_bottom()
        {
            float h = Row(768) * 2f + 5f;
            float y = NoticePlace.Y(768, h, MenuFrame.TabsTextTop(768));
            Assert.Equal(768f - 7f - h, y);
        }
    }
}
