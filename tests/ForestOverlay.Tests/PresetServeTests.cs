using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0469 (checker fault 1): one timeout owner, and never the runner's
    // slot during a run start.
    public class PresetServeTests
    {
        [Fact]
        public void APracticeLoad_ExpiresOnItsOwnClock()
        {
            Assert.False(PresetServe.Expired(false, 10f, 130f, 120f));
            Assert.True(PresetServe.Expired(false, 10f, 130.5f, 120f));
        }

        [Fact]
        public void ARunStartsLoad_NeverExpiresHere()
        {
            Assert.False(PresetServe.Expired(true, 10f, 10f + 121f, 120f));
            Assert.False(PresetServe.Expired(true, 10f, 10f + 10000f, 120f));
        }

        [Theory]
        // key, serving, save, run start -> read
        [InlineData(false, true, true, true, ResumeRead.Slot)]       // another key: untouched
        [InlineData(true, true, true, true, ResumeRead.Pending)]     // the preset is served
        [InlineData(true, true, true, false, ResumeRead.Pending)]
        [InlineData(true, false, true, true, ResumeRead.Nothing)]    // serve gone mid run start: never the slot
        [InlineData(true, true, false, true, ResumeRead.Nothing)]    // level data pending: Resume is replaced, a read is not the slot's
        [InlineData(true, false, false, false, ResumeRead.Slot)]     // no load of ours: the game's own
        [InlineData(true, true, false, false, ResumeRead.Slot)]      // a practice data load: Resume is replaced, a read stays the game's
        public void Read(bool key, bool serving, bool save, bool runStart, ResumeRead want)
        {
            Assert.Equal(want, PresetServe.Read(key, serving, save, runStart));
        }

        [Theory]
        // serving, save, run start -> Resume
        [InlineData(true, true, true, ResumeRead.Slot)]        // the game's own Resume reads the preset
        [InlineData(true, false, true, ResumeRead.Pending)]    // a capture run start: data in Resume's place
        [InlineData(true, false, false, ResumeRead.Pending)]   // a practice title load
        [InlineData(false, true, true, ResumeRead.Nothing)]    // serve gone mid run start: Resume skipped
        [InlineData(false, false, true, ResumeRead.Nothing)]
        [InlineData(false, false, false, ResumeRead.Slot)]     // no load of ours
        public void Resume(bool serving, bool save, bool runStart, ResumeRead want)
        {
            Assert.Equal(want, PresetServe.Resume(serving, save, runStart));
        }
    }
}
