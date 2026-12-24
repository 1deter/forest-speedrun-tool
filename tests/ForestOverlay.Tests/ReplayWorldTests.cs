using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class ReplayWorldTests
    {
        [Theory]
        [InlineData(true, false, 5, 4, true)]    // a bridge restore or a death's reload over the load
        [InlineData(true, false, 4, 4, false)]   // the WATCH's own, going on after the endgame came in
        [InlineData(true, true, 5, 4, false)]    // the WATCH asking for its own
        [InlineData(false, false, 5, 4, false)]  // nothing loading
        public void ARestoreThatIsNotTheWatchsDropsItsLoad(bool loading, bool own, int begun, int asked, bool drops)
        {
            Assert.Equal(drops, ReplayWorld.DropsLoad(loading, own, begun, asked));
        }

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

        [Theory]
        [InlineData(true, "cave05", false, "")]       // pressed on the way in: they came from the surface
        [InlineData(false, "cave05", true, "cave05")] // on the way out: from the cave the door has already cleared
        [InlineData(false, "", true, "")]
        public void ADoorsWalkBeganOnTheOtherSideOfIt(bool goingIn, string last, bool inCave, string cave)
        {
            Assert.True(CaveState.BeforeDoor(goingIn, last).Same(new CaveState(inCave, cave)));
        }

        private static CaveState At(IList<RunEvent> events, float t, CaveState start)
        {
            return new ReplayWorld().At(events, t, start);
        }

        [Fact]
        public void One_cursor_reads_on_and_starts_over_only_on_a_seek_back()
        {
            var w = new ReplayWorld();
            CaveState surface = CaveState.Surface;
            Assert.False(w.At(InAndOut, 1f, surface).InCave);
            Assert.True(w.At(InAndOut, 2f, surface).InCave);
            Assert.Equal(1, w.Read);
            Assert.True(w.At(InAndOut, 2.1f, surface).InCave);
            Assert.Equal(0, w.Read);                              // nothing new: nothing read
            Assert.False(w.At(InAndOut, 41f, surface).InCave);    // a seek forward reads the rest
            Assert.Equal(2, w.Read);
            Assert.True(w.At(InAndOut, 39f, surface).InCave);     // back: from the top
            Assert.Equal(2, w.Read);
            // Another run's track, and another start: from the top too.
            Assert.False(w.At(new List<RunEvent>(), 39f, surface).InCave);
            Assert.True(w.At(InAndOut, 1f, new CaveState(true, "cave06")).InCave);
            Assert.False(w.At(InAndOut, 1f, surface).InCave);
        }

        [Fact]
        public void The_cave_state_follows_the_entry_and_the_exit_both_ways()
        {
            CaveState surface = CaveState.Surface;
            Assert.True(At(InAndOut, 0f, surface).Same(surface));
            Assert.True(At(InAndOut, 1.759f, surface).Same(new CaveState(true, "cave05")));
            Assert.True(At(InAndOut, 39f, surface).Same(new CaveState(true, "cave05")));
            Assert.True(At(InAndOut, 41f, surface).Same(surface));
            Assert.True(At(InAndOut, 10f, surface).InCave);    // a seek back
            Assert.False(At(InAndOut, 1f, surface).InCave);
        }

        [Fact]
        public void Without_cave_events_the_start_holds()
        {
            CaveState start = new CaveState(true, "cave06");
            Assert.True(At(null, 5f, start).Same(start));
            Assert.True(At(new List<RunEvent>(), 5f, start).Same(start));
            Assert.True(At(InAndOut, 1f, start).Same(start));
        }

        [Fact]
        public void A_cave_to_cave_change_ends_in_the_new_one()
        {
            var events = new List<RunEvent> { E(3f, "cave-exit", "Cave 1 - Dead Cave"), E(3f, "cave-enter", "Cave 2 - Hanging Cave") };
            Assert.Equal("cave02", At(events, 3f, new CaveState(true, "cave01")).Cave);
        }

        [Fact]
        public void An_entry_the_label_does_not_name_changes_nothing()
        {
            var events = new List<RunEvent> { E(3f, "cave-enter", "Cave 99"), E(4f, "cave-enter", "") };
            Assert.False(At(events, 10f, CaveState.Surface).InCave);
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
            var w = new ReplayWorld();
            w.At(events, 29f, CaveState.Surface);
            Assert.False(w.LabNeeded);
            w.At(events, 30f, CaveState.Surface);
            Assert.True(w.LabNeeded);
            w.At(events, 29f, CaveState.Surface);
            Assert.False(w.LabNeeded);
            kind = ReplayMarks.KindFor(BusEvents.EndgameLeave, null, out text);
            w.At(new List<RunEvent> { E(1f, kind, text) }, 5f, CaveState.Surface);
            Assert.False(w.LabNeeded);
            w.At(null, 5f, CaveState.Surface);
            Assert.False(w.LabNeeded);
        }

        [Theory]
        [InlineData(true, false, WatchStart.Restore)]
        [InlineData(true, true, WatchStart.Restore)]          // the title: the restore loads the game
        [InlineData(false, false, WatchStart.AsItIs)]
        [InlineData(false, true, WatchStart.LoadAGameFirst)]  // never a camera over the title's scene
        public void What_watch_does_first(bool canRestore, bool atTitle, WatchStart expected)
        {
            Assert.Equal(expected, ReplayWorld.StartFor(canRestore, atTitle));
        }

        [Fact]
        public void The_lab_areas_line_asks_the_loader_for_the_lab()
        {
            Assert.True(CapturedAreas.HadEndgame(ReplayWorld.LabAreas));
        }

        [Fact]
        public void A_run_with_no_start_state_begins_in_the_cave_its_spot_or_track_says()
        {
            // The spot's cave first, whatever the track says.
            CaveState s = ReplayWorld.StartOf("cave06", InAndOut, false);
            Assert.True(s.InCave);
            Assert.Equal("cave06", s.Cave);
            // A track that enters a cave first began outside.
            Assert.False(ReplayWorld.StartOf("", InAndOut, false).InCave);
            // A track that leaves a cave first began in it.
            var outFirst = new List<RunEvent> { E(2f, "rope-grab", ""), E(5f, "cave-exit", "Cave 5 - Submerged Cave") };
            CaveState o = ReplayWorld.StartOf("", outFirst, false);
            Assert.True(o.InCave);
            Assert.Equal(EventNames.CaveIdOf("Cave 5 - Submerged Cave"), o.Cave);
            // No cave events: under the ground is a cave with no number, else the surface.
            Assert.True(ReplayWorld.StartOf("", new List<RunEvent>(), true).InCave);
            Assert.Equal("", ReplayWorld.StartOf("", null, true).Cave);
            Assert.False(ReplayWorld.StartOf(null, null, false).InCave);
        }

        [Fact]
        public void The_runner_is_moved_only_for_another_side_or_another_numbered_cave()
        {
            CaveState six = new CaveState(true, "cave06"), five = new CaveState(true, "cave05"), some = new CaveState(true, "");
            Assert.True(ReplayWorld.MoveFor(six, CaveState.Surface));
            Assert.True(ReplayWorld.MoveFor(CaveState.Surface, six));
            Assert.True(ReplayWorld.MoveFor(five, six));
            Assert.False(ReplayWorld.MoveFor(six, six));
            Assert.False(ReplayWorld.MoveFor(some, six));      // a cave with no number fits the one the runner is in
            Assert.False(ReplayWorld.MoveFor(CaveState.Surface, CaveState.Surface));
        }
    }
}
