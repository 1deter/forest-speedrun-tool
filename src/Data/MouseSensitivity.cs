using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The game's two mouse sensitivities as one setting (T-2841) and as a
    // distance per full turn (T-2842). Pure, tested. The game's formula is
    // IL (docs/game-notes.md *Mouse look: sensitivity to degrees*): degrees
    // per axis unit = Lerp(0.25, 3, s) x rotationSpeed, s the stored value
    // 0..1; nothing here writes outside 0..1, the game's own slider range.
    // Author, 2026-12-31 (cards): one row, a tick splits it; an install whose
    // X and Y differ keeps both until the runner takes the tick off.
    // ------------------------------------------------------------------
    public static class MouseSensitivity
    {
        /// Two stored values this close are one setting (a slider drag's steps are far larger).
        public const float Same = 0.0005f;

        /// The game's Lerp(0.25, 3, s) ends.
        public const float SlowFactor = 0.25f, FastFactor = 3f;

        public const float CmPerInch = 2.54f;

        public static bool Differ(float x, float y)
        {
            float d = x - y;
            return d > Same || d < -Same;
        }

        /// Whether the page shows X and Y apart: when the runner ticked it, and always while the two values
        /// differ (values that differ are never hidden behind one row, whoever wrote them).
        public static bool Separate(bool ticked, float x, float y)
        {
            return ticked || Differ(x, y);
        }

        /// Whether X moved between two draws, so a joined Y takes its value: any change at all. A page that is
        /// only looked at writes nothing.
        public static bool Follows(float xBefore, float xNow) { return xBefore != xNow; }

        /// Draws both values must stand still before the page is decided (the game fills its sliders at the end
        /// of the menu's first frame).
        public const int StillDraws = 3;

        /// The count of draws in a row with both values unchanged: one more, or 0 after a change.
        public static int Still(int count, float xBefore, float xNow, float yBefore, float yNow)
        {
            return xBefore == xNow && yBefore == yNow ? count + 1 : 0;
        }

        /// Whether the distance between the X and the Y row (the menu's units; 43.75 live) is one row, so the
        /// rows below can move down by it. Anything else: a layout we do not know, nothing is moved.
        public static bool PitchOk(float pitch) { return pitch >= 25f && pitch <= 70f; }

        /// The game's factor for a stored value (it clamps on read, as Mathf.Lerp does).
        public static float Factor(float s)
        {
            float v = s < 0f ? 0f : s > 1f ? 1f : s;
            return SlowFactor + (FastFactor - SlowFactor) * v;
        }

        /// Degrees turned per mouse count: `axisPerCount` axis units a count (measured), `speed` the rotator's
        /// rotationSpeed.
        public static float DegreesPerCount(float s, float axisPerCount, float speed)
        {
            return axisPerCount * speed * Factor(s);
        }

        /// Centimetres of mouse travel for one full turn; NaN when a factor or the DPI is not positive.
        public static float CmPerTurn(float s, float dpi, float axisPerCount, float speed)
        {
            float deg = DegreesPerCount(s, axisPerCount, speed);
            if (!(deg > 0f) || !(dpi > 0f)) return float.NaN;
            return 360f / deg / dpi * CmPerInch;
        }

        /// The stored value for a distance per turn, held inside the game's range: false (and the nearest end)
        /// when the distance lies past it at this DPI, or for a distance / DPI that is not positive.
        public static bool TryValue(float cm, float dpi, float axisPerCount, float speed, out float s)
        {
            s = 0f;
            float unit = axisPerCount * speed;
            if (!(cm > 0f) || !(dpi > 0f) || !(unit > 0f)) return false;
            float factor = 360f / (cm / CmPerInch * dpi) / unit;
            float v = (factor - SlowFactor) / (FastFactor - SlowFactor);
            if (v < 0f) { s = 0f; return false; }
            if (v > 1f) { s = 1f; return false; }
            s = v;
            return true;
        }

        /// The longest and the shortest distance per turn the game's range gives at this DPI, in centimetres.
        public static void Range(float dpi, float axisPerCount, float speed, out float longest, out float shortest)
        {
            longest = CmPerTurn(0f, dpi, axisPerCount, speed);
            shortest = CmPerTurn(1f, dpi, axisPerCount, speed);
        }

        public static float ToInches(float cm) { return cm / CmPerInch; }
        public static float ToCm(float inches) { return inches * CmPerInch; }
    }
}
