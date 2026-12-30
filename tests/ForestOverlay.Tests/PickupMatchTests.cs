using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // After a Full load, which pickups did the capture have? Positions from
    // real bridge sessions (cave 5, v0.24.51): the coin pile, a bottle that
    // settled 0.27 m away, the modern axe 1.2 m away.
    // ------------------------------------------------------------------
    public class PickupMatchTests
    {
        private static PickupMatch.Entry E(int id, float x, float y, float z)
        {
            PickupMatch.Entry e;
            e.Id = id;
            e.Position = new Vector3(x, y, z);
            return e;
        }

        private static List<PickupMatch.Entry> Keys(params string[] keys)
        {
            List<PickupMatch.Entry> l = new List<PickupMatch.Entry>();
            foreach (string k in keys)
            {
                PickupMatch.Entry e;
                Assert.True(PickupMatch.TryParse(k, out e), k);
                l.Add(e);
            }
            return l;
        }

        [Fact]
        public void ParsesThePickupKey()
        {
            PickupMatch.Entry e;
            Assert.True(PickupMatch.TryParse(SavestateFile.PickupKey(38, 814.1f, 11.56f, -835.26f), out e));
            Assert.Equal(38, e.Id);
            Assert.Equal(814.1f, e.Position.x, 3);
            Assert.Equal(11.6f, e.Position.y, 3);
            Assert.Equal(-835.3f, e.Position.z, 3);

            Assert.False(PickupMatch.TryParse("", out e));
            Assert.False(PickupMatch.TryParse("38", out e));
            Assert.False(PickupMatch.TryParse("x@1,2,3", out e));
            Assert.False(PickupMatch.TryParse("38@1,2", out e));
        }

        [Fact]
        public void APileTakenBeforeTheCaptureIsUnmatched()
        {
            // Captured: cash elsewhere only. Live: that cash plus the pile.
            List<PickupMatch.Entry> cap = Keys("38@750.8,76.1,625.2");
            List<PickupMatch.Entry> live = new List<PickupMatch.Entry>
            {
                E(38, 750.8f, 76.1f, 625.19f),
                E(38, 814.1f, 11.56f, 835.26f), E(38, 814.21f, 11.56f, 834.68f),
                E(91, 813.94f, 11.66f, 835.38f),
            };
            bool[] m = PickupMatch.Match(cap, live, 2.5f);
            Assert.Equal(new[] { true, false, false, false }, m);
        }

        [Fact]
        public void PartOfAPileTakenLeavesOnlyTheExtras()
        {
            // Three coins close together, one taken: two captured, three live.
            List<PickupMatch.Entry> cap = Keys("91@814.7,11.7,835.3", "91@814.1,11.7,834.6");
            List<PickupMatch.Entry> live = new List<PickupMatch.Entry>
            {
                E(91, 814.74f, 11.66f, 835.28f), E(91, 814.74f, 11.66f, 835.05f), E(91, 814.06f, 11.66f, 834.59f),
            };
            bool[] m = PickupMatch.Match(cap, live, 2.5f);
            int unmatched = 0;
            foreach (bool b in m) if (!b) unmatched++;
            Assert.Equal(1, unmatched);
            Assert.True(m[0]);
            Assert.True(m[2]);
        }

        [Fact]
        public void SettledOrRespawnedElsewhereStillMatches()
        {
            // The bottle 0.27 m off, the modern axe 1.2 m off, and an item
            // at another spawn point 300 m away.
            List<PickupMatch.Entry> cap = Keys("37@818.2,6.6,846.5", "88@-268.7,-67.8,1007.9", "50@0.0,0.0,0.0");
            List<PickupMatch.Entry> live = new List<PickupMatch.Entry>
            {
                E(37, 818.05f, 6.57f, 846.72f), E(88, -269.9f, -68.1f, 1007.4f), E(50, 300f, 0f, 0f),
            };
            Assert.Equal(new[] { true, true, true }, PickupMatch.Match(cap, live, 2.5f));
        }

        [Fact]
        public void NearestPairsWinOverFarOnes()
        {
            // One captured cash between two live ones: the near one is it.
            List<PickupMatch.Entry> cap = Keys("38@10.0,0.0,0.0");
            List<PickupMatch.Entry> live = new List<PickupMatch.Entry> { E(38, 12f, 0f, 0f), E(38, 10.1f, 0f, 0f) };
            Assert.Equal(new[] { false, true }, PickupMatch.Match(cap, live, 2.5f));
        }

        [Fact]
        public void NearOnlyLeavesANewSaplingStickUnmatched()
        {
            // Quick load (bridge, 2026-09-25): a sapling cut since the
            // capture dropped two sticks; the capture lists greeble sticks
            // all over. With the far pass a leftover greeble would account
            // for the new sticks; near only, just the one that lay there.
            List<PickupMatch.Entry> cap = Keys("57@403.6,70.8,298.3", "57@900.0,50.0,100.0", "57@-300.0,60.0,20.0");
            List<PickupMatch.Entry> live = new List<PickupMatch.Entry>
            {
                E(57, 403.58f, 70.81f, 298.28f), E(57, 408.16f, 70.45f, 297.78f), E(57, 408.28f, 70.36f, 298.49f),
            };
            Assert.Equal(new[] { true, true, true }, PickupMatch.Match(cap, live, 2.5f));
            Assert.Equal(new[] { true, false, false }, PickupMatch.Match(cap, live, 2.5f, false));
        }

        [Fact]
        public void AReRolledGreebleSlotIsTaken()
        {
            List<PickupMatch.Entry> cap = Keys("37@818.9,6.9,846.1");
            Assert.True(PickupMatch.SpotTaken(cap, new Vector3(818.92f, 6.89f, 846.06f), 0.1f));
            Assert.False(PickupMatch.SpotTaken(cap, new Vector3(814.1f, 11.56f, 835.26f), 0.1f));
        }

        [Fact]
        public void OnlyLayerRocksUnderThePickupPoolAreSkipped()
        {
            Assert.True(ForestOverlay.Game.LayerRocks.IsLayerRock("Pooling/Pool_PickUps/Rock_Low(Clone)003"));
            Assert.True(ForestOverlay.Game.LayerRocks.IsLayerRock("Pooling/Pool_PickUps/Rock_High(Clone)001"));
            Assert.False(ForestOverlay.Game.LayerRocks.IsLayerRock("Pooling/Pool_PickUps/Log(Clone)"));
            Assert.False(ForestOverlay.Game.LayerRocks.IsLayerRock("Pooling/Pool_Greebles/Cash(Clone)"));
            Assert.False(ForestOverlay.Game.LayerRocks.IsLayerRock("Pooling/Pool_Greebles/Rock(Clone)"));
            Assert.False(ForestOverlay.Game.LayerRocks.IsLayerRock(null));
        }

        [Fact]
        public void SticksTakeTheNearestPlacesHiddenOnesLast()
        {
            List<PickupMatch.Entry> gone = Keys("57@10,75,0", "57@12,75,0");
            Assert.Equal(new[] { 1, 0 }, PickupMatch.TakePlaces(gone, Keys("57@12.5,78,0", "57@13,78,0"), new[] { false, false }, 10f));
            Assert.Equal(new[] { -1, 0, 1 }, PickupMatch.TakePlaces(gone, Keys("57@12,75,0", "57@10,75,0", "57@18,75,0"), new[] { true, false, false }, 10f));
            Assert.Equal(new[] { 0, 1 }, PickupMatch.TakePlaces(gone, Keys("57@10,75,0", "57@12,75,0"), new[] { true, false }, 10f));
            Assert.Equal(new[] { -1, -1 }, PickupMatch.TakePlaces(gone, Keys("53@10,75,0", "57@30,75,0"), new[] { false, false }, 10f));
        }

        [Fact]
        public void AStickThatSettledByAHairIsStillListed()
        {
            string[] list = { "57@450.2,75.0,-0.1" };
            Assert.True(PickupMatch.ListedBeside(list, SavestateFile.PickupKey(57, 450.251f, 74.949f, -0.04f)));
            Assert.True(PickupMatch.ListedBeside(list, "57@450.2,75.0,-0.1"));
            Assert.False(PickupMatch.ListedBeside(list, "57@450.4,75.0,-0.1"));
            Assert.False(PickupMatch.ListedBeside(list, "53@450.2,75.0,-0.1"));
            Assert.False(PickupMatch.ListedBeside(list, "junk"));
        }

        // T-2264: a berry has no "(Clone)" in its own name and was taken for one placed by hand.
        [Theory]
        [InlineData("Pooling/Pool_Bushes/TwinBerryBush_High(Clone)005/Twinberries_03", 8f)]
        [InlineData("Pooling/Pool_PickUps/M_libertycapclustertall(Clone)001", 8f)]
        [InlineData("Pooling/Pool_Greebles/Coins(Clone)", 50f)]
        [InlineData("C6_Props/Desk/Keycard", 0f)]
        [InlineData("Pooling2/Keycard", 0f)]
        [InlineData("Stick(Clone)", 0f)]
        public void HowFarACapturesListTells(string path, float reach)
        {
            Assert.Equal(reach, PickupMatch.PoolReach(path));
        }

        // T-2266: taken before the state was made, so a load must not leave the game's new one there.
        [Theory]
        [InlineData("276@10.0,5.0,0.0", 4f, true)]
        [InlineData("276@10.0,5.0,0.0", 40f, false)]      // too far off for the list to tell
        [InlineData("276@20.0,5.0,0.0", 4f, false)]       // listed
        [InlineData("276@20.0,5.1,0.0", 4f, false)]       // a step beside a listed one
        [InlineData("junk", 4f, false)]
        public void WhatACapturesListSaysIsGone(string key, float off, bool gone)
        {
            string[] list = { "276@20.0,5.0,0.0" };
            PickupMatch.Entry e;
            PickupMatch.TryParse(key, out e);
            Vector3 at = e.Position + new Vector3(off, 0f, 0f);
            Assert.Equal(gone, PickupMatch.SaysGone(list, key, "Pooling/Pool_PickUps/M_cap(Clone)001", at));
            Assert.False(PickupMatch.SaysGone(list, key, "C6_Props/Keycard", at));
            Assert.False(PickupMatch.SaysGone(null, key, "Pooling/Pool_PickUps/M_cap(Clone)001", at));
        }

        [Fact]
        public void OneOfItsKindListedCloseBy()
        {
            List<PickupMatch.Entry> list = Keys("276@10,5,0", "37@20,5,0");
            Assert.True(PickupMatch.KindNear(list, 276, new Vector3(10.3f, 5f, 0f), 2.5f));
            Assert.False(PickupMatch.KindNear(list, 276, new Vector3(14f, 5f, 0f), 2.5f));
            Assert.False(PickupMatch.KindNear(list, 276, new Vector3(20f, 5f, 0f), 2.5f));
        }

        [Theory]
        [InlineData("M_libertycapclustertall(Clone)001", "M_libertycapclustertall(Clone)012", true)]
        [InlineData("Stick_Greeble_01(Clone)001", "Stick_Greeble_02(Clone)001", false)]
        [InlineData("Stick(Clone)", "StickLong(Clone)", false)]
        [InlineData("Keycard", "Keycard", false)]      // no pool's
        [InlineData("(Clone)", "(Clone)", false)]
        public void OnePrefabsObjects(string a, string b, bool same)
        {
            Assert.Equal(same, PickupMatch.SamePrefab(a, b));
        }

        [Fact]
        public void TheNearestOfItsKindInTheCapture()
        {
            string[] list = { "37@10.0,75.0,0.0", "37@10.0,75.0,3.0", "53@10.0,75.0,0.4", "junk" };
            Assert.Equal("0.5 m", PickupMatch.NearestListed(list, "37@10.0,75.0,0.5"));
            Assert.Equal("none", PickupMatch.NearestListed(list, "91@10.0,75.0,0.5"));
            Assert.Equal("none", PickupMatch.NearestListed(list, "junk"));
        }

        [Fact]
        public void ALayerRockCannotStealAZoneRocksEntry()
        {
            // T-0532: the capture has one Rock at 100 m; live has a layer Rock
            // at 3 m from it and the zone Rock 30 m away. Ignoring the layer
            // rock, the zone rock is the one accounted for.
            List<PickupMatch.Entry> cap = Keys("10@100,0,0");
            List<PickupMatch.Entry> live = Keys("10@103,0,0", "10@130,0,0");
            Assert.Equal(new[] { true, false }, PickupMatch.Match(cap, live, 5f));
            Assert.Equal(new[] { false, true }, PickupMatch.MatchIgnoring(cap, live, new[] { true, false }, 5f));
            Assert.Equal(new[] { true, false }, PickupMatch.MatchIgnoring(cap, live, new[] { false, false }, 5f));
        }
    }
}
