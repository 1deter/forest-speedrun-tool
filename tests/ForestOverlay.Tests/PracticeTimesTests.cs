using System;
using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class PracticeTimesTests
    {
        [Fact]
        public void EnterTakesTheActionOnlyOnTheOnlinePageWithNothingTyping()
        {
            Assert.True(OnlineSpots.EnterTakesAction(true, true, false, false));
            Assert.False(OnlineSpots.EnterTakesAction(false, true, false, false));   // LOCAL
            Assert.False(OnlineSpots.EnterTakesAction(true, false, false, false));   // another key
            Assert.False(OnlineSpots.EnterTakesAction(true, true, true, false));     // a confirm box
            Assert.False(OnlineSpots.EnterTakesAction(true, true, false, true));     // a field has the keys
        }

        [Fact]
        public void AFinishedFetchPicksItsCopyOnlyWhileThatSpotIsPicked()
        {
            Assert.True(OnlineSpots.FollowsCopy("cave7", "cave7"));
            Assert.True(OnlineSpots.FollowsCopy("Cave7", "cave7"));      // ids ignore case
            Assert.False(OnlineSpots.FollowsCopy("cave7", "sinkhole"));  // another spot picked meanwhile
            Assert.False(OnlineSpots.FollowsCopy("cave7", null));        // nothing picked
            Assert.False(OnlineSpots.FollowsCopy(null, "cave7"));        // no fetch
        }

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
        public void FooterKeepsNewSpotForThePressThatEndedTheFind()
        {
            Assert.True(SpotFind.FooterMakesSpot(true, false, true));    // typing
            Assert.True(SpotFind.FooterMakesSpot(false, true, true));    // the press landed on the footer first
            Assert.False(SpotFind.FooterMakesSpot(false, false, true));  // find line left: F6 line
            Assert.False(SpotFind.FooterMakesSpot(true, true, false));   // nothing to make
        }

        [Fact]
        public void TheLatchHoldsFromThePressThroughTheButtonsRelease()
        {
            // MouseDown off the find line: the tab latches, the footer's button uses the press
            bool latched = SpotFind.FooterMakesSpot(true, false, true);
            latched = SpotFind.LatchAfter(latched, false);               // the Used MouseDown
            Assert.True(SpotFind.FooterMakesSpot(false, latched, true)); // drags / repaints: button still there
            latched = SpotFind.LatchAfter(latched, false);
            Assert.True(SpotFind.FooterMakesSpot(false, latched, true)); // MouseUp: the button draws and clicks
            latched = SpotFind.LatchAfter(latched, true);
            Assert.False(SpotFind.FooterMakesSpot(false, latched, true)); // after it, the F6 line again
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
        public void UntickingTimedAsksWheneverAnythingGoes()
        {
            Assert.True(TimedTick.UntickAsks(true, true, 0));    // zones only, no checkpoint
            Assert.True(TimedTick.UntickAsks(true, false, 0));
            Assert.True(TimedTick.UntickAsks(false, true, 0));
            Assert.True(TimedTick.UntickAsks(false, false, 2));
            Assert.False(TimedTick.UntickAsks(false, false, 0));
            Assert.Equal("Its start and end zones go. Its times stay.", TimedTick.Goes(true, true, 0));
            Assert.Equal("Its start, its end and 1 checkpoint go. Its times stay.", TimedTick.Goes(true, true, 1));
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
        public void PracticeFileTabsRunPracticeViewsCollectiblesSettingsUpdates()
        {
            Assert.True(TabOrders.Practice < TabOrders.Views);
            Assert.True(TabOrders.Views < TabOrders.Collectibles);
            Assert.True(TabOrders.Collectibles < TabOrders.Settings);
            Assert.True(TabOrders.Settings < TabOrders.Updates);
        }

        [Fact]
        public void FramesAreTheMocksFromThePaneX()
        {
            // 1920x1080 stage: the pane at mock 608 (96 + 512), 1124 wide, the frames 84 apart (T-0898)
            float paneW, fw, ex;
            float paneX = MenuFrame.Units(512f);
            PracticeLayout.Frames(MenuFrame.Units(1728f), paneX, MenuFrame.Units(1124f), MenuFrame.Units(84f), out paneW, out fw, out ex);
            Assert.Equal(MenuFrame.Units(1124f), paneW, 2);
            Assert.Equal(MenuFrame.Units(520f), fw, 2);
            Assert.Equal(paneX + fw + MenuFrame.Units(84f), ex, 2);
        }

        [Fact]
        public void FramesShrinkWithANarrowTab()
        {
            float paneW, fw, ex;
            PracticeLayout.Frames(500f, 379f, 832f, 62f, out paneW, out fw, out ex);
            Assert.Equal(121f, paneW);
            Assert.Equal(29.5f, fw);
            PracticeLayout.Frames(300f, 379f, 832f, 62f, out paneW, out fw, out ex);
            Assert.Equal(0f, paneW);
            Assert.Equal(0f, fw);
        }

        [Fact]
        public void OnlineActionFollowsWhatIsHere()
        {
            Assert.Equal(OnlineAction.Download, OnlineSpots.ActionFor(false, false, false));
            Assert.Equal(OnlineAction.Update, OnlineSpots.ActionFor(true, false, false));   // a read-only copy is here
            Assert.Equal(OnlineAction.None, OnlineSpots.ActionFor(false, true, false));     // another runner's id in the own list
            Assert.Equal(OnlineAction.Update, OnlineSpots.ActionFor(false, true, true));    // the runner's own spot
        }

        [Fact]
        public void OnlineListIsByNameIgnoringCase()
        {
            List<int> order = new List<int>();
            OnlineSpots.ByName(new[] { "yacht", "Cave 7", "cave 2", "Cave 2" }, order);
            Assert.Equal(new[] { 2, 3, 1, 0 }, order.ToArray());   // equal names keep the site's order
        }

        [Fact]
        public void OnlineTopSplitsAreTheFastestRunnersAndEndsOnItsTime()
        {
            BoardEntry slow = new BoardEntry { Duration = 80f, Splits = new[] { 20f, 50f, 80f } };
            BoardEntry fast = new BoardEntry { Duration = 70f, Splits = new[] { 17.6f, 43f, 70f } };
            float[] best = OnlineSpots.TopSplits(new List<BoardEntry> { slow, fast }, 3);
            Assert.Equal(new[] { 17.6f, 43f, 70f }, best);
            float[] old = OnlineSpots.TopSplits(new List<BoardEntry> { new BoardEntry { Duration = 65f, Splits = new float[0] } }, 3);
            Assert.True(float.IsNaN(old[0]));
            Assert.Equal(65f, old[2]);
            Assert.Equal(0, OnlineSpots.TopSplits(null, 0).Length);
        }

        [Fact]
        public void OnlineRankedPutsTheFastestFirst()
        {
            List<BoardEntry> board = new List<BoardEntry>
            {
                new BoardEntry { Duration = 72f }, new BoardEntry { Duration = 70f }, new BoardEntry { Duration = 71f },
            };
            List<int> rank = new List<int>();
            OnlineSpots.Ranked(board, rank);
            Assert.Equal(new[] { 1, 2, 0 }, rank.ToArray());
        }

        [Fact]
        public void GoldsWithNoAttemptsComeFromCheckpointRestartsAndUnfinishedRuns()
        {
            // T-0844: two checkpoints, so three rows (the end last)
            var segs = new List<PracticeSegment>
            {
                new PracticeSegment { Route = "r", Row = 1, Seconds = 9f, Utc = DateTime.UtcNow },
                new PracticeSegment { Route = "r", Row = 2, Seconds = 7f, Utc = DateTime.UtcNow },
                new PracticeSegment { Route = "other", Row = 2, Seconds = 1f, Utc = DateTime.UtcNow },   // another route
            };
            var unfinished = new List<UnfinishedAttempt>
            {
                new UnfinishedAttempt { Route = "r", Splits = new[] { 12f, 20f } },   // rows 0 and 1: 12, 8
            };
            float[] golds = SpotBest.Golds(2, segs, unfinished, "r");
            Assert.Equal(3, golds.Length);
            Assert.Equal(12f, golds[0]);
            Assert.Equal(8f, golds[1]);    // the unfinished run beat the restart's 9
            Assert.Equal(7f, golds[2]);

            float[] none = SpotBest.Golds(2, null, new List<UnfinishedAttempt>(), "r");
            Assert.True(float.IsNaN(none[0]) && float.IsNaN(none[2]));
        }
    }
}
