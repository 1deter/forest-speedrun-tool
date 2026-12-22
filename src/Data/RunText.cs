using System;
using System.Globalization;
using System.Text;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The bytes of .run lines being written (T-1234). A long run is written
    // while it is played, and float.ToString makes a string for each of its
    // millions of numbers: here the digits go straight into the array, as
    // the invariant "F0" to "F6" would write them.
    // ------------------------------------------------------------------
    public sealed class RunText
    {
        private const char NL = (char)10;

        public byte[] Bytes;
        public int Length;

        private readonly byte[] _digits = new byte[24];

        public RunText(int capacity) { Bytes = new byte[Math.Max(64, capacity)]; }

        public void Clear() { Length = 0; }

        public override string ToString() { return Encoding.UTF8.GetString(Bytes, 0, Length); }

        private void Room(int n)
        {
            if (Length + n > Bytes.Length) Array.Resize(ref Bytes, Math.Max(Length + n, Bytes.Length * 2));
        }

        public RunText Append(char ascii)
        {
            Room(1);
            Bytes[Length++] = (byte)ascii;
            return this;
        }

        public RunText Append(string s)
        {
            if (string.IsNullOrEmpty(s)) return this;
            Room(s.Length);
            int at = Length;
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] >= 128) { Room(Encoding.UTF8.GetByteCount(s)); Length += Encoding.UTF8.GetBytes(s, 0, s.Length, Bytes, Length); return this; }
                Bytes[at++] = (byte)s[i];
            }
            Length = at;
            return this;
        }

        public RunText End() { return Append(NL); }

        public RunText Whole(long v) { Digits(v, 0, false); return this; }

        /// `v` with `decimals` (0 to 6) digits after the point, a half away from zero; a zero has no minus.
        public RunText Fixed(float v, int decimals) { return Number(v, decimals, false); }

        /// The same without zeros at the end ("0.###").
        public RunText Short(float v, int decimals) { return Number(v, decimals, true); }

        private RunText Number(float v, int decimals, bool trim)
        {
            // A float times a power of ten this small is exact in a double.
            double scaled = v * AttemptFormat.Tens[decimals];
            if (!(scaled < 1e15 && scaled > -1e15)) return Append(v.ToString("F" + decimals, CultureInfo.InvariantCulture));
            Digits((long)(scaled < 0 ? scaled - 0.5 : scaled + 0.5), decimals, trim);
            return this;
        }

        private void Digits(long v, int decimals, bool trim)
        {
            bool minus = v < 0;
            ulong u = minus ? (ulong)(-v) : (ulong)v;
            while (trim && decimals > 0 && u % 10 == 0) { u /= 10; decimals--; }
            int n = _digits.Length, count = 0;
            while (u != 0 || count <= decimals)
            {
                if (count == decimals && decimals > 0) _digits[--n] = (byte)'.';
                _digits[--n] = (byte)('0' + (int)(u % 10));
                u /= 10;
                count++;
            }
            if (minus) _digits[--n] = (byte)'-';
            int len = _digits.Length - n;
            Room(len);
            for (int i = 0; i < len; i++) Bytes[Length + i] = _digits[n + i];
            Length += len;
        }
    }
}
