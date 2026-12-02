using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class GameExcuseTests
    {
        [Fact]
        public void FastForwardAddsNMinusOneTimesRealTime()
        {
            var e = new GameExcuse();
            for (int i = 0; i < 100; i++) e.Frame(0.1f, 0.01f, true);   // 100 frames, 1 s real at timeScale 10
            Assert.Equal(9000.0, e.Ms, 0);
        }

        [Fact]
        public void LoadAndSavestateFramesLikewise()
        {
            var e = new GameExcuse();
            e.Frame(0.05f, 0.01f, true);   // a load / savestate action: excused by the caller
            Assert.Equal(40.0, e.Ms, 3);
        }

        [Fact]
        public void NormalPlayAddsNothing()
        {
            var e = new GameExcuse();
            for (int i = 0; i < 600; i++) e.Frame(0.016f, 0.016f, false);
            Assert.Equal(0.0, e.Ms);
        }

        [Fact]
        public void UnexcusedSpeedUpIsNotExcused()
        {
            var e = new GameExcuse();
            e.Frame(0.04f, 0.02f, false);   // a cheat at x2: stays on the clock for the site to flag
            Assert.Equal(0.0, e.Ms);
        }

        [Fact]
        public void SlowFramesAndResetAddNothing()
        {
            var e = new GameExcuse();
            e.Frame(0.005f, 0.01f, true);
            Assert.Equal(0.0, e.Ms);
            e.Frame(0.05f, 0.01f, true);
            e.Reset();
            Assert.Equal(0.0, e.Ms);
        }
    }
}
