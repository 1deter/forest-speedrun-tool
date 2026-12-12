using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // When `first-input` fires (T-0536 slice 1): the rising edge after the
    // still time, and run mode's rearm at control - a key held through the
    // load starts the clock on the next reading instead of never.
    // ------------------------------------------------------------------
    public class FirstInputGateTests
    {
        [Fact]
        public void AFreshGateNeedsTheStillTimeBeforeItFires()
        {
            FirstInputGate g = new FirstInputGate();
            Assert.False(g.Update(true, false, 0f));     // held since before the first reading
            Assert.False(g.Update(false, false, 1f));    // released: the still time starts
            Assert.False(g.Update(false, false, 1.1f));
            Assert.False(g.Update(true, false, 1.2f));   // pressed after 0.2 s: too soon
            Assert.False(g.Update(false, false, 1.3f));
            Assert.False(g.Update(false, false, 1.6f));
            Assert.True(g.Update(true, false, 2f));      // 0.25 s still, then a press
        }

        [Fact]
        public void AHeldInputFiresOnceUntilReleasedForTheStillTime()
        {
            FirstInputGate g = new FirstInputGate();
            g.Update(false, false, 0f);
            g.Update(false, false, 0.25f);
            Assert.True(g.Update(true, false, 0.3f));
            for (int i = 1; i <= 100; i++) Assert.False(g.Update(true, false, 0.3f + i * 0.1f));   // 10 s held
            Assert.False(g.Update(false, false, 11f));
            Assert.False(g.Update(true, false, 11.1f));  // a short release is the same press
            Assert.False(g.Update(false, false, 11.2f));
            Assert.False(g.Update(false, false, 11.5f));
            Assert.True(g.Update(true, false, 11.6f));
        }

        [Fact]
        public void HeldThroughForgetDoesNotFire()
        {
            // The hole proved live (T-0536 notes 2 A): a key held through a
            // load walks the player and no event comes.
            FirstInputGate g = new FirstInputGate();
            g.Update(false, false, 0f);
            g.Update(false, false, 0.3f);
            Assert.True(g.Update(true, false, 0.4f));
            g.Forget();                                   // the title screen / the load
            for (int i = 0; i < 50; i++) Assert.False(g.Update(true, false, 20f + i * 0.2f));
            Assert.True(g.Fired);
        }

        [Fact]
        public void HeldAtRearmFiresOnTheNextUpdate()
        {
            FirstInputGate g = new FirstInputGate();
            g.Forget();
            Assert.False(g.Update(true, false, 5f));      // the load's last frame: held, no event
            g.Rearm();                                    // run mode armed the clock at control
            Assert.True(g.Rearmed);
            Assert.True(g.Update(true, false, 5.016f));   // the first frame of control
            Assert.False(g.Rearmed);
            Assert.False(g.Update(true, false, 5.033f));  // once
        }

        [Fact]
        public void RearmWithNothingHeldWaitsForTheFirstPress()
        {
            FirstInputGate g = new FirstInputGate();
            g.Forget();
            g.Rearm();
            Assert.False(g.Update(false, false, 5f));     // looking around: still primed
            Assert.False(g.Update(false, false, 5.05f));
            Assert.True(g.Update(true, false, 5.1f));     // the first step, no still time needed
            Assert.False(g.Update(true, false, 5.2f));
        }

        [Fact]
        public void ARearmWaitsThroughBlockedReadings()
        {
            // A placement or a cursor on screen in the frames after the
            // arming does not lose the held key.
            FirstInputGate g = new FirstInputGate();
            g.Forget();
            g.Rearm();
            Assert.False(g.Update(false, true, 5f));
            Assert.False(g.Update(false, true, 5.1f));
            Assert.True(g.Rearmed);
            Assert.True(g.Update(true, false, 5.2f));
        }

        [Fact]
        public void ForgetDropsARearm()
        {
            FirstInputGate g = new FirstInputGate();
            g.Rearm();
            g.Forget();                                   // back to the title screen before control
            Assert.False(g.Rearmed);
            Assert.False(g.Update(true, false, 9f));
        }

        [Fact]
        public void ABlockedReadingLeavesItFired()
        {
            // A menu's cursor / a teleport: the next event needs a release,
            // the still time and a new press (as before the gate).
            FirstInputGate g = new FirstInputGate();
            g.Update(false, false, 0f);
            g.Update(false, false, 0.3f);                 // ready to fire
            Assert.False(g.Update(false, true, 0.4f));    // a cursor showed
            Assert.False(g.Update(true, false, 0.5f));    // an input right after: not the event
            Assert.False(g.Update(false, false, 0.6f));
            Assert.False(g.Update(false, false, 0.9f));
            Assert.True(g.Update(true, false, 1f));
        }
    }
}
