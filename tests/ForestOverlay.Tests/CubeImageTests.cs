using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The ghost tint list's picture (T-0710, T-0722): the game's flat, slightly tilted swatch cube.
    public class CubeImageTests
    {
        [Fact]
        public void TheTileIsSolidInsideEmptyInTheCornersAndTilted()
        {
            int h = 40, w = CubeImage.Width(h);
            Assert.Equal(45, w);
            float[] a = new float[w * h];
            CubeImage.Pixels(w, h, a);
            Assert.Equal(1f, a[20 * w + 22]);   // the middle
            Assert.Equal(0f, a[0]);             // a corner of the box
            // turned: the top-left and top-right corners are not alike
            float tl = 0f, tr = 0f;
            for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++) { tl += a[y * w + x]; tr += a[y * w + (w - 1 - x)]; }
            Assert.NotEqual(tl, tr, 1);
        }

        [Fact]
        public void ItsEdgesAreAntiAliased()
        {
            int h = 24, w = CubeImage.Width(h);
            float[] a = new float[w * h];
            CubeImage.Pixels(w, h, a);
            bool partial = false;
            for (int i = 0; i < a.Length; i++) if (a[i] > 0f && a[i] < 1f) { partial = true; break; }
            Assert.True(partial);
        }

        [Fact]
        public void TheCubesAreAsBrightAsTheClosedRow()
        {
            // Tint 1 (0.796) shows 180 on the closed row; the purple row (117, 13, 178) of (0.514, 0, 0.784)
            Assert.InRange(CubeImage.Shade(0.796f) * 255f, 175f, 185f);
            Assert.InRange(CubeImage.Shade(0.514f) * 255f, 112f, 122f);
            Assert.InRange(CubeImage.Shade(0.784f) * 255f, 173f, 183f);
            Assert.Equal(0f, CubeImage.Shade(-1f));
            Assert.Equal(1f, CubeImage.Shade(5f));
        }

        [Fact]
        public void BadSizesDrawNothing()
        {
            float[] a = new float[4];
            CubeImage.Pixels(0, 4, a);
            CubeImage.Pixels(4, 4, new float[3]);
            Assert.Equal(0f, a[0]);
            Assert.Equal(1, CubeImage.Width(0));
        }
    }
}
