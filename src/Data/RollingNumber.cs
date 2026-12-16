using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // A number that changes by steps rolls (decisions.md; T-0752, mock
    // docs/mocks/T-0712-lists.html .roll): the old digit slides down and
    // out, the new one comes in from above, ~0.35 s ease-out. Pure: the
    // drawing (Core/RollDraw) asks for the cells and draws them; nothing
    // here allocates after the first call. Never used for the timer's clock.
    // ------------------------------------------------------------------

    /// One digit place of a rolling number. -1: nothing there.
    public struct RollCell
    {
        public int Old;
        public int New;
        /// How far the roll is, 0 (the old digit in place) to 1 (the new one), eased.
        public float Offset;
        public bool Rolling { get { return Old != New; } }
    }

    public sealed class RollingNumber
    {
        public const float Duration = 0.35f;
        /// The most digits a cell array needs (an int).
        public const int MaxDigits = 11;

        private int _from, _to;
        private float _at = -1000f;

        public int Value { get { return _to; } }

        /// Sets the value with no roll (the first reading, a load).
        public void Reset(int value)
        {
            _from = _to = Math.Max(0, value);
            _at = -1000f;
        }

        /// A new value at `now`; it rolls from the one before. The same value is no step.
        public void Set(int value, float now)
        {
            value = Math.Max(0, value);
            if (value == _to) return;
            _from = _to;
            _to = value;
            _at = now;
        }

        public bool Rolling(float now)
        {
            return _from != _to && now - _at < Duration;
        }

        public static float Ease(float t)
        {
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            float u = 1f - t;
            return 1f - u * u * u;
        }

        /// The cells left to right (`cells` at least MaxDigits long); returns
        /// how many. A digit that did not change stays still while the others roll.
        public int Fill(float now, RollCell[] cells)
        {
            bool rolling = Rolling(now);
            int nTo = Digits(_to), nFrom = rolling ? Digits(_from) : nTo;
            int n = Math.Max(nTo, nFrom);
            float e = rolling ? Ease((now - _at) / Duration) : 0f;
            for (int i = 0; i < n; i++)
            {
                int j = n - 1 - i;   // the place from the right
                int nu = j < nTo ? DigitAt(_to, j) : -1;
                int old = rolling ? (j < nFrom ? DigitAt(_from, j) : -1) : nu;
                cells[i].New = nu;
                cells[i].Old = old;
                cells[i].Offset = old == nu ? 0f : e;
            }
            return n;
        }

        public static int Digits(int v)
        {
            int n = 1;
            while (v >= 10) { v /= 10; n++; }
            return n;
        }

        public static int DigitAt(int v, int fromRight)
        {
            for (int i = 0; i < fromRight; i++) v /= 10;
            return v % 10;
        }
    }
}
