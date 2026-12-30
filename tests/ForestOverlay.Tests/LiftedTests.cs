using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class LiftedTests
    {
        [Fact]
        public void Held_off_its_place_by_a_changing_amount_and_back_exactly()
        {
            Lifted l = new Lifted();
            float y = l.At(-300f, 50f);
            Assert.Equal(-250f, y);
            y = l.At(y, 50f);              // every frame: the same place
            Assert.Equal(-250f, y);
            y = l.At(y, 20f);              // sliding back down
            Assert.Equal(-280f, y);
            Assert.Equal(20f, l.By);
            y = l.At(y, 0f);
            Assert.Equal(-300f, y);
            Assert.Equal(-300f, l.Back(y));
            Assert.False(l.On);
            Assert.Equal(0f, l.By);
        }

        [Fact]
        public void Back_from_any_amount_is_its_own_place()
        {
            Lifted l = new Lifted();
            float y = l.At(12.5f, 37.25f);
            Assert.Equal(12.5f, l.Back(y));
        }

        [Fact]
        public void A_place_the_game_sets_meanwhile_becomes_its_own()
        {
            Lifted l = new Lifted();
            l.At(-300f, 50f);
            float y = l.At(-420f, 50f);    // a new screen size: the game placed it again
            Assert.Equal(-370f, y);
            Assert.Equal(-420f, l.Back(y));
        }

        [Fact]
        public void Never_held_or_placed_again_before_the_end_is_left_alone()
        {
            Lifted l = new Lifted();
            Assert.Equal(7f, l.Back(7f));
            l.At(-300f, 50f);
            Assert.Equal(-420f, l.Back(-420f));
            l.At(-300f, 50f);
            l.Forget();
            Assert.Equal(-250f, l.Back(-250f));
        }
    }
}
