using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class ParkedTests
    {
        [Fact]
        public void Goes_away_and_comes_back()
        {
            Parked p = new Parked();
            float away = p.Park(12f);
            Assert.Equal(12f - Parked.Away, away);
            Assert.Equal(away, p.Park(away));   // every frame: the same place
            Assert.Equal(12f, p.Back(away));
            Assert.False(p.On);
        }

        [Fact]
        public void Says_where_it_belongs_while_away()
        {
            Parked p = new Parked();
            Assert.Equal(12f, p.Home(12f));
            float away = p.Park(12f);
            Assert.Equal(12f, p.Home(away));
            Assert.Equal(40f, p.Home(40f));   // the game has placed it anew
        }

        [Fact]
        public void A_place_the_game_sets_meanwhile_is_the_one_kept()
        {
            Parked p = new Parked();
            p.Park(12f);
            float away = p.Park(40f);
            Assert.Equal(40f, p.Back(away));
        }

        [Fact]
        public void Never_parked_or_placed_again_is_left_alone()
        {
            Parked p = new Parked();
            Assert.Equal(7f, p.Back(7f));
            p.Park(12f);
            Assert.Equal(30f, p.Back(30f));
        }
    }
}
