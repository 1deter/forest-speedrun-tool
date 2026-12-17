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
