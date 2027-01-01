using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // How old the flames of a replay's fire are (Data/FlameAge, I-1564).
    public class FlameAgeTests
    {
        private const float Dt = 1f / 60f;

        private static bool Told(ref FlameAge a, float lit, float passed, out float by)
        {
            by = lit;
            return a.Wrong(ref by, passed);
        }

        [Fact]
        public void LitAsTheReplayPlaysItGrowsByItself()
        {
            FlameAge a = new FlameAge();
            float by;
            for (int i = 0; i < 900; i++) Assert.False(Told(ref a, i * Dt, Dt, out by));
        }

        [Theory]
        [InlineData(0.004f)]
        [InlineData(0.012f)]
        [InlineData(0.03f)]
        public void FirstSeenAFrameAfterItWasLitItGrowsByItselfToo(float first)
        {
            FlameAge a = new FlameAge();
            float by;
            for (int i = 0; i < 300; i++) Assert.False(Told(ref a, first + i * Dt, Dt, out by));
        }

        [Fact]
        public void AfterAPausedJumpItIsToldOnceAndHoldsStill()
        {
            FlameAge a = new FlameAge();
            float by;
            Assert.True(Told(ref a, 2f, 0f, out by));
            Assert.Equal(2f, by);
            for (int i = 0; i < 100; i++) Assert.False(Told(ref a, 2f, 0f, out by));
            for (int i = 0; i < 900; i++) Assert.False(Told(ref a, 2f + i * Dt, Dt, out by));
        }

        [Fact]
        public void OneLitForLongIsFullGrown()
        {
            FlameAge a = new FlameAge();
            float by;
            Assert.True(Told(ref a, 300f, 0f, out by));
            Assert.Equal(FlameAge.Grown, by);
            Assert.False(Told(ref a, 20f, 0f, out by));    // a jump from old to old: they look the same
            Assert.True(Told(ref a, 1f, 0f, out by));      // back to just after it was lit
            Assert.Equal(1f, by);
        }

        [Fact]
        public void SteppedAlongWhilePausedItHasFlamesAtOnce()
        {
            FlameAge a = new FlameAge();
            float by;
            List<float> told = new List<float>();
            for (int i = 0; i < 90; i++) if (Told(ref a, i / 30f, 0f, out by)) told.Add(by);
            Assert.True(told[0] < 0.2f, "first told at " + told[0]);
            Assert.InRange(told.Count, 5, 7);              // not in every frame: each makes them anew
        }

        [Theory]
        [InlineData(1.7f, 2f, 4f, 3.4f)]     // a flame at twice the clock, its particles live 4 of its own seconds
        [InlineData(1.7f, 1f, 4f, 1.7f)]
        [InlineData(5f, 2f, 4f, 5f)]         // no more than until the first have died
        [InlineData(0.5f, 0f, 4f, 0.5f)]
        public void AFlameIsWorkedOutInItsOwnSeconds(float lit, float speed, float life, float want)
        {
            Assert.Equal(want, FlameAge.Own(lit, speed, life), 3);
        }

        [Fact]
        public void AJumpOnInsideTheFireIsToldAgain()
        {
            FlameAge a = new FlameAge();
            float by;
            Assert.True(Told(ref a, 1.73f, 0f, out by));
            Assert.True(Told(ref a, 4.8f, 0f, out by));
            Assert.Equal(4.8f, by, 3);
        }

        [Fact]
        public void GoneAndBackItBeginsAnew()
        {
            FlameAge a = new FlameAge();
            float by;
            Assert.True(Told(ref a, 9f, 0f, out by));
            a.Off();
            Assert.True(Told(ref a, 9f, 0f, out by));
        }

        [Fact]
        public void ATrackSaysForHowLongItHasBeenOn()
        {
            PartTrack p = new PartTrack(PartTrack.Switch);
            foreach (float[] k in new[] { new[] { 1f, 0f }, new[] { 4f, 1f }, new[] { 6f, 2f }, new[] { 9f, 0f }, new[] { 12f, 1f } })
                p.Steps.Add(new SkyKey { T = k[0], V = k[1] });
            Assert.Equal(0f, p.OnFor(2f));
            Assert.Equal(1f, p.OnFor(5f));
            Assert.Equal(4f, p.OnFor(8f));      // another look of the same fire
            Assert.Equal(0f, p.OnFor(10f));
            Assert.Equal(8f, p.OnFor(20f));

            PartTrack before = new PartTrack(PartTrack.Switch);     // it burnt before the run
            before.Steps.Add(new SkyKey { T = 0f, V = 1f });
            float lit = before.OnFor(1f);
            Assert.True(new FlameAge().Wrong(ref lit, 0f));
            Assert.Equal(FlameAge.Grown, lit);
        }
    }
}
