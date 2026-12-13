using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The ghost tint list's picture (T-0710): a small cube seen from
    // above a corner, three faces shaded light / mid / dark, like the
    // game's swatch cube on the option row. Drawn by us, not by the
    // game's ghost shader: that shader on a flat GUI quad gave flat,
    // near-invisible squares whose brightness followed the world's
    // lighting (forest-tester run 12, 2026-12-13). Coverage is
    // supersampled 4 x 4 per pixel, so the edges are anti-aliased at any
    // size; Core/CubeIcon rasterises it at the exact device-pixel size.
    // ------------------------------------------------------------------
    public static class CubeImage
    {
        /// The faces' brightness as a share of the tint colour: top, left, right.
        public const float Top = 1f, Left = 0.78f, Right = 0.58f;

        /// A dark tint is lifted until its strongest channel reaches this (blue and purple sat at about 1.2:1
        /// against the list, forest-ux 2026-12-13, T-0722); a bright one is left as it is.
        public const float Lift = 0.9f;

        /// The factor a tint (r, g, b) is multiplied by before shading: Lift / its strongest channel, never below 1.
        public static float LiftOf(float r, float g, float b)
        {
            float m = Math.Max(r, Math.Max(g, b));
            return m <= 0f || m >= Lift ? 1f : Lift / m;
        }

        /// The width of a cube image `height` pixels high (a hexagon slightly narrower than tall).
        public static int Width(int height)
        {
            int w = (int)Math.Round(height * 0.9);
            return w < 1 ? 1 : w;
        }

        /// Per pixel (row by row, top row first): coverage 0..1 and the face shade (one of Top / Left /
        /// Right, or their mix on a shared edge; 0 where nothing covers it).
        public static void Pixels(int w, int h, float[] alpha, float[] shade)
        {
            if (w < 1 || h < 1 || alpha == null || shade == null || alpha.Length < w * h || shade.Length < w * h) return;
            float cx = w * 0.5f;
            // the hexagon's corners: top, upper right, lower right, bottom, lower left, upper left; the centre
            float ty = 0f, ury = h * 0.25f, lry = h * 0.75f, by = h, my = h * 0.5f;
            const int S = 4;
            for (int py = 0; py < h; py++)
                for (int px = 0; px < w; px++)
                {
                    int n = 0;
                    float sum = 0f;
                    for (int sy = 0; sy < S; sy++)
                        for (int sx = 0; sx < S; sx++)
                        {
                            float x = px + (sx + 0.5f) / S, y = py + (sy + 0.5f) / S;
                            float f = 0f;
                            if (InQuad(x, y, cx, ty, w, ury, cx, my, 0f, ury)) f = Top;
                            else if (InQuad(x, y, 0f, ury, cx, my, cx, by, 0f, lry)) f = Left;
                            else if (InQuad(x, y, cx, my, w, ury, w, lry, cx, by)) f = Right;
                            if (f > 0f) { n++; sum += f; }
                        }
                    int i = py * w + px;
                    alpha[i] = n / (float)(S * S);
                    shade[i] = n > 0 ? sum / n : 0f;
                }
        }

        // Inside the convex quad a-b-c-d (either winding), edges included.
        public static bool InQuad(float x, float y, float ax, float ay, float bx, float by, float cx, float cy, float dx, float dy)
        {
            float s1 = Cross(ax, ay, bx, by, x, y), s2 = Cross(bx, by, cx, cy, x, y);
            float s3 = Cross(cx, cy, dx, dy, x, y), s4 = Cross(dx, dy, ax, ay, x, y);
            bool neg = s1 < 0f || s2 < 0f || s3 < 0f || s4 < 0f, pos = s1 > 0f || s2 > 0f || s3 > 0f || s4 > 0f;
            return !(neg && pos);
        }

        private static float Cross(float ax, float ay, float bx, float by, float x, float y)
        {
            return (bx - ax) * (y - ay) - (by - ay) * (x - ax);
        }
    }
}
