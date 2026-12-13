using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The hold ring's pixels (T-0516, mock docs/mocks/T-0516.html fill B):
    // a dark disc, a faint white track round it and an arc in the fill
    // colour growing clockwise from the top, anti-aliased, as RGBA32 rows
    // bottom first (a Texture2D's raw data). The geometry is the mock's 56
    // unit box: radius 25, stroke 3. Fills a buffer the caller keeps, so a
    // redraw allocates nothing.
    // ------------------------------------------------------------------
    public static class RingPixels
    {
        public const float BoxUnits = 56f;
        public const float RadiusUnits = 25f;
        public const float StrokeUnits = 3f;

        private const float DiscAlpha = 0.35f;
        private const float TrackAlpha = 0.22f;
        private const double TwoPi = Math.PI * 2.0;

        /// Fills `rgba` (size * size * 4 bytes) with the ring at `progress`
        /// (0..1) in the colour r, g, b.
        public static void Fill(byte[] rgba, int size, float progress, byte r, byte g, byte b)
        {
            if (size <= 0 || rgba == null || rgba.Length < size * size * 4) return;
            if (progress < 0f) progress = 0f;
            if (progress > 1f) progress = 1f;
            float k = size / BoxUnits;
            float radius = RadiusUnits * k;
            float half = StrokeUnits * k * 0.5f;
            float c = size * 0.5f;
            double end = progress * TwoPi;

            int i = 0;
            for (int row = 0; row < size; row++)
            {
                float dy = row + 0.5f - c;                  // up
                for (int col = 0; col < size; col++, i += 4)
                {
                    float dx = col + 0.5f - c;              // right
                    float d = (float)Math.Sqrt(dx * dx + dy * dy);

                    // The disc, then the stroke over it (the track, or the arc where it has grown).
                    float a = Clamp01(radius + 0.5f - d) * DiscAlpha;
                    float cr = 0f, cg = 0f, cb = 0f;

                    float stroke = Clamp01(half + 0.5f - Math.Abs(d - radius));
                    if (stroke > 0f)
                    {
                        float arc = progress > 0f ? ArcCover(dx, dy, d, end, progress) : 0f;
                        // The track where the arc is not.
                        float ta = stroke * TrackAlpha * (1f - arc);
                        Over(ref cr, ref cg, ref cb, ref a, 1f, 1f, 1f, ta);
                        float aa = stroke * arc;
                        Over(ref cr, ref cg, ref cb, ref a, r / 255f, g / 255f, b / 255f, aa);
                    }

                    rgba[i] = ToByte(cr);
                    rgba[i + 1] = ToByte(cg);
                    rgba[i + 2] = ToByte(cb);
                    rgba[i + 3] = ToByte(a);
                }
            }
        }

        // How much of the pixel lies on the arc: clockwise from the top to
        // `end` radians, with butt ends softened over a pixel.
        private static float ArcCover(float dx, float dy, float d, double end, float progress)
        {
            if (progress >= 1f) return 1f;
            double ang = Math.Atan2(dx, dy);                // 0 at the top, clockwise
            if (ang < 0) ang += TwoPi;
            float px = d < 1f ? 1f : d;                     // radians to pixels at this distance
            float fromStart = (float)(ang * px) + 0.5f;
            float toEnd = (float)((end - ang) * px) + 0.5f;
            return Math.Min(Clamp01(fromStart), Clamp01(toEnd));
        }

        // Straight-alpha "source over".
        private static void Over(ref float r, ref float g, ref float b, ref float a, float sr, float sg, float sb, float sa)
        {
            if (sa <= 0f) return;
            float outA = sa + a * (1f - sa);
            if (outA <= 0f) return;
            r = (sr * sa + r * a * (1f - sa)) / outA;
            g = (sg * sa + g * a * (1f - sa)) / outA;
            b = (sb * sa + b * a * (1f - sa)) / outA;
            a = outA;
        }

        private static float Clamp01(float v) { return v < 0f ? 0f : v > 1f ? 1f : v; }

        private static byte ToByte(float v) { return (byte)(Clamp01(v) * 255f + 0.5f); }
    }
}
