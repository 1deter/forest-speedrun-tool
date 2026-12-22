using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class ResetPlanTests
    {
        // bools: 0 axeHeld, 1 lighterHeld, 2 bookHeld, 3 attackBool
        [Fact]
        public void SameHandsAndASwingIsCutAndItsBoolSwitchedOff()
        {
            bool[] rest = { true, true, false, false };
            bool[] now = { true, true, false, true };
            Assert.True(ResetPlan.SameHands(rest, now, true));
            Assert.True(ResetPlan.CrossFade(true, false, true, true, true));
            Assert.True(ResetPlan.SwitchOff(rest[3], now[3], true));
        }

        [Fact]
        public void BookRestWithLighterNowSwitchesNothingOff()
        {
            bool[] rest = { false, false, true, false };
            bool[] now = { false, true, false, false };
            bool same = ResetPlan.SameHands(rest, now, true);
            Assert.False(same);
            Assert.False(ResetPlan.SwitchOff(rest[1], now[1], same));
        }

        [Fact]
        public void PlacementRestWithAxeAndLighterNowSwitchesNothingOffNorFades()
        {
            bool[] rest = { false, true, false, false };
            bool[] now = { true, true, false, false };
            bool same = ResetPlan.SameHands(rest, now, false);   // the axe view is new
            Assert.False(same);
            Assert.False(ResetPlan.SwitchOff(rest[0], now[0], same));
            Assert.False(ResetPlan.CrossFade(false, false, true, true, same));
        }

        [Fact]
        public void ChangedHandsFadeOnlyATaggedAction()
        {
            Assert.True(ResetPlan.CrossFade(true, false, true, true, false));
            Assert.False(ResetPlan.CrossFade(false, false, true, true, false));
            Assert.True(ResetPlan.CrossFade(false, false, true, false, false));
        }

        [Fact]
        public void AddPutAwayPutsTheStowedHandItemsFirst()
        {
            List<int> held = new List<int> { 48, 199 };
            Assert.Equal(1, ResetPlan.AddPutAway(held, new List<string> { "0:80", "1:48", "2:5" }));
            Assert.Equal(new List<int> { 80, 48, 199 }, held);
            Assert.Equal(0, ResetPlan.AddPutAway(held, null));
        }

        [Fact]
        public void HandsAtWatchAreKnownWithNothingOpenOrTheBookButNotTheInventory()
        {
            Assert.True(ResetPlan.HandsKnown(false, false));   // play: what the hands hold, empty included
            Assert.True(ResetPlan.HandsKnown(true, true));     // the book: its memory, as a capture reads it
            Assert.False(ResetPlan.HandsKnown(true, false));   // the inventory: not confirmed, hands left alone
        }

        [Fact]
        public void AfterAReplayWhatWasHeldIsEquippedAndTheRestPutAway()
        {
            // The spear (56) at WATCH, the start's lighter (48) in the left hand after.
            List<int> wanted = new List<int> { 56 };
            Assert.True(HandPlan.PutAway(48, wanted));
            List<HandPlan.Step> steps = HandPlan.Build(null, wanted, new List<int> { 48 });
            Assert.Single(steps);
            Assert.Equal(56, steps[0].Id);
            Assert.True(steps[0].FromBag);
        }

        [Fact]
        public void HandIdsTakesSlotsZeroAndOneOnly()
        {
            List<int> ids = ResetPlan.HandIds(new List<string> { "0:80", "1:48", "2:199", "x", "1:48" });
            Assert.Equal(new List<int> { 80, 48 }, ids);
            Assert.Empty(ResetPlan.HandIds(null));
        }
    }
}
