using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The ghost tint list's pictures (T-1030): the crop of the game's view and the alpha key.
    public class TintArtMathTests
    {
        // the game's pose on the title: the cube about (1.136, 0.596, 2.076) from the camera, 0.05 wide
        private static float[] Box(float x, float y, float z, float half)
        {
            float[] p = new float[24];
            int n = 0;
            for (int i = 0; i < 8; i++)
            {
                p[n++] = x + ((i & 1) == 0 ? -half : half);
                p[n++] = y + ((i & 2) == 0 ? -half : half);
                p[n++] = z + ((i & 4) == 0 ? -half : half);
            }
            return p;
        }

        [Fact]
        public void TheCropHoldsEveryCornerWithTheMarginAndIsSquareInPixels()
        {
            float[] p = Box(1.136f, 0.596f, 2.076f, 0.25f);
            float sx, sy, tx, ty;
            Assert.True(TintArtMath.Crop(p, 60f, 1.5f, out sx, out sy, out tx, out ty));
            float t = (float)System.Math.Tan(30.0 * System.Math.PI / 180.0);
            float lo = 9f, hi = -9f, lox = 9f, hix = -9f;
            for (int i = 0; i < 24; i += 3)
            {
                float nx = p[i] / p[i + 2] / (t * 1.5f) * sx + tx, ny = p[i + 1] / p[i + 2] / t * sy + ty;
                lo = System.Math.Min(lo, ny); hi = System.Math.Max(hi, ny); lox = System.Math.Min(lox, nx); hix = System.Math.Max(hix, nx);
            }
            Assert.InRange(lo, -1f, 1f); Assert.InRange(hi, -1f, 1f); Assert.InRange(lox, -1f, 1f); Assert.InRange(hix, -1f, 1f);
            // the larger side fills the crop less its margin
            float fill = System.Math.Max(hi - lo, (hix - lox));
            Assert.InRange(fill, 2f / (1f + 2f * TintArtMath.Margin) - 0.01f, 2f / (1f + 2f * TintArtMath.Margin) + 0.01f);
        }

        [Fact]
        public void BothCubesMakeAWidePictureThatHoldsThem()
        {
            // the row's two cubes, Cube (1) 0.1195 to the right of Cube (live read, 2026-12-20)
            float[] a = Box(1.136f, 0.596f, 2.076f, 0.03f), b = Box(1.2555f, 0.596f, 2.076f, 0.03f);
            float[] p = new float[a.Length + b.Length];
            a.CopyTo(p, 0); b.CopyTo(p, a.Length);
            float shape = TintArtMath.Shape(p, 60f, 1.5f);
            Assert.InRange(shape, 2f, TintArtMath.MaxShape);
            Assert.InRange(TintArtMath.Shape(a, 60f, 1.5f), 1f, 1.25f);   // one cube: about square (seen off axis)
            float sx, sy, tx, ty;
            Assert.True(TintArtMath.Crop(p, 60f, 1.5f, shape, out sx, out sy, out tx, out ty));
            float t = (float)System.Math.Tan(30.0 * System.Math.PI / 180.0);
            float lox = 9f, hix = -9f, loy = 9f, hiy = -9f;
            for (int i = 0; i < p.Length; i += 3)
            {
                float nx = p[i] / p[i + 2] / (t * 1.5f) * sx + tx, ny = p[i + 1] / p[i + 2] / t * sy + ty;
                Assert.InRange(nx, -1f, 1f); Assert.InRange(ny, -1f, 1f);
                lox = System.Math.Min(lox, nx); hix = System.Math.Max(hix, nx); loy = System.Math.Min(loy, ny); hiy = System.Math.Max(hiy, ny);
            }
            // the pair fills the wide picture along one side less the margin (not lost in a crop too wide or too tall)
            Assert.True(System.Math.Max(hix - lox, hiy - loy) > 1.5f);
            // and keeps its proportions: width / height in pixels as the view shows it
            float viewW = 0f, viewH = 0f, vlx = 9f, vhx = -9f, vly = 9f, vhy = -9f;
            for (int i = 0; i < p.Length; i += 3)
            {
                float x = p[i] / p[i + 2] * 1.5f / (t * 1.5f), y = p[i + 1] / p[i + 2] / t;
                vlx = System.Math.Min(vlx, x); vhx = System.Math.Max(vhx, x); vly = System.Math.Min(vly, y); vhy = System.Math.Max(vhy, y);
            }
            viewW = vhx - vlx; viewH = vhy - vly;
            Assert.InRange((hix - lox) * shape / (hiy - loy), viewW / viewH * 0.98f, viewW / viewH * 1.02f);
        }

        [Fact]
        public void ABehindCameraPointOrBadInputGivesNoCrop()
        {
            float sx, sy, tx, ty;
            Assert.False(TintArtMath.Crop(new float[] { 0f, 0f, -1f }, 60f, 1.6f, out sx, out sy, out tx, out ty));
            Assert.False(TintArtMath.Crop(null, 60f, 1.6f, out sx, out sy, out tx, out ty));
            Assert.False(TintArtMath.Crop(new float[] { 0f, 0f, 1f }, 0f, 1.6f, out sx, out sy, out tx, out ty));
            Assert.False(TintArtMath.Crop(new float[] { 0f, 0f, 1f, 0f }, 60f, 1.6f, out sx, out sy, out tx, out ty));
        }

        [Fact]
        public void TheKeyClearsWhatStayedBackgroundInBothRenders()
        {
            byte[] black = { 0, 0, 0, 255, 138, 138, 138, 255, 0, 0, 0, 255 };
            byte[] white = { 255, 255, 255, 255, 255, 255, 255, 255, 0, 0, 0, 255 };
            byte[] r = new byte[12];
            Assert.Equal(2, TintArtMath.Key(black, white, r));
            Assert.Equal(0, r[3]);                      // outside: black then white
            Assert.Equal(138, r[4]); Assert.Equal(255, r[7]);   // the cube
            Assert.Equal(255, r[11]);                   // the rim: black in both stays
        }

        [Fact]
        public void TheKeyRefusesMismatchedArrays()
        {
            Assert.Equal(-1, TintArtMath.Key(new byte[8], new byte[12], new byte[8]));
            Assert.Equal(-1, TintArtMath.Key(null, new byte[4], new byte[4]));
            Assert.Equal(-1, TintArtMath.Key(new byte[0], new byte[0], new byte[0]));
            Assert.Equal(-1, TintArtMath.Key(new byte[6], new byte[6], new byte[6]));
        }
    }
}
