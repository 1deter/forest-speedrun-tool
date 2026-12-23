using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-1226: the watcher's zones of small plants stay as they were, whatever a replay shows of them.
    public class ZoneLoanTests
    {
        private static readonly byte[] Never = { 254, 254, 254 }, Stands = { 253, 253, 253 }, OneTaken = { 253, 255, 253 };

        [Fact]
        public void AZoneTheReplayWokeGoesBackOnceItIsAway()
        {
            ZoneLoan l = new ZoneLoan(3);
            l.Take(0, false, -1, (byte[])Never.Clone(), null);
            l.Take(1, false, 7, (byte[])OneTaken.Clone(), "plants");
            Assert.False(l.Returns(0, false, -1, Never));          // untouched
            Assert.False(l.Returns(0, true, 40, Stands));          // still shows
            Assert.True(l.Returns(0, false, 40, Stands));
            Assert.Equal(-1, l.Seed(0));
            Assert.Equal(Never, l.States(0));
            Assert.True(l.Returns(1, false, 7, Stands));           // a taken plant grew again
            Assert.Equal(OneTaken, l.States(1));
            Assert.Equal("plants", l.Plants(1));
            Assert.True(l.Returns(1, false, 8, OneTaken));         // the seed counts too
            Assert.True(l.Returns(1, false, 7, null));
            Assert.False(l.Returns(2, false, 7, Stands));          // no zone there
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
            Assert.False(l.Returns(0, false, 7, Stands));
            Assert.False(l.Writes(0, 7, Stands));
            l.Read(0, 7, (byte[])OneTaken.Clone(), null);
            Assert.False(l.Unread(0));
            l.Read(0, 7, (byte[])Stands.Clone(), null);            // the replay's own hiding is no news
            Assert.True(l.Returns(0, false, 7, Stands));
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
            Assert.False(l.Returns(0, true, 7, OneTaken));
            Assert.True(l.Returns(0, false, 7, OneTaken));
            Assert.False(l.Returns(0, false, 7, OneTaken));
        }
    }
}
