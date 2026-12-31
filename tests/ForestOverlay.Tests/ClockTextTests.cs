using System;
using System.Globalization;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The HUD's running clock is built in one go now (fewer strings while a
    // run is on): it must read as the old formatter did - mm:ss.mmm and a
    // signed two-decimal delta - and the split names that fill the table
    // are the same string every time, not a new one per refresh.
    public class ClockTextTests
    {
        private static string Old(float seconds)
        {
            int m = (int)(seconds / 60f);
            float s = seconds - m * 60f;
            return m.ToString("00") + ":" + s.ToString("00.000");
        }

        private static double Seconds(string text)
        {
            string sep = NumberFormatInfo.CurrentInfo.NumberDecimalSeparator;
            int colon = text.IndexOf(':');
            Assert.True(colon > 0, text);
            double m = double.Parse(text.Substring(0, colon), CultureInfo.InvariantCulture);
            double s = double.Parse(text.Substring(colon + 1).Replace(sep, "."), CultureInfo.InvariantCulture);
            return m * 60.0 + s;
        }

        [Fact]
        public void ExactValuesReadLikeTheOldFormat()
        {
            float[] values = { 0f, 0.5f, 1f, 12.5f, 59.25f, 65.25f, 600f, 3599.5f, 3600f, 7322.25f };
            foreach (float v in values) Assert.Equal(Old(v), ClockText.Clock(v));
        }

        [Fact]
        public void EveryValueIsWithinAMillisecondOfTheOldFormat()
        {
            Random r = new Random(7);
            for (int i = 0; i < 5000; i++)
            {
                float v = (float)(r.NextDouble() * (i % 3 == 0 ? 5000.0 : 200.0));
                string text = ClockText.Clock(v);
                Assert.Matches(@"^\d\d+:\d\d\.\d\d\d$", text.Replace(NumberFormatInfo.CurrentInfo.NumberDecimalSeparator, "."));
                Assert.InRange(Math.Abs(Seconds(text) - Seconds(Old(v))), 0.0, 0.00101);
            }
        }

        // T-0946: parallel test classes once shared one static buffer and
        // read each other's digits (57 s off in a tag build). Each thread
        // now writes its own; four threads at once must each read back
        // exactly what one thread alone makes.
        [Fact]
        public void ParallelCallersNeverSeeEachOthersDigits()
        {
            const int threads = 4, calls = 20000;
            string[] failure = new string[threads];
            System.Threading.Thread[] workers = new System.Threading.Thread[threads];
            using (System.Threading.Barrier start = new System.Threading.Barrier(threads))
            {
                for (int k = 0; k < threads; k++)
                {
                    int id = k;
                    workers[k] = new System.Threading.Thread(() =>
                    {
                        float v = 100f * (id + 1) + 0.125f;   // a different clock per thread
                        float d = -(id + 1) - 0.25f;
                        string clock = Old(v), signed = ClockText.Signed(d);
                        start.SignalAndWait();
                        for (int i = 0; i < calls && failure[id] == null; i++)
                        {
                            string c = ClockText.Clock(v), s = ClockText.Signed(d);
                            if (c != clock) failure[id] = c + " for " + clock;
                            else if (s != signed) failure[id] = s + " for " + signed;
                        }
                    });
                    workers[k].Start();
                }
                foreach (System.Threading.Thread w in workers) w.Join();
            }
            for (int k = 0; k < threads; k++) Assert.True(failure[k] == null, "thread " + k + ": " + failure[k]);
        }

        // A time a hair under a whole minute rounds into the next one.
        [Theory]
        [InlineData(59.9999f, "01:00.000")]
        [InlineData(119.99996f, "02:00.000")]
        [InlineData(3599.9998f, "60:00.000")]
        public void NeverSixtySeconds(float seconds, string read)
        {
            string sep = NumberFormatInfo.CurrentInfo.NumberDecimalSeparator;
            Assert.Equal(read.Replace(".", sep), ClockText.Clock(seconds));
        }

        [Fact]
        public void DeltaIsSignedWithTwoDecimals()
        {
            // Its own value since T-0336: nothing is appended to the clock.
            string sep = NumberFormatInfo.CurrentInfo.NumberDecimalSeparator;
            Assert.Equal("+1" + sep + "25", ClockText.Signed(1.25f));
            Assert.Equal("-0" + sep + "45", ClockText.Signed(-0.45f));
            Assert.Equal("+0" + sep + "00", ClockText.Signed(0f));
            Assert.Equal("+12" + sep + "30", ClockText.Signed(12.3f));
            Assert.Equal("-75" + sep + "50", ClockText.Signed(-75.5f));
        }

        [Fact]
        public void StrangeValuesFallBackInsteadOfBreaking()
        {
            Assert.Equal(Old(-1f), ClockText.Clock(-1f));
            Assert.Equal(Old(float.NaN), ClockText.Clock(float.NaN));
            Assert.NotNull(ClockText.Signed(float.NaN));
        }

        [Fact]
        public void UnnamedCheckpointsKeepTheirText()
        {
            Segment s = new Segment();
            s.Checkpoints.Add(new Trigger());
            s.Checkpoints.Add(new Trigger());
            Assert.Equal("Checkpoint 1", s.SplitName(0));
            Assert.Equal("Checkpoint 2", s.SplitName(1));
            Assert.Equal("End", s.SplitName(2));
            Assert.Same(s.SplitName(0), s.SplitName(0));
            Segment many = new Segment();
            for (int i = 0; i < 100; i++) many.Checkpoints.Add(new Trigger());
            Assert.Equal("Checkpoint 100", many.SplitName(99));
        }
    }
}
