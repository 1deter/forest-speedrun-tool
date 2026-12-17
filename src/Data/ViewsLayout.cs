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
        // frame is as wide as its band (the mock's .pvb, margin 0 -10px: 492 px); the picture in it is
        // the 472 px. PreviewMin 265 is the old 250 floor for the picture plus the 14.8 hang.
        public const float ColW = 385.2f, Gap = 47.4f, PreviewW = 349.6f, PreviewBandW = 364.4f, PreviewMin = 265f, PreviewH = 385f;
        /// The frame is its band's width (mock 492 px); the picture inside is `PictureWidth` of it.
        public static float FrameWidth(float band) { return band; }
        /// The picture's width in a frame of `band` units (the mock's 472 px svg in the 492 px frame).
        public static float PictureWidth(float band) { return band - (PreviewBandW - PreviewW); }

        public struct Plan
        {
            /// Columns the page's rows are laid in (1 or 2).
            public int Cols;
            /// One column's width.
            public float Col;
            /// The PREVIEW band's left edge and width (its frame is FrameWidth less, at the left edge); Preview 0 = none.
            public float PreviewX, Preview;
        }

        /// Where the 1 px rule before the PREVIEW column sits (the mock has one before every column, the REPLAY page's
        /// empty middle one too; T-0931): half a gap left of the band. -1 when the page has no preview.
        public static float PreviewRuleX(Plan p) { return p.Preview > 0f ? p.PreviewX - Gap * 0.5f : -1f; }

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
