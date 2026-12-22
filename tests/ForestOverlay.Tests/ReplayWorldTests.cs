using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class ReplayWorldTests
    {
        private static RunEvent E(float t, string kind, string detail)
        {
            RunEvent e = new RunEvent();
            e.T = t;
            e.Kind = kind;
            e.Detail = detail;
            return e;
        }

        private static readonly List<RunEvent> InAndOut = new List<RunEvent>
        {
            E(1.759f, "cave-enter", "Cave 5 - Submerged Cave"),
            E(20f, "rope-grab", ""),
            E(40f, "cave-exit", "Cave 5 - Submerged Cave"),
        };

        [Fact]
        public void The_cave_state_follows_the_entry_and_the_exit_both_ways()
        {
            CaveState surface = CaveState.Surface;
            Assert.True(ReplayWorld.CaveAt(InAndOut, 0f, surface).Same(surface));
            Assert.True(ReplayWorld.CaveAt(InAndOut, 1.759f, surface).Same(new CaveState(true, "cave05")));
            Assert.True(ReplayWorld.CaveAt(InAndOut, 39f, surface).Same(new CaveState(true, "cave05")));
            Assert.True(ReplayWorld.CaveAt(InAndOut, 41f, surface).Same(surface));
            Assert.True(ReplayWorld.CaveAt(InAndOut, 10f, surface).InCave);    // a seek back
            Assert.False(ReplayWorld.CaveAt(InAndOut, 1f, surface).InCave);
        }

        [Fact]
        public void Without_cave_events_the_start_holds()
        {
            CaveState start = new CaveState(true, "cave06");
            Assert.True(ReplayWorld.CaveAt(null, 5f, start).Same(start));
            Assert.True(ReplayWorld.CaveAt(new List<RunEvent>(), 5f, start).Same(start));
            Assert.True(ReplayWorld.CaveAt(InAndOut, 1f, start).Same(start));
        }

        [Fact]
        public void A_cave_to_cave_change_ends_in_the_new_one()
        {
            var events = new List<RunEvent> { E(3f, "cave-exit", "Cave 1 - Dead Cave"), E(3f, "cave-enter", "Cave 2 - Hanging Cave") };
            Assert.Equal("cave02", ReplayWorld.CaveAt(events, 3f, new CaveState(true, "cave01")).Cave);
        }

        [Fact]
        public void An_entry_the_label_does_not_name_changes_nothing()
        {
            var events = new List<RunEvent> { E(3f, "cave-enter", "Cave 99"), E(4f, "cave-enter", "") };
            Assert.False(ReplayWorld.CaveAt(events, 10f, CaveState.Surface).InCave);
        }

        [Fact]
        public void Every_label_the_recorder_writes_maps_back_to_its_cave()
        {
            Assert.Equal(EventNames.Caves.Length, EventNames.CaveLabels.Length);
            for (int i = 0; i < EventNames.Caves.Length; i++)
            {
                Assert.Equal(EventNames.Caves[i], EventNames.CaveIdOf(EventNames.CaveLabels[i]));
                Assert.Equal(EventNames.Caves[i], EventNames.CaveIdOf(EventNames.Caves[i]));
            }
            Assert.Null(EventNames.CaveIdOf("Geese Lake"));
            Assert.Null(EventNames.CaveIdOf(null));
        }

        [Fact]
        public void The_lab_is_needed_from_the_endgame_entry_on()
        {
            string text;
            string kind = ReplayMarks.KindFor(BusEvents.EndgameEnter, null, out text);
            var events = new List<RunEvent> { E(30f, kind, text) };
            Assert.False(ReplayWorld.LabNeededBy(events, 29f));
            Assert.True(ReplayWorld.LabNeededBy(events, 30f));
            kind = ReplayMarks.KindFor(BusEvents.EndgameLeave, null, out text);
            Assert.False(ReplayWorld.LabNeededBy(new List<RunEvent> { E(1f, kind, text) }, 5f));
            Assert.False(ReplayWorld.LabNeededBy(null, 5f));
        }

        [Fact]
        public void The_lab_areas_line_asks_the_loader_for_the_lab()
        {
            Assert.True(CapturedAreas.HadEndgame(ReplayWorld.LabAreas));
        }
    }
}
