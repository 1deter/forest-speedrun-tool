namespace ForestOverlay.Data
{
    /// The dark outline behind HUD text (T-0335): the game's bottom-left
    /// messages are NGUI labels with effectStyle Outline8, black, distance 1
    /// (bridge 2026-10-16) - the text drawn eight times around itself, one
    /// NGUI unit away, then once on top.
    public static class TextOutline
    {
        /// NGUI's UIRoot is manual-height 720: one unit is Screen.height / 720 px.
        public const float GameUnitsHigh = 720f;

        /// The eight neighbours (Outline8), as unit steps.
        public static readonly float[] Dx = { -1f, 0f, 1f, -1f, 1f, -1f, 0f, 1f };
        public static readonly float[] Dy = { -1f, -1f, -1f, 0f, 0f, 1f, 1f, 1f };

        /// One game unit in real pixels at this screen height.
        public static float UnitPx(float screenHeight)
        {
            return screenHeight > 0f ? screenHeight / GameUnitsHigh : 1f;
        }

        /// The ring's width in whole screen pixels (the game's unit, rounded,
        /// never under 1): a fractional step put the copies between pixels, so
        /// the stroke came out thicker on one text and thinner on the next
        /// (finish screen, T-0995).
        public static float WholePx(float screenHeight)
        {
            float px = (float)System.Math.Floor(UnitPx(screenHeight) + 0.5f);
            return px < 1f ? 1f : px;
        }

        /// The offset in the units a draw is made in, when the GUI matrix
        /// scales those by guiScale (real px per drawn unit): the game's
        /// outline width in whole pixels, so the ring is as thick as the
        /// game's at any resolution and HUD scale, and the same on every text.
        public static float Distance(float screenHeight, float guiScale)
        {
            return WholePx(screenHeight) / (guiScale > 0.01f ? guiScale : 1f);
        }

        /// A text corner on the screen pixel it lands on, as a coordinate in
        /// the drawn units: `at` is the corner in those units, `scale` and
        /// `offset` the matrix's scale and translation on that axis. The
        /// glyphs and the eight ring copies all start on whole pixels, so a
        /// ring step of whole pixels is that many pixels on every text.
        public static float SnapUnits(float at, float scale, float offset)
        {
            if (scale <= 0.01f) return at;
            float px = (float)System.Math.Floor(at * scale + offset + 0.5f);
            return (px - offset) / scale;
        }

        /// A rect's extent with both edges on whole pixels (T-0995): right /
        /// centre aligned text starts at the far edge minus its width, so a
        /// fractional far edge put it on a sub-pixel even with the corner snapped.
        /// Returns the size in the drawn units.
        public static float SnapSize(float at, float size, float scale, float offset)
        {
            if (scale <= 0.01f) return size;
            return SnapUnits(at + size, scale, offset) - SnapUnits(at, scale, offset);
        }
    }
}
