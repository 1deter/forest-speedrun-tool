namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The lines of a framed box and of a split frame (author, 2026-12-19).
    //
    // A frame is four lines. Drawn full length each, the top and bottom
    // lines and the two sides share the four corner pixels, and a
    // see-through colour (a key cap's edge) is laid twice there: brighter
    // dots at the corners (T-0962). So the sides run between the top and
    // bottom lines, never over them.
    //
    // A frame split in two columns has one hairline midway in the gap
    // between them (T-0963), on every such frame.
    // ------------------------------------------------------------------
    public static class BoxLines
    {
        /// The side lines of a frame at `y`, `height` high, its lines `line` thick: where a side
        /// starts and how long it is, clear of the top and bottom lines. False when the frame is
        /// so low that the top and bottom lines are all of it (no side is drawn).
        public static bool Sides(float y, float height, float line, out float top, out float length)
        {
            top = y + line;
            length = height - line * 2f;
            return length > 0f;
        }

        /// Where a rect's corner lands on the screen: a window-unit coordinate at `k` pixels a
        /// unit, on a whole pixel (the rounding of every rect's corner, UiScale.WindowPx). At
        /// k = 1 (outside the window) it is left as it is.
        public static float Edge(float units, float k)
        {
            return k == 1f ? units : UiScale.WindowPx(units, k);
        }

        /// How many screen pixels a fill `units` long lights from a whole-pixel corner. A rect's
        /// size is only multiplied (WinPx.Px), and the screen lights a pixel when its centre is
        /// covered: so a fill of 25.3 px lights 25 and one of 25.6 lights 26. A frame uses this
        /// length, so its far lines sit on the last pixels the box's own fill lights - never
        /// one outside it, never one inside (T-0962, the checker's second count).
        public static float Lit(float units, float k)
        {
            if (k == 1f) return units;
            float n = (float)System.Math.Ceiling(units * k - 0.5f);
            return n < 0f ? 0f : n;
        }

        /// A frame line `units` thick, in whole screen pixels at `k`, never under one. A size
        /// that was only multiplied (1 unit = 1.4 px at 1080p) made a side end short of the
        /// bottom line on some rows and over it on others (T-0962, the checker's pixel count).
        public static float LinePx(float units, float k)
        {
            if (k == 1f) return units;
            float px = (float)System.Math.Floor(units * k + 0.5f);
            return px < 1f ? 1f : px;
        }

        /// The lines of a frame at (x, y, w, h) in window units, `line` units thick, as screen
        /// rects into `into` (x, y, w, h each; room for four): the top and bottom lines, then
        /// the sides between them. Returns how many (0 to 4). Every edge on a whole pixel, no
        /// pixel in two lines, none of the box's outline left out.
        public static int Frame(float x, float y, float w, float h, float line, float k, float[] into)
        {
            float x0 = Edge(x, k), y0 = Edge(y, k);
            float bw = Lit(w, k), bh = Lit(h, k);
            float p = LinePx(line, k);
            if (bw < p || bh < p) return 0;
            int n = 0;
            n = Put(into, n, x0, y0, bw, p);
            if (bh >= p * 2f) n = Put(into, n, x0, y0 + bh - p, bw, p);
            float top, sides;
            if (!Sides(y0, bh, p, out top, out sides)) return n;
            n = Put(into, n, x0, top, p, sides);
            if (bw >= p * 2f) n = Put(into, n, x0 + bw - p, top, p, sides);
            return n;
        }

        /// The same frame for a rect drawn under a scaling matrix (the HUD: GUI.matrix scales its
        /// virtual units by sx / sy and moves them by ox / oy pixels; the window's own k is 1
        /// there). Unsnapped, a 1-unit line under a scale below 1, or at an unlucky sub-pixel
        /// place, lit no pixel row at all: the finish screen's key caps lost their top edge
        /// (author's picture, 2026-12-22). Here every line is found in screen pixels - the
        /// box's corners on the pixels its fill lights, each line at least one pixel - and
        /// handed back in the rect's own units, so the matrix puts it on exactly those pixels.
        public static int FrameScaled(float x, float y, float w, float h, float line, float sx, float ox, float sy, float oy, float[] into)
        {
            int n = FramePixels(x, y, w, h, line, sx, ox, sy, oy, into);
            for (int i = 0; i < n; i++)
            {
                int o = i * 4;
                into[o] = (into[o] - ox) / sx; into[o + 1] = (into[o + 1] - oy) / sy;
                into[o + 2] /= sx; into[o + 3] /= sy;
            }
            return n;
        }

        /// FrameScaled's lines left in screen pixels, to be drawn with no matrix (WinPx.Frame):
        /// handed back in units, a line under one unit thick (a scale between 1 and 1.5) still
        /// lost a side in game (tester-2, 2026-12-22), so the HUD draws these pixel rects as
        /// they are, the way the window's own frames (and scale 1) always drew whole.
        public static int FramePixels(float x, float y, float w, float h, float line, float sx, float ox, float sy, float oy, float[] into)
        {
            if (sx <= 0.01f || sy <= 0.01f) return 0;
            // the pixels a fill lights: those whose centre is in [start, end)
            float x0 = FirstLit(x * sx + ox), x1 = FirstLit((x + w) * sx + ox);
            float y0 = FirstLit(y * sy + oy), y1 = FirstLit((y + h) * sy + oy);
            float bw = x1 - x0, bh = y1 - y0;
            float pw = Whole(line * sx), ph = Whole(line * sy);   // a side's width, a top / bottom line's height
            if (bw < pw || bh < ph) return 0;
            int n = 0;
            n = Put(into, n, x0, y0, bw, ph);
            if (bh >= ph * 2f) n = Put(into, n, x0, y1 - ph, bw, ph);
            float top, sides;
            if (!Sides(y0, bh, ph, out top, out sides)) return n;
            n = Put(into, n, x0, top, pw, sides);
            if (bw >= pw * 2f) n = Put(into, n, x1 - pw, top, pw, sides);
            return n;
        }

        /// One axis of a fill on the screen, from `a` to `b` pixels, as the whole pixels it lights
        /// (their centres in [a, b)); a span that lights none (thinner than a pixel, between two
        /// centres) gets the one pixel its middle is in, so a hairline under a HUD scale never
        /// vanishes (T-1290). Returns the first pixel and the count.
        public static float SpanPx(float a, float b, out float count)
        {
            float s = FirstLit(a), e = FirstLit(b);
            if (e - s >= 1f) { count = e - s; return s; }
            count = 1f;
            return (float)System.Math.Floor((a + b) * 0.5f);
        }

        // The first pixel whose centre is at or after `at` (screen pixels).
        private static float FirstLit(float at) { return (float)System.Math.Ceiling(at - 0.5f); }

        // A line's thickness in whole pixels, never under one.
        private static float Whole(float px)
        {
            float n = (float)System.Math.Floor(px + 0.5f);
            return n < 1f ? 1f : n;
        }

        private static int Put(float[] into, int n, float x, float y, float w, float h)
        {
            int i = n * 4;
            into[i] = x; into[i + 1] = y; into[i + 2] = w; into[i + 3] = h;
            return n + 1;
        }

        /// A coordinate on the whole screen pixel it lands on at scale `f`, in pixels: ties go up
        /// (never Mathf.Round, whose ties go to the even pixel: at 1.875 a key edge at 7.5 went
        /// up and one at 22.5 went down, and a border snapped as two edges came out 2 px on one
        /// key and 3 px on the next, T-0993).
        public static float SnapPx(float units, float f)
        {
            return (float)System.Math.Floor(units * f + 0.5f);
        }

        /// A key cap at (x, y, w, h) in virtual units under scale `f`, its border `line` units
        /// (at least one pixel), as whole screen pixels into `into`: the outer box x, y, right,
        /// bottom (0..3) then the inner box (4..7), the border the same pixel count on all four
        /// sides because the inner box is the outer one less that count, not snapped by itself.
        /// Returns the border in pixels.
        public static float Cap(float x, float y, float w, float h, float line, float f, float[] into)
        {
            float x0 = SnapPx(x, f), y0 = SnapPx(y, f), x1 = SnapPx(x + w, f), y1 = SnapPx(y + h, f);
            float b = (float)System.Math.Floor(line * f + 0.5f);
            if (b < 1f) b = 1f;
            into[0] = x0; into[1] = y0; into[2] = x1; into[3] = y1;
            into[4] = x0 + b; into[5] = y0 + b;
            into[6] = System.Math.Max(x0 + b, x1 - b); into[7] = System.Math.Max(y0 + b, y1 - b);
            return b;
        }

        /// The x of the hairline between two columns: midway in the `gap` after a left column `leftW` wide.
        public static float RuleX(float leftW, float gap) { return leftW + gap * 0.5f; }

        /// A hairline from `top` to `bottom` is drawn only when it has a length.
        public static bool RuleShows(float top, float bottom) { return bottom > top; }
    }
}
