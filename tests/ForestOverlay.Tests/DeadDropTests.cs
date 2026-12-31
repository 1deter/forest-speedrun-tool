using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    public class DeadDropTests
    {
        private const string Club = "Club_Dynamic(Clone)";
        private static readonly Vector3 Here = new Vector3(638f, 93f, -690f);

        [Fact]
        public void AClubDroppedSinceTheWorldWasInPlaceIsLeftOut()
        {
            Assert.True(DeadDrop.LeaveOut(Club, -200, -100, Here, null));
            Assert.True(DeadDrop.LeaveOut("TeethPickup_Dynamic(Clone)", -200, -100, Here, new List<Vector3>()));
        }

        [Fact]
        public void WhatTheStartHadStays()
        {
            Assert.False(DeadDrop.LeaveOut(Club, -100, -100, Here, null));
            Assert.False(DeadDrop.LeaveOut(Club, -50, -100, Here, null));
            Assert.False(DeadDrop.LeaveOut(Club, 50, -100, Here, null));   // the scene's own
            Assert.False(DeadDrop.LeaveOut(Club, -200, SpawnMark.Unknown, Here, null));
        }

        [Fact]
        public void WhatTheRunTookStays()
        {
            List<Vector3> taken = new List<Vector3> { new Vector3(0f, 0f, 0f), Here + new Vector3(0.5f, 0f, 0f) };
            Assert.False(DeadDrop.LeaveOut(Club, -200, -100, Here, taken));
            Assert.True(DeadDrop.LeaveOut(Club, -200, -100, Here + new Vector3(5f, 0f, 0f), taken));
        }

        [Fact]
        public void OtherLooseThingsStay()
        {
            foreach (string name in new[] { "Stick_Dynamic(Clone)", "TurtleShell(Clone)", "Club", "Club_Dynamic", "Arm(Clone)", null })
                Assert.False(DeadDrop.LeaveOut(name, -200, -100, Here, null));
        }
    }
}
