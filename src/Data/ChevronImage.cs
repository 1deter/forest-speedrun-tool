using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The one chevron the UI draws (T-0699): per-pixel coverage of a "v"
    // stroke, computed analytically from the distance to its two segments
    // (a round-capped line), so the edge is anti-aliased at any size. The
    // old caret was five stacked 1-px strips that landed on fractional
    // pixels under WinPx scaling (author, 2026-12-13: "lines through the
    // chevrons"). Core/Chevron turns this into a texture once.
    // ------------------------------------------------------------------
    public enum ChevronDir { Down, Up, Right, Left }

    public static class ChevronImage
    {
        // The stroke in a unit square, y down: left tip, bottom point, right tip.
        public const float TipX = 0.14f, TipY = 0.34f, PointY = 0.68f, Half = 0.085f;

        /// The pixel's coverage 0..1 in a size x size image; the point faces `dir`.
        public static float Coverage(int size, int px, int py, ChevronDir dir)
        {
            if (size < 1 || px < 0 || py < 0 || px >= size || py >= size) return 0f;
            float sx = (px + 0.5f) / size;
            float sy = (py + 0.5f) / size;
            float x = sx, y = sy;   // the stroke is drawn pointing down; the others turn the pixel first
            if (dir == ChevronDir.Up) y = 1f - sy;
            else if (dir == ChevronDir.Right) { x = sy; y = sx; }
            else if (dir == ChevronDir.Left) { x = sy; y = 1f - sx; }
            float d = Math.Min(Segment(x, y, TipX, TipY, 0.5f, PointY), Segment(x, y, 0.5f, PointY, 1f - TipX, TipY));
            float c = 0.5f - (d - Half) * size;   // one pixel wide edge ramp
            return c < 0f ? 0f : c > 1f ? 1f : c;
        }

        /// The alpha bytes, row by row (top row first).
        public static byte[] Alpha(int size, ChevronDir dir)
        {
            byte[] a = new byte[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    a[y * size + x] = (byte)Math.Round(Coverage(size, x, y, dir) * 255f);
            return a;
        }

        /// Side of the square a chevron is drawn in, for a row `height` high: a whole pixel count
        /// so the image lands on pixel edges.
        public static float Side(float height)
        {
            float s = (float)Math.Round(height * 0.45f);
            return s < 10f ? 10f : s > 22f ? 22f : s;
        }

        private static float Segment(float x, float y, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay;
            float t = ((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy);
            t = t < 0f ? 0f : t > 1f ? 1f : t;
            float cx = ax + t * dx - x, cy = ay + t * dy - y;
            return (float)Math.Sqrt(cx * cx + cy * cy);
        }
    }
}
