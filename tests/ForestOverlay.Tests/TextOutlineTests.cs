using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class TextOutlineTests
    {
        [Fact]
        public void EightDistinctNonZeroDirections()
        {
            Assert.Equal(8, TextOutline.Dx.Length);
            Assert.Equal(8, TextOutline.Dy.Length);
            var seen = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < 8; i++)
            {
                Assert.False(TextOutline.Dx[i] == 0f && TextOutline.Dy[i] == 0f);
                Assert.True(seen.Add(TextOutline.Dx[i] + "," + TextOutline.Dy[i]));
            }
        }

        [Fact]
        public void UnitIsScreenHeightOver720()
        {
            Assert.Equal(1.5f, TextOutline.UnitPx(1080f), 3);
            Assert.Equal(2f, TextOutline.UnitPx(1440f), 3);
            Assert.Equal(1f, TextOutline.UnitPx(0f), 3);
        }

        [Fact]
        public void DistanceIsInDrawnUnits()
        {
            Assert.Equal(2f, TextOutline.Distance(1080f, 1f), 3);   // 1.5 px rounds to a whole 2 (T-0995)
            Assert.Equal(2f / 1.875f, TextOutline.Distance(1440f, 1.875f), 3);
            Assert.Equal(1f, TextOutline.Distance(720f, 0f), 3);
        }

        [Theory]
        [InlineData(720f, 1f)]
        [InlineData(1080f, 2f)]
        [InlineData(1440f, 2f)]
        [InlineData(300f, 1f)]
        public void TheRingIsWholePixels(float h, float px)
        {
            Assert.Equal(px, TextOutline.WholePx(h));
        }

        [Fact]
        public void BothEdgesOfARectLandOnWholePixels()
        {
            // 1440p over 768: f = 1.875. Width in pixels is whole, and so is the right edge (right / centre aligned text).
            for (float x = 0f; x < 30f; x += 0.41f)
                for (float w = 5f; w < 60f; w += 1.3f)
                {
                    float sx = TextOutline.SnapUnits(x, 1.875f, 3.2f);
                    float sw = TextOutline.SnapSize(x, w, 1.875f, 3.2f);
                    float left = sx * 1.875f + 3.2f, right = (sx + sw) * 1.875f + 3.2f;
                    Assert.Equal(System.Math.Round(left), left, 3);
                    Assert.Equal(System.Math.Round(right), right, 3);
                }
            Assert.Equal(7f, TextOutline.SnapSize(1f, 7f, 0f, 0f));
        }

        [Fact]
        public void ACornerLandsOnAWholePixelAtEveryScale()
        {
            // 1440p over a 768 reference: f = 1.875. Any corner, with or without a ring step, ends on a pixel.
            for (float x = 0f; x < 40f; x += 0.37f)
            {
                float px = TextOutline.SnapUnits(x, 1.875f, 0f) * 1.875f;
                Assert.Equal(System.Math.Round(px), px, 3);
                float ring = TextOutline.SnapUnits(x + TextOutline.Distance(1440f, 1.875f), 1.875f, 0f) * 1.875f;
                Assert.Equal(System.Math.Round(ring), ring, 3);
            }
        }

        [Fact]
        public void TwoTextsGetTheSameRingWidth()
        {
            // Whatever the fraction a text starts at, its ring copy is the same whole pixels away.
            float f = 1.875f, d = TextOutline.Distance(1440f, f);
            for (float x = 0f; x < 5f; x += 0.11f)
            {
                float a = TextOutline.SnapUnits(x, f, 0f) * f, b = TextOutline.SnapUnits(x - d, f, 0f) * f;
                Assert.Equal(2f, a - b, 3);
            }
        }
    }
}
