using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class KeptPlaceTests
    {
        [Fact]
        public void Asleep_and_lifted_goes_back_each_time()
        {
            KeptPlace k = new KeptPlace(true);
            Assert.False(k.Step(0.1f, false, 0f, 0f));
            Assert.True(k.Step(0.5f, true, 0f, 27f));
            Assert.False(k.Step(0.6f, true, 0f, 0f));
            Assert.True(k.Step(9f, true, 0.2f, 29f));   // later than the one look at 4.5 s
            Assert.Equal(2, k.Times);
            Assert.Equal(0.5f, k.First);
            Assert.Equal(9f, k.Last);
            Assert.Equal(29f, k.Highest);
            Assert.True(k.FirstAsleep);
        }

        [Fact]
        public void Asleep_beside_or_under_its_place_goes_back()
        {
            Assert.True(new KeptPlace(true).Step(3f, true, 6f, 0f));
            Assert.True(new KeptPlace(true).Step(3f, true, 0f, -27f));
            Assert.False(new KeptPlace(true).Step(3f, true, 0.8f, 0.5f));
        }

        [Fact]
        public void Lifted_awake_goes_back_too()
        {
            Assert.True(new KeptPlace(false).Step(2f, false, 0f, 27f));
            Assert.True(new KeptPlace(true).Step(2f, false, 0f, 27f));
        }

        [Fact]
        public void One_that_walks_is_left_alone()
        {
            KeptPlace awake = new KeptPlace(false);
            Assert.False(awake.Step(2f, false, 15f, 3f));
            Assert.False(awake.Step(3f, true, 15f, 3f));     // lay down where it liked
            Assert.False(awake.Step(4f, false, 30f, 12f));   // up a slope, far from its place

            KeptPlace woke = new KeptPlace(true);
            Assert.False(woke.Step(1f, true, 0f, 0f));
            Assert.False(woke.Step(2f, false, 4f, 0f));
            Assert.False(woke.Step(9f, true, 12f, 0f));
            Assert.Equal(0, woke.Times);
        }

        [Fact]
        public void One_that_climbs_is_left_alone()
        {
            KeptPlace woke = new KeptPlace(true);
            woke.Step(1f, true, 0f, 0f);
            for (int i = 0; i < 200; i++) Assert.False(woke.Step(2f + i * 0.02f, false, 6f, i * 0.05f));
        }

        [Fact]
        public void Woken_and_put_to_sleep_anew_it_is_still_not_lifted()
        {
            KeptPlace k = new KeptPlace(true);
            k.Step(1f, true, 0f, 0f);
            k.Step(5f, false, 0f, 0f);
            Assert.True(k.Step(5.1f, true, 0f, 27f));
        }

        [Fact]
        public void Not_for_ever()
        {
            Assert.True(new KeptPlace(true).Step(19.9f, true, 0f, 27f));
            Assert.False(new KeptPlace(true).Step(20.1f, true, 0f, 27f));
        }

        [Fact]
        public void One_of_a_ceiling_family_on_the_floor_did_not_hang()
        {
            Assert.False(KeptPlace.Hung(true, 0f));
            Assert.False(KeptPlace.Hung(true, 0.6f));
            Assert.True(KeptPlace.Hung(true, 1.3f));
            Assert.True(KeptPlace.Hung(true, null));    // the floor is further down than we look
            Assert.False(KeptPlace.Hung(false, 26f));
            Assert.False(KeptPlace.Hung(false, null));
        }
    }
}
