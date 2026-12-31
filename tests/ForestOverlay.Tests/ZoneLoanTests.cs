using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-1226: the watcher's zones of small plants stay as they were, whatever a replay shows of them.
    public class ZoneLoanTests
    {
        private static readonly byte[] Never = { 254, 254, 254 }, Stands = { 253, 253, 253 }, OneTaken = { 253, 255, 253 };

        [Fact]
        public void AZoneTheReplayWokeGoesBack()
        {
            ZoneLoan l = new ZoneLoan(3);
            l.Take(0, false, -1, (byte[])Never.Clone(), null);
            l.Take(1, false, 7, (byte[])OneTaken.Clone(), "plants");
            Assert.False(l.Returns(0, -1, Never));          // untouched
            Assert.True(l.Returns(0, 40, Stands));
            Assert.Equal(-1, l.Seed(0));
            Assert.Equal(Never, l.States(0));
            Assert.True(l.Returns(1, 7, Stands));           // a taken plant grew again
            Assert.Equal(OneTaken, l.States(1));
            Assert.Equal("plants", l.Plants(1));
            Assert.True(l.Returns(1, 8, OneTaken));         // the seed counts too
            Assert.True(l.Returns(1, 7, null));
            Assert.False(l.Returns(2, 7, Stands));          // no zone there
        }

        [Fact]
        public void WhatIsKeptIsNotTheCallersToChange()
        {
            ZoneLoan l = new ZoneLoan(1);
            l.Take(0, false, 7, (byte[])OneTaken.Clone(), null);
            l.States(0)[0] = 9;
            Assert.Equal(OneTaken, l.States(0));
        }

        // What was taken from a zone in view is written down only as the game hides it.
        [Fact]
        public void AZoneInViewIsReadAsItHides()
        {
            ZoneLoan l = new ZoneLoan(1);
            l.Take(0, true, 7, null, null);
            Assert.True(l.Unread(0));
            Assert.False(l.Returns(0, 7, Stands));
            Assert.False(l.Writes(0, 7, Stands));
            l.Read(0, 7, (byte[])OneTaken.Clone(), null);
            Assert.False(l.Unread(0));
            l.Read(0, 7, (byte[])Stands.Clone(), null);            // the replay's own hiding is no news
            Assert.True(l.Returns(0, 7, Stands));
            Assert.Equal(OneTaken, l.States(0));
        }

        [Fact]
        public void ASaveInAReplayHoldsWhatWasKept()
        {
            ZoneLoan l = new ZoneLoan(2);
            l.Take(0, false, 7, (byte[])OneTaken.Clone(), null);
            l.Take(1, false, 5, (byte[])Stands.Clone(), null);
            Assert.True(l.Writes(0, 7, Stands));
            Assert.False(l.Writes(1, 5, Stands));
            // The save's side is right by now, the zone itself still is the replay's.
            Assert.True(l.Returns(0, 7, OneTaken));
            Assert.False(l.Returns(0, 7, OneTaken));
        }

        // A zone filling again as a save is written: 253 there, 254 unused, 255 taken (I-1350).
        [Fact]
        public void APlantNotUpYetIsNotSavedAsTaken()
        {
            byte[] before = { 253, 253, 255, 253, 254 }, states = { 253, 255, 255, 255, 255 };
            Assert.Equal(2, ZoneLoan.Unmark(states, before, 2));
            // The second was up already and is gone: taken since. The third was taken before.
            Assert.Equal(new byte[] { 253, 255, 255, 253, 254 }, states);
            Assert.Equal(0, ZoneLoan.Unmark(states, before, 5));
        }

        [Fact]
        public void WhatStoodIsNotTakenAsItsSceneGoes()
        {
            byte[] before = { 252, 255, 1, 253 }, states = { 255, 255, 255, 2 };
            Assert.Equal(1, ZoneLoan.Restand(states, before, new[] { true, true, false, true }));
            // The first stood; the second had its mark before; the third was gone already; the fourth is written properly.
            Assert.Equal(new byte[] { 252, 255, 255, 2 }, states);
            Assert.Equal(0, ZoneLoan.Restand(states, null, new[] { true }));
            Assert.Equal(0, ZoneLoan.Restand(states, before, null));
        }

        [Fact]
        public void AZoneMadeAnewIsKnownByNameAndPlace()
        {
            string[] names = { "Flares", "Meds", "Meds", "Meds" };
            Vector3 a = new Vector3(100f, 5f, 0f), b = new Vector3(100f, 5f, 3f);
            Vector3[] places = { a, a, b, b };
            bool[] gone = { true, true, true, true };
            Assert.Equal(1, ZoneLoan.Again("Meds", a, names, places, gone));
            Assert.Equal(2, ZoneLoan.Again("Meds", b + new Vector3(0f, 0.01f, 0f), names, places, gone));
            gone[2] = false;   // found already, or never gone
            Assert.Equal(3, ZoneLoan.Again("Meds", b, names, places, gone));
            Assert.Equal(-1, ZoneLoan.Again("Flares", b, names, places, gone));
            Assert.Equal(-1, ZoneLoan.Again("Coins", a, names, places, gone));
        }

        [Fact]
        public void MarksOfAnotherLengthAreLeftAlone()
        {
            byte[] states = { 255, 255 };
            Assert.Equal(0, ZoneLoan.Unmark(states, new byte[] { 253 }, 0));
            Assert.Equal(0, ZoneLoan.Unmark(null, states, 0));
            Assert.Equal(0, ZoneLoan.Unmark(states, null, 0));
            Assert.Equal(new byte[] { 255, 255 }, states);
        }
    }
}
