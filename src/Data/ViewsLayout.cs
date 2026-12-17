namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Where the columns and the PREVIEW frame of a Views page go (T-0763 stage 2;
    // mock docs/mocks/T-0712-views.html: two 500 px columns and a 472 px frame
    // at 1920, in menu units 370 / 349 with a 62 gap). Pure: width in, plan out.
    //
    // Rule (no existing rule covered it, so this is the build's; open question
    // for the author): the preview takes the right-hand column when the page's
    // columns and it fit; else the page's columns stack into one and the
    // preview keeps the right (down to PreviewMin); below that the preview is
    // hidden and the page lays out as it did before (columns of the menu's
    // width, two where they fit).
    // ------------------------------------------------------------------
    public static class ViewsLayout
    {
        // A column is its band's extent: the 500 px rows (370 units) and the 10 px hang each side
        // (520 px); the bands sit 64 px apart, the pitch the mocks' 584 px (T-0882). The PREVIEW's
        // frame is the 472 px, its band 20 px wider.
        public const float ColW = 385.2f, Gap = 47.4f, PreviewW = 349.6f, PreviewBandW = 364.4f, PreviewMin = 265f, PreviewH = 385f;
        /// The frame's width under a PREVIEW band of `band` units (the band hangs past it, the mock's 492 over 472 px).
        public static float FrameWidth(float band) { return band - (PreviewBandW - PreviewW); }

        public struct Plan
        {
            /// Columns the page's rows are laid in (1 or 2).
            public int Cols;
            /// One column's width.
            public float Col;
            /// The PREVIEW band's left edge and width (its frame is FrameWidth less, at the left edge); Preview 0 = none.
            public float PreviewX, Preview;
        }

        /// `wanted` columns (1 or 2) for the page; `plainCol` the menu's column width, used
        /// when the preview is hidden.
        public static Plan Make(float w, int wanted, float plainCol)
        {
            Plan p = new Plan();
            if (wanted < 1) wanted = 1;
            if (wanted > 2) wanted = 2;
            for (int c = wanted; c >= 1; c--)
            {
                float cols = c * ColW + c * Gap;
                if (w >= cols + PreviewBandW) { p.Cols = c; p.Col = ColW; p.PreviewX = cols; p.Preview = PreviewBandW; return p; }
            }
            if (w >= ColW + Gap + PreviewMin)
            {
                p.Cols = 1; p.Col = ColW; p.PreviewX = ColW + Gap;
                p.Preview = w - ColW - Gap < PreviewBandW ? w - ColW - Gap : PreviewBandW;
                return p;
            }
            // no preview: the page as before
            p.Col = w < plainCol ? w : plainCol;
            p.Cols = wanted == 2 && w >= plainCol * 2f + Gap ? 2 : 1;
            return p;
        }
    }
}
