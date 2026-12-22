using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class SpotSoundsTests
    {
        [Theory]
        [InlineData(0, 0f, false)]       // the split's own frame
        [InlineData(1, 0.016f, false)]   // the finish's frame, one later: still waiting (it drops it)
        [InlineData(2, 0.033f, false)]   // 60 fps: two frames are under 50 ms
        [InlineData(3, 0.05f, true)]
        [InlineData(2, 0.2f, true)]      // 10 fps: two frames
        [InlineData(1, 0.5f, false)]     // one long frame: the finish can still be in the next
        [InlineData(10, 0.04f, false)]   // 240 fps: 40 ms, under the 50 ms hold (more than a 1/30 s step)
        public void TheCheckpointSoundWaitsForAFinish(int frames, float seconds, bool due)
        {
            Assert.Equal(due, SpotSounds.CheckpointDue(frames, seconds));
        }
    }
}
