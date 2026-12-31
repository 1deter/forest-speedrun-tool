using System;
using System.Globalization;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The running clock as text, built in one go for the HUD (ten times a
    // second while a run is on) and the replay camera's time: the old way
    // was m.ToString("00") + ":" + s.ToString("00.000") + the delta's own
    // strings, about six allocations and ~250 bytes per refresh for one
    // line. This writes the digits into a reused buffer and makes the one
    // string.
    //
    // The same look as PracticeRunModule.Format ("mm:ss.mmm") and its
    // signed delta ("+1.23", two decimals), with the current culture's
    // decimal separator. The milliseconds are rounded from the double
    // value, so a clock can differ from the float formatter's digit by 1 ms
    // at an exact rounding boundary - a display of a running clock, never
    // a saved time (Format still makes those).
    //
    // One buffer per thread (T-0946): the game calls it from the main
    // thread only, so it keeps one buffer there as before; the tests call
    // it from parallel test classes, which once overwrote each other's
    // digits in a shared static buffer. Pure: linked into the tests.
    // ------------------------------------------------------------------
    public static class ClockText
    {
        [ThreadStatic] private static char[] _buffer;
        private static char[] Buffer { get { return _buffer ?? (_buffer = new char[48]); } }

        /// "01:05.250" for 65.25 s.
        public static string Clock(float seconds)
        {
            char[] buf = Buffer;
            int n = WriteClock(buf, 0, seconds);
            return n < 0 ? Fallback(seconds) : new string(buf, 0, n);
        }

        /// "+1.23" / "-0.45": the HUD's Delta value, its own value since the
        /// clock carries nothing appended (author, 2026-10-14, T-0336).
        public static string Signed(float d)
        {
            char[] buf = Buffer;
            int n = WriteSigned(buf, 0, "", d);
            return n < 0 ? (d >= 0f ? "+" : "-") + Math.Abs(d).ToString("0.00") : new string(buf, 0, n);
        }

        // Digits at `at`; the end index, or -1 when the value is not a plain
        // finite non-negative number (the caller falls back to the formatter).
        private static int WriteClock(char[] buf, int at, float seconds)
        {
            if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds < 0f || seconds > 3.0e6f) return -1;
            // Rounded before the minutes are split off: 59.9999 s is 01:00.000, never 00:60.000.
            long ms = (long)Math.Round(seconds * 1000.0, MidpointRounding.AwayFromZero);
            long m = ms / 60000, whole = ms / 1000 % 60, frac = ms % 1000;

            at = Int(buf, at, m, 2);
            buf[at++] = ':';
            at = Int(buf, at, whole, 2);
            at = Separator(buf, at);
            return Int(buf, at, frac, 3);
        }

        private static int WriteSigned(char[] buf, int at, string prefix, float d)
        {
            float a = Math.Abs(d);
            if (float.IsNaN(a) || float.IsInfinity(a) || a > 1.0e6f) return -1;
            for (int i = 0; i < prefix.Length; i++) buf[at++] = prefix[i];
            buf[at++] = d >= 0f ? '+' : '-';
            long h = (long)Math.Round(a * 100.0, MidpointRounding.AwayFromZero);
            at = Int(buf, at, h / 100, 1);
            at = Separator(buf, at);
            return Int(buf, at, h % 100, 2);
        }

        private static int Separator(char[] buf, int at)
        {
            string sep = NumberFormatInfo.CurrentInfo.NumberDecimalSeparator;
            if (sep == null || sep.Length == 0) sep = ".";
            for (int i = 0; i < sep.Length && at < buf.Length - 8; i++) buf[at++] = sep[i];
            return at;
        }

        // `v` (>= 0) in at least `width` digits, zero padded.
        private static int Int(char[] buf, int at, long v, int width)
        {
            int digits = 1;
            for (long t = v / 10; t > 0; t /= 10) digits++;
            int len = Math.Max(digits, width);
            for (int i = len - 1; i >= 0; i--)
            {
                buf[at + i] = (char)('0' + (int)(v % 10));
                v /= 10;
            }
            return at + len;
        }

        private static string Fallback(float seconds)
        {
            int m = (int)(seconds / 60f);
            float s = seconds - m * 60f;
            return m.ToString("00") + ":" + s.ToString("00.000");
        }
    }
}
