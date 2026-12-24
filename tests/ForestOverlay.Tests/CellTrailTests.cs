using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // The places a replay woke, asked again after it (Data/CellTrail, T-2010).
    public class CellTrailTests
    {
        private static readonly Vector3 Body = new Vector3(0f, 0f, 0f);

        private static Vector3 X(float x) { return new Vector3(x, 50f, 0f); }

        // Which place is asked in each of `frames` frames of 1/60 s; null = the body's.
        private static List<float?> Ask(CellTrail t, float from, int frames)
        {
            List<float?> d = new List<float?>();
            for (int i = 0; i < frames; i++)
            {
                Vector3 p;
                if (t.Next(from + i / 60f, Body, out p)) d.Add(p.x); else d.Add(null);
            }
            return d;
        }

        [Fact]
        public void PlacesCloseTogetherAreOne()
        {
            CellTrail t = new CellTrail();
            for (int x = 1000; x <= 1600; x += 10) t.Pass(X(x));
            Assert.Equal(5, t.Count);
            t.Pass(X(1000));   // back again
            Assert.Equal(5, t.Count);
        }

        [Fact]
        public void TheWatchersOwnPlaceComesFirstAndKeepsHalfTheFrames()
        {
            CellTrail t = new CellTrail();
            t.Pass(X(1000));
            t.Begin(10f);
            Assert.All(Ask(t, 10f, 209), delegate(float? x) { Assert.Null(x); });
            List<float?> after = Ask(t, 13.6f, 100);
            Assert.Equal(50, after.FindAll(delegate(float? x) { return x.HasValue; }).Count);
        }

        [Fact]
        public void EachPlaceIsAskedEnoughAndThenItEnds()
        {
            CellTrail t = new CellTrail();
            t.Pass(X(1000));
            t.Pass(X(2000));
            t.Begin(0f);
            List<float?> all = Ask(t, 4f, 1000);
            Assert.Equal(CellTrail.Turns, all.FindAll(delegate(float? x) { return x == 1000f; }).Count);
            Assert.Equal(CellTrail.Turns, all.FindAll(delegate(float? x) { return x == 2000f; }).Count);
            Assert.True(all.IndexOf(2000f) < all.IndexOf(1000f));   // where the replay ended first
            Assert.Equal(0, t.Count);
        }

        [Fact]
        public void APlaceByTheWatcherNeedsNoAsking()
        {
            CellTrail t = new CellTrail();
            t.Pass(X(100));
            t.Begin(0f);
            Assert.All(Ask(t, 4f, 300), delegate(float? x) { Assert.Null(x); });
            Assert.Equal(0, t.Count);
        }

        // Looks come and go on the game's time: the pause menu, a spot that waits for the first move.
        [Fact]
        public void WhileTheGamesTimeStandsNothingIsAskedOrCounted()
        {
            CellTrail t = new CellTrail();
            t.Pass(X(1000));
            t.Begin(0f);
            int before = Ask(t, 4f, 100).FindAll(delegate(float? x) { return x.HasValue; }).Count;
            Vector3 p;
            for (int i = 0; i < 2000; i++) Assert.False(t.Next(4f + 99 / 60f, Body, out p));
            Assert.Equal(1, t.Count);
            int after = Ask(t, 6f, 1000).FindAll(delegate(float? x) { return x.HasValue; }).Count;
            Assert.Equal(CellTrail.Turns, before + after);
        }

        [Fact]
        public void AWatcherWhoWalksThereNeedsNoAskingEither()
        {
            CellTrail t = new CellTrail();
            t.Pass(X(1000));
            t.Pass(X(2000));
            t.Begin(0f);
            Vector3 p;
            for (int i = 0; i < 400; i++) t.Next(4f + i / 60f, X(1000), out p);   // 2000 is through, 1000 is theirs
            Assert.Equal(0, t.Count);
        }

        [Fact]
        public void AnotherReplayMeanwhileKeepsWhatIsLeft()
        {
            CellTrail t = new CellTrail();
            t.Pass(X(1000));
            t.Pass(X(2000));
            t.Begin(0f);
            Ask(t, 4f, 50);
            t.Pass(X(3000));
            t.Begin(10f);
            List<float?> all = Ask(t, 14f, 2000);
            foreach (float at in new[] { 1000f, 2000f, 3000f })
                Assert.Equal(CellTrail.Turns, all.FindAll(delegate(float? x) { return x == at; }).Count);
        }
    }
}
