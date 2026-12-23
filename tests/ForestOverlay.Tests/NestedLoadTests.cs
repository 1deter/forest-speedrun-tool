using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The run start against a load already under way (T-1560).
    public class NestedLoadTests
    {
        // The game's LevelLoader.Load: 9 for the load, then what it found.
        private float _step = NestedLoad.Default;
        private float BeginLoad() { float found = _step; _step = 9f; return found; }

        [Fact]
        public void ALoadInsideALoadLeavesNineAndItIsPutBack()
        {
            NestedLoad s = new NestedLoad();
            Assert.Equal(0f, s.StuckAt(_step));
            float first = BeginLoad(), second = BeginLoad();
            _step = first;
            _step = second;
            Assert.Equal(9f, _step);
            Assert.Equal(NestedLoad.Default, s.StuckAt(_step));
        }

        [Fact]
        public void TheStepPutBackIsTheOneTheGamePlayedWith()
        {
            NestedLoad s = new NestedLoad();
            Assert.Equal(0f, s.StuckAt(1f / 30f));   // low quality physics
            Assert.Equal(1f / 30f, s.StuckAt(9f));
            Assert.Equal(NestedLoad.Default, new NestedLoad().StuckAt(9f));   // never seen playing
        }

        [Fact]
        public void AStartWaitsUntilTheLoadBeforeItIsOver()
        {
            NestedLoad s = new NestedLoad();
            s.Wait();
            for (int i = 0; i < 100; i++) Assert.False(s.MayStart(true));
            Assert.False(s.MayStart(false));
            Assert.False(s.MayStart(true));    // the operation ends a frame before FinishGameLoad is cleared
            Assert.False(s.MayStart(false));
            Assert.True(s.MayStart(false));
            s.Wait();
            Assert.False(s.MayStart(false));   // the next wait counts anew
        }
    }
}
