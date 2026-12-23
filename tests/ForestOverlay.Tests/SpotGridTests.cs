using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    public class SpotGridTests
    {
        [Fact]
        public void EverythingWithinACellOfAPlaceIsNear()
        {
            SpotGrid g = new SpotGrid();
            Vector3[] places = { new Vector3(652.3f, 93f, -710.1f), new Vector3(-0.1f, 0f, 0.1f), new Vector3(-1200f, 5f, 3.99f) };
            for (int i = 0; i < places.Length; i++) g.Add(places[i]);
            for (int i = 0; i < places.Length; i++)
                for (float dx = -SpotGrid.Cell; dx <= SpotGrid.Cell; dx += 0.5f)
                    for (float dz = -SpotGrid.Cell; dz <= SpotGrid.Cell; dz += 0.5f)
                        Assert.True(g.Near(new Vector3(places[i].x + dx, 50f, places[i].z + dz)));
        }

        [Fact]
        public void FarPlacesAreNotNearAlsoAcrossTheMiddleOfTheMap()
        {
            SpotGrid g = new SpotGrid();
            g.Add(new Vector3(650f, 0f, -710f));
            Assert.False(g.Near(new Vector3(650f, 0f, 710f)));
            Assert.False(g.Near(new Vector3(-650f, 0f, -710f)));
            Assert.False(g.Near(new Vector3(-710f, 0f, 650f)));
            Assert.False(g.Near(new Vector3(650f + 2f * SpotGrid.Cell + 0.1f, 0f, -710f)));
        }

        [Fact]
        public void NothingIsNearAnEmptyOne()
        {
            SpotGrid g = new SpotGrid();
            Assert.True(g.Empty);
            Assert.False(g.Near(Vector3.zero));
            g.Add(Vector3.zero);
            Assert.True(g.Near(Vector3.zero));
            g.Clear();
            Assert.False(g.Near(Vector3.zero));
        }
    }
}
