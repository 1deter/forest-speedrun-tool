using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class ReplayBlockTests
    {
        [Fact]
        public void Nothing_is_blocked_before_a_replay()
        {
            Assert.False(new ReplayBlock().Blocks("Inventory", 0));
        }

        [Fact]
        public void Actions_are_blocked_the_held_frame_and_the_next_then_work_again()
        {
            ReplayBlock b = new ReplayBlock();
            b.Hold(100);
            Assert.True(b.Blocks("Inventory", 100));
            Assert.True(b.Blocks("Jump", 101));
            Assert.False(b.Blocks("Inventory", 102));
        }

        [Fact]
        public void The_menu_keeps_Esc_and_Back()
        {
            ReplayBlock b = new ReplayBlock();
            b.Hold(5);
            Assert.False(b.Blocks("Esc", 5));
            Assert.False(b.Blocks("Back", 5));
        }
    }
}
