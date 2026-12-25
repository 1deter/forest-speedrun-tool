using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-1047: which hand an in-place restore empties, and what it equips
    // the moment the load ends.
    public class HandPlanTests
    {
        [Theory]
        [InlineData(0, true, 1, 0)]    // the save's slot item, back in the hand
        [InlineData(0, true, 2, 1)]    // and one swapped into the loaded bag
        [InlineData(1, false, 2, 1)]   // kept in the hand, and the save has it in the bag
        [InlineData(1, false, 1, 0)]   // equipped from the bag
        [InlineData(20, false, 21, 1)] // a stick put away after the load
        [InlineData(20, false, 19, -1)] // pulled out of the loaded bag, then dropped
        [InlineData(19, true, 19, -1)] // the same, of the kind the save holds
        [InlineData(1, false, 3, 1)]   // never more than one
        [InlineData(20, false, 20, 0)] // pulled out of the loaded bag and put away again
        public void TellsWhatACountIsOffBy(int savedBag, bool inSlot, int now, int extra)
        {
            Assert.Equal(extra, HandPlan.Off(savedBag, inSlot, now));
        }

        private const int Axe = 80, Lighter = 48, Bow = 79, Boots = 200;

        private static List<int> L(params int[] ids) { return new List<int>(ids); }

        [Theory]
        [InlineData(Axe, false)]      // captured: stays
        [InlineData(Lighter, false)]
        [InlineData(Bow, true)]       // another weapon out
        [InlineData(0, false)]        // empty
        public void OnlyAHandWithSomethingElseIsEmptied(int live, bool away)
        {
            Assert.Equal(away, HandPlan.PutAway(live, L(Axe, Lighter)));
        }

        [Fact]
        public void EmptyCaptureOrUnknownEmptiesTheHand()
        {
            Assert.True(HandPlan.PutAway(Axe, L()));
            Assert.True(HandPlan.PutAway(Axe, null));
            Assert.False(HandPlan.PutAway(0, null));
        }

        [Fact]
        public void WornThingsTheCaptureLacksComeOff()
        {
            const int Rebreather = 143;
            Assert.Equal(L(2), HandPlan.TakeOff(L(Bow, 0, Rebreather, 0), L(Axe)));      // T-1081
            Assert.Empty(HandPlan.TakeOff(L(Bow, 0, Rebreather, 0), L(Rebreather)));      // worn at the capture: stays, the hands are not its business
            Assert.Equal(L(2, 3), HandPlan.TakeOff(L(0, 0, Rebreather, Boots), null));   // not known: all, the save's slots go on after the load
            Assert.Empty(HandPlan.TakeOff(L(Axe, Lighter, 0, 0), L()));
            Assert.Empty(HandPlan.TakeOff(null, L()));
        }

        [Fact]
        public void WhatIsWornNeedsNoEquipAfterALoad()   // T-2520
        {
            const int Rebreather = 143;
            Assert.True(HandPlan.IsWorn(L(Axe, 0, Rebreather, Boots), Rebreather));
            Assert.True(HandPlan.IsWorn(L(Axe, 0, Rebreather, Boots), Boots));
            Assert.False(HandPlan.IsWorn(L(Axe, Lighter, Rebreather, 0), Boots));     // not on yet: equipped
            Assert.False(HandPlan.IsWorn(L(Axe, Lighter, 0, 0), Axe));                // a hand: always equipped again
            Assert.False(HandPlan.IsWorn(L(Axe, Lighter, 0, 0), Lighter));
            Assert.False(HandPlan.IsWorn(L(Axe, 0, 0, 0), 0));
            Assert.False(HandPlan.IsWorn(null, Boots));
        }

        [Fact]
        public void AfterAReplayWhatWasWornAtWatchGoesBackOnAndTheStartsComesOff()
        {
            const int Rebreather = 143;
            // the start's slots after the replay: axe in hand, rebreather worn; at WATCH: bow, boots worn (T-1141)
            Assert.Equal(L(2), HandPlan.TakeOff(L(Axe, 0, Rebreather, 0), L(Bow, Boots)));
            List<HandPlan.Step> on = HandPlan.Build(null, L(Bow, Boots), L(Axe));
            Assert.Equal(2, on.Count);
            Assert.Equal(Bow, on[0].Id);
            Assert.Equal(Boots, on[1].Id);   // equipped from the bag like the hands
            Assert.Empty(HandPlan.TakeOff(L(Axe, 0, Rebreather, 0), L(Bow, Rebreather)));   // worn in both: stays on
        }

        [Fact]
        public void ThePutBackWaitsForTheRestoresOwnEquipButNotForever()
        {
            Assert.True(HandPlan.EquipWait(1, 0.5f));    // a replay left at once: the start's equip still runs (T-1142)
            Assert.True(HandPlan.EquipWait(2, 2.6f));    // a cutscene start's ReEquip
            Assert.False(HandPlan.EquipWait(0, 0.5f));   // done
            Assert.False(HandPlan.EquipWait(1, HandPlan.EquipWaitMax));   // dropped unfinished: no longer
        }

        [Fact]
        public void SameHandsNeedNothing()
        {
            Assert.Empty(HandPlan.Build(new[] { Axe, Lighter, -1 }, L(Axe, Lighter), L(Axe, Lighter)));
        }

        [Fact]
        public void MissingItemComesFromTheSavesSlot()
        {
            List<HandPlan.Step> s = HandPlan.Build(new[] { Axe, Lighter, Boots }, L(Axe, Lighter, Boots), L(Lighter, Boots));
            Assert.Single(s);
            Assert.Equal(0, s[0].Slot);
            Assert.Equal(Axe, s[0].Id);
            Assert.False(s[0].FromBag);
        }

        [Fact]
        public void BookCaptureEquipsFromTheBag()
        {
            // T-0487: the save's hand slots are empty, the items in the bag.
            List<HandPlan.Step> s = HandPlan.Build(null, L(Axe, Lighter), L());
            Assert.Equal(2, s.Count);
            Assert.True(s[0].FromBag);
            Assert.True(s[1].FromBag);
        }

        [Fact]
        public void SlotSaveWithoutACaptureUsesItsSlots()
        {
            List<HandPlan.Step> s = HandPlan.Build(new[] { Bow, 0 }, null, L());
            Assert.Single(s);
            Assert.Equal(Bow, s[0].Id);
        }

        [Fact]
        public void AnItemInBothIsEquippedOnce()
        {
            List<HandPlan.Step> s = HandPlan.Build(new[] { Axe }, L(Axe), null);
            Assert.Single(s);
            Assert.False(s[0].FromBag);
        }

        [Fact]
        public void EmptyCaptureEquipsNothing()
        {
            Assert.Empty(HandPlan.Build(new[] { -1, 0 }, L(), L()));
        }
    }

    public class StreamedScenesTests
    {
        [Theory]
        [InlineData("MainSceneGreebles", true)]
        [InlineData("MainSceneWorldStorySpots", true)]
        [InlineData("ForestMain_v08", false)]
        [InlineData("endgame_streaming", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void OnlyTheRestoresOwnScenesKeepLookups(string scene, bool keeps)
        {
            Assert.Equal(keeps, StreamedScenes.KeepsLookups(scene));
        }

        [Theory]
        [InlineData("endgame_streaming", true)]
        [InlineData("endgame_animPrefabs", true)]
        [InlineData("ForestMain_v08", false)]
        [InlineData(null, false)]
        public void EndgameScenes(string scene, bool endgame)
        {
            Assert.Equal(endgame, StreamedScenes.IsEndgame(scene));
        }
    }
}
