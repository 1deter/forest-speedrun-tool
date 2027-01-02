using System;
using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // The search for buildings round the runner, in columns (Data/SweepTiles, T-2891).
    public class SweepTilesTests
    {
        private struct Column { public Vector3 Middle; public float Half; }

        private static List<Column> All(SweepTiles s, Func<Column, bool> full)
        {
            List<Column> met = new List<Column>();
            Column c;
            while (s.Next(out c.Middle, out c.Half)) if (!full(c) || !s.Split()) met.Add(c);
            return met;
        }

        private static int Holding(List<Column> all, float x, float z)
        {
            int n = 0;
            foreach (Column c in all) if (Math.Abs(x - c.Middle.x) <= c.Half + 0.001f && Math.Abs(z - c.Middle.z) <= c.Half + 0.001f) n++;
            return n;
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void NothingWithinReachIsLeftOut(bool thicket)
        {
            SweepTiles s = new SweepTiles(50f);
            Vector3 from = new Vector3(642f, 61f, -402.7f);
            s.Begin(from);
            // Crowded to one side: those columns are cut down to the smallest.
            List<Column> all = All(s, c => thicket && c.Middle.x > from.x + 5f);
            for (float x = -50f; x <= 50f; x += 1.7f)
                for (float z = -50f; z <= 50f; z += 1.7f) Assert.True(Holding(all, from.x + x, from.z + z) >= 1, x + ", " + z);
            float ground = 0f;
            foreach (Column c in all) { ground += 4f * c.Half * c.Half; Assert.Equal(61f, c.Middle.y); }
            Assert.Equal(10000f, ground, 0);      // and nothing asked twice
        }

        [Fact]
        public void TheNearestComeFirst()
        {
            SweepTiles s = new SweepTiles(50f);
            s.Begin(new Vector3(10f, 0f, 20f));
            List<Column> all = All(s, c => false);
            Assert.Equal(25, all.Count);
            Assert.Equal(10f, all[0].Middle.x, 3);
            Assert.Equal(20f, all[0].Middle.z, 3);
            for (int i = 1; i < all.Count; i++)
                Assert.True(Vector3.Distance(all[i].Middle, all[0].Middle) >= Vector3.Distance(all[i - 1].Middle, all[0].Middle) - 0.001f);
        }

        [Fact]
        public void ACrowdedOneIsAskedInQuartersAtOnce()
        {
            SweepTiles s = new SweepTiles(50f);
            s.Begin(Vector3.zero);
            Column c;
            Assert.True(s.Next(out c.Middle, out c.Half));
            Assert.Equal(10f, c.Half);
            Assert.True(s.Split());
            Assert.Equal(28, s.Left);
            for (int i = 0; i < 4; i++)
            {
                Assert.True(s.Next(out c.Middle, out c.Half));
                Assert.Equal(5f, c.Half);
                Assert.Equal(5f, Math.Abs(c.Middle.x));
                Assert.Equal(5f, Math.Abs(c.Middle.z));
            }
            Assert.True(s.Split());
            s.Next(out c.Middle, out c.Half);
            Assert.Equal(SweepTiles.Smallest, c.Half);
            Assert.False(s.Split());
        }

        [Fact]
        public void EachSearchBeginsWhole()
        {
            SweepTiles s = new SweepTiles(50f);
            Column c;
            Assert.False(s.Next(out c.Middle, out c.Half));
            s.Begin(Vector3.zero);
            s.Next(out c.Middle, out c.Half);
            s.Split();
            s.Begin(Vector3.zero);
            Assert.Equal(25, s.Left);
            s.Clear();
            Assert.False(s.Next(out c.Middle, out c.Half));
        }
    }
}
