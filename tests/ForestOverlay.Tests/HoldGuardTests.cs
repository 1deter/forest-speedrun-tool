using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // Hold to restart (T-0516): a tap under 30 s fires at once; past it the
    // key must be held 0.5 s, letting go early does nothing; the ring's
    // fill; and its pixels (RingPixels).
    // ------------------------------------------------------------------
    public class HoldGuardTests
    {
        private const float Frame = 0.1f;

        [Fact]
        public void ATapUnderTheThresholdFiresAtOnce()
        {
            HoldGuard g = new HoldGuard();
            Assert.True(g.Step(true, true, 29.9, Frame));
            Assert.False(g.Holding);
            Assert.Equal(0f, g.Progress);
        }

        [Fact]
        public void ATapWithNoAttemptRunningFiresAtOnce()
        {
            HoldGuard g = new HoldGuard();
            Assert.True(g.Step(true, true, -1, Frame));
        }

        [Fact]
        public void PastTheThresholdATapDoesNothing()
        {
            HoldGuard g = new HoldGuard();
            Assert.False(g.Step(true, true, 30, Frame));
            Assert.True(g.Holding);
            Assert.False(g.Step(false, false, 30.1, Frame));   // let go
            Assert.False(g.Holding);
            for (int i = 0; i < 10; i++) Assert.False(g.Step(false, false, 31, Frame));
        }

        [Fact]
        public void PastTheThresholdAFullHoldFiresOnce()
        {
            HoldGuard g = new HoldGuard();
            Assert.False(g.Step(true, true, 271, Frame));
            Assert.False(g.Step(false, true, 271, 0.2f));
            Assert.Equal(0.4f, g.Progress, 3);
            Assert.False(g.Step(false, true, 271, 0.2f));
            Assert.True(g.Step(false, true, 271, 0.2f));        // 0.6 s held
            Assert.False(g.Holding);
            // Still held: nothing more until a new press.
            for (int i = 0; i < 20; i++) Assert.False(g.Step(false, true, 0, Frame));
        }

        [Fact]
        public void AnEarlyReleaseDrainsTheRing()
        {
            HoldGuard g = new HoldGuard();
            g.Step(true, true, 40, Frame);
            g.Step(false, true, 40, 0.25f);
            Assert.Equal(0.5f, g.Progress, 3);
            Assert.False(g.Step(false, false, 40, Frame));
            Assert.Equal(0.5f, g.Progress, 3);                  // drains from where it was
            g.Step(false, false, 40, 0.03f);
            Assert.True(g.Progress < 0.5f && g.Progress > 0f);
            g.Step(false, false, 40, 0.2f);
            Assert.Equal(0f, g.Progress);
        }

        [Fact]
        public void TheThresholdIsReadWhenTheKeyGoesDown()
        {
            HoldGuard g = new HoldGuard();
            Assert.False(g.Step(true, true, 30.5, Frame));
            // The attempt ends mid hold (its timer gone): the hold still decides.
            Assert.False(g.Step(false, true, -1, 0.2f));
            Assert.True(g.Step(false, true, -1, 0.4f));
        }

        [Fact]
        public void TheSettingsMoveTheRule()
        {
            HoldGuard g = new HoldGuard();
            g.AfterSeconds = 10f;
            g.HoldSeconds = 1f;
            Assert.False(g.Step(true, true, 12, Frame));
            Assert.False(g.Step(false, true, 12, 0.6f));
            Assert.True(g.Step(false, true, 12, 0.5f));

            g.AfterSeconds = 0f;                                 // every press of a running attempt held
            Assert.False(g.Step(true, true, 0, Frame));
            g.Cancel();
            Assert.False(g.Holding);
        }

        [Fact]
        public void AHoldOfZeroSecondsTurnsTheGuardOff()
        {
            HoldGuard g = new HoldGuard();
            g.HoldSeconds = 0f;
            Assert.True(g.Step(true, true, 999, Frame));
        }

        [Fact]
        public void CancelDropsAHold()
        {
            HoldGuard g = new HoldGuard();
            g.Step(true, true, 60, Frame);
            g.Step(false, true, 60, 0.2f);
            g.Cancel();
            Assert.Equal(0f, g.Progress);
            Assert.False(g.Step(false, true, 60, 1f));
        }

        [Fact]
        public void TheSettingsStepFromTheNearestValue()
        {
            Assert.Equal(45f, HoldGuard.StepFrom(HoldGuard.AfterSteps, 30f, +1));
            Assert.Equal(20f, HoldGuard.StepFrom(HoldGuard.AfterSteps, 30f, -1));
            Assert.Equal(30f, HoldGuard.StepFrom(HoldGuard.AfterSteps, 33f, 0));      // a hand-edited value snaps
            Assert.Equal(0f, HoldGuard.StepFrom(HoldGuard.HoldSteps, 0f, -1));        // the ends hold
            Assert.Equal(2f, HoldGuard.StepFrom(HoldGuard.HoldSteps, 9f, +1));
            Assert.Equal("0.5 s", HoldGuard.Seconds(0.5f));
            Assert.Equal("30 s", HoldGuard.Seconds(30f));
        }

        [Fact]
        public void RestartFromCheckpointCountsFromTheCheckpointsTime()
        {
            Assert.Equal(25000L, HoldGuard.SinceCheckpointMs(505000, 480f));    // 8:25 on the clock, checkpoint at 8:00
            Assert.Equal(0L, HoldGuard.SinceCheckpointMs(480000, 480f));
            Assert.Equal(300000L, HoldGuard.SinceCheckpointMs(300000, 480f));   // not there yet: the run's own clock
            Assert.Equal(-1L, HoldGuard.SinceCheckpointMs(-1, 0f));             // no running timer
            HoldGuard g = new HoldGuard();
            Assert.True(g.Step(true, true, HoldGuard.SinceCheckpointMs(505000, 480f) / 1000.0, Frame));   // 25 s in: a tap
            Assert.False(g.Step(true, true, HoldGuard.SinceCheckpointMs(515000, 480f) / 1000.0, Frame));  // 35 s in: a hold
        }

        // --- RingPixels ---

        private static int Alpha(byte[] px, int size, int col, int row) { return px[(row * size + col) * 4 + 3]; }
        private static int Red(byte[] px, int size, int col, int row) { return px[(row * size + col) * 4]; }

        [Fact]
        public void TheRingIsADarkDiscWithATrack()
        {
            const int n = 56;
            byte[] px = new byte[n * n * 4];
            RingPixels.Fill(px, n, 0f, 227, 195, 0);
            Assert.Equal(0, Alpha(px, n, 0, 0));                 // a corner: outside
            int centre = Alpha(px, n, 28, 28);
            Assert.InRange(centre, 85, 95);                      // the disc, 0.35
            Assert.Equal(0, Red(px, n, 28, 28));                 // black
            // On the track at the top (pixel centre 24.5 out): lighter and more opaque than the disc.
            Assert.True(Alpha(px, n, 28, 28 + 24) > centre);
            Assert.True(Red(px, n, 28, 28 + 24) > 0);
        }

        [Fact]
        public void TheArcGrowsClockwiseFromTheTop()
        {
            const int n = 56;
            byte[] px = new byte[n * n * 4];
            RingPixels.Fill(px, n, 0.3f, 230, 64, 64);
            // Rows go bottom first: row 28 + 25 is the top, col 28 + 25 the right.
            int right = (28 * n + 28 + 25) * 4;                  // a quarter turn: on the arc
            Assert.Equal(230, px[right]);
            Assert.Equal(64, px[right + 1]);
            Assert.Equal(255, px[right + 3]);
            int left = (28 * n + 28 - 25) * 4;                   // three quarters: the track, grey
            Assert.True(px[left] > 0);
            Assert.Equal(px[left], px[left + 1]);

            RingPixels.Fill(px, n, 1f, 230, 64, 64);
            Assert.Equal(64, px[left + 1]);                      // full: the arc all round
        }
    }
}
