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

        // --- the distance unit (T-2842; author, 2026-12-31: GAME / CM / IN as three words, a DPI row) ---

        /// Measured in the live game (tester, 2026-12-31, tasks/notes/mouse-sensitivity-results.md part 2): one
        /// mouse count is 0.05 on the game's look axis (Rewired's mouse sensitivity 0.1 on Unity's 0.5 a count);
        /// the body turns at rotationSpeed 5, the camera's pitch at 4. Windows' pointer speed and "Enhance
        /// pointer precision" change nothing; the same at 30 fps and in one move or many.
        public const float AxisPerCount = 0.05f, YawSpeed = 5f, PitchSpeed = 4f;

        public const int Game = 0, Cm = 1, In = 2;
        public const int MinDpi = 50, MaxDpi = 64000;

        public static int Unit(int stored) { return stored == Cm || stored == In ? stored : Game; }

        /// Whether the sensitivity rows read as a distance: a distance unit and a DPI typed.
        public static bool AsDistance(int unit, int dpi) { return Unit(unit) != Game && dpi >= MinDpi && dpi <= MaxDpi; }

        /// The overlay's rows under the tick row: the unit row, and the DPI row while a distance unit is picked.
        public static int ExtraRows(int unit) { return Unit(unit) == Game ? 1 : 2; }

        /// Decimals of a shown distance: 1 for centimetres, 2 for inches.
        public static int Decimals(int unit) { return Unit(unit) == In ? 2 : 1; }

        /// The distance per full turn in the unit (centimetres or inches) for a stored value.
        public static float Distance(int unit, int dpi, float s, float speed)
        {
            float cm = CmPerTurn(s, dpi, AxisPerCount, speed);
            return Unit(unit) == In ? ToInches(cm) : cm;
        }

        /// The distance as the row shows it: always its unit's decimals (10.0, 3.90), a dot, no unit mark.
        public static string DistanceText(int unit, int dpi, float s, float speed)
        {
            return Distance(unit, dpi, s, speed).ToString(Unit(unit) == In ? "0.00" : "0.0", System.Globalization.CultureInfo.InvariantCulture);
        }

        /// What a row's number is built as: 0 = the game's own number, else one value per unit, DPI
        /// and turn speed. The shown text is rebuilt when this or the stored value changes.
        public static int Reads(int unit, int dpi, float speed)
        {
            if (speed <= 0f || !AsDistance(unit, dpi)) return 0;
            return (dpi * 4 + Unit(unit)) * 16 + (int)speed;
        }

        /// Whether a number being typed was begun as something the row no longer reads (`was` and
        /// `now` from Reads): keeping it would store the old unit's digits as the new unit's.
        public static bool TypedAsAnother(bool typing, bool hadText, int was, int now)
        {
            return typing && hadText && was != now;
        }

        /// Whether text kept from the DPI row that is no DPI earns the notice: only when something
        /// was typed. Nothing typed (an empty field, a click in and out) says nothing.
        public static bool SaysWhyNot(string kept)
        {
            return kept != null && kept.Trim().Length > 0;
        }

        /// Whether typed text is a number at all (8 on the way to 800 is; "fast" is not).
        public static bool IsNumber(string typed)
        {
            float n;
            return SliderNumber.TryParse(typed, 0f, float.MaxValue, out n);
        }

        /// A typed distance in the unit to the stored value. False for text that is no positive number; a
        /// distance past the game's range gives its nearest end (still true: the row then reads that end).
        public static bool TryTyped(int unit, int dpi, float speed, string typed, out float s)
        {
            s = 0f;
            float n;
            if (!SliderNumber.TryParse(typed, 0f, float.MaxValue, out n) || !(n > 0f) || !AsDistance(unit, dpi)) return false;
            TryValue(Unit(unit) == In ? ToCm(n) : n, dpi, AxisPerCount, speed, out s);
            return true;
        }

        /// A typed DPI: a whole number in MinDpi..MaxDpi (a number outside is no DPI, not clamped).
        public static bool TryDpi(string typed, out int dpi)
        {
            dpi = 0;
            float n;
            if (!SliderNumber.TryParse(typed, 0f, float.MaxValue, out n)) return false;
            int v = (int)Math.Round(n);
            if (v < MinDpi || v > MaxDpi) return false;
            dpi = v;
            return true;
        }

        public static float ToInches(float cm) { return cm / CmPerInch; }
        public static float ToCm(float inches) { return inches * CmPerInch; }
    }
}
