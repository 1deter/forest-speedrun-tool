using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class RestartHoldTests
    {
        [Theory]
        [InlineData("F7 restart", true)]
        [InlineData("Go", true)]
        [InlineData("start-state restore", true)]
        [InlineData("segment edit", false)]          // may have waited for a run to finish
        [InlineData("abort", false)]                 // W still down: no new attempt by itself
        [InlineData("checkpoints edited", false)]
        [InlineData("checkpoint restore", false)]    // the clock is resumed
        public void AKeyAlreadyDownStartsTheClockAfterAPlacementOnly(string cause, bool primes)
        {
            Assert.Equal(primes, RestartHold.PrimesFirstInput(cause));
        }

        private static Trigger Start(TriggerKind kind, string evt)
        {
            Trigger t = new Trigger();
            t.Kind = kind;
            t.EventName = evt;
            return t;
        }

        // T-0570 (author 2026-12-09): hold only when the clock runs or
        // starts on the first input.
        [Fact]
        public void Wanted_OnlyForARunningClockOrAFirstInputStart()
        {
            Assert.False(RestartHold.Wanted(false, Start(TriggerKind.Zone, null)));
            Assert.False(RestartHold.Wanted(false, Start(TriggerKind.Item, null)));
            Assert.False(RestartHold.Wanted(false, Start(TriggerKind.Manual, null)));
            Assert.False(RestartHold.Wanted(false, Start(TriggerKind.None, null)));
            Assert.False(RestartHold.Wanted(false, Start(TriggerKind.Event, "hold-interact")));
            Assert.True(RestartHold.Wanted(false, Start(TriggerKind.Event, "first-input")));
            Assert.True(RestartHold.Wanted(false, Start(TriggerKind.Event, "hold-interact|first-input")));
            Assert.True(RestartHold.Wanted(false, Start(TriggerKind.Event, "First-Input")));
            // An event name only matches as an event trigger.
            Assert.False(RestartHold.Wanted(false, Start(TriggerKind.Zone, "first-input")));
            // A checkpoint restore resumes a running clock: always held.
            Assert.True(RestartHold.Wanted(true, Start(TriggerKind.Zone, null)));
        }

        [Fact]
        public void TheWorldWaitsOnlyOnceTheRestoreIsThrough()
        {
            // still placing: time runs (the restore's waits are game time)
            Assert.Equal(RestartHold.World.Leave, RestartHold.WorldStep(true, true, false, false, 1f));
            Assert.Equal(RestartHold.World.Stop, RestartHold.WorldStep(true, false, false, false, 1f));
            Assert.Equal(RestartHold.World.Leave, RestartHold.WorldStep(true, false, false, true, 0f));
            // a new restore during the wait lets time run until it is through
            Assert.Equal(RestartHold.World.Release, RestartHold.WorldStep(true, true, false, true, 0f));
        }

        [Fact]
        public void TheWorldWait_LeavesThePauseMenuAndOtherSpeedsAlone()
        {
            Assert.Equal(RestartHold.World.Leave, RestartHold.WorldStep(true, false, true, true, 0f));
            Assert.Equal(RestartHold.World.Leave, RestartHold.WorldStep(true, false, true, false, 0f));
            // the menu closed and wrote 1: ours again
            Assert.Equal(RestartHold.World.Stop, RestartHold.WorldStep(true, false, false, true, 1f));
            // a fast-forward, or a pause that is not ours: not stopped by us
            Assert.Equal(RestartHold.World.Leave, RestartHold.WorldStep(true, false, false, false, 6f));
            Assert.Equal(RestartHold.World.Leave, RestartHold.WorldStep(true, false, false, false, 0f));
            // switched off in the config: never, and let go if it was on
            Assert.Equal(RestartHold.World.Leave, RestartHold.WorldStep(false, false, false, false, 1f));
            Assert.Equal(RestartHold.World.Release, RestartHold.WorldStep(false, false, false, true, 0f));
        }

        [Fact]
        public void LettingTheWorldGo_WritesOneOnlyOverOurOwnZero()
        {
            Assert.Equal(1f, RestartHold.ReleaseScale(false, 0f));
            Assert.Equal(-1f, RestartHold.ReleaseScale(true, 0f));    // the menu's 0 now: closing it writes 1
            Assert.Equal(-1f, RestartHold.ReleaseScale(false, 1f));
            Assert.Equal(-1f, RestartHold.ReleaseScale(false, 6f));
        }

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
            Assert.True(RestartHold.ClosesCard("F7 restart"));
            Assert.False(RestartHold.ClosesCard("auto-restart"));   // the finish card stays (T-1355)
            Assert.False(RestartHold.ClosesCard("replay ended"));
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

        [Fact]
        public void NothingHurtsAHeldRunnerUntilTheWorldStands()
        {
            Assert.True(RestartHold.KeepsHarmOff(true, false));
            Assert.False(RestartHold.KeepsHarmOff(true, true));     // nothing moves: the hold lapses before he does
            Assert.False(RestartHold.KeepsHarmOff(false, false));   // the frame the hold ends
        }

        [Fact]
        public void AHeldRunnerKeepsTheHealthTheRestoreGaveHim()
        {
            float kept = -1f;
            kept = RestartHold.KeptHealth(kept, 100f, true);    // the runner's old health, the restore still runs
            Assert.Equal(-1f, kept);
            kept = RestartHold.KeptHealth(kept, 40f, false);    // the spot's own
            Assert.Equal(40f, kept);
            kept = RestartHold.KeptHealth(kept, 12f, false);    // a hit
            Assert.Equal(40f, kept);
            kept = RestartHold.KeptHealth(kept, 41f, false);    // the game's own slow regain stays
            Assert.Equal(41f, kept);
            Assert.Equal(41f, RestartHold.KeptHealth(kept, -15f, false));   // a hit that would have killed
            Assert.Equal(-1f, RestartHold.KeptHealth(-1f, 0f, false));      // never his own health
            Assert.Equal(-1f, RestartHold.KeptHealth(kept, 41f, true));   // a second restore starts over
        }
    }
}
