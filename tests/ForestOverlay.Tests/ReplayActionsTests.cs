using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0783: a replay's actions as the bar shows them - repeats merged with a count.
    public class ReplayActionsTests
    {
        private static RunEvent E(float t, string kind, string detail)
        {
            return new RunEvent { T = t, Kind = kind, Detail = detail };
        }

        [Fact]
        public void ARepeatSoonAfterJoinsItsMarkWithACount()
        {
            var events = new List<RunEvent>
            {
                E(1f, RunAudit.Crafted, "Bomb"),
                E(5f, RunAudit.Crafted, "Stick"),
                E(7f, RunAudit.Crafted, "Stick"),
                E(9f, RunAudit.Crafted, "Stick"),
                E(40f, RunAudit.Crafted, "Stick"),   // long after: a mark of its own
            };
            var g = new List<ReplayActions.Group>();
            ReplayActions.Merge(events, g);
            Assert.Equal(3, g.Count);
            Assert.Equal(1, g[0].Count);
            Assert.Equal("", g[0].CountText);
            Assert.Equal("Crafted bomb", g[0].Plain);
            Assert.Equal(3, g[1].Count);
            Assert.Equal(1, g[1].First);
            Assert.Equal(5f, g[1].T);
            Assert.Equal(9f, g[1].Last);
            Assert.Equal("\u00d73", g[1].CountText);
            Assert.Equal("CRAFTED STICK \u00d73", g[1].Upper);
            Assert.Equal("Crafted stick \u00d73", g[1].Plain);
            Assert.Equal(40f, g[2].T);
        }

        [Theory]   // T-2310: the names a player knows, the record keeps the game's
        [InlineData(RunAudit.Crafted, "AxeCrafted", "Crafted axe", "Crafted: Crafted axe")]
        [InlineData(RunAudit.Crafted, "BombTimed", "Crafted timed bomb", "Crafted: Timed bomb")]
        [InlineData(RunAudit.Used, "MedicineCrafted", "Used crafted medicine", "Used: Crafted medicine")]
        [InlineData(RunAudit.Built, "LeafShelter", "Built leaf shelter", "Built: Leaf shelter")]
        [InlineData(RunAudit.Built, "WallEx", "Built wall", "Built: Wall")]
        [InlineData(RunAudit.Built, "Gazeebo", "Built gazebo", "Built: Gazebo")]
        [InlineData(RunAudit.Kill, "mutant_male_BASE", "Enemy killed cannibal", "Enemy killed: Cannibal")]
        [InlineData(RunAudit.Kill, "male_creepy", "Enemy killed armsy", "Enemy killed: Armsy")]
        [InlineData(RunAudit.Kill, "female_creepy", "Enemy killed virginia", "Enemy killed: Virginia")]
        [InlineData(RunAudit.Kill, "mutant_baby(Clone)0010", "Enemy killed mutant baby", "Enemy killed: Mutant baby")]
        [InlineData(RunAudit.Hit, "regularMale", "Hit by cannibal", "Hit by an enemy: Cannibal")]
        [InlineData(RunAudit.Hit, "skinnyFemale", "Hit by cannibal", "Hit by an enemy: Cannibal")]
        [InlineData(RunAudit.Hit, "creepySpiderLady", "Hit by virginia", "Hit by an enemy: Virginia")]
        [InlineData(RunAudit.Hit, "creepyArmsy", "Hit by armsy", "Hit by an enemy: Armsy")]
        [InlineData(RunAudit.Hit, "creepyFat", "Hit by cowman", "Hit by an enemy: Cowman")]
        [InlineData(RunAudit.Hit, "creepyBaby", "Hit by mutant baby", "Hit by an enemy: Mutant baby")]
        [InlineData(RunAudit.Hit, null, "Hit by an enemy", "Hit by an enemy")]
        [InlineData(RunAudit.Hit, "3 hits (regularMale, skinnyFemale, creepyFat)", "Hit by 3 hits (cannibal, cowman)", "Hit by an enemy: 3 hits (Cannibal, Cowman)")]
        [InlineData(RunAudit.Hit, "2 hits", "Hit by 2 hits", "Hit by an enemy: 2 hits")]
        [InlineData(RunAudit.Story, "RedManOnYacht", "Story red man on yacht", "Story: Red man on yacht")]
        [InlineData(RunAudit.Setting, "difficulty: HardSurvival", "Game setting changed difficulty: hard survival", "Game setting changed: difficulty: Hard survival")]
        [InlineData(RunAudit.Items, "+3 Stick, -1 AxeCrafted", "Items +3 stick, -1 crafted axe", "Items: +3 Stick, -1 Crafted axe")]
        [InlineData(RunAudit.Items, "+1 BombTimed, +1 AxeCrafted (from 1:23)", "Items +1 timed bomb, +1 crafted axe (from 1:23)", "Items: +1 Timed bomb, +1 Crafted axe (from 1:23)")]
        [InlineData(RunAudit.Built, "Ex_WallChunk", "Built wall", "Built: Wall")]
        [InlineData(RunAudit.Built, "Ex_WallChunkH", "Built wall", "Built: Wall")]
        [InlineData(RunAudit.Built, "Ex_StickFenceChunkV2", "Built stick fence", "Built: Stick fence")]
        [InlineData("cave-enter", "Cave 6 - Hanging", "Cave entered cave 6 - hanging", "Cave entered: Cave 6 - Hanging")]
        [InlineData(RunAudit.Death, null, "Death", "Death")]
        public void ADetailIsSaidInThePlayersWords(string kind, string detail, string bar, string list)
        {
            Assert.Equal(bar, ReplayActions.Words(kind, detail));
            RunEvent e = default(RunEvent);
            e.Kind = kind; e.Detail = detail;
            Assert.Equal(list, ReplayMarks.Label(e));
        }

        [Fact]   // T-2329
        public void HitsThatReadTheSameAreOneMark()
        {
            var events = new List<RunEvent>
            {
                E(1f, RunAudit.Hit, "regularMale"), E(1f, RunAudit.Hit, "regularMale"), E(2f, RunAudit.Hit, "skinnyFemale"),
                E(3f, RunAudit.Hit, "creepyArmsy"), E(4f, RunAudit.Hit, null), E(5f, RunAudit.Hit, ""),
            };
            var g = new List<ReplayActions.Group>();
            ReplayActions.Merge(events, g);
            Assert.Equal(new[] { "HIT BY CANNIBAL \u00d73", "HIT BY ARMSY", "HIT BY AN ENEMY \u00d72" }, g.ConvertAll(m => m.Upper).ToArray());
        }

        [Fact]
        public void AnItemsEventNameIsSaidToo()
        {
            Assert.Equal("Crafted axe", ItemWords.SaySlug("axe-crafted"));
            Assert.Equal("Plane axe", ItemWords.SaySlug("axe-plane"));
            Assert.Equal("Air canister", ItemWords.SaySlug("air-canister"));
        }

        [Fact]
        public void AStreamOfRepeatsDoesNotChainIntoOneMark()
        {
            // T-0973: walkway pieces every 2 s from 2 s to 84 s were one "x42" mark at 2 s.
            var events = new List<RunEvent>();
            for (float t = 2f; t <= 84f; t += 2f) events.Add(E(t, RunAudit.Crafted, "Walkway"));
            var g = new List<ReplayActions.Group>();
            ReplayActions.Merge(events, g);
            Assert.True(g.Count > 1);
            int n = 0;
            foreach (var m in g)
            {
                Assert.True(m.Last - m.T <= ReplayActions.MergeSeconds);
                n += m.Count;
            }
            Assert.Equal(events.Count, n);
            Assert.True(g[g.Count - 1].T > 70f);
        }

        [Fact]
        public void AnotherActionBetweenEndsTheRun()
        {
            var events = new List<RunEvent> { E(1f, RunAudit.Used, "Soda"), E(2f, RunAudit.Crafted, "Stick"), E(3f, RunAudit.Used, "Soda") };
            var g = new List<ReplayActions.Group>();
            ReplayActions.Merge(events, g);
            Assert.Equal(3, g.Count);
        }

        [Fact]
        public void TheLastActionPassed()
        {
            var events = new List<RunEvent> { E(1f, RunAudit.Used, "Soda"), E(4f, RunAudit.Crafted, "Stick"), E(8f, RunAudit.Used, "Soda") };
            var g = new List<ReplayActions.Group>();
            ReplayActions.Merge(events, g);
            Assert.Equal(-1, ReplayActions.LastAt(g, 0.5f));
            Assert.Equal(0, ReplayActions.LastAt(g, 1f));
            Assert.Equal(1, ReplayActions.LastAt(g, 7.9f));
            Assert.Equal(2, ReplayActions.LastAt(g, 100f));
            ReplayActions.Merge(null, g);
            Assert.Empty(g);
            Assert.Equal(-1, ReplayActions.LastAt(g, 3f));
        }

        [Fact]
        public void EachSplitListsItsActionsUpToTheClock()
        {
            var events = new List<RunEvent>
            {
                E(2f, RunAudit.Used, "Soda"), E(8f, RunAudit.Crafted, "Bomb"),        // split 1 (to 10 s)
                E(12f, RunAudit.Crafted, "Stick"), E(15f, RunAudit.Used, "Soda"),   // the end
                E(18f, RunAudit.Used, "Meds"), E(30f, RunAudit.Used, "Rope"),
            };
            var g = new List<ReplayActions.Group>();
            ReplayActions.Merge(events, g);
            float[] splits = { 10f };
            int first;
            Assert.Equal(2, ReplayActions.OfSplit(g, splits, 2, 0, 100f, 4, out first));
            Assert.Equal(0, first);
            Assert.Equal(4, ReplayActions.OfSplit(g, splits, 2, 1, 100f, 4, out first));
            Assert.Equal(2, first);
            // up to the clock only
            Assert.Equal(2, ReplayActions.OfSplit(g, splits, 2, 1, 16f, 4, out first));
            Assert.Equal(1, ReplayActions.OfSplit(g, splits, 2, 0, 5f, 4, out first));
            // at most `max`, the latest kept
            Assert.Equal(2, ReplayActions.OfSplit(g, splits, 2, 1, 100f, 2, out first));
            Assert.Equal(4, first);
            // untrusted splits: everything is the last row's
            Assert.Equal(0, ReplayActions.OfSplit(g, null, 2, 0, 100f, 9, out first));
            Assert.Equal(6, ReplayActions.OfSplit(g, null, 2, 1, 100f, 9, out first));
            Assert.Equal("00:02.000".Length > 0, g[0].TimeText.Length > 0);
        }
    }
}
