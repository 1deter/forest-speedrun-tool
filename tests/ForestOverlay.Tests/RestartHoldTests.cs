using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class RestartHoldTests
    {
        [Fact]
        public void NoReader_NeverHolds()
        {
            RestartHold h = new RestartHold();
            Assert.False(h.Begin(false));
            Assert.False(h.Holding);
            Assert.Equal(RestartHold.EndReason.NoReader, h.LastEnd);
            Assert.Equal(0.02f, h.ClockDt(0.02f));
        }

        [Fact]
        public void HoldsUntilInput_ClockStandsIncludingTheInputFrame()
        {
            RestartHold h = new RestartHold();
            Assert.True(h.Begin(true));
            Assert.False(h.Update(false, false, false, true));
            Assert.True(h.Holding);
            Assert.Equal(0f, h.ClockDt(0.5f));
            Assert.True(h.Update(true, false, false, true));
            Assert.False(h.Holding);
            Assert.Equal(RestartHold.EndReason.Input, h.LastEnd);
            Assert.Equal(0f, h.ClockDt(0.016f));        // the input frame
            h.Update(false, false, false, true);
            Assert.Equal(0.016f, h.ClockDt(0.016f));    // from the next frame on
        }

        // T-0502: the module calls Update only while Holding, so after the
        // release nothing but ClockDt runs - the clock must count anyway.
        [Fact]
        public void ClockCountsAfterRelease_WithoutFurtherUpdates()
        {
            RestartHold h = new RestartHold();
            Assert.True(h.Begin(true));
            Assert.Equal(0f, h.ClockDt(0.016f));                 // held
            Assert.True(h.Update(true, false, false, true));     // the input
            Assert.Equal(0f, h.ClockDt(0.016f));                 // the input frame
            for (int i = 0; i < 5; i++)
                Assert.Equal(0.016f, h.ClockDt(0.016f));         // every frame after
        }

        [Fact]
        public void DeathOrLeavingEndsIt()
        {
            RestartHold h = new RestartHold();
            h.Begin(true);
            Assert.True(h.Update(false, true, false, true));
            Assert.Equal(RestartHold.EndReason.Died, h.LastEnd);
            h.Begin(true);
            Assert.True(h.Update(false, false, true, true));
            Assert.Equal(RestartHold.EndReason.Left, h.LastEnd);
        }

        [Fact]
        public void ReaderLostMidHold_Ends()
        {
            RestartHold h = new RestartHold();
            h.Begin(true);
            Assert.True(h.Update(false, false, false, false));
            Assert.Equal(RestartHold.EndReason.NoReader, h.LastEnd);
        }

        [Fact]
        public void NoInput_HoldsIndefinitely_PauseDoesNotRelease()
        {
            RestartHold h = new RestartHold();
            h.Begin(true);
            for (int i = 0; i < 1000; i++) Assert.False(h.Update(false, false, false, true));
            Assert.True(h.Holding);
        }

        [Fact]
        public void BlindReader_EndsAfterTwoSeconds_ButNotWhileSeeing()
        {
            RestartHold h = new RestartHold();
            h.Begin(true);
            for (int i = 0; i < 100; i++) Assert.False(h.Update(false, false, false, true, true, 0.016f));   // 1.6 s
            Assert.False(h.Update(false, false, false, true, false, 0.016f));                                 // sees again: resets
            for (int i = 0; i < 100; i++) Assert.False(h.Update(false, false, false, true, true, 0.016f));
            for (int i = 0; i < 30; i++) h.Update(false, false, false, true, true, 0.016f);
            Assert.False(h.Holding);
            Assert.Equal(RestartHold.EndReason.NoReader, h.LastEnd);
        }

        [Fact]
        public void OnlyRestartCausesHold()
        {
            Assert.True(RestartHold.IsRestartCause("F7 restart"));
            Assert.True(RestartHold.IsRestartCause("start-state restore"));
            Assert.True(RestartHold.IsRestartCause("auto-restart"));
            Assert.False(RestartHold.IsRestartCause("Go"));
            Assert.False(RestartHold.IsRestartCause("spot reached"));
        }

        [Fact]
        public void Cancel_DropsTheHold()
        {
            RestartHold h = new RestartHold();
            h.Begin(true);
            h.Cancel();
            Assert.False(h.Holding);
            Assert.False(h.Update(true, false, false, true));
        }
    }
}
