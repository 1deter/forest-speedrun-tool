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

        [Fact]
        public void TheNearestOfItsNameSinceItWasOpened()
        {
            Assert.Equal(12f, Run().TakenAt(5f, "33", "gone ClothPickUp_Big", P, 1f), 1);
            Assert.Equal(14f, Run().TakenAt(5f, "33", "gone Other", P, 1f), 1);
        }

        [Fact]
        public void NeverWhereTheRunTookNone()
        {
            Assert.Equal(float.MaxValue, Run().TakenAt(5f, "34", "gone ClothPickUp_Big", P, 1f));
            Assert.Equal(float.MaxValue, Run().TakenAt(5f, "33", "gone ClothPickUp_Big", P + new Vector3(3f, 0f, 0f), 1f));
            Assert.Equal(float.MaxValue, Run().TakenAt(20f, "33", "gone ClothPickUp_Big", P, 1f));
            Assert.Equal(float.MaxValue, new WorldSet().TakenAt(0f, "33", WorldMark.Gone, P, 1f));
        }
    }
}
