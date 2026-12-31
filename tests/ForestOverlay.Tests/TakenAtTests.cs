using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    public class TakenAtTests
    {
        private static readonly Vector3 P = new Vector3(10f, 5f, 10f);

        private static WorldSet Run()
        {
            WorldSet s = new WorldSet();
            s.Add(2f, WorldMark.Pickup, P, "33", "gone ClothPickUp_Big");                              // another time, before it was opened
            s.Add(8f, WorldMark.Bush, P, "33", WorldMark.Gone);
            s.Add(9f, WorldMark.Pickup, P + new Vector3(0.4f, 0f, 0f), "33", "gone ClothPickUp_Big");
            s.Add(12f, WorldMark.Pickup, P + new Vector3(0.1f, 0f, 0f), "33", "gone ClothPickUp_Big");
            s.Add(14f, WorldMark.Pickup, P, "33", "gone Other");
            return s;
        }

        private static float One(WorldSet run, float from, string name, string state, Vector3 p)
        {
            return Of(run, from, name, new[] { state }, new[] { p })[0];
        }

        private static List<float> Of(WorldSet run, float from, string name, string[] states, Vector3[] places)
        {
            List<string> names = new List<string>();
            foreach (string s in states) names.Add(name);
            List<float> times = new List<float> { 99f };
            run.TakenAt(from, names, new List<string>(states), new List<Vector3>(places), 1f, times);
            return times;
        }

        [Fact]
        public void TheNearestOfItsNameSinceItWasOpened()
        {
            Assert.Equal(12f, One(Run(), 5f, "33", "gone ClothPickUp_Big", P), 1);
            Assert.Equal(14f, One(Run(), 5f, "33", "gone Other", P), 1);
        }

        [Fact]
        public void NeverWhereTheRunTookNone()
        {
            Assert.Equal(float.MaxValue, One(Run(), 5f, "34", "gone ClothPickUp_Big", P));
            Assert.Equal(float.MaxValue, One(Run(), 5f, "33", "gone ClothPickUp_Big", P + new Vector3(3f, 0f, 0f)));
            Assert.Equal(float.MaxValue, One(Run(), 20f, "33", "gone ClothPickUp_Big", P));
            Assert.Equal(float.MaxValue, One(new WorldSet(), 0f, "33", WorldMark.Gone, P));
        }

        // The two bundles of arrows in a flare case, 5 cm apart, in a run that names no part.
        [Fact]
        public void OneMarkTakesOneThing()
        {
            string[] states = { "gone ModernArrows", "gone ModernArrows (1)" };
            Vector3[] at = { P, P + new Vector3(0.05f, 0f, 0f) };
            WorldSet s = new WorldSet();
            s.Add(6f, WorldMark.Pickup, at[1], "7", WorldMark.Gone);
            Assert.Equal(new List<float> { float.MaxValue, 6f }, Of(s, 5f, "7", states, at));
            s.Add(8f, WorldMark.Pickup, at[0], "7", WorldMark.Gone);
            Assert.Equal(new List<float> { 8f, 6f }, Of(s, 5f, "7", states, at));
        }
    }
}
