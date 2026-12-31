using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;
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

        [Fact]
        public void From_a_cave_to_a_run_that_starts_outside_a_later_cave_fades_in_full()
        {
            var w = new ReplayWorld();
            w.LightBegins(false, ReplayWorld.FadeFor);
            Assert.InRange(Runs(w, 30f, CaveState.Surface), ReplayWorld.FadeFor - 0.2f, ReplayWorld.FadeFor + 0.01f);
        }

        // Seconds of game time the paused replay at `t` lets run, at 0.05 a frame.
        private static float Runs(ReplayWorld w, float t, CaveState start)
        {
            int n = 0;
            do w.At(InAndOut, t, start);
            while (w.LightBehind(n == 0 ? 0f : 0.05f) && ++n < 1000);
            return n * 0.05f;
        }

        [Theory]
        [InlineData(1f, 0f)]                       // on the surface
        [InlineData(1.759f, 0f)]                   // he goes in as the run did
        [InlineData(4.759f, 3f)]                   // a jump to 3 s after the entry
        [InlineData(30f, ReplayWorld.FadeFor)]     // long inside
        [InlineData(41f, 0f)]                      // out again
        public void A_jump_into_a_cave_gives_the_light_the_time_the_run_had(float t, float seconds)
        {
            var w = new ReplayWorld();
            Runs(w, 41f, CaveState.Surface);
            Assert.InRange(Runs(w, t, CaveState.Surface), seconds - 0.2f, seconds + 0.01f);
            Assert.Equal(0f, Runs(w, t, CaveState.Surface));   // once
        }

        [Fact]
        public void Steps_through_the_entry_give_the_light_as_much_as_one_jump()
        {
            var w = new ReplayWorld();
            float sum = 0f;
            for (float t = 1f; t < 12f; t += 1f) sum += Runs(w, t, CaveState.Surface);
            Assert.InRange(sum, ReplayWorld.FadeFor - 0.2f, ReplayWorld.FadeFor + 0.01f);
            Runs(w, 1f, CaveState.Surface);                    // back out: the light is the surface's again
            Assert.InRange(Runs(w, 30f, CaveState.Surface), ReplayWorld.FadeFor - 0.2f, ReplayWorld.FadeFor + 0.01f);
        }

        [Fact]
        public void Played_into_the_cave_the_light_is_never_behind_and_a_later_jump_gives_the_rest()
        {
            var w = new ReplayWorld();
            w.LightBegins(false, 0f);
            for (float t = 1f; t < 2.759f; t += 0.05f)
            {
                w.At(InAndOut, t, CaveState.Surface);
                Assert.False(w.LightBehind(0.05f));
            }
            Assert.InRange(Runs(w, 30f, CaveState.Surface), 4.8f, 5.1f);
        }

        [Theory]
        [InlineData(ReplayWorld.FadeFor, 0f)]      // loaded over a cave long dark
        [InlineData(1f, 5f)]                       // over a replay paused 1 s past an entry
        [InlineData(0f, ReplayWorld.FadeFor)]      // put there from the surface
        public void A_run_that_began_in_a_cave_has_its_light_from_the_start(float had, float seconds)
        {
            var w = new ReplayWorld();
            w.LightBegins(true, had);
            Assert.InRange(Runs(w, 0.5f, new CaveState(true, "cave06")), Mathf.Max(0f, seconds - 0.2f), seconds + 0.01f);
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
        public void An_entry_with_no_number_is_a_cave_too()
        {
            var events = new List<RunEvent> { E(3f, "cave-enter", EventNames.CaveNoNumber), E(9f, "cave-exit", EventNames.CaveNoNumber) };
            Assert.True(At(events, 4f, CaveState.Surface).Same(new CaveState(true, "")));
            Assert.False(At(events, 10f, CaveState.Surface).InCave);
        }

        [Fact]
        public void A_cave_entered_without_its_door_is_missing_from_the_track_after_a_while()
        {
            var side = new CaveSide();
            side.Told(false, "");
            Assert.Equal(CaveSide.Missing.None, side.Look(true, "", 10f));
            Assert.Equal(CaveSide.Missing.None, side.Look(true, "", 11.9f));
            Assert.Equal(CaveSide.Missing.Entry, side.Look(true, "", 12f));
            side.Told(true, "");
            Assert.Equal(CaveSide.Missing.None, side.Look(true, "", 60f));
            // Its number comes later: which one is news.
            side.Look(true, "cave06", 61f);
            Assert.Equal(CaveSide.Missing.Entry, side.Look(true, "cave06", 63f));
            side.Told(true, "cave06");
            side.Look(false, "", 70f);
            Assert.Equal("cave06", side.Cave);
            Assert.Equal(CaveSide.Missing.Exit, side.Look(false, "", 72f));
        }

        [Fact]
        public void A_load_or_the_lab_starts_the_wait_anew_and_a_run_begins_as_it_stands()
        {
            var side = new CaveSide();
            side.Begin();
            Assert.Equal(CaveSide.Missing.None, side.Look(true, "cave06", 5f));
            Assert.Equal("cave06", side.Cave);
            side.Look(false, "", 10f);
            side.Skip();                                                    // a load, or the lab
            Assert.Equal(CaveSide.Missing.None, side.Look(false, "", 60f));
            Assert.Equal(CaveSide.Missing.Exit, side.Look(false, "", 62f));
            side.Begin();
            Assert.Equal(CaveSide.Missing.None, side.Look(false, "", 70f));
            Assert.Equal(CaveSide.Missing.None, side.Look(false, "", 80f));
        }

        [Fact]
        public void A_run_that_begins_in_a_doors_walk_gets_its_mark_after_it()
        {
            var side = new CaveSide();
            side.Begin();
            side.Walks(false);          // the flag is still the surface's
            side.Walks(true);
            Assert.Equal(CaveSide.Missing.None, side.Look(true, "cave06", 10f));
            Assert.Equal(CaveSide.Missing.Entry, side.Look(true, "cave06", 12f));
            side.Begin();
            side.Walks(true);           // the way out
            side.Look(false, "", 20f);
            Assert.Equal(CaveSide.Missing.Exit, side.Look(false, "", 22f));
        }

        [Fact]
        public void A_door_that_sets_the_one_before_the_other_lacks_nothing()
        {
            var side = new CaveSide();
            side.Told(false, "");
            side.Look(true, "", 10f);          // the flag first
            side.Told(true, "cave06");         // the mark a moment later
            Assert.Equal(CaveSide.Missing.None, side.Look(true, "cave06", 10.5f));
            side.Told(false, null);            // out: the mark first
            side.Look(true, "", 20f);
            Assert.Equal(CaveSide.Missing.None, side.Look(false, "", 21f));
            Assert.Equal(CaveSide.Missing.None, side.Look(true, "", 25f));   // counted anew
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
            string kind = EventMarks.KindFor(BusEvents.EndgameEnter, null, out text);
            var events = new List<RunEvent> { E(30f, kind, text) };
            var w = new ReplayWorld();
            w.At(events, 29f, CaveState.Surface);
            Assert.False(w.LabNeeded);
            w.At(events, 30f, CaveState.Surface);
            Assert.True(w.LabNeeded);
            w.At(events, 29f, CaveState.Surface);
            Assert.False(w.LabNeeded);
            kind = EventMarks.KindFor(BusEvents.EndgameLeave, null, out text);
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

        private static readonly Vector3 Hangs = new Vector3(-682f, 104f, 1101f), Away = new Vector3(400f, 80f, -300f);

        // Away until `woke`, by the capture's place (or `to`) from then on.
        private static List<RunSample> Path(float woke, Vector3 to)
        {
            var all = new List<RunSample>();
            for (int i = 0; i <= 70; i++) all.Add(new RunSample { T = i, P = (i < woke ? Away : to) + new Vector3(i * 0.1f, 0f, 0f) });
            return all;
        }

        private const string Two = "Cave 2 - Hanging Cave", Five = "Cave 5 - Submerged Cave";

        [Fact]
        public void A_run_from_before_with_a_capture_gets_its_cave_entry_from_the_path()
        {
            var events = new List<RunEvent> { E(1f, "crafted", "Bomb"), E(10f, "death", ""), E(12f, "pause-open", ""), E(60f, "cave-exit", Two) };
            IList<RunEvent> all = ReplayWorld.WithCapture(events, Path(25f, Hangs), false);
            Assert.Equal(5, all.Count);
            Assert.Equal(4, events.Count);   // the run itself stays
            Assert.Equal("cave-enter", all[3].Kind);
            Assert.Equal(25f, all[3].T);
            Assert.False(ReplayWorld.StartOf("", all, false).InCave);
            Assert.True(ReplayWorld.ChangesCave(all));   // so it follows, for a watcher on the surface too
            var w = new ReplayWorld();
            Assert.False(w.At(all, 24f, CaveState.Surface).InCave);
            Assert.Equal("cave02", w.At(all, 30f, CaveState.Surface).Cave);
            Assert.False(w.At(all, 61f, CaveState.Surface).InCave);
        }

        [Fact]
        public void A_fall_captures_in_the_same_moment_and_a_run_may_end_there()
        {
            Assert.Equal(2, ReplayWorld.WithCapture(new List<RunEvent> { E(10f, "death", "") }, Path(10f, Hangs), false).Count);
        }

        [Fact]
        public void A_run_that_began_in_a_cave_and_is_captured()
        {
            // In Cave 2 by its track: as before.
            var two = new List<RunEvent> { E(10f, "death", ""), E(60f, "cave-exit", Two) };
            Assert.Same(two, ReplayWorld.WithCapture(two, Path(25f, Hangs), true));
            Assert.Equal("cave02", ReplayWorld.StartOf("", two, true).Cave);
            // Gone into Cave 5 before: that one until the capture.
            var five = new List<RunEvent> { E(5f, "cave-enter", Five), E(10f, "death", ""), E(60f, "cave-exit", Two) };
            IList<RunEvent> all = ReplayWorld.WithCapture(five, Path(25f, Hangs), false);
            var w = new ReplayWorld();
            Assert.Equal("cave05", w.At(all, 20f, CaveState.Surface).Cave);
            Assert.Equal("cave02", w.At(all, 30f, CaveState.Surface).Cave);
            // Recorded with it, out of Cave 5.
            var with = new List<RunEvent> { E(10f, "death", ""), E(25f, "cave-exit", Five), E(25f, "cave-enter", Two), E(60f, "cave-exit", Two) };
            Assert.Equal("cave05", ReplayWorld.StartOf("", with, true).Cave);
            Assert.Same(with, ReplayWorld.WithCapture(with, Path(25f, Hangs), true));
        }

        [Fact]
        public void Nothing_is_added_without_a_capture()
        {
            var path = Path(25f, Hangs);
            var began = new List<RunEvent> { E(60f, "cave-exit", Two) };   // no death
            Assert.Same(began, ReplayWorld.WithCapture(began, path, false));
            var died = new List<RunEvent> { E(10f, "death", ""), E(20f, "cave-exit", Two) };   // out before the jump
            Assert.Same(died, ReplayWorld.WithCapture(died, path, false));
            // A revive puts the runner at the spot, in another cave.
            var revived = new List<RunEvent> { E(5f, "cave-enter", Five), E(10f, "death", "") };
            Assert.Same(revived, ReplayWorld.WithCapture(revived, Path(10f, new Vector3(100f, -40f, 200f)), false));
            var with = new List<RunEvent> { E(10f, "death", ""), E(25f, "cave-enter", Two), E(60f, "cave-exit", Two) };
            Assert.Same(with, ReplayWorld.WithCapture(with, path, false));
            Assert.Null(ReplayWorld.WithCapture(null, path, false));
            Assert.False(ReplayWorld.ChangesCave(null));
            Assert.False(ReplayWorld.ChangesCave(new List<RunEvent> { E(1f, "death", "") }));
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
