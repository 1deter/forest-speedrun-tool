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
            Assert.All(Ask(t, 10f, 89), delegate(float? x) { Assert.Null(x); });
            List<float?> after = Ask(t, 11.6f, 100);
            Assert.Equal(50, after.FindAll(delegate(float? x) { return x.HasValue; }).Count);
        }

        [Fact]
        public void EachPlaceIsAskedEnoughAndThenItEnds()
        {
            CellTrail t = new CellTrail();
            t.Pass(X(1000));
            t.Pass(X(2000));
            t.Begin(0f);
            List<float?> all = Ask(t, 2f, 1000);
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
            Assert.All(Ask(t, 2f, 300), delegate(float? x) { Assert.Null(x); });
            Assert.Equal(0, t.Count);
        }
    }
}
