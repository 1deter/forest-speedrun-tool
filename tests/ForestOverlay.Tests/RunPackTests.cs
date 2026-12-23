using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-1230: a packed run unfolds to the same bytes, whatever is in it, and a damaged one is refused.
    public class RunPackTests
    {
        private static byte[] B(string s) { return Encoding.UTF8.GetBytes(s); }

        private static byte[] RoundTrip(byte[] text)
        {
            byte[] packed = RunPack.Packed(text);
            Assert.True(RunPack.Is(packed));
            Assert.Equal(text, RunPack.Unpack(packed, Math.Max(1, text.Length)));
            return packed;
        }

        /// A run as the recorder writes one: a walk, its state, an actor.
        private static string Run(int seconds)
        {
            StringBuilder sb = new StringBuilder("anchor|deter/route.x\nrecorded|2026-12-22T11:00:00.0000000Z\nduration|" + seconds + ".000\nroute|ab12\nchannels|Health|Stamina|Energy\n");
            Random r = new Random(5);
            CultureInfo ci = CultureInfo.InvariantCulture;
            for (int i = 0; i < seconds * 30; i++)
                sb.Append(string.Format(ci, "s|{0:F3}|{1:F3}|{2:F3}|{3:F3}|{4:F3}\n", i / 30.0, 300 + i * 0.12 + r.NextDouble() * 0.01, 104.25, -848 + Math.Sin(i * 0.02) * 9, 3.6));
            for (int i = 0; i < seconds * 5; i++) sb.Append(string.Format(ci, "v|{0:F3}|100.000|{1:F3}|89.200\n", i / 5.0, 100 - i * 0.1));
            for (int i = 0; i < seconds * 8; i++)
                sb.Append(string.Format(ci, "xk|{0}|{1:F3}|0|{2}|{3:F3}|0.6275|1.000|0.000\nxf|{0}|{1:F3}|2={4:F3}:41.238|9={5:F3}:-2438.990\n",
                                        i % 3, i / 8.0, i % 7 < 4 ? 1087174470 : -178524345, r.NextDouble(), r.NextDouble() * 3, r.NextDouble() * 360));
            return sb.ToString();
        }

        [Fact]
        public void ARunComesBackByteForByteAndSmall()
        {
            byte[] text = B(Run(60));
            byte[] packed = RoundTrip(text);
            Assert.True(packed.Length * 8 < text.Length, packed.Length + " of " + text.Length);
        }

        [Theory]
        [InlineData("")]
        [InlineData("\n")]
        [InlineData("|")]
        [InlineData("a")]
        [InlineData("s|1.0|1.00|1|01|-0|-0.0|-0.5|0.5|1.|.5|1.2.3|--1|1e5|+3|NaN\n")]
        [InlineData("s|9999999|10000000|-9999999|999999999999999|0.0000001|0.123456|-0.123456|123456789012345678\n")]
        [InlineData("s|1.000\r\ns|1.033\r\n\r\ns|1.067")]
        [InlineData("\uFEFFanchor|caf\u00e9 \u65e5\u672c=:|::==\n\n\ni|0.000|Stick:5|a:b:c:7\nmarks|1:2:x|3:4:y\n")]
        [InlineData("x|5\nx|a\nx|5\nx|5.0\nx|a\nx|a\nx|b\nx|a\nx|b\n")]
        public void OddTextComesBackByteForByte(string text) { RoundTrip(B(text)); }

        [Fact]
        public void AnyBytesComeBack()
        {
            Random r = new Random(7);
            const string some = "0123456789.-|=:\nas";
            for (int n = 0; n < 400; n++)
            {
                byte[] b = new byte[r.Next(0, 600)];
                if (n % 4 == 0) r.NextBytes(b);
                else for (int i = 0; i < b.Length; i++) b[i] = (byte)some[r.Next(some.Length)];
                RoundTrip(b);
            }
            byte[] same = new byte[300000];
            RoundTrip(same);
        }

        [Fact]
        public void ADamagedOneIsRefusedAndNothingElseHappens()
        {
            byte[] text = B(Run(4)), packed = RunPack.Packed(text);
            Random r = new Random(3);
            int right = 0;
            for (int n = 0; n < 400; n++)
            {
                byte[] bad = (byte[])packed.Clone();
                if (n % 3 == 0) Array.Resize(ref bad, r.Next(0, packed.Length - 8));
                else { int at = r.Next(8, packed.Length - 6); bad[at] = (byte)(bad[at] ^ (1 << r.Next(8))); }
                // Refused, or (the odd bit nothing depends on) read right all the same: never a wrong text.
                try { Assert.Equal(text, RunPack.Unpack(bad, RunPack.MaxText)); right++; }
                catch (FormatException) { }
            }
            Assert.InRange(right, 0, 20);
            Assert.Throws<FormatException>(delegate { RunPack.Unpack(B("s|0.000|1|2|3|4\n"), 100); });
        }

        /// Texts that would have the model remember without end: it stops, and they still come back.
        [Fact]
        public void ATextMadeToUseUpMemoryDoesNot()
        {
            StringBuilder kinds = new StringBuilder(), names = new StringBuilder(), words = new StringBuilder();
            for (int i = 0; i < 60000; i++) kinds.Append('k').Append(i.ToString("x")).Append('\n');
            for (int i = 0; i < 60000; i++) names.Append("n|q").Append(i.ToString("x")).Append("=1\n");
            for (int i = 0; i < 150000; i++) words.Append("w|a|b|z").Append(i.ToString("x")).Append('\n');
            foreach (StringBuilder sb in new[] { kinds, names, words })
            {
                byte[] text = B(sb.ToString()), packed = RunPack.Packed(text);
                long before = GC.GetAllocatedBytesForCurrentThread();
                Assert.Equal(text, RunPack.Unpack(packed, text.Length));
                Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 80L << 20);
            }
        }

        /// Codes that are no packed text end in an error, soon: none may stand still or run on for its length's sake.
        [Fact]
        public void MadeUpCodeEndsSoon()
        {
            Random r = new Random(21);
            System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew();
            for (int n = 0; n < 300; n++)
            {
                byte[] bad = RunPack.Packed(new byte[1]);
                Array.Resize(ref bad, 3000);
                r.NextBytes(bad);
                if (n % 3 == 0) for (int i = 16; i < bad.Length; i++) bad[i] = (byte)(n % 2 == 0 ? 0xFF : 0);
                Buffer.BlockCopy(RunPack.Packed(new byte[1]), 0, bad, 0, 8);
                bad[8] = bad[9] = 0xFF; bad[10] = 7; bad[11] = 0;   // says half a MB
                Assert.Throws<FormatException>(delegate { RunPack.Unpack(bad, RunPack.MaxText); });
            }
            Assert.InRange(w.Elapsed.TotalSeconds, 0, 20);
        }

        [Fact]
        public void ALongerTextThanAllowedIsRefusedUnread()
        {
            byte[] packed = RunPack.Packed(new byte[5000]);
            Assert.Equal(5000, RunPack.TextLength(packed));
            Assert.Throws<FormatException>(delegate { RunPack.Unpack(packed, 4999); });
        }

        [Fact]
        public void WorkedOnInStepsItIsTheSame()
        {
            // With a long line no step may do in one go (a start state's data).
            StringBuilder sb = new StringBuilder(Run(10)).Append("data = ");
            Random r = new Random(9);
            for (int i = 0; i < 200000; i++) sb.Append((char)('A' + r.Next(26)));
            sb.Append("\nend|1\n");
            byte[] text = B(sb.ToString());
            RunPack p = RunPack.Packing(text);
            int steps = 1;
            while (!p.Go(0.2)) steps++;
            Assert.True(steps > 5, steps + " steps");
            Assert.Equal(RunPack.Packed(text), p.Result);
            RunPack u = RunPack.Unpacking(p.Result, text.Length);
            while (!u.Go(0.2)) { }
            Assert.Null(u.Error);
            Assert.Equal(text, u.Result);
        }

        [Theory]
        [InlineData(511)]
        [InlineData(512)]
        [InlineData(513)]
        [InlineData(1024)]
        [InlineData(5000)]
        public void ALongAtomIsCutAndJoined(int n)
        {
            RoundTrip(B(new string('9', n)));
            RoundTrip(B("a|" + new string('q', n) + "|b\na|" + new string('q', n) + "|b\na|c"));
        }

        [Fact]
        public void TheHeadIsReadWithoutTheRest()
        {
            byte[] packed = RunPack.Packed(B(Run(30)));
            string head = Encoding.UTF8.GetString(RunPack.Head(packed, 100));
            Assert.InRange(head.Length, 100, 200);
            Assert.StartsWith("anchor|deter/route.x\n", head);
            Assert.Equal("a|1\n", Encoding.UTF8.GetString(RunPack.Head(RunPack.Packed(B("a|1\n")), 100)));
        }

        /// A file packed by the first version must read back for good: when this fails the model was
        /// changed without a new version (RunPack's header comment).
        [Fact]
        public void TheFirstVersionsFilesStillRead()
        {
            const string text = "anchor|x\ns|0.000|315.000|104.000|-848.000|0.000\ns|0.033|315.120|104.000|-848.010|3.600\ni|0.000|Stick:5\nxk|0|1.288|0|1087174470|0.558|0.6275|1.000|0.000\n";
            byte[] kept = Convert.FromBase64String("Rk9SVU5QSwGYAAAA6TrDBgDBy63MbQ3uQYJiB8ydTeYQ4ZVr0lv8rG+ZZ6XWPy9D0AD6Ub2EGP9tl/KudRd3wIi2Wmr2KL5AdZT9UvFFeJ3CI0KytiwKEpYYVFoQZmuTEwnW0kspEXbHvu8QAA==");
            Assert.Equal(text, Encoding.UTF8.GetString(RunPack.Unpack(kept, 1000)));
            Assert.Equal(kept, RunPack.Packed(B(text)));
        }

        [Fact]
        public void NumbersReadAsTheFrameworkReadsThem()
        {
            Random r = new Random(11);
            List<string> all = new List<string> { "", "-", ".", "-.", "1.", "-1.", ".5", "1..2", "1.2.3", " 1.5", "1e3", "NaN", "abc", "-0.000", "16777217", "16777217.0", "9999999999999", "0.1234567", null };
            for (int i = 0; i < 200000; i++)
            {
                int dec = r.Next(0, 7);
                all.Add(((r.NextDouble() - 0.5) * Math.Pow(10, r.Next(1, 8))).ToString("F" + dec, CultureInfo.InvariantCulture));
            }
            foreach (string s in all)
            {
                float want;
                float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out want);
                Assert.True(want.Equals(AttemptFormat.P(s)), s + ": " + AttemptFormat.P(s).ToString("R") + ", not " + want.ToString("R"));
            }
        }

        [Fact]
        public void SavedRunsGoInBundlesByNumberAndSize()
        {
            string[] texts = { new string('a', 60), new string('b', 30), new string('c', 20), new string('d', 500), "e" };
            Assert.Equal(2, SiteProtocol.BundleCount(texts, 0, 20, 100));
            Assert.Equal(1, SiteProtocol.BundleCount(texts, 2, 20, 100));
            Assert.Equal(1, SiteProtocol.BundleCount(texts, 3, 20, 100));   // too long alone still goes
            Assert.Equal(1, SiteProtocol.BundleCount(texts, 4, 20, 100));
            Assert.Equal(3, SiteProtocol.BundleCount(texts, 0, 3, 100000));
        }
    }
}
