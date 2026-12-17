using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // The lit row's look (T-0784; mock docs/mocks/T-0712-practice-settings.html
    // frame jump): a faint yellow band 10 px past the row each side and a 3 px
    // yellow edge at its left, fading with Data/RowLight. Drawn before the
    // row's own text, so it lies under it. One look for every lit row: a
    // notice's setting and a KEYS row opened from a key cap (T-0776).
    // Nothing allocates.
    // ------------------------------------------------------------------
    public static class LitRow
    {
        private const float Pad = 10f, Edge = 3f, BandAlpha = 0.2f;

        /// Draws the light behind row `r` when `row` is the lit one, and brings it into view
        /// once (the frame it is drawn in moves at its commit, Core/BlockFrame.Show).
        public static void Mark(RowLight light, string row, Rect r)
        {
            if (light == null) return;
            if (light.RevealWaits(row) && MenuRows.Repaint)
            {
                light.TakeReveal(row, Time.unscaledTime);
                BlockFrame.Show(r);
            }
            Band(r, light.Alpha(row, Time.unscaledTime));
        }

        /// The band itself at `alpha` (0 = nothing), for a page that brings its rows into view
        /// by itself (KEYS).
        public static void Band(Rect r, float alpha)
        {
            if (alpha <= 0f) return;
            Color y = MenuRows.Yellow;
            // the mock's 10 px pad to the left, but never past the page's own edge: a row at x 0
            // in a clipped page keeps its yellow edge in view (I-0220)
            float left = r.x - Pad < 0f ? 0f : r.x - Pad;
            MenuRows.Fill(new Rect(left, r.y, r.xMax + Pad - left, r.height), new Color(y.r, y.g, y.b, BandAlpha * alpha));
            MenuRows.Fill(new Rect(left, r.y, Edge, r.height), new Color(y.r, y.g, y.b, alpha));
        }
    }
}
