using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0595: the plane spawn is a marker name, resolved to the game's index.
    public class PlaneSitesTests
    {
        [Fact]
        public void EverySite_HasItsOwnRunnerName_NeverTheMarker()
        {
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (PlaneSites.Site s in PlaneSites.All)
            {
                Assert.False(string.IsNullOrEmpty(s.Name));
                Assert.DoesNotContain("planecrash", s.Name);
                Assert.True(seen.Add(s.Name), "two sites named " + s.Name);
            }
            Assert.Equal("Yacht", PlaneSites.NameOf("planecrashPos8"));
            Assert.Equal("Geese Lake", PlaneSites.NameOf("planecrashPos14"));
            Assert.Equal("planecrashPos99", PlaneSites.NameOf("planecrashPos99"));   // unknown: kept
            Assert.Equal("", PlaneSites.NameOf(null));
        }

        [Fact]
        public void ByName_ListsEverySiteOnce_InNameOrder()
        {
            int[] order = PlaneSites.ByName();
            Assert.Equal(PlaneSites.All.Length, order.Length);
            Assert.Equal(PlaneSites.All.Length, new System.Collections.Generic.HashSet<int>(order).Count);
            for (int i = 1; i < order.Length; i++)
                Assert.True(string.CompareOrdinal(PlaneSites.All[order[i - 1]].Name, PlaneSites.All[order[i]].Name) < 0);
            Assert.Equal("Camping Site", PlaneSites.All[order[0]].Name);
        }

        // The 16 markers under _crashMarkers (bridge 2026-12-09) less the
        // four inactive ones (0, 6, 13, 15), in hierarchy order.
        private static readonly string[] ActiveInScene =
        {
            "planecrashPos1", "planecrashPos2", "planecrashPos3", "planecrashPos4", "planecrashPos5",
            "planecrashPos7", "planecrashPos8", "planecrashPos9", "planecrashPos10", "planecrashPos11",
            "planecrashPos12", "planecrashPos14",
        };

        [Fact]
        public void Table_IsTheGamesOrder()
        {
            string[] order = PlaneSites.GameOrder(ActiveInScene);
            Assert.Equal(12, PlaneSites.All.Length);
            for (int i = 0; i < order.Length; i++) Assert.Equal(order[i], PlaneSites.All[i].Marker);
        }

        // The live table (game-notes): index 4 is planecrashPos14 (the Normal
        // Any% preset's wreck), 7 the axe-held state's, 10 Slot 1's.
        [Theory]
        [InlineData("planecrashPos1", 0)]
        [InlineData("planecrashPos10", 1)]
        [InlineData("planecrashPos14", 4)]
        [InlineData("planecrashPos2", 5)]
        [InlineData("planecrashPos4", 7)]
        [InlineData("planecrashPos8", 10)]
        [InlineData("planecrashPos9", 11)]
        public void IndexIn_TheGamesOrder(string marker, int index)
        {
            Assert.Equal(index, PlaneSites.IndexIn(PlaneSites.GameOrder(ActiveInScene), marker));
        }

        // Resolved against the live array, never a fixed index: a marker
        // added by an update moves the index, not the spawn.
        [Fact]
        public void IndexIn_FollowsTheLiveArray()
        {
            List<string> withNew = new List<string>(ActiveInScene);
            withNew.Add("planecrashPos0");
            string[] order = PlaneSites.GameOrder(withNew);
            Assert.Equal(5, PlaneSites.IndexIn(order, "planecrashPos14"));
            Assert.Equal("planecrashPos14", order[PlaneSites.IndexIn(order, "planecrashPos14")]);
        }

        [Theory]
        [InlineData("planecrashPos13")]   // inactive in the scene
        [InlineData("PLANECRASHPOS14")]   // names are exact
        [InlineData("")]
        [InlineData(null)]
        public void IndexIn_UnknownIsMinusOne(string marker)
        {
            Assert.Equal(-1, PlaneSites.IndexIn(PlaneSites.GameOrder(ActiveInScene), marker));
        }

        [Fact]
        public void Find_GivesTheWreck()
        {
            PlaneSites.Site s = PlaneSites.Find("planecrashPos14");
            Assert.NotNull(s);
            Assert.Equal(893.66f, s.X);
            Assert.Null(PlaneSites.Find("planecrashPos6"));
        }

        [Theory]
        [InlineData("Normal planecrashPos14", "Normal", "planecrashPos14")]
        [InlineData("hard  planecrashPos2", "Hard", "planecrashPos2")]
        [InlineData("HardSurvival\tplanecrashPos1", "HardSurvival", "planecrashPos1")]
        public void ParseNewGame_Good(string value, string d, string m)
        {
            string diff, marker;
            Assert.Null(PlaneSites.ParseNewGame(value, out diff, out marker));
            Assert.Equal(d, diff);
            Assert.Equal(m, marker);
        }

        [Theory]
        [InlineData("Normal")]
        [InlineData("Creative planecrashPos14")]
        [InlineData("Normal planecrashPos13")]
        [InlineData("Normal planecrashPos14 extra")]
        [InlineData("")]
        public void ParseNewGame_Bad(string value)
        {
            string diff, marker;
            Assert.NotNull(PlaneSites.ParseNewGame(value, out diff, out marker));
            Assert.Equal("", diff);
            Assert.Equal("", marker);
        }

        private static string Write(Segment s)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            SegmentFormat.WriteSegment(sb, s, "\n");
            return sb.ToString();
        }

        [Fact]
        public void Segment_NewGameRoundTrips()
        {
            Segment s = new Segment();
            s.Id = "t1";
            Assert.Null(SegmentFormat.ApplyKey(s, "newgame", "Normal planecrashPos14"));
            Assert.True(s.IsNewGameStart);
            string text = Write(s);
            Assert.Contains("newgame  = Normal planecrashPos14", text);
            List<Segment> back = SegmentFormat.ParseAll(text.Split('\n'), null);
            Assert.Single(back);
            Assert.Equal("Normal", back[0].NewGameDifficulty);
            Assert.Equal("planecrashPos14", back[0].NewGameSpawn);
        }

        // A new-game spot with no start / spawn of its own: the clock waits
        // for the first input, the spawn is above its wreck (T-0595).
        [Fact]
        public void Segment_NewGameDefaultsStartAndSpawn()
        {
            Segment s = new Segment();
            Assert.Null(SegmentFormat.ApplyKey(s, "newgame", "Normal planecrashPos14"));
            Assert.Equal(TriggerKind.Event, s.Start.Kind);
            Assert.Equal(TriggerParser.FirstInput, s.Start.EventName);
            Assert.True(s.HasSpawn);
            Assert.Equal(893.66f, s.SpawnPosition.x);
            Assert.Equal(97.24f + PlaneSites.WakeAbove, s.SpawnPosition.y, 3);
            Assert.Equal(290.6f, s.SpawnYaw);
        }

        // Its own lines win, before or after the newgame line.
        [Fact]
        public void Segment_NewGameKeepsGivenStartAndSpawn()
        {
            Segment before = new Segment();
            Assert.Null(SegmentFormat.ApplyKey(before, "start", "zone 1 2 3 4"));
            Assert.Null(SegmentFormat.ApplyKey(before, "spawn", "10 20 30 90"));
            Assert.Null(SegmentFormat.ApplyKey(before, "newgame", "Hard planecrashPos2"));
            Assert.Equal(TriggerKind.Zone, before.Start.Kind);
            Assert.Equal(10f, before.SpawnPosition.x);

            Segment after = new Segment();
            Assert.Null(SegmentFormat.ApplyKey(after, "newgame", "Hard planecrashPos2"));
            Assert.Null(SegmentFormat.ApplyKey(after, "start", "zone 1 2 3 4"));
            Assert.Null(SegmentFormat.ApplyKey(after, "spawn", "10 20 30 90"));
            Assert.Equal(TriggerKind.Zone, after.Start.Kind);
            Assert.Equal(10f, after.SpawnPosition.x);
        }

        [Fact]
        public void Segment_WithoutNewGame_WritesNoLine()
        {
            Segment s = new Segment();
            s.Id = "t2";
            Assert.False(s.IsNewGameStart);
            Assert.DoesNotContain("newgame", Write(s));
        }

        [Fact]
        public void Preset_NewGameHashIsTheStart()
        {
            RunPreset a = RunPreset.NewGame("Any%", "Normal", "planecrashPos14");
            RunPreset b = RunPreset.NewGame("other name", "Normal", "planecrashPos14");
            RunPreset c = RunPreset.NewGame("Any%", "Normal", "planecrashPos2");
            Assert.True(a.IsNewGame);
            Assert.False(a.IsPreset);
            Assert.Equal(64, a.Hash.Length);
            Assert.Equal(a.Hash, b.Hash);
            Assert.NotEqual(a.Hash, c.Hash);
            Assert.Equal(Segment.StateHash("newgame Normal planecrashPos14 mechanism " + RunPreset.NewGameMechanism), a.Hash);
            Assert.StartsWith("new game Normal, plane spawn planecrashPos14, ", a.Describe());
        }

        // T-0623: the fast-forward changed (the frame step is capped), so
        // a start made the new way must not report mechanism 1's hash;
        // T-0790: x3 instead of x10, not mechanism 2's either; T-0831 / T-0832:
        // x1 until the plane is down, not mechanism 4's; T-1061: the plane axe
        // at control, not mechanism 6's.
        [Fact]
        public void Preset_NewGameHashIsNotMechanism1s()
        {
            RunPreset a = RunPreset.NewGame("Any%", "Normal", "planecrashPos14");
            Assert.True(RunPreset.NewGameMechanism >= 7);
            Assert.NotEqual(Segment.StateHash("newgame Normal planecrashPos14 mechanism 1"), a.Hash);
            Assert.NotEqual(Segment.StateHash("newgame Normal planecrashPos14 mechanism 2"), a.Hash);
            Assert.NotEqual(Segment.StateHash("newgame Normal planecrashPos14 mechanism 3"), a.Hash);
            Assert.NotEqual(Segment.StateHash("newgame Normal planecrashPos14 mechanism 4"), a.Hash);
            Assert.NotEqual(Segment.StateHash("newgame Normal planecrashPos14 mechanism 5"), a.Hash);
            Assert.NotEqual(Segment.StateHash("newgame Normal planecrashPos14 mechanism 6"), a.Hash);   // T-1061: no plane axe at control
            Assert.Equal("newgame Normal planecrashPos14 mechanism " + RunPreset.NewGameMechanism,
                         RunPreset.NewGameIdentity("Normal", "planecrashPos14"));
        }

        [Fact]
        public void IsRunSpot_NewGameCounts()
        {
            Assert.True(RunPreset.IsRunSpot("Any%", false, true));
            Assert.False(RunPreset.IsRunSpot("", false, true));
            Assert.False(RunPreset.IsRunSpot("Any%", false, false));
        }
    }
}
