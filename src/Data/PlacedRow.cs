using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // A placed value's look and where a new run value lands (T-0757;
    // author, 2026-12-13, I-0109, mock docs/mocks/T-0712-hud.html PLACED
    // VALUES): a small heading over a large number, centred; a run value
    // (the timer module's: Run timer, Live delta, LRT, Next split, Last
    // time) ticked on while it is in the column is placed on its own in a
    // row at bottom centre, the row centred with the new one at its end.
    //
    // The mock's sizes at the 1080 reference: a 34 px number under a 14 px
    // heading, each value at least 150 px wide, 64 px apart, the row's
    // bottom 150 px above the screen's. Pure; linked into the tests.
    // ------------------------------------------------------------------
    public static class PlacedRow
    {
        /// The heading's size against the number's (14 / 34).
        public const float HeadRatio = 14f / 34f;
        /// A value's least width against its number's size (150 / 34).
        public const float MinWidthRatio = 150f / 34f;
        /// The scale a new run value gets (a 32 px number: the mock's 34
        /// rounded to the Edit HUD's quarter steps of 16 px).
        public const float NewScale = 2f;
        /// Between two values of the row, and from the row's bottom to the
        /// screen's, in pixels at the 1080 reference.
        public const float Gap = 64f, BottomGap = 150f;
        public const float ReferenceHeight = 1080f;

        /// The heading drawn over a value: the runner's text before it,
        /// trimmed, in capitals; "" for none (the number alone).
        public static string Heading(string before)
        {
            if (string.IsNullOrEmpty(before)) return "";
            return before.Trim().ToUpperInvariant();
        }

        /// Whether a HUD value is a run value (the timer module's).
        public static bool IsRunValue(HudLine line)
        {
            return line != null && line.ConfigKey != null && !line.Locked && string.Equals(line.Module, "runtimer", StringComparison.Ordinal);
        }

        /// The row's top on a screen `screenH` tall, for values `itemH` tall.
        public static float RowY(float screenH, float itemH)
        {
            float y = screenH - BottomGap * screenH / ReferenceHeight - itemH;
            return y < 0f ? 0f : (float)Math.Round(y);
        }

        /// The left edges of `count` values `itemW` wide, `gap` apart, the
        /// row centred on a screen `screenW` wide (never off its left edge).
        public static float[] Lefts(int count, float screenW, float itemW, float gap)
        {
            if (count < 1) return new float[0];
            float total = count * itemW + (count - 1) * gap;
            float x = (screenW - total) * 0.5f;
            if (x < 0f) x = 0f;
            float[] xs = new float[count];
            for (int i = 0; i < count; i++) xs[i] = (float)Math.Round(x + i * (itemW + gap));
            return xs;
        }

        /// The comparison's time at the next split of a running attempt:
        /// `compare` at the first split `times` has not reached; NaN when
        /// every split is reached or the comparison has no time there.
        public static float NextCompare(float[] times, float[] compare)
        {
            if (times == null || compare == null) return float.NaN;
            for (int i = 0; i < times.Length; i++)
                if (float.IsNaN(times[i])) return i < compare.Length ? compare[i] : float.NaN;
            return float.NaN;
        }
    }
}
