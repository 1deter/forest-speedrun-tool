namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Where a newly opened panel goes in Panels mode (T-0580): the first
    // free place, left to right then top to bottom, right of the launcher,
    // that overlaps no open panel and fits on screen; if none fits, the
    // spot that overlaps the open panels least (never stacked exactly on
    // one). Rectangles as x, y, w, h arrays - pure, linked into the tests.
    // ------------------------------------------------------------------
    public static class PanelPlace
    {
        public const float Gap = 8f;

        /// `open`: the open panels' rectangles, 4 floats each (x, y, w, h),
        /// `openCount` of them. `left`: the first x (right of the launcher);
        /// `top`: the first y. Returns the new panel's x and y.
        public static void Find(float[] open, int openCount, float left, float top,
                                float w, float h, float screenW, float screenH, out float x, out float y)
        {
            float bestX = left, bestY = top, bestArea = float.MaxValue;
            float stepX = w + Gap, stepY = 24f;
            for (float cy = top; cy + h <= screenH + 0.01f || cy == top; cy += stepY)
            {
                for (float cx = left; cx + w <= screenW + 0.01f || cx == left; cx += stepX)
                {
                    float area = Overlap(open, openCount, cx, cy, w + Gap, h + Gap);   // a gap after it
                    if (area <= 0f) { x = cx; y = cy; return; }
                    if (area < bestArea) { bestArea = area; bestX = cx; bestY = cy; }
                    if (cx + w > screenW) break;
                }
                if (cy + h > screenH) break;
            }
            // Nothing free: the old cascade (24 a step) is also a candidate,
            // so the new panel never lands exactly on an open one.
            for (int k = 1; k <= openCount + 1; k++)
            {
                float cx = left + 24f * k, cy = top + 24f * k;
                float area = Overlap(open, openCount, cx, cy, w, h);
                if (area < bestArea) { bestArea = area; bestX = cx; bestY = cy; }
            }
            x = bestX;
            y = bestY;
        }

        /// The area of (x, y, w, h) covered by the open panels (each counted).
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
