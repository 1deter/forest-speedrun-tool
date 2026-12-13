using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The ghost tint list's cube picture (T-0710): three shaded faces, anti-aliased edges, empty corners.
    public class CubeImageTests
    {
        [Fact]
        public void TheCubeHasThreeFacesAndEmptyCorners()
        {
            int h = 24, w = CubeImage.Width(h);
            Assert.Equal(22, w);
            float[] a = new float[w * h], s = new float[w * h];
            CubeImage.Pixels(w, h, a, s);
            // the corners of the box are outside the hexagon
            Assert.Equal(0f, a[0]);
            Assert.Equal(0f, a[w - 1]);
            Assert.Equal(0f, a[(h - 1) * w]);
            // inside each face: fully covered, that face's shade
            Assert.Equal(1f, a[4 * w + w / 2]);
            Assert.Equal(CubeImage.Top, s[4 * w + w / 2], 3);
            Assert.Equal(1f, a[15 * w + 3]);
            Assert.Equal(CubeImage.Left, s[15 * w + 3], 3);
            Assert.Equal(1f, a[15 * w + w - 4]);
            Assert.Equal(CubeImage.Right, s[15 * w + w - 4], 3);
            // the top is the lightest face, so the cube reads as lit from above whatever the world's light
            Assert.True(CubeImage.Top > CubeImage.Left && CubeImage.Left > CubeImage.Right);
        }

        [Fact]
        public void ItsEdgesAreAntiAliased()
        {
            int h = 24, w = CubeImage.Width(h);
            float[] a = new float[w * h], s = new float[w * h];
            CubeImage.Pixels(w, h, a, s);
            bool partial = false;
            for (int i = 0; i < a.Length; i++) if (a[i] > 0f && a[i] < 1f) { partial = true; break; }
            Assert.True(partial);
        }

        [Fact]
        public void ADarkTintIsLiftedABrightOneIsNot()
        {
            // blue (0, 0.392, 0.784) and purple (0.514, 0, 0.784): their strongest channel reaches Lift
            Assert.Equal(CubeImage.Lift, 0.784f * CubeImage.LiftOf(0f, 0.392f, 0.784f), 3);
            Assert.Equal(CubeImage.Lift, 0.784f * CubeImage.LiftOf(0.514f, 0f, 0.784f), 3);
            Assert.Equal(1f, CubeImage.LiftOf(0.95f, 0.95f, 0.95f));
            Assert.Equal(1f, CubeImage.LiftOf(0f, 0f, 0f));
        }

        [Fact]
        public void BadSizesDrawNothing()
        {
            float[] a = new float[4], s = new float[4];
            CubeImage.Pixels(0, 4, a, s);
            CubeImage.Pixels(4, 4, new float[3], s);
            Assert.Equal(0f, a[0]);
            Assert.Equal(1, CubeImage.Width(0));
        }
    }
}
