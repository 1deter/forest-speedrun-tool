using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    public class OnlineRunFileTests
    {
        private static string TwoSamples()
        {
            var a = new Attempt { AnchorLabel = "s-1", Duration = 2f, Completed = true };
            RunSample s;
            s.T = 0f; s.P = new Vector3(1, 2, 3); s.Speed = 0f;
            a.Samples.Add(s);
            s.T = 1f; s.P = new Vector3(2, 2, 3); s.Speed = 1f;
            a.Samples.Add(s);
            return AttemptFormat.Write(a);
        }

        private static Trigger T(string text)
        {
            Trigger t;
            Assert.True(TriggerParser.Parse(text, out t));
            return t;
        }

        private static Segment Spot(string id, params string[] checkpoints)
        {
            var s = new Segment { Id = id, End = T("event end-game") };
            foreach (string c in checkpoints) s.Checkpoints.Add(T(c));
            return s;
        }

        [Fact]
        public void TheStartIsFetchedOnlyWhenTheRunsVersionIsNotHere()
        {
            Segment mine = Spot("s-1", "event cave-enter"), site = Spot("s-1", "event cave-exit");
            Assert.False(OnlineRunFile.NeedsStart(null, null, false));
            Assert.False(OnlineRunFile.NeedsStart(site, null, false));   // the spot has no start state
            site.StartState = "ab";
            Assert.True(OnlineRunFile.NeedsStart(site, null, false));
            Assert.False(OnlineRunFile.NeedsStart(site, site, false));   // the spot here: its own business
            mine.StartState = "cd";
            Assert.True(OnlineRunFile.NeedsStart(site, mine, true));     // another start
            mine.StartState = "AB";
            Assert.False(OnlineRunFile.NeedsStart(site, mine, true));    // the same start, other splits
            Assert.True(OnlineRunFile.NeedsStart(site, mine, false));    // named here, its file is gone
        }

        [Fact]
        public void AWebsiteRunIsShownOnTheVersionItWasMadeOn()
        {
            Segment mine = Spot("s-1", "event cave-enter"), site = Spot("s-1", "event cave-exit");
            Assert.NotEqual(mine.RouteFingerprint(), site.RouteFingerprint());
            var a = new Attempt { AnchorLabel = "s-1", Route = site.RouteFingerprint() };

            Assert.Same(site, OnlineRunFile.SpotOf(a, mine, site));    // the same number of splits, other ones
            Assert.Same(site, OnlineRunFile.SpotOf(a, null, site));    // not downloaded
            a.Route = mine.RouteFingerprint();
            Assert.Same(mine, OnlineRunFile.SpotOf(a, mine, site));    // the one here is the run's
            Assert.Null(OnlineRunFile.SpotOf(a, null, site));          // the website's moved on since
            a.Route = "";
            Assert.Same(mine, OnlineRunFile.SpotOf(a, mine, site));    // an old run names no version
            a.Route = "00000000";
            Assert.Same(mine, OnlineRunFile.SpotOf(a, mine, null));    // nothing better known
        }

        [Fact]
        public void AFetchedRunFileBecomesTheAttemptTheReplayPlays()
        {
            string why;
            Attempt a = OnlineRunFile.Watchable(AttemptReader.Read(System.Text.Encoding.UTF8.GetBytes(TwoSamples().Replace("\n", "\r\n")), 100000), null, "Ann", out why);
            Assert.NotNull(a);
            Assert.Equal("", why);
            Assert.Equal(2, a.Samples.Count);
        }

        [Fact]
        public void AFailedFetchSaysWhyInTheExistingWords()
        {
            string why;
            Assert.Null(OnlineRunFile.Watchable(null, "timeout", "Ann", out why));
            Assert.Equal("Could not fetch Ann's run (timeout).", why);
            Assert.Null(OnlineRunFile.Watchable(null, null, "Ann", out why));
            Assert.Equal("Could not fetch Ann's run (not a run file).", why);
        }

        [Fact]
        public void ARunWithNoPathCannotBeWatched()
        {
            string why;
            var a = new Attempt { AnchorLabel = "s-1", Duration = 1f };
            Assert.Null(OnlineRunFile.Watchable(a, null, "Ann", out why));
            Assert.Contains("Ann", why);
        }

        [Fact]
        public void ClickingATopTimeRowPicksItAndAgainLetsItGo()
        {
            Assert.Equal(7, OnlineRunFile.Toggle(0, 7));
            Assert.Equal(9, OnlineRunFile.Toggle(7, 9));
            Assert.Equal(0, OnlineRunFile.Toggle(7, 7));
            Assert.Equal(7, OnlineRunFile.Toggle(7, 0));    // a row with no run on the site is not pickable
            Assert.Equal(0, OnlineRunFile.Toggle(0, -3));
        }

        [Fact]
        public void TheCacheDropsTheOldestRunFirst()
        {
            var held = new System.Collections.Generic.Dictionary<long, Attempt>();
            var order = new System.Collections.Generic.List<long>();
            for (long id = 1; id <= OnlineRunFile.CacheCap + 1; id++) OnlineRunFile.Remember(held, order, id, new Attempt());
            Assert.Equal(OnlineRunFile.CacheCap, held.Count);
            Assert.False(held.ContainsKey(1));
            Assert.True(held.ContainsKey(2));
            Assert.True(held.ContainsKey(OnlineRunFile.CacheCap + 1));
            OnlineRunFile.Remember(held, order, 2, new Attempt());   // again: kept, now the newest
            OnlineRunFile.Remember(held, order, 99, new Attempt());
            Assert.True(held.ContainsKey(2));
            Assert.False(held.ContainsKey(3));
        }
    }
}
