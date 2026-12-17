using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0783 (forest-ux I-0219): a mode title stays centred and clear of the screen edges and of
    // the tool title on its line; the spot's name is cut to what is left.
    public class ModeTitleFitTests
    {
        [Fact]
        public void Without_the_tool_title_the_room_is_the_screen_less_its_margins()
        {
            Assert.Equal(944f, ModeTitleFit.Room(1024f, 40f, false, 0f, 0f, 24f));
        }

        [Fact]
        public void The_tool_title_at_the_left_narrows_it_on_both_sides()
        {
            // centre 512; the title ends at 300 -> half 512 - 300 - 24 = 188
            Assert.Equal(376f, ModeTitleFit.Room(1024f, 40f, true, 10f, 300f, 24f));
        }

        [Fact]
        public void The_tool_title_at_the_right_narrows_it_too()
        {
            Assert.Equal(376f, ModeTitleFit.Room(1024f, 40f, true, 724f, 1014f, 24f));
        }

        [Fact]
        public void A_title_across_the_centre_is_not_avoided()
        {
            Assert.Equal(944f, ModeTitleFit.Room(1024f, 40f, true, 400f, 600f, 24f));
        }

        [Fact]
        public void The_detail_gets_what_the_word_leaves()
        {
            Assert.Equal(200f, ModeTitleFit.DetailRoom(376f, 160f, 16f));
            Assert.Equal(0f, ModeTitleFit.DetailRoom(100f, 160f, 16f));
        }
    }
}
