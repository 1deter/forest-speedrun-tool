using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // What the bug hunt in the replays proved (T-1363 to T-1368): each
    // failed before its fix.
    // ------------------------------------------------------------------
    public class ReplayHuntTests
    {
        [Fact]
        public void AReplayUnderTheFirstMoveWaitLeavesTheHealthAsItWas()
        {
            float kept = RestartHold.KeptHealth(-1f, 40f, false);
            for (float h = 40f; h <= 70f; h += 5f) kept = RestartHold.KeptHealth(kept, h, true);   // the replay plays, the game heals
            kept = RestartHold.KeptHealth(kept, 40f, false);                                        // put back as it ends
            Assert.Equal(40f, kept);
            Assert.Equal(40f, RestartHold.KeptHealth(kept, 30f, false));                            // a hit still goes back
        }
    }
}
