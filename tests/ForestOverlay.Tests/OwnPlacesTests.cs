using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-2649: the lake a swimmer has left goes back to its own place.
    public class OwnPlacesTests
    {
        [Fact]
        public void TheFirstPlaceSeenIsItsOwn()
        {
            OwnPlaces<string> p = new OwnPlaces<string>();
            Vector3 own;
            Assert.False(p.Own("lake", out own));
            p.Note("lake", new Vector3(1f, 2f, 3f));
            p.Note("lake", new Vector3(700f, 2f, 3f));   // moved by the game since
            Assert.True(p.Own("lake", out own));
            Assert.Equal(1f, own.x);
        }

        [Fact]
        public void WhatWasLeftIsSaidOnce()
        {
            OwnPlaces<string> p = new OwnPlaces<string>();
            Assert.Null(p.Left(null));
            Assert.Null(p.Left("lake"));
            Assert.Null(p.Left("lake"));
            Assert.Equal("lake", p.Left("pond"));   // from one straight into the other
            Assert.Equal("pond", p.Left(null));
            Assert.Null(p.Left(null));
        }
    }
}
