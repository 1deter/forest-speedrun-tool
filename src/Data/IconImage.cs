using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The UI's small icons as per-pixel coverage (T-0593): each shape is
    // a few round-capped strokes, anti-aliased analytically at any size,
    // so Core/Icons can rasterise it at the exact device-pixel size it is
    // drawn at (strips of 1-px rects land on fractional pixels under
    // WinPx scaling and show seams; a Unicode glyph may not exist in the
    // game's font). The chevrons are Data/ChevronImage's.
    // ------------------------------------------------------------------
    // A run's file holds their numbers (Data/DrawTrack): a new one goes at the end, and into Core/DrawTape.Draw's check.
    public enum IconKind { ChevronDown, ChevronUp, ChevronRight, ChevronLeft, Cross, ArrowUpRight, Reset, Ring, Dot }

    public static class IconImage
    {
        public const float CrossLo = 0.26f, CrossHi = 0.74f, CrossHalf = 0.075f;

        /// The pixel's coverage 0..1 in a size x size image.
        public static float Coverage(IconKind kind, int size, int px, int py)
        {
            switch (kind)
            {
                case IconKind.ChevronDown: return ChevronImage.Coverage(size, px, py, ChevronDir.Down);
                case IconKind.ChevronUp: return ChevronImage.Coverage(size, px, py, ChevronDir.Up);
                case IconKind.ChevronRight: return ChevronImage.Coverage(size, px, py, ChevronDir.Right);
                case IconKind.ChevronLeft: return ChevronImage.Coverage(size, px, py, ChevronDir.Left);
            }
            if (size < 1 || px < 0 || py < 0 || px >= size || py >= size) return 0f;
            float x = (px + 0.5f) / size, y = (py + 0.5f) / size;
            float d, half;
            if (kind == IconKind.Ring || kind == IconKind.Dot)
            {
                // a kept recording's ring and a pinned one's dot (T-0897; the mock's 11 px circle, its ring 2 px)
                float dist = (float)Math.Sqrt((x - 0.5f) * (x - 0.5f) + (y - 0.5f) * (y - 0.5f));
                d = kind == IconKind.Dot ? dist : Math.Abs(dist - 0.32f);
                half = kind == IconKind.Dot ? 0.45f : 0.09f;
                float cc = 0.5f - (d - half) * size;
                return cc < 0f ? 0f : cc > 1f ? 1f : cc;
            }
            if (kind == IconKind.Cross)
            {
                d = Math.Min(ChevronImage.Segment(x, y, CrossLo, CrossLo, CrossHi, CrossHi),
                             ChevronImage.Segment(x, y, CrossLo, CrossHi, CrossHi, CrossLo));
                half = CrossHalf;
            }
            else if (kind == IconKind.Reset)
            {
                // a reset (T-0748): a circle open at the upper right, its head at the top end pointing back
                d = ResetArc(x, y);
                d = Math.Min(d, Math.Min(Math.Min(ChevronImage.Segment(x, y, 0.58f, 0.22f, 0.42f, 0.08f),
                                                  ChevronImage.Segment(x, y, 0.58f, 0.22f, 0.42f, 0.36f)),
                                         ChevronImage.Segment(x, y, 0.47f, 0.22f, 0.58f, 0.22f)));
                half = 0.065f;
            }
            else
            {
                // up and right: the shaft from the lower left, the head's two sides at the top right
                d = Math.Min(ChevronImage.Segment(x, y, 0.2f, 0.8f, 0.8f, 0.2f),
                    Math.Min(ChevronImage.Segment(x, y, 0.3f, 0.2f, 0.8f, 0.2f),
                             ChevronImage.Segment(x, y, 0.8f, 0.2f, 0.8f, 0.7f)));
                half = 0.085f;
            }
            float c = 0.5f - (d - half) * size;
            return c < 0f ? 0f : c > 1f ? 1f : c;
        }

        // Distance to the reset mark's arc: radius 0.3 around the centre, every angle but the upper right's gap.
        private static float ResetArc(float x, float y)
        {
            const float cx = 0.5f, cy = 0.52f, r = 0.3f;
            const double gapFrom = -95.0, gapTo = -10.0;   // degrees, y down: the gap from 12 to about 3 o'clock
            float dx = x - cx, dy = y - cy;
            double a = Math.Atan2(dy, dx) * 180.0 / Math.PI;
            if (a < gapFrom || a > gapTo) return Math.Abs((float)Math.Sqrt(dx * dx + dy * dy) - r);
            float best = float.MaxValue;
            double[] ends = { gapFrom, gapTo };
            for (int i = 0; i < 2; i++)
            {
                double rad = ends[i] * Math.PI / 180.0;
                float ex = cx + r * (float)Math.Cos(rad), ey = cy + r * (float)Math.Sin(rad);
                float ddx = x - ex, ddy = y - ey;
                best = Math.Min(best, (float)Math.Sqrt(ddx * ddx + ddy * ddy));
            }
            return best;
        }

        /// The alpha bytes, row by row (top row first).
        public static byte[] Alpha(IconKind kind, int size)
        {
            byte[] a = new byte[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    a[y * size + x] = (byte)Math.Round(Coverage(kind, size, x, y) * 255f);
            return a;
        }

        /// The device-pixel side an icon of `units` window units is drawn at (K = window units to pixels): whole, at least `min`.
        public static int PixelSide(float units, float k, int min)
        {
            int n = (int)Math.Floor(units * k + 0.5f);
            return n < min ? min : n;
        }
    }
}
