using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0605: the Runs tab's island map places the 12 spawns on its picture.
    public class SpawnMapTests
    {
        [Fact]
        public void EverySpawnLiesOnThePicture()
        {
            foreach (PlaneSites.Site s in PlaneSites.All)
            {
                float u, v;
                SpawnMap.UV(s.X, s.Z, out u, out v);
                Assert.InRange(u, 0.05f, 0.95f);
                Assert.InRange(v, 0.05f, 0.95f);
            }
        }

        [Fact]
        public void ThePictureHasXRightAndZUp()
        {
            float u0, v0, u1, v1;
            SpawnMap.UV(SpawnMap.MinX, SpawnMap.MinZ, out u0, out v0);
            Assert.Equal(0f, u0, 3); Assert.Equal(1f, v0, 3);   // bottom-left
            SpawnMap.UV(SpawnMap.MinX + SpawnMap.Size, SpawnMap.MinZ + SpawnMap.Size, out u1, out v1);
            Assert.Equal(1f, u1, 3); Assert.Equal(0f, v1, 3);   // top-right
        }

        [Fact]
        public void TheNearestDotIsFound()
        {
            PlaneSites.Site yacht = PlaneSites.Find("planecrashPos8");
            float u, v;
            SpawnMap.UV(yacht.X, yacht.Z, out u, out v);
            Assert.Equal("planecrashPos8", PlaneSites.All[SpawnMap.Nearest(u + 0.002f, v, 0.01f)].Marker);
            Assert.Equal(-1, SpawnMap.Nearest(0.01f, 0.01f, 0.01f));
        }
    }
}
