using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-2648: a defensive gate's two points, written over at each load in place.
    public class PointRepeatTests
    {
        private static readonly Vector3 A = new Vector3(1f, 2f, 3f), B = new Vector3(4f, 2f, 3f), C = new Vector3(4f, 2f, 9f);

        private static List<Vector3> Times(int n, params Vector3[] of)
        {
            List<Vector3> all = new List<Vector3>();
            for (int i = 0; i < n; i++) all.AddRange(of);
            return all;
        }

        [Fact]
        public void ALoadWrittenOverIsCutToTheNote()
        {
            Assert.Equal(2, PointRepeat.After(Times(2, A, B), 2));
            Assert.Equal(3, PointRepeat.After(Times(2, A, B, C), 3));
        }

        [Fact]
        public void AStateSavedSwollenComesBackToOneSet()
        {
            Assert.Equal(2, PointRepeat.After(Times(131072, A, B), 131072));
            Assert.Equal(2, PointRepeat.After(Times(8, A, B), 8));
            Assert.Equal(3, PointRepeat.After(Times(6, A, B, C), 18));   // not only doubled
        }

        [Fact]
        public void TwentyLoadsLeaveTheListAsItWas()
        {
            List<Vector3> live = Times(1, A, B);
            for (int i = 0; i < 20; i++)
            {
                int note = live.Count;
                live.AddRange(new List<Vector3>(live));
                live.RemoveRange(PointRepeat.After(live, note), live.Count - PointRepeat.After(live, note));
            }
            Assert.Equal(Times(1, A, B), live);
        }

        [Fact]
        public void WhatIsBuiltStays()
        {
            Assert.Equal(5, PointRepeat.After(new List<Vector3> { A, B, C, new Vector3(1f, 2f, 9f), A }, 5));   // a closed floor
            List<Vector3> round = new List<Vector3>();
            for (int i = 0; i < 16; i++) round.Add(new Vector3(i % 4, 2f, i / 8));   // rows that come back over the same places
            round.Add(round[0]);
            Assert.Equal(17, PointRepeat.After(round, 17));
            round.RemoveAt(16);
            round[15] = A;
            Assert.Equal(16, PointRepeat.After(round, 16));
            Assert.Equal(2, PointRepeat.After(Times(1, A, B), 0));
            Assert.Equal(2, PointRepeat.After(Times(1, A, B), 9));   // a note of more than there is
            Assert.Equal(4, PointRepeat.After(Times(2, A, B), 0));   // no note, twice only: left alone
            Assert.Equal(1, PointRepeat.After(Times(1, A), 1));
            Assert.Equal(0, PointRepeat.After(new List<Vector3>(), 2));
            List<Vector3> near = Times(4, A, B);
            near[7] = new Vector3(4f, 2f, 3.000001f);
            Assert.Equal(8, PointRepeat.After(near, 0));
        }

        [Fact]
        public void AStateFarBiggerThanTheLastIsTold()
        {
            StateGrowth g = new StateGrowth();
            long before;
            Assert.False(g.Far(75000000, out before));   // the first
            Assert.False(g.Far(500000, out before));
            Assert.False(g.Far(700000, out before));     // too little to tell
            Assert.True(g.Far(1400000, out before));
            Assert.Equal(700000, before);
            Assert.False(g.Far(2000000, out before));    // under half as much again
            Assert.False(g.Far(2000000, out before));
        }
    }
}
