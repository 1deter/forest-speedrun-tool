using System;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // The box of a building in a run (T-2328).
    public class BuildingBoxTests
    {
        [Fact]
        public void ReachesWhatTheCornersReach()
        {
            Vector3 c = new Vector3(3f, 1f, -2f), x = new Vector3(1.5f, 0f, -0.8f), y = new Vector3(0.1f, 2f, 0f), z = new Vector3(0.4f, -0.2f, 0.9f);
            BuildingBox b = default(BuildingBox);
            b.Add(c, x, y, z);
            Vector3 min = new Vector3(99f, 99f, 99f), max = new Vector3(-99f, -99f, -99f);
            for (int k = 0; k < 8; k++)
            {
                Vector3 p = c + x * ((k & 1) == 0 ? -1f : 1f) + y * ((k & 2) == 0 ? -1f : 1f) + z * ((k & 4) == 0 ? -1f : 1f);
                min = new Vector3(Math.Min(min.x, p.x), Math.Min(min.y, p.y), Math.Min(min.z, p.z));
                max = new Vector3(Math.Max(max.x, p.x), Math.Max(max.y, p.y), Math.Max(max.z, p.z));
            }
            Assert.True((b.Min - min).sqrMagnitude < 1e-8f && (b.Max - max).sqrMagnitude < 1e-8f);
        }

        [Fact]
        public void HoldsEveryMesh()
        {
            BuildingBox b = default(BuildingBox);
            Assert.False(b.Any);
            Vector3 h = new Vector3(0.5f, 0f, 0f), u = new Vector3(0f, 0.5f, 0f), f = new Vector3(0f, 0f, 0.5f);
            b.Add(new Vector3(5f, 5f, 5f), h, u, f);
            Assert.Equal(new Vector3(4.5f, 4.5f, 4.5f), b.Min);   // nothing at the structure's own place is taken in
            b.Add(new Vector3(-2f, 5f, 5f), h, u, f);
            Assert.True(b.Any);
            Assert.Equal(new Vector3(-2.5f, 4.5f, 4.5f), b.Min);
            Assert.Equal(new Vector3(5.5f, 5.5f, 5.5f), b.Max);
        }

        [Fact]
        public void DefaultSizeByKind()
        {
            Assert.Equal(new Vector3(7f, 5f, 7f), BuildingBox.DefaultSize("LogCabin"));
            Assert.Equal(new Vector3(4f, 3f, 0.6f), BuildingBox.DefaultSize("WallDefensive"));
            Assert.Equal(new Vector3(2f, 2f, 2f), BuildingBox.DefaultSize("SomethingNew"));
            Assert.Equal(new Vector3(2f, 2f, 2f), BuildingBox.DefaultSize(null));
        }
    }
}
