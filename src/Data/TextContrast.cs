using System;

namespace ForestOverlay.Data
{
    /// Which text reads on a fill: WCAG's contrast ratio (docs/ux.md check 27: 4.5:1 or
    /// more). The input overlay's pressed keys take their text's colour from it (T-1052:
    /// white on Blue was 2.7:1, on Red 3.7:1).
    public static class TextContrast
    {
        /// The dark text's grey, each channel.
        public const float Dark = 0.07f;

        /// The contrast of two colours, 1 to 21.
        public static double Ratio(float r1, float g1, float b1, float r2, float g2, float b2)
        {
            double a = Luminance(r1, g1, b1), b = Luminance(r2, g2, b2);
            return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
        }

        /// Dark text reads better than white on this fill.
        public static bool DarkOn(float r, float g, float b)
        {
            return Ratio(r, g, b, Dark, Dark, Dark) > Ratio(r, g, b, 1f, 1f, 1f);
        }

        private static double Luminance(float r, float g, float b)
        {
            return 0.2126 * Linear(r) + 0.7152 * Linear(g) + 0.0722 * Linear(b);
        }

        private static double Linear(double c)
        {
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }
    }
}
