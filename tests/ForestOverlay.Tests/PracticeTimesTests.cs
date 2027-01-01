using System;
using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class PracticeTimesTests
    {
        [Fact]
        public void EachOnlineSpotHasANameToType()
        {
            Assert.Equal(new[] { "Labskip", "cave 6 id2", "Cave 6 id3", "id4" },
                         ForestOverlay.Data.OnlineSpots.Named(new[] { "Labskip ", "cave 6", "Cave 6", null }, new[] { "id1", "id2", "id3", "id4" }));
        }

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
        public void ACopyPickedFromElsewhereOpensOnlineOnIt()   // T-2870
        {
            Assert.True(OnlineSpots.OpensFor(true, false, "cave7", "cave7"));       // LOCAL shows
            Assert.True(OnlineSpots.OpensFor(true, true, "sinkhole", "cave7"));     // another one is picked there
            Assert.True(OnlineSpots.OpensFor(true, true, null, "cave7"));
            Assert.False(OnlineSpots.OpensFor(true, true, "Cave7", "cave7"));       // it shows already
            Assert.False(OnlineSpots.OpensFor(false, false, "cave7", "cave7"));     // an own spot stays on LOCAL
            Assert.False(OnlineSpots.OpensFor(false, true, "sinkhole", "cave7"));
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
        public void UnfinishedRunsOfTheRouteJoinTheAttemptsAsUnfinished()
        {
            var t = new DateTime(2026, 12, 22, 19, 0, 0, DateTimeKind.Utc);
            var list = new List<UnfinishedAttempt>
            {
                new UnfinishedAttempt { StartedUtc = t, Route = "r1", Duration = 12.5f, Splits = new[] { 4f } },
                new UnfinishedAttempt { StartedUtc = t.AddMinutes(1), Route = "", Duration = 3f },
                new UnfinishedAttempt { StartedUtc = t.AddMinutes(2), Route = "old", Duration = 9f },
                null,
            };
            var into = new List<Attempt> { new Attempt { Completed = true } };
            OwnRuns.AddUnfinished(list, "r1", into);
            Assert.Equal(3, into.Count);                  // the finished one, then the two on this route
            Assert.False(into[1].Completed);
            Assert.Equal(t, into[1].RecordedUtc);
            Assert.Equal(12.5f, into[1].Duration);
            Assert.Equal(new[] { 4f }, into[1].Splits);
            Assert.NotSame(list[0].Splits, into[1].Splits);
            Assert.Equal(0, into[1].Samples.Count);      // no recording: never kept, never watched
            Assert.Equal(t.AddMinutes(1), into[2].RecordedUtc);
            OwnRuns.AddUnfinished(null, "r1", into);
            Assert.Equal(3, into.Count);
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
            Assert.Equal("The start and end zones go.", TimedTick.Goes(true, true, 0));
            Assert.Equal("The start, the end and 1 checkpoint go.", TimedTick.Goes(true, true, 1));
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
        public void DownloadIsForASpotThatIsNotHere()
        {
            Assert.True(OnlineSpots.CanDownload(false, false));
            Assert.False(OnlineSpots.CanDownload(true, false));   // a read-only copy is here
            Assert.False(OnlineSpots.CanDownload(false, true));   // the runner's own spot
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

        // --- the TIMES page, T-0896 / T-0897 -----------------------------------------------------

        [Fact]
        public void TimesFollowTheDecimalsSetting()
        {
            Assert.Equal("0:19.9", SpotClock.Time(19.94f, 1));
            Assert.Equal("0:19.94", SpotClock.Time(19.94f, 2));
            Assert.Equal("0:10.918", SpotClock.Time(10.918f, 3));
            Assert.Equal("0:20", SpotClock.Time(19.94f, 0));
            Assert.Equal("1:00.00", SpotClock.Time(59.999f, 2));   // never "0:60.00"
            Assert.Equal("0:07.05", SpotClock.Time(7.05f, 2));     // the zero after the point stays
            Assert.Equal("14:32.1", SpotClock.Time(872.1f, 1));
            Assert.Equal("1:02:03.4", SpotClock.Time(3723.4f, 1));
            Assert.Equal("-", SpotClock.Time(float.NaN, 2));
            // the two attempts the review could not tell apart
            Assert.NotEqual(SpotClock.Time(72.84f, 2), SpotClock.Time(72.79f, 2));
            Assert.Equal("+0.7", SpotClock.Delta(0.7f, 1));
            Assert.Equal("-1.40", SpotClock.Delta(-1.4f, 2));
            Assert.Equal("+1:02.3", SpotClock.Delta(62.3f, 1));
            Assert.Equal("-1", SpotClock.Delta(-1.4f, 0));
            Assert.Equal("", SpotClock.Delta(float.NaN, 2));
        }

        [Theory]
        [InlineData(0.04f, 1, "0.0", 0)]
        [InlineData(-0.04f, 1, "0.0", 0)]
        [InlineData(-0.04f, 2, "-0.04", -1)]
        [InlineData(0.004f, 2, "0.00", 0)]
        [InlineData(0.004f, 3, "+0.004", 1)]
        [InlineData(-0.4f, 0, "0", 0)]
        [InlineData(0f, 2, "0.00", 0)]
        public void ADeltaThatRoundsToZeroIsNeutral(float d, int decimals, string text, int sign)
        {
            Assert.Equal(text, SpotClock.Delta(d, decimals));
            Assert.Equal(sign, SpotClock.Sign(d, decimals));
        }

        [Fact]
        public void ColumnsEndAtTheInsetAndFollowEachOtherByTheirGaps()
        {
            float[] w = { 0f, 30f, 30f, 40f }, g = { 25f, 25f, 25f, 25f }, xs = new float[4];
            ColumnLayout.Place(w, g, 4, 10f, 300f, 7f, xs);
            Assert.Equal(10f, xs[0]);
            Assert.Equal(10f + 300f - 7f - 40f, xs[3]);
            Assert.Equal(xs[3] - 25f - 30f, xs[2]);
            Assert.Equal(xs[2] - 25f - 30f, xs[1]);
            ColumnLayout.Place(w, g, 4, 10f, 60f, 7f, xs);   // too narrow: never left of the table
            Assert.True(xs[1] >= 10f);
        }

        // TIMES at 1024x768 (tester 2026-12-25): BEST LAST DELTA took the whole width, no name left
        [Fact]
        public void TheNamesKeepRoomWhileTheGapsCanGiveIt()
        {
            float[] w = { 0f, 50f, 50f, 45f }, g = { 25f, 25f, 25f }, xs = new float[4];
            float room = ColumnLayout.PlaceFit(w, g, 4, 0f, 300f, 7f, xs, 60f, 12f);
            Assert.True(room > 60f);                    // wide: as Place, gaps kept
            Assert.Equal(25f, g[0]);
            g = new[] { 25f, 25f, 25f };
            room = ColumnLayout.PlaceFit(w, g, 4, 0f, 270f, 7f, xs, 60f, 12f);
            Assert.Equal(60f, room, 2);                 // 270 - 152 = 118 for names and gaps: 60 + 3 x 19.3
            Assert.True(g[0] >= 12f && g[0] < 25f);
            Assert.Equal(xs[1] - g[0], room, 2);
            Assert.True(xs[1] > 0f && xs[2] > xs[1] + w[1] && xs[3] > xs[2] + w[2]);
            g = new[] { 25f, 25f, 25f };
            room = ColumnLayout.PlaceFit(w, g, 4, 0f, 150f, 7f, xs, 60f, 12f);
            Assert.Equal(12f, g[0]);                    // no more to give: the least gap, names cut to what is left
            Assert.True(room >= 0f && room < 60f);
        }

        [Fact]
        public void LinesOfDifferentHeightsFitWholeAndScrollToTheEnd()
        {
            float[] h = { 27f, 30f, 30f, 27f, 30f, 30f };
            Assert.Equal(2, LineFit.Visible(h, 6, 0, 60f));     // 27 + 30 fits, the next does not
            Assert.Equal(1, LineFit.Visible(h, 6, 0, 10f));     // at least one line
            Assert.Equal(6, LineFit.Visible(h, 6, 0, 500f));
            Assert.Equal(0, LineFit.MaxFirst(h, 6, 500f));       // all fit
            Assert.Equal(4, LineFit.MaxFirst(h, 6, 60f));        // the last two fill it
            Assert.Equal(0, LineFit.Visible(h, 0, 0, 60f));
        }

        [Fact]
        public void KeptShowsThePinnedThenTheBestThenTheLastFive()
        {
            // newest first: 0..8; all kept; 7 pinned; 3 is the quickest finished; 8 has no recording
            int n = 9;
            var order = new List<int>(); for (int i = 0; i < n; i++) order.Add(i);
            var kept = new List<bool>(); var pinned = new List<bool>(); var dur = new List<float>();
            for (int i = 0; i < n; i++) { kept.Add(i != 8); pinned.Add(i == 7); dur.Add(i == 3 ? 10f : 12f + i); }
            dur[1] = float.NaN;   // unfinished: never the best
            int[] group = new int[n];
            KeptPick.Pick(order, kept, pinned, dur, group);
            Assert.Equal(KeptPick.Pinned, group[7]);
            Assert.Equal(KeptPick.Best, group[3]);
            Assert.Equal(KeptPick.LastFive, group[0]);
            Assert.Equal(KeptPick.LastFive, group[1]);
            Assert.Equal(KeptPick.LastFive, group[2]);
            Assert.Equal(KeptPick.LastFive, group[4]);
            Assert.Equal(KeptPick.LastFive, group[5]);
            Assert.Equal(KeptPick.None, group[6]);   // the sixth newest left out
            Assert.Equal(KeptPick.None, group[8]);   // no recording
        }

        private static Attempt Rec(int minute, float duration, int samples)
        {
            Attempt a = new Attempt { AnchorLabel = "cave7", RecordedUtc = new DateTime(2026, 12, 18, 10, minute, 0, DateTimeKind.Utc),
                                      Duration = duration, Completed = true, Splits = new[] { duration / 2f } };
            for (int i = 0; i < samples; i++) a.Samples.Add(new RunSample { T = i, P = new UnityEngine.Vector3(i, 1f, 2f), Speed = 3f });
            return a;
        }

        [Fact]
        public void RecordingsOutsideBestLastFiveAndPinnedAreDropped()
        {
            // T-0915: ten recorded attempts, oldest first; the oldest is the best, the second oldest pinned,
            // the third has no recording any more
            var all = new List<Attempt>();
            for (int i = 0; i < 10; i++) all.Add(Rec(i, i == 0 ? 50f : 60f + i, i == 2 ? 1 : 3));
            var pinned = new List<bool>();
            for (int i = 0; i < 10; i++) pinned.Add(i == 1);
            var into = new List<int>();
            RecordingDrop.Drops(all, pinned, -1, new List<int>(), into);
            Assert.Equal(new List<int> { 3, 4 }, into);   // 5..9 are the last five; 0 best, 1 pinned, 2 already dropped
            RecordingDrop.Drops(all, pinned, 4, new List<int>(), into);
            Assert.Equal(new List<int> { 3 }, into);      // 4 is the run the comparison races (AVERAGE's nearest)
        }

        [Fact]
        public void ABestThatWasNotSavedDoesNotTakeTheSavedBestsRecording()
        {
            // the newest is a new best whose file could not be written: the best on file keeps its recording
            var all = new List<Attempt>();
            for (int i = 0; i < 8; i++) all.Add(Rec(i, i == 0 ? 50f : i == 7 ? 45f : 60f + i, 3));
            all[7].NotSaved = true;
            var into = new List<int>();
            RecordingDrop.Drops(all, new List<bool>(), -1, new List<int>(), into);
            Assert.Equal(new List<int> { 1 }, into);   // 0 the saved best, 2..6 the last five saved
        }

        [Fact]
        public void NothingDropsWhileEveryRecordingIsKept()
        {
            var all = new List<Attempt> { Rec(0, 60f, 3), Rec(1, 61f, 3), Rec(2, 59f, 3) };
            var into = new List<int> { 7 };
            RecordingDrop.Drops(all, new List<bool>(), -1, new List<int>(), into);
            Assert.Empty(into);
        }

        [Fact]
        public void AStrippedRunKeepsItsTimesAndOneSample()
        {
            Attempt a = Rec(4, 64.5f, 40);
            a.Route = "r1"; a.RunnerId = "id"; a.RunnerName = "me"; a.HasLoads = true; a.Loads = 1; a.LoadTime = 2.5f;
            a.Events.Add(new RunEvent { T = 1f, Kind = "pickup", Detail = "stick" });
            a.Marks.Add(new RunMark { TimerMs = 1200, N = 1, Name = "cave-enter-cave06" });
            string text = RecordingDrop.Strip(AttemptFormat.Write(a).Split('\n'));
            Attempt back = AttemptFormat.Parse(text.Split('\n'));
            Assert.NotNull(back);
            Assert.Single(back.Samples);
            Assert.Equal(39f, back.Samples[0].T);           // the last sample
            Assert.Empty(back.Events);
            Assert.Equal(64.5f, back.Duration, 3);
            Assert.Equal(a.RecordedUtc, back.RecordedUtc);
            Assert.Equal(a.Splits, back.Splits);
            Assert.Equal("r1", back.Route);
            Assert.Equal("id", back.RunnerId);
            Assert.Equal(1, back.Loads);
            Assert.Single(back.Marks);
            Assert.Equal(AttemptFormat.FileName(a), AttemptFormat.FileName(back));   // the same file
            Assert.Null(RecordingDrop.Strip(new[] { "anchor|x", "duration|1.0" }));
        }

        [Fact]
        public void PinsRoundTripAsOneNameALine()
        {
            var pins = new HashSet<string> { "a.run", "b.run" };
            var back = new HashSet<string>();
            PinFile.Parse(PinFile.Write(pins), back);
            Assert.Equal(2, back.Count);
            Assert.Contains("b.run", back);
            PinFile.Parse("\n  x.run \r\n\n", back);
            Assert.Single(back);
            Assert.Contains("x.run", back);
        }

        [Fact]
        public void ABestSplitThatIsAlsoTheBestSegmentIsGold()
        {
            float[] pb = { 18.2f, 63.1f, 135.9f };
            float[] best = { 18.2f, 44.9f, 70.0f };
            Assert.True(SpotBest.IsGold(pb, best, 0));
            Assert.True(SpotBest.IsGold(pb, best, 1));    // 63.1 - 18.2 = 44.9
            Assert.False(SpotBest.IsGold(pb, best, 2));   // 72.8 against a best of 70.0
            Assert.False(SpotBest.IsGold(pb, best, 5));
        }

        [Fact]
        public void TheMockLeavesOutTheBreadcrumbAndWhatItHasNoRowFor()
        {
            Assert.False(PracticeMock.ShowsStatus("-> UIsweepA (where its save puts you)"));
            Assert.False(PracticeMock.ShowsStatus(""));
            Assert.True(PracticeMock.ShowsStatus("Times cleared."));
            Assert.False(PracticeMock.ShowOnlineExtras);   // T-0935: no bands, tag, DUPLICATE / REMOVE on ONLINE
            Assert.False(ViewsMock.ShowZonesRow);   // T-0930: the mock has no Zones row
            Assert.Equal(16, PracticeMock.PageWordSize);   // T-0929: LOCAL / ONLINE at Views' page-row size
            Assert.True(PracticeMock.StatusLive(0f));
            Assert.True(PracticeMock.StatusLive(PracticeMock.StatusSeconds - 0.1f));
            Assert.False(PracticeMock.StatusLive(PracticeMock.StatusSeconds));
            // T-0933: an autosave failure with unsaved spots does not fade; a finished action does.
            Assert.True(PracticeMock.StatusLasts("Autosave failed (2 unsaved). Retrying.", 2));
            Assert.False(PracticeMock.StatusLasts("Autosave failed (0 unsaved). Retrying.", 0));
            Assert.False(PracticeMock.StatusLasts("Deleted.", 3));
            Assert.False(PracticeMock.ShowMore);
        }

        [Fact]
        public void ALabelDrawsOnlyTheMocksFieldsWhileItsExtrasAreOffAndTheStoredChoiceStays()
        {
            MarkSpec stored = MarkSpec.Parse("time,delta,segment,speed,ch:Health,item:Soda,wrap");
            MarkSpec drawn = stored.Limited(false);
            Assert.True(drawn.Time && drawn.Delta && drawn.Speed);
            Assert.False(drawn.Segment);
            Assert.Empty(drawn.Channels);
            Assert.Empty(drawn.Items);
            Assert.False(drawn.Wrap);
            Assert.Equal(3, drawn.FieldCount);
            // the stored choice is untouched, and with the extras on it is what draws
            Assert.Equal("time,delta,segment,speed,ch:Health,item:Soda,wrap", stored.Serialize());
            Assert.Same(stored, stored.Limited(true));
            // the text a checkpoint draws: time only, no "seg" and no stats
            float[] times = { 10f, 25f };
            string text = MarkLabels.LabelText(drawn, null, times, 1, 1);
            Assert.DoesNotContain("seg", text);
            Assert.DoesNotContain("Health", text);
            Assert.Equal(SplitTable.Time(25f, 1), text);
            // only hidden fields on: nothing visible is chosen
            Assert.Equal(0, MarkSpec.Parse("segment,ch:Health").Limited(false).FieldCount);
        }
    }
}
