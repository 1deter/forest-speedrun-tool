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

        [Fact]
        public void AFetchedRunFileBecomesTheAttemptTheReplayPlays()
        {
            string why;
            Attempt a = OnlineRunFile.Parse(200, TwoSamples().Replace("\n", "\r\n"), null, "Ann", out why);
            Assert.NotNull(a);
            Assert.Equal("", why);
            Assert.Equal(2, a.Samples.Count);
        }

        [Fact]
        public void AFailedFetchSaysWhyInTheExistingWords()
        {
            string why;
            Assert.Null(OnlineRunFile.Parse(0, null, "timeout", "Ann", out why));
            Assert.Equal("Could not fetch Ann's run (timeout).", why);
            Assert.Null(OnlineRunFile.Parse(0, null, null, "Ann", out why));
            Assert.Equal("Could not fetch Ann's run (no answer).", why);
            Assert.Null(OnlineRunFile.Parse(404, "x", null, "Ann", out why));
            Assert.Equal("Could not fetch Ann's run (answer 404).", why);
            Assert.Null(OnlineRunFile.Parse(200, "not a run", null, "Ann", out why));
            Assert.Equal("Could not fetch Ann's run (not a run file).", why);
        }

        [Fact]
        public void ARunWithNoPathCannotBeWatched()
        {
            string why;
            var a = new Attempt { AnchorLabel = "s-1", Duration = 1f };
            Assert.Null(OnlineRunFile.Parse(200, AttemptFormat.Write(a), null, "Ann", out why));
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
