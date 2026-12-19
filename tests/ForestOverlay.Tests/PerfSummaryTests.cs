using System;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0953: the performance summary's lines, histograms and where they ride.
    public class PerfSummaryTests
    {
        private static PerfSummary Sample()
        {
            PerfSummary s = new PerfSummary();
            s.HitchMs = 25f;
            s.HasSys = true;
            s.Cpu = "AMD Ryzen|7 7800X3D"; s.Threads = 16; s.RamMb = 32768; s.Gpu = "RTX 4070"; s.VramMb = 12000;
            s.GfxApi = "Direct3D11"; s.Width = 2560; s.Height = 1440; s.Fullscreen = true; s.Vsync = 0; s.FpsCap = 144; s.Quality = "High";
            s.Settings.Add(new System.Collections.Generic.KeyValuePair<string, string>("LimitCores", "False"));
            s.Settings.Add(new System.Collections.Generic.KeyValuePair<string, string>("shadows", "a=b"));
            PerfStat a = new PerfStat(); a.Name = "surface"; a.Hist = new int[PerfSummary.HistBuckets];
            a.Hist[8] = 100; a.Hist[16] = 800; a.Hist[40] = 3; a.Hist[100] = 1;
            a.Frames = 904; a.TotalMs = 15000.5; a.Worst = 250.2f; a.Over = 4;
            PerfSummary.Finish(a);
            s.Areas.Add(a);
            PerfStat sp = new PerfStat(); sp.Name = "0"; sp.Frames = 10; sp.TotalMs = 170; sp.P50 = 17; sp.P99 = 20; sp.Worst = 21; sp.Over = 0;
            s.Splits.Add(sp);
            PerfHitch h = new PerfHitch(); h.RunMs = 12345; h.LengthMs = 250.2f; h.Area = "surface"; h.X = 1.5f; h.Y = -2f; h.Z = 300f; h.Cause = "gc+scene-load";
            s.Hitches.Add(h);
            PerfLoad l = new PerfLoad(); l.Kind = "newgame"; l.RunMs = 9000; l.LengthMs = 4100.4f;
            s.Loads.Add(l);
            s.HasGc = true; s.GcCount = 7; s.GcPauseMs = 311.5; s.HeapStartKb = 1000; s.HeapEndKb = 2000;
            return s;
        }

        [Fact]
        public void WriteThenParseKeepsEverything()
        {
            PerfSummary s = Sample();
            string text = s.Write();
            Assert.StartsWith("perf|1|25.0\n", text);
            Assert.DoesNotContain("\r", text);
            PerfSummary b = PerfSummary.Parse(text);
            Assert.NotNull(b);
            Assert.Equal(25f, b.HitchMs);
            Assert.True(b.HasSys);
            Assert.Equal("AMD Ryzen 7 7800X3D", b.Cpu);   // the | was cleaned
            Assert.Equal(16, b.Threads); Assert.Equal(2560, b.Width); Assert.Equal(1440, b.Height);
            Assert.True(b.Fullscreen); Assert.Equal(144, b.FpsCap); Assert.Equal("High", b.Quality);
            Assert.Equal(2, b.Settings.Count);
            Assert.Equal("LimitCores", b.Settings[0].Key); Assert.Equal("False", b.Settings[0].Value);
            Assert.Equal("a=b", b.Settings[1].Value);   // the value keeps its '='
            Assert.Single(b.Areas);
            Assert.Equal(904, b.Areas[0].Frames);
            Assert.Equal(s.Areas[0].P50, b.Areas[0].P50);
            Assert.Equal(s.Areas[0].Hist, b.Areas[0].Hist);
            Assert.Single(b.Splits); Assert.Equal(20f, b.Splits[0].P99);
            Assert.Single(b.Hitches);
            Assert.Equal(12345, b.Hitches[0].RunMs); Assert.Equal("gc+scene-load", b.Hitches[0].Cause); Assert.Equal(-2f, b.Hitches[0].Y);
            Assert.Equal("newgame", b.Loads[0].Kind); Assert.Equal(9000, b.Loads[0].RunMs);
            Assert.True(b.HasGc); Assert.Equal(7, b.GcCount); Assert.Equal(2000, b.HeapEndKb);
            Assert.Equal(text, b.Write());   // write is stable
        }

        [Fact]
        public void HistogramPercentilesAndThresholdRecount()
        {
            int[] h = new int[PerfSummary.HistBuckets];
            h[16] = 98; h[40] = 1; h[100] = 1;   // 100 frames
            Assert.Equal(17f, PerfSummary.Percentile(h, 100, 0.5, 300f));    // upper edge of 16 ms
            Assert.Equal(17f, PerfSummary.Percentile(h, 100, 0.98, 300f));
            Assert.Equal(41f, PerfSummary.Percentile(h, 100, 0.99, 300f));
            Assert.Equal(300f, PerfSummary.Percentile(h, 100, 1.0, 300f));   // the overflow bucket: the worst
            Assert.Equal(16.3f, PerfSummary.Percentile(h, 100, 0.5, 16.3f)); // never past the worst
            Assert.Equal(2, PerfSummary.OverFromHist(h, 25f));
            Assert.Equal(100, PerfSummary.OverFromHist(h, 10f));
            Assert.Equal(1, PerfSummary.OverFromHist(h, 99f));
            Assert.Equal(0f, PerfSummary.Percentile(h, 0, 0.5, 1f));
        }

        [Fact]
        public void HistTextIsCompactAndRoundTrips()
        {
            int[] h = new int[PerfSummary.HistBuckets];
            h[0] = 5; h[3] = 2; h[4] = 7; h[100] = 1;
            string t = PerfSummary.HistText(h);
            Assert.StartsWith("5,z2,2,7,z95,1", t);
            Assert.Equal(h, PerfSummary.ParseHist(t));
            Assert.Equal("", PerfSummary.HistText(new int[PerfSummary.HistBuckets]));
            Assert.Null(PerfSummary.ParseHist("x,1"));
        }

        [Fact]
        public void HitchesPastTheCapAreCountedNotListed()
        {
            PerfSummary s = new PerfSummary();
            for (int i = 0; i < PerfSummary.HitchCap + 30; i++)
            {
                PerfHitch h = new PerfHitch(); h.RunMs = i; h.LengthMs = 30f; h.Area = "surface";
                s.Hitches.Add(h);
            }
            s.Lost = 5;
            PerfSummary b = PerfSummary.Parse(s.Write());
            Assert.Equal(PerfSummary.HitchCap, b.Hitches.Count);
            Assert.Equal(35, b.Lost);
        }

        [Fact]
        public void StripLeavesTheTextWithoutPerfLinesAndOtherTextAlone()
        {
            string withPerf = "anchor|x\r\ns|0|1|2|3|4\r\n" + Sample().Write().Replace("\n", "\r\n");
            string stripped = PerfSummary.Strip(withPerf);
            Assert.Equal("anchor|x\r\ns|0|1|2|3|4\r\n", stripped);
            Assert.False(PerfSummary.Has(stripped));
            Assert.True(PerfSummary.Has(withPerf));
            string plain = "anchor|x\ns|0|1|2|3|4\n";
            Assert.Same(plain, PerfSummary.Strip(plain));
            Assert.Null(PerfSummary.Parse(plain));
        }

        [Fact]
        public void ParseSkipsShortLinesAndUnknownPerfLines()
        {
            PerfSummary b = PerfSummary.Parse("perf|1|50\nperf.area|surface|1\nperf.future|1|2\nperf.hitch|1|2\nperf.load|load|5|6\n");
            Assert.NotNull(b);
            Assert.Equal(50f, b.HitchMs);
            Assert.Empty(b.Areas); Assert.Empty(b.Hitches);
            Assert.Single(b.Loads);
        }

        private static Attempt AttemptWith(PerfSummary perf)
        {
            Attempt a = new Attempt();
            a.AnchorLabel = "x"; a.RecordedUtc = new DateTime(2026, 12, 19, 10, 0, 0, DateTimeKind.Utc); a.Duration = 12f;
            RunSample s; s.T = 0f; s.P = new Vector3(1, 2, 3); s.Speed = 1f;
            a.Samples.Add(s);
            a.Perf = perf;
            return a;
        }

        [Fact]
        public void AttemptTextRoundTripsThePerfSummaryAndOldTextStillParses()
        {
            string text = AttemptFormat.Write(AttemptWith(Sample()));
            Attempt back = AttemptFormat.Parse(text.Split('\n'));
            Assert.NotNull(back);
            Assert.NotNull(back.Perf);
            Assert.Single(back.Perf.Hitches);
            Assert.Equal("surface", back.Perf.Areas[0].Name);
            // written only when there is a summary
            string none = AttemptFormat.Write(AttemptWith(null));
            Assert.DoesNotContain("perf", none);
            Assert.Null(AttemptFormat.Parse(none.Split('\n')).Perf);
            // a reader that knows the run without the lines (consent off)
            Attempt stripped = AttemptFormat.Parse(PerfSummary.Strip(text).Split('\n'));
            Assert.Null(stripped.Perf);
            Assert.Equal(12f, stripped.Duration);
            // and the runner line still goes in front of the samples with perf at the end
            string named = AttemptFormat.WithRunner(text, "r-1", "Me");
            Assert.Equal("r-1", AttemptFormat.Parse(named.Split('\n')).RunnerId);
            Assert.NotNull(AttemptFormat.Parse(named.Split('\n')).Perf);
        }

        [Fact]
        public void AttemptLogCarriesThePerfSectionAfterTheReportOutsideTheChain()
        {
            AttemptChain c = new AttemptChain();
            c.Header("a-0123456789abcdef", "r-00000000000000aa", "R", "0.24.1", "Any%", "-", "-", "s", DateTime.UtcNow);
            c.Step(1000, -1, true, 1f, 2f, 3f);
            c.End(2000, "finished", 900);
            string perf = Sample().Write();
            string log = AttemptChain.WithReport(c.Text, "report line\n", perf);
            AttemptChain.Replay r = AttemptChain.Read(log);
            Assert.Null(r.Error);
            Assert.Equal("report line", r.Report);
            Assert.Equal(perf.TrimEnd('\n'), r.Perf);
            Assert.NotNull(PerfSummary.Parse(r.Perf));
            // not folded: the head is the same without it
            AttemptChain.Replay plain = AttemptChain.Read(AttemptChain.WithReport(c.Text, "report line\n"));
            Assert.Equal(plain.FinalHead, r.FinalHead);
            Assert.Equal("", plain.Perf);
            // a report with no trailing newline still gets its marker on its own line
            Assert.Equal("x", AttemptChain.Read(AttemptChain.WithReport(c.Text, "x", perf)).Report);
            // the local file's stream writes the same text
            Assert.Equal(c.Text + "[report]\nr\n[perf]\nP", AttemptChain.WithReport(c.Text, "r\n", "P"));
        }
    }
}
