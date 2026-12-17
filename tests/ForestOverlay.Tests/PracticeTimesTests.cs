using System;
using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class PracticeTimesTests
    {
        [Fact]
        public void FindMatchesLettersInOrderInNameOrGroup()
        {
            Assert.True(SpotFind.Matches("clmb", "Climb to the cave", "Elsewhere"));
            Assert.False(SpotFind.Matches("clmb", "Cabin lamp", "Elsewhere"));
            Assert.True(SpotFind.Matches("cav", "x", "Caves"));
            Assert.True(SpotFind.Matches("cav", "Hang glider", "Caves"));
            Assert.False(SpotFind.Matches("zq", "Hang glider", "Caves"));
            Assert.True(SpotFind.Matches("", "a", "b"));
        }

        [Fact]
        public void ClearTimesRemovesOnlyTheRunsTimesShows()
        {
            System.Predicate<string> own = id => id == "me";
            Assert.True(OwnRuns.Shown(new Attempt { RunnerId = "me", Route = "r1" }, "r1", own));
            Assert.True(OwnRuns.Shown(new Attempt { RunnerId = "me", Route = "" }, "r1", own));
            Assert.False(OwnRuns.Shown(new Attempt { RunnerId = "me", Route = "old" }, "r1", own));
            Assert.False(OwnRuns.Shown(new Attempt { RunnerId = "them", Route = "r1" }, "r1", own));
            Assert.False(OwnRuns.Shown(null, "r1", own));
        }

        [Fact]
        public void EnterMakesASpotOnlyWhenNothingMatches()
        {
            string[] names = { "Cave 5", "Plane" };
            Assert.True(SpotFind.EnterCreates("Boat", 0, names));
            Assert.False(SpotFind.EnterCreates("Boat", 2, names));    // the list shows spots: ENTER only ends the find
            Assert.False(SpotFind.EnterCreates("plane", 0, names));   // a name a spot has
            Assert.False(SpotFind.EnterCreates("", 0, names));
        }

        [Fact]
        public void ConfirmAskRunsYesOnceAndBackNever()
        {
            ConfirmAsk a = new ConfirmAsk();
            int ran = 0;
            Assert.False(a.Open);
            Assert.False(a.Yes());
            a.Ask("Replace the start?", "It goes.", "replace", () => ran++);
            Assert.True(a.Open);
            Assert.Equal("REPLACE", a.Action);
            Assert.True(a.Back());
            Assert.False(a.Open);
            Assert.Equal(0, ran);
            Assert.False(a.Yes());
            a.Ask("Delete?", "", "delete", () => ran++);
            Assert.True(a.Yes());
            Assert.False(a.Yes());
            Assert.Equal(1, ran);
            Assert.False(a.Open);
        }

        [Fact]
        public void ConfirmAskVersionMovesWithEveryAsk()
        {
            ConfirmAsk a = new ConfirmAsk();
            int v = a.Version;
            a.Ask("a", "b", "c", null);
            Assert.NotEqual(v, a.Version);
            Assert.True(a.Yes());   // no action: closes, nothing to run
            Assert.False(a.Open);
        }

        [Fact]
        public void SecondAskWhileOpenIsRefused()
        {
            ConfirmAsk a = new ConfirmAsk();
            int first = 0, second = 0;
            Assert.True(a.Ask("First?", "one", "delete", () => first++));
            int v = a.Version;
            Assert.False(a.Ask("Second?", "two", "restart", () => second++));
            Assert.Equal("First?", a.Title);
            Assert.Equal("DELETE", a.Action);
            Assert.Equal(v, a.Version);
            Assert.True(a.Yes());
            Assert.Equal(1, first);
            Assert.Equal(0, second);
            Assert.True(a.Ask("Second?", "two", "restart", () => second++));
        }

        [Fact]
        public void YesMayAskAgain()
        {
            ConfirmAsk a = new ConfirmAsk();
            a.Ask("one", "", "ok", () => a.Ask("two", "", "ok", null));
            Assert.True(a.Yes());
            Assert.True(a.Open);
            Assert.Equal("two", a.Title);
        }

        [Fact]
        public void SwapMovesTriggerNameAndMarkTogether()
        {
            Trigger a = new Trigger { Kind = TriggerKind.Item, ItemId = 7 };
            Trigger b = new Trigger { Kind = TriggerKind.Manual };
            List<Trigger> cps = new List<Trigger> { a, b };
            List<string> names = new List<string> { "Rope" };   // shorter than the checkpoints
            List<bool> hidden = new List<bool>();
            Assert.True(CheckpointOrder.Swap(cps, names, hidden, 0, 1));
            Assert.Equal(TriggerKind.Manual, cps[0].Kind);
            Assert.Equal(7, cps[1].ItemId);
            Assert.Equal("", names[0]);
            Assert.Equal("Rope", names[1]);
            Assert.Equal(2, hidden.Count);
            Assert.False(CheckpointOrder.Swap(cps, names, hidden, 1, 2));
            Assert.False(CheckpointOrder.Swap(cps, names, hidden, -1, 0));
            Assert.Equal("Rope", names[1]);
        }

        [Fact]
        public void CanCreateNeedsANewName()
        {
            string[] names = { "Cave 5", "Plane" };
            Assert.True(SpotFind.CanCreate("Boat", names));
            Assert.False(SpotFind.CanCreate("plane", names));
            Assert.False(SpotFind.CanCreate("  ", names));
            Assert.False(SpotFind.CanCreate(null, names));
        }

        [Fact]
        public void BandsNameTodayYesterdayAndDates()
        {
            DateTime now = new DateTime(2026, 12, 17, 10, 0, 0);
            Assert.Equal("TODAY", AttemptDays.Band(new DateTime(2026, 12, 17), now));
            Assert.Equal("YESTERDAY", AttemptDays.Band(new DateTime(2026, 12, 16), now));
            Assert.Equal("3 OCT", AttemptDays.Band(new DateTime(2026, 10, 3), now));
            Assert.Equal("3 OCT 2025", AttemptDays.Band(new DateTime(2025, 10, 3), now));
            Assert.Equal("EARLIER", AttemptDays.Band(AttemptDays.LocalDay(default(DateTime)), now));
        }

        [Fact]
        public void NewestFirstAndBest()
        {
            List<Attempt> l = new List<Attempt>();
            l.Add(new Attempt { RecordedUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), Duration = 50f, Completed = true });
            l.Add(new Attempt { RecordedUtc = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc), Duration = 40f, Completed = false });
            l.Add(new Attempt { RecordedUtc = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc), Duration = 45f, Completed = true });
            List<int> order = new List<int>();
            AttemptDays.NewestFirst(l, order);
            Assert.Equal(new[] { 1, 2, 0 }, order.ToArray());
            Assert.Equal(45f, SpotBest.Best(l));
            Assert.True(float.IsNaN(SpotBest.Best(new List<Attempt>())));
        }

        [Fact]
        public void BestBeforeReadsOnlyEarlierFinishedAttempts()
        {
            List<Attempt> l = new List<Attempt>();
            l.Add(new Attempt { RecordedUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), Duration = 50f, Completed = true });
            l.Add(new Attempt { RecordedUtc = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc), Duration = 45f, Completed = true });
            Assert.True(float.IsNaN(SpotBest.BestBefore(l, 0)));
            Assert.Equal(50f, SpotBest.BestBefore(l, 1));
        }

        [Fact]
        public void SplitAtGivesCheckpointsThenTheEnd()
        {
            Attempt a = new Attempt { Completed = true, Duration = 30f, Splits = new[] { 10f, 20f } };
            Assert.Equal(10f, SpotBest.SplitAt(a, 0, 3));
            Assert.Equal(30f, SpotBest.SplitAt(a, 2, 3));
            Assert.True(float.IsNaN(SpotBest.SplitAt(new Attempt { Completed = true, Duration = 5f }, 0, 3)));
            Assert.True(float.IsNaN(SpotBest.SplitAt(new Attempt { Duration = 5f }, 1, 2)));
        }

        [Fact]
        public void ColumnsSplitTheRestEvenly()
        {
            float fx, fw, ex;
            PracticeLayout.Columns(1000f, 318f, 14f, out fx, out fw, out ex);
            Assert.Equal(332f, fx);
            Assert.Equal(fw, 1000f - ex);
            Assert.Equal(327f, fw);
        }
    }
}
