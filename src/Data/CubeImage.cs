using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The ghost tint list's picture (T-0710, T-0722): the game's swatch
    // cube as the closed option row shows it - one flat colour, a square
    // tilted a little, about 45 x 40 px at 1080p (forest-tester run 14).
    // Drawn by us, not by the game's ghost shader: that shader on a flat
    // GUI quad gave flat, near-invisible squares whose brightness followed
    // the world's lighting (run 12). Coverage is supersampled 4 x 4 per
    // pixel, so the edges are anti-aliased at any size; Core/CubeIcon
    // rasterises it at the exact device-pixel size.
    // ------------------------------------------------------------------
    public static class CubeImage
    {
        /// The game's swatch cube: about 45 px wide, 40 px high, turned by this many degrees.
        public const float Aspect = 45f / 40f, TiltDeg = -8f;

        /// The closed row's boosted cube is the tint at about this brightness (forest-tester 2026-12-13: Tint 1
        /// (0.796) shows 180, the purple row (117, 13, 178) of (0.514, 0, 0.784)); our cubes use the same, so the
        /// list and header match the row and stay quiet (full strength read as loud blocks, T-0735).
        public const float RowShade = 0.89f;

        /// One channel of a tint as the closed row shows it (clamped 0..1).
        public static float Shade(float v)
        {
            float s = v * RowShade;
            return s > 0f ? (s < 1f ? s : 1f) : 0f;
        }

        /// The width of a cube image `height` pixels high.
        public static int Width(int height)
        {
            int w = (int)Math.Round(height * Aspect);
            return w < 1 ? 1 : w;
        }

        /// Per pixel (row by row, top row first): coverage 0..1 of the tilted square that fits a w x h box.
        public static void Pixels(int w, int h, float[] alpha)
        {
            if (w < 1 || h < 1 || alpha == null || alpha.Length < w * h) return;
            double t = TiltDeg * Math.PI / 180.0;
            float cos = (float)Math.Cos(t), sin = (float)Math.Sin(t);
            float ac = Math.Abs(cos), asn = Math.Abs(sin);
            // the turned rectangle (aspect kept) that fits the box: half sides hx, hy
            float k = Math.Min(w / (Aspect * ac + asn), h / (Aspect * asn + ac));
            float hx = k * Aspect * 0.5f, hy = k * 0.5f, cx = w * 0.5f, cy = h * 0.5f;
            const int S = 4;
            for (int py = 0; py < h; py++)
                for (int px = 0; px < w; px++)
                {
                    int n = 0;
                    for (int sy = 0; sy < S; sy++)
                        for (int sx = 0; sx < S; sx++)
                        {
                            float x = px + (sx + 0.5f) / S - cx, y = py + (sy + 0.5f) / S - cy;
                            float u = x * cos + y * sin, v = -x * sin + y * cos;   // into the square's own axes
                            if (Math.Abs(u) <= hx && Math.Abs(v) <= hy) n++;
                        }
                    alpha[py * w + px] = n / (float)(S * S);
                }
        }
    }
}
