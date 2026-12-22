using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class FrameHoldTests
    {
        [Fact]
        public void Held_while_asked_and_lapses_after()
        {
            FrameHold h = new FrameHold();
            Assert.False(h.Held(0));
            h.Ask(10);
            Assert.True(h.Held(10));
            Assert.True(h.Held(10 + FrameHold.Lapse));
            Assert.False(h.Held(11 + FrameHold.Lapse));
        }

        [Fact]
        public void One_asker_stopping_leaves_the_other()
        {
            FrameHold h = new FrameHold();
            h.Ask(5);   // noclip and a replay
            h.Ask(5);
            h.Ask(9);   // only one of them now
            Assert.True(h.Held(10));
        }
    }
}
