using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Where a newly opened panel goes in Panels mode (T-0580): the first
    // free place on screen - right of the launcher first, then left of it;
    // top to bottom from the launcher's top, then above it - that overlaps
    // no open panel nor the launcher. If none is free, the on-screen place
    // that overlaps them least. Every candidate is on screen (a panel
    // larger than the screen sits at 0). Rectangles as x, y, w, h arrays,
    // the launcher among them - pure, linked into the tests.
    // ------------------------------------------------------------------
    public static class PanelPlace
    {
        public const float Gap = 8f;
        private const float StepY = 24f;

        /// `open`: the rectangles to keep clear (open panels and the
        /// launcher), 4 floats each, `openCount` of them. `left`: the first x
        /// to try (right of the launcher); `top`: the first y.
        public static void Find(float[] open, int openCount, float left, float top,
                                float w, float h, float screenW, float screenH, out float x, out float y)
        {
            List<float> xs = Steps(left, w + Gap, w, screenW);
            List<float> ys = Steps(top, StepY, h, screenH);
            float bestX = xs[0], bestY = ys[0], bestArea = float.MaxValue;
            for (int j = 0; j < ys.Count; j++)
            {
                for (int i = 0; i < xs.Count; i++)
                {
                    float area = Overlap(open, openCount, xs[i], ys[j], w + Gap, h + Gap);   // a gap after it
                    if (area <= 0f) { x = xs[i]; y = ys[j]; return; }
                    if (area < bestArea) { bestArea = area; bestX = xs[i]; bestY = ys[j]; }
                }
            }
            x = bestX;
            y = bestY;
        }

        // From `first` to the end in `step`s, then from 0 up to `first`;
        // only places where `size` fits in `room`. None fits: the one place
        // that shows the most (0, or room - size).
        private static List<float> Steps(float first, float step, float size, float room)
        {
            List<float> s = new List<float>();
            float max = room - size;
            if (max < 0f) { s.Add(0f); return s; }
            if (first > max) first = max;
            if (first < 0f) first = 0f;
            for (float v = first; v <= max + 0.01f; v += step) s.Add(v);
            for (float v = first - step; v >= -0.01f; v -= step) s.Add(System.Math.Max(0f, v));
            return s;
        }

        /// The area of (x, y, w, h) covered by the rectangles (each counted).
        public static float Overlap(float[] open, int openCount, float x, float y, float w, float h)
        {
            float sum = 0f;
            for (int i = 0; i < openCount; i++)
            {
                float ox = open[i * 4], oy = open[i * 4 + 1], ow = open[i * 4 + 2], oh = open[i * 4 + 3];
                float ix = System.Math.Min(x + w, ox + ow) - System.Math.Max(x, ox);
                float iy = System.Math.Min(y + h, oy + oh) - System.Math.Max(y, oy);
                if (ix > 0f && iy > 0f) sum += ix * iy;
            }
            return sum;
        }
    }
}
