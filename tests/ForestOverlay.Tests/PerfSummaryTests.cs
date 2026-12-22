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
            s.HitchRatio = 2.5f; s.HitchMinMs = 4f;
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
            PerfHitch h = new PerfHitch(); h.RunMs = 12345; h.LengthMs = 250.2f; h.MedianMs = 16.5f; h.Area = "surface"; h.X = 1.5f; h.Y = -2f; h.Z = 300f; h.Cause = "gc+scene-load";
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
            Assert.StartsWith("perf|1|2.5|4.0\n", text);
            Assert.Contains("\nperf.hitch|12345|250.2|16.5|surface|1.5|-2.0|300.0|gc+scene-load\n", text);
            Assert.DoesNotContain("\r", text);
            PerfSummary b = PerfSummary.Parse(text);
            Assert.NotNull(b);
            Assert.Equal(2.5f, b.HitchRatio); Assert.Equal(4f, b.HitchMinMs); Assert.Equal(16.5f, b.Hitches[0].MedianMs);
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
            PerfSummary b = PerfSummary.Parse("perf|1|3|5\nperf.area|surface|1\nperf.future|1|2\nperf.hitch|1|2|3\nperf.load|load|5|6\n");
            Assert.NotNull(b);
            Assert.Equal(3f, b.HitchRatio); Assert.Equal(5f, b.HitchMinMs);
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
    
        private static PerfFrame Fr(float dt, int area = PerfSampler.AreaSurface, int causes = 0, bool load = false, int gc = 0)
        {
            PerfFrame f = new PerfFrame();
            f.DtMs = dt; f.Area = area; f.Causes = causes; f.InLoad = load; f.GcCount = gc; f.X = 1f; f.Y = 2f; f.Z = 3f;
            return f;
        }

        [Fact]
        public void SamplerCountsByAreaAndSplitAndKeepsHitchesWithTheirCause()
        {
            PerfSampler s = new PerfSampler();
            s.Begin(3, 2.5f, 4f, 1000, 0);
            PerfFrame f;
            for (int i = 0; i < 98; i++) { f = Fr(16.4f); s.Frame(ref f); }
            s.SetSplit(1);
            f = Fr(80f, PerfSampler.AreaCave + 2, PerfSampler.CauseSceneLoad | PerfSampler.CauseGc, false, 1); s.Frame(ref f);
            f = Fr(50f, PerfSampler.AreaCave + 2, 0, false, 1); s.Frame(ref f);
            PerfSummary r = s.Snapshot(2000, 1);
            Assert.Equal(2, r.Areas.Count);
            Assert.Equal("surface", r.Areas[0].Name);
            Assert.Equal(98, r.Areas[0].Frames);
            Assert.Equal(16.4f, r.Areas[0].P50, 2);   // the bucket edge (17) is capped at the worst frame
            Assert.Equal("cave03", r.Areas[1].Name);
            Assert.Equal(2, r.Areas[1].Over);
            Assert.Equal(80f, r.Areas[1].Worst);
            Assert.Equal(2, r.Splits.Count);
            Assert.Equal("1", r.Splits[1].Name);
            Assert.Equal(2, r.Hitches.Count);
            Assert.Equal("scene-load+gc", r.Hitches[0].Cause);
            Assert.Equal("cave03", r.Hitches[0].Area);
            Assert.InRange(r.Hitches[0].RunMs, 1680L, 1690L);
            Assert.Equal("", r.Hitches[1].Cause);
            Assert.Equal(1, r.GcCount);
            Assert.Equal(80.0, r.GcPauseMs, 3);
            Assert.Equal(1000, r.HeapStartKb); Assert.Equal(2000, r.HeapEndKb);
            // the same threshold counted again from the histogram
            Assert.Equal(r.Areas[1].Over, PerfSummary.OverFromHist(r.Areas[1].Hist, 25f));
        }

        // a steady stretch of `n` frames of `ms`, then one frame of `len`
        private static void Run(PerfSampler s, int n, float ms, float len)
        {
            PerfFrame f = Fr(ms);
            for (int i = 0; i < n; i++) s.Frame(ref f);
            f = Fr(len); s.Frame(ref f);
        }

        [Fact]
        public void HitchIsRelativeToTheMachinesMedian()
        {
            // steady 3 ms, then 12 ms: a hitch (over 7.5 ms and 4 ms above)
            PerfSampler s = new PerfSampler();
            s.Begin(1, 2.5f, 4f, 0, 0);
            Run(s, 400, 3f, 12f);
            PerfSummary r = s.Snapshot(0, 0);
            Assert.Single(r.Hitches);
            Assert.Equal(12f, r.Hitches[0].LengthMs);
            Assert.Equal(3f, r.Hitches[0].MedianMs, 1);
            Assert.Equal(1, r.Areas[0].Over);
            // steady 16 ms, then 30 ms: under 2.5x (40 ms)
            s.Begin(1, 2.5f, 4f, 0, 0);
            Run(s, 150, 16f, 30f);
            Assert.Empty(s.Snapshot(0, 0).Hitches);
            // a 1 ms median and a 5 ms frame: over 2.5x but not 4 ms above
            s.Begin(1, 2.5f, 4f, 0, 0);
            Run(s, 800, 1f, 5f);
            Assert.Empty(s.Snapshot(0, 0).Hitches);
            // and a 6 ms one is
            Run(s, 0, 1f, 6f);
            Assert.Single(s.Snapshot(0, 0).Hitches);
            // nothing is called before the window has warmed up
            s.Begin(1, 2.5f, 4f, 0, 0);
            Run(s, 10, 3f, 50f);
            Assert.Empty(s.Snapshot(0, 0).Hitches);
        }

        [Fact]
        public void TheMedianFollowsTheWindowNotTheWholeRun()
        {
            PerfSampler s = new PerfSampler();
            s.Begin(1, 2.5f, 4f, 0, 0);
            Run(s, 300, 16f, 16f);       // 5 s of 16 ms: the old frames have left the window
            Run(s, 3000, 3f, 3f);        // 9 s of 3 ms
            Run(s, 0, 3f, 12f);
            PerfSummary r = s.Snapshot(0, 0);
            Assert.Equal(12f, r.Hitches[r.Hitches.Count - 1].LengthMs);
            Assert.Equal(3f, r.Hitches[r.Hitches.Count - 1].MedianMs, 1);
        }

        [Fact]
        public void AStreamOfSmallHitchesPastTheCapSurvivesAsOneBurst()
        {
            PerfSampler s = new PerfSampler();
            s.Begin(1, 2.5f, 4f, 0, 0);
            Run(s, 100, 16f, 16f);   // warm up
            for (int i = 0; i < 2000; i++) Run(s, 10, 16f, 50f);   // a hitch every 210 ms: one stream
            PerfSummary r = s.Snapshot(0, 0);
            Assert.Equal(PerfSummary.HitchCap, r.Hitches.Count);
            Assert.Equal(0, r.Lost);
            Assert.Equal(2000, r.Areas[0].Over);
            Assert.Single(r.Bursts);
            PerfBurst b = r.Bursts[0];
            Assert.Equal(1500, b.Count);
            Assert.Equal(1500 * 50.0, b.TotalMs, 1);
            Assert.Equal(50f, b.WorstMs);
            Assert.Equal(1499 * 210.0 + 50.0, b.SpanMs, 0);
            Assert.Equal(r.Hitches[PerfSummary.HitchCap - 1].RunMs + 210L, b.StartMs);
            Assert.Equal("surface", b.Area);
            Assert.Equal(1f, b.X);
        }

        [Fact]
        public void HitchesPastTheCapSplitIntoBurstsByTheGapAndKeepTheWorstAndCauses()
        {
            PerfSampler s = new PerfSampler();
            s.Begin(1, 2.5f, 4f, 0, 0);
            Run(s, 100, 16f, 16f);
            for (int i = 0; i < PerfSummary.HitchCap; i++) Run(s, 10, 16f, 50f);
            PerfFrame f;
            Run(s, 100, 16f, 60f);            // 1.6 s quiet: a new burst, 60 ms
            f = Fr(200f, PerfSampler.AreaSurface, PerfSampler.CauseGc); s.Frame(ref f);   // right after: same burst
            Run(s, 100, 16f, 55f);            // 1.6 s quiet: another
            PerfSummary r = s.Snapshot(0, 0);
            Assert.Equal(2, r.Bursts.Count);
            Assert.Equal(2, r.Bursts[0].Count);
            Assert.Equal(200f, r.Bursts[0].WorstMs);
            Assert.Equal("gc", r.Bursts[0].Cause);
            Assert.Equal(1, r.Bursts[1].Count);
            Assert.Equal(55f, r.Bursts[1].SpanMs);
            Assert.True(r.Bursts[1].StartMs > r.Bursts[0].StartMs + r.Bursts[0].SpanMs);
        }

        [Fact]
        public void BurstsRoundTripAndPastTheBurstCapTheLastTakesTheRest()
        {
            PerfSummary s = new PerfSummary();
            PerfBurst b = new PerfBurst();
            b.StartMs = 12345; b.SpanMs = 4000.5f; b.Count = 80; b.TotalMs = 1500.2f; b.WorstMs = 90f; b.Area = "cave03";
            b.X = 1.5f; b.Y = -2f; b.Z = 30f; b.Cause = "gc+load";
            s.Bursts.Add(b);
            Assert.Contains("perf.burst|12345|4000.5|80|1500.2|90.0|cave03|1.5|-2.0|30.0|gc+load\n", s.Write());
            PerfSummary r = PerfSummary.Parse("perf|1|2.5|4\n" + s.Write());
            Assert.Single(r.Bursts);
            Assert.Equal(12345L, r.Bursts[0].StartMs); Assert.Equal(80, r.Bursts[0].Count);
            Assert.Equal(4000.5f, r.Bursts[0].SpanMs); Assert.Equal("gc+load", r.Bursts[0].Cause);
            Assert.Equal(-2f, r.Bursts[0].Y);
            Assert.True(PerfSummary.IsPerfLine("perf.burst|1"));
            Assert.Equal("keep\n", PerfSummary.Strip("keep\nperf|1|2.5|4\n" + s.Write()));

            // 296 streams over a second apart: the cap holds, the leftover 40 are only tallied, none is lost
            PerfSampler sm = new PerfSampler();
            sm.Begin(1, 2.5f, 4f, 0, 0);
            Run(sm, 100, 16f, 16f);
            for (int i = 0; i < PerfSummary.HitchCap; i++) Run(sm, 10, 16f, 50f);
            for (int i = 0; i < PerfSampler.MaxBursts + 40; i++) Run(sm, 100, 16f, 50f);
            PerfSummary o = sm.Snapshot(0, 0);
            Assert.Equal(PerfSampler.MaxBursts, o.Bursts.Count);
            int n = 0; foreach (PerfBurst x in o.Bursts) n += x.Count;
            Assert.Equal(PerfSampler.MaxBursts, n);
            Assert.Equal(40, o.OverflowCount);
            Assert.Equal(40 * 50.0, o.OverflowTotalMs, 1);
            Assert.Equal(50f, o.OverflowWorstMs);
            Assert.Equal(0, o.Lost);
        }

        [Fact]
        public void PastBothCapsTheLastAggregateSpanStaysHonestAndTheRestIsTallied()
        {
            PerfSampler s = new PerfSampler();
            s.Begin(1, 2.5f, 4f, 0, 0);
            Run(s, 100, 16f, 16f);
            for (int i = 0; i < PerfSummary.HitchCap; i++) Run(s, 10, 16f, 50f);
            for (int i = 0; i < PerfSampler.MaxBursts; i++) Run(s, 100, 16f, 50f);   // 256 aggregates
            for (int i = 0; i < 5; i++) Run(s, 10, 16f, 50f);                             // join the 256th: a short stream
            for (int i = 0; i < 300; i++) Run(s, 100, 16f, 80f);                          // far apart, past the cap
            for (int i = 0; i < 10; i++) Run(s, 10, 16f, 50f);                            // a stream right after: still overflow
            PerfSummary r = s.Snapshot(0, 0);
            Assert.Equal(PerfSampler.MaxBursts, r.Bursts.Count);
            PerfBurst last = r.Bursts[PerfSampler.MaxBursts - 1];
            Assert.Equal(6, last.Count);
            Assert.True(last.SpanMs < 1500f, "span " + last.SpanMs);   // never stretched over the later hitches
            Assert.Equal(310, r.OverflowCount);
            Assert.Equal(300 * 80.0 + 10 * 50.0, r.OverflowTotalMs, 1);
            Assert.Equal(80f, r.OverflowWorstMs);
            // and it travels
            PerfSummary back = PerfSummary.Parse("perf|1|2.5|4\n" + r.Write());
            Assert.Equal(310, back.OverflowCount);
            Assert.Equal(80f, back.OverflowWorstMs);
            Assert.Contains("perf.overflow|310|", r.Write());
        }

        [Fact]
        public void TheNoticeIsNeverDueWhileAClockRunsAndWaitsForTheTitleOrAReadySummary()
        {
            Assert.False(PerfSummary.NoticeDue(true, false, true, true, true));    // a clock runs
            Assert.False(PerfSummary.NoticeDue(true, true, false, true, true));    // told already
            Assert.False(PerfSummary.NoticeDue(false, false, false, true, true));  // not collecting
            Assert.False(PerfSummary.NoticeDue(true, false, false, false, false)); // in game, nothing to send
            Assert.True(PerfSummary.NoticeDue(true, false, false, true, false));   // the title screen
            Assert.True(PerfSummary.NoticeDue(true, false, false, false, true));   // a run ended, its summary waits
        }

        [Fact]
        public void SamplerTimesLoadsByTheKindTheFeedTold()
        {
            PerfSampler s = new PerfSampler();
            s.Begin(1, 2.5f, 4f, 0, 0);
            PerfFrame f = Fr(16f); s.Frame(ref f);
            f = Fr(500f, PerfSampler.AreaSurface, 0, true); f.LoadHint = PerfSampler.LoadRestart; s.Frame(ref f);
            f = Fr(500f, PerfSampler.AreaSurface, 0, true); f.LoadHint = PerfSampler.LoadRestart; s.Frame(ref f);
            f = Fr(16f, PerfSampler.AreaCave); s.Frame(ref f);   // out of the load, in a cave: still the load's
            f = Fr(300f, PerfSampler.AreaCave, 0, true); f.LoadHint = PerfSampler.LoadNewGame; s.Frame(ref f);
            f = Fr(16f, PerfSampler.AreaCave); s.Frame(ref f);
            f = Fr(200f, PerfSampler.AreaCave, 0, true); f.LoadHint = PerfSampler.LoadSave; s.Frame(ref f);
            f = Fr(16f, PerfSampler.AreaCave); s.Frame(ref f);
            f = Fr(100f, PerfSampler.AreaCave, 0, true); s.Frame(ref f);   // nothing told
            f = Fr(16f, PerfSampler.AreaCave); s.Frame(ref f);
            PerfSummary r = s.Snapshot(0, 0);
            Assert.Equal(4, r.Loads.Count);
            Assert.Equal("restart", r.Loads[0].Kind);
            Assert.Equal(1000f, r.Loads[0].LengthMs);
            Assert.Equal("newgame", r.Loads[1].Kind);
            Assert.Equal(300f, r.Loads[1].LengthMs);
            Assert.Equal("saveload", r.Loads[2].Kind);
            Assert.Equal("load", r.Loads[3].Kind);
        }

        [Fact]
        public void SamplerTimesACaveSwapUntilFramesSettleAndCallsTheEndgameOwnKind()
        {
            PerfSampler s = new PerfSampler();
            s.Begin(1, 2.5f, 4f, 0, 0);
            PerfFrame f;
            for (int i = 0; i < 100; i++) { f = Fr(16f); s.Frame(ref f); }
            // the crossing frame, two slow frames, a settled frame, a slow one again, then settled
            f = Fr(40f, PerfSampler.AreaCave); s.Frame(ref f);
            f = Fr(300f, PerfSampler.AreaCave); s.Frame(ref f);
            f = Fr(16f, PerfSampler.AreaCave); s.Frame(ref f);
            f = Fr(100f, PerfSampler.AreaCave); s.Frame(ref f);
            for (int i = 0; i < PerfSampler.SettleFrames; i++) { f = Fr(16f, PerfSampler.AreaCave); s.Frame(ref f); }
            for (int i = 0; i < 100; i++) { f = Fr(16f, PerfSampler.AreaEndgame); if (i == 0) f.DtMs = 50f; s.Frame(ref f); }
            PerfSummary r = s.Snapshot(0, 0);
            Assert.Equal(2, r.Loads.Count);
            Assert.Equal("cave", r.Loads[0].Kind);
            Assert.Equal(40f + 300f + 16f + 100f, r.Loads[0].LengthMs);   // the settling frames are not counted
            Assert.Equal("endgame", r.Loads[1].Kind);
            Assert.Equal(50f, r.Loads[1].LengthMs);
        }

        [Fact]
        public void AnAreaChangeInsideALoadIsNotASwap()
        {
            PerfSampler s = new PerfSampler();
            s.Begin(1, 2.5f, 4f, 0, 0);
            PerfFrame f;
            for (int i = 0; i < 60; i++) { f = Fr(16f); s.Frame(ref f); }
            f = Fr(400f, PerfSampler.AreaCave, 0, true); f.LoadHint = PerfSampler.LoadSave; s.Frame(ref f);
            for (int i = 0; i < 60; i++) { f = Fr(16f, PerfSampler.AreaCave); s.Frame(ref f); }
            PerfSummary r = s.Snapshot(0, 0);
            Assert.Single(r.Loads);
            Assert.Equal("saveload", r.Loads[0].Kind);
        }

        [Fact]
        public void GcPauseTakesTheLongerOfTheFramesAroundACollection()
        {
            PerfSampler s = new PerfSampler();
            s.Begin(1, 2.5f, 4f, 0, 0);
            PerfFrame f;
            for (int i = 0; i < 50; i++) { f = Fr(16f); s.Frame(ref f); }
            f = Fr(16f, PerfSampler.AreaSurface, 0, false, 1); s.Frame(ref f);   // the count moved: short frame
            f = Fr(90f, PerfSampler.AreaSurface, 0, false, 1); s.Frame(ref f);   // the long one follows
            f = Fr(16f, PerfSampler.AreaSurface, 0, false, 1); s.Frame(ref f);
            Assert.Equal(90.0, s.Snapshot(0, 1).GcPauseMs, 3);
        }

        [Fact]
        public void SamplerAllocatesNothingPerFrame()
        {
            // Three passes, each with a sampler of its own, the least kept
            // (as LiveDeltaTests.AStepAllocatesNothing): an allocation of
            // Frame's own is in every pass, while one seen once mid-suite
            // (336 bytes, CI run 50922829026; never alone) is the runtime's.
            long least = long.MaxValue;
            for (int pass = 0; pass < 3; pass++)
            {
                PerfSampler s = new PerfSampler();
                s.Begin(4, 2.5f, 4f, 0, 0);
                PerfFrame f = Fr(16f);
                f.HasPhases = true; f.WaitMs = 4f; f.PhysicsMs = 1f; f.ScriptsMs = 5f; f.RenderMs = 6f;
                for (int i = 0; i < 2000; i++) s.Frame(ref f);   // warm up
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 20000; i++)
                {
                    f.PhysicsStep = i % 2 == 0;
                    f.RenderMs = (i % 97 == 0) ? 50f : 6f;
                    f.DtMs = (i % 97 == 0) ? 60f : 16f + (i % 5);
                    f.Causes = (i % 97 == 0) ? PerfSampler.CauseGc | PerfSampler.CauseLoad : 0;
                    f.InLoad = i % 5000 < 20;
                    f.GcCount = i / 300;
                    f.Area = i % 3 == 0 ? PerfSampler.AreaCave + 1 : PerfSampler.AreaSurface;
                    if (i % 1000 == 0) s.SetSplit(i / 1000);
                    s.Frame(ref f);
                }
                least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
            }
            Assert.Equal(0L, least);
        }

        [Fact]
        public void AFrameSplitPairsWithItsOwnLengthAndALongPresentWaitIsTheHitchsWait()
        {
            // The path PerfFeed takes: in a frame's update the engine's delta is start(N-1) -> start(N)
            // and the split is frame N-1's work plus the wait after it (FrameTimeline.LastPhases).
            const long Freq = 1000;   // one tick = 1 ms
            FrameTimeline t = new FrameTimeline();
            int cam = t.AddCamera(1, "Main");
            PerfSampler s = new PerfSampler();
            s.Begin(2, 2.5f, 4f, 0, 0);
            t.EndOfFrame(0);
            long start = 2, prevStart = 0;
            for (int k = 0; k < 80; k++)
            {
                t.FrameStart(start, start + 1);   // frame k's first callback
                if (k > 0)
                {
                    float w, p, sc, r; bool step;
                    Assert.True(t.LastPhases(Freq, out w, out p, out sc, out r, out step));
                    float dt = start - prevStart;
                    Assert.Equal(dt, w + p + sc + r, 3);   // the split adds up to the engine's delta
                    Assert.Equal(5f, sc); Assert.Equal(5f, r);
                    Assert.Equal(k == 71 ? 60f : 2f, w);   // the wait after frame 70 is the long one
                    PerfFrame f = Fr(dt);
                    f.HasPhases = true; f.WaitMs = w; f.PhysicsMs = p; f.ScriptsMs = sc; f.RenderMs = r;
                    s.Frame(ref f);
                }
                t.Update(start + 1);
                t.LateUpdate(start + 5);
                t.PreCull(cam, start + 6);
                t.PostRender(cam, start + 9);
                t.EndOfFrame(start + 10);
                prevStart = start;
                start += 10 + (k == 70 ? 60 : 2);
            }
            PerfSummary r2 = s.Snapshot(0, 0);
            Assert.Single(r2.Hitches);
            Assert.Equal("wait", r2.Hitches[0].Phase);
        }

        [Fact]
        public void SamplerSumsPhasesPerAreaAndSplitAndNamesEachHitchsBiggestPhase()
        {
            PerfSampler s = new PerfSampler();
            s.Begin(2, 2.5f, 4f, 0, 0);
            PerfFrame f = Fr(16f);
            f.HasPhases = true; f.WaitMs = 4f; f.PhysicsMs = 0f; f.ScriptsMs = 6f; f.RenderMs = 6f;
            for (int i = 0; i < 98; i++) { f.PhysicsStep = i % 4 == 0; s.Frame(ref f); }
            s.SetSplit(1);
            // a hitch of each kind
            f.DtMs = 60f; f.WaitMs = 50f; f.RenderMs = 5f; f.ScriptsMs = 5f; s.Frame(ref f);
            f.DtMs = 16f; f.WaitMs = 4f; f.RenderMs = 6f; f.ScriptsMs = 6f; for (int i = 0; i < 40; i++) s.Frame(ref f);
            f.DtMs = 60f; f.PhysicsMs = 40f; f.WaitMs = 4f; f.ScriptsMs = 10f; f.RenderMs = 6f; s.Frame(ref f);
            f.PhysicsMs = 0f; f.DtMs = 16f; f.WaitMs = 4f; f.ScriptsMs = 6f; f.RenderMs = 6f; for (int i = 0; i < 40; i++) s.Frame(ref f);
            f.DtMs = 60f; f.WaitMs = 4f; f.ScriptsMs = 6f; f.RenderMs = 48f; s.Frame(ref f);
            f.DtMs = 16f; f.HasPhases = false;   // a frame with no split is a hitch with no phase, and is not summed
            for (int i = 0; i < 40; i++) s.Frame(ref f);
            f.DtMs = 60f; s.Frame(ref f);
            PerfSummary r = s.Snapshot(0, 0);
            Assert.Equal(4, r.Hitches.Count);
            Assert.Equal("wait", r.Hitches[0].Phase);
            Assert.Equal("physics", r.Hitches[1].Phase);
            Assert.Equal("render", r.Hitches[2].Phase);
            Assert.Equal("", r.Hitches[3].Phase);
            Assert.Single(r.AreaPhases);
            PerfPhase a = r.AreaPhases[0];
            Assert.Equal("surface", a.Name);
            Assert.Equal(98 + 1 + 40 + 1 + 40 + 1, a.Frames);
            Assert.Equal(98 * 4.0 + 50 + 40 * 4.0 + 4 + 40 * 4.0 + 4, a.WaitMs, 3);
            Assert.Equal(25, a.StepFrames);   // 98 frames, every 4th; the hitch frames repeat the last flag (false)
            Assert.Equal(2, r.SplitPhases.Count);
            Assert.Equal("0", r.SplitPhases[0].Name);
            Assert.Equal(98, r.SplitPhases[0].Frames);
            Assert.Equal(25, r.SplitPhases[0].StepFrames);
            // written and read back; a line without the new fields still parses
            PerfSummary b = PerfSummary.Parse(r.Write());
            Assert.Equal(2, b.SplitPhases.Count);
            Assert.Equal(a.Frames, b.AreaPhases[0].Frames);
            Assert.Equal(a.RenderMs, b.AreaPhases[0].RenderMs, 0);
            Assert.Equal("physics", b.Hitches[1].Phase);
            Assert.Equal("", b.Hitches[3].Phase);
        }

        [Fact]
        public void PhaseLinesAndTheTrailingPhaseRoundTripAndOldLinesStillParse()
        {
            PerfSummary s = Sample();
            PerfPhase p = new PerfPhase(); p.Name = "surface"; p.Frames = 900; p.WaitMs = 5000.5; p.PhysicsMs = 700; p.ScriptsMs = 4000; p.RenderMs = 5200; p.StepFrames = 300;
            s.AreaPhases.Add(p);
            PerfPhase sp = new PerfPhase(); sp.Name = "0"; sp.Frames = 10; sp.WaitMs = 1; sp.PhysicsMs = 2; sp.ScriptsMs = 3; sp.RenderMs = 4; sp.StepFrames = 5;
            s.SplitPhases.Add(sp);
            s.Hitches[0].Phase = "scripts";
            PerfBurst bu = new PerfBurst(); bu.StartMs = 100; bu.SpanMs = 50; bu.Count = 3; bu.TotalMs = 90; bu.WorstMs = 40; bu.Area = "surface"; bu.Cause = ""; bu.Phase = "render";
            s.Bursts.Add(bu);
            string text = s.Write();
            Assert.Contains("\nperf.phase|surface|900|5000.5|700.0|4000.0|5200.0|300\n", text);
            Assert.Contains("\nperf.splitphase|0|10|1.0|2.0|3.0|4.0|5\n", text);
            Assert.Contains("|gc+scene-load|scripts\n", text);
            PerfSummary b = PerfSummary.Parse(text);
            Assert.Equal(300, b.AreaPhases[0].StepFrames); Assert.Equal(4000.0, b.AreaPhases[0].ScriptsMs, 1);
            Assert.Equal(900, b.AreaPhases[0].Frames);
            Assert.Equal(5, b.SplitPhases[0].StepFrames);
            Assert.Equal("scripts", b.Hitches[0].Phase);
            Assert.Equal("render", b.Bursts[0].Phase);
            // before T-0967: no phase lines, no trailing field
            PerfSummary old = PerfSummary.Parse("perf|1|2.5|4.0\nperf.hitch|1|50.0|16.0|surface|0|0|0|gc\nperf.burst|1|2.0|3|4.0|5.0|surface|0|0|0|\n");
            Assert.Empty(old.AreaPhases);
            Assert.Equal("", old.Hitches[0].Phase); Assert.Equal("gc", old.Hitches[0].Cause);
            Assert.Equal("", old.Bursts[0].Phase);
            // and a plugin that predates it skips the lines it does not know (IsPerfLine takes them)
            Assert.True(PerfSummary.IsPerfLine("perf.phase|x"));
        }

        [Fact]
        public void InactiveSamplerRecordsNothingAndBeginStartsOver()
        {
            PerfSampler s = new PerfSampler();
            PerfFrame f = Fr(99f);
            s.Frame(ref f);
            s.Begin(1, 2.5f, 4f, 0, 0);
            Assert.Empty(s.Snapshot(0, 0).Areas);
            s.Frame(ref f);
            s.End();
            s.Frame(ref f);
            Assert.Equal(1, s.Snapshot(0, 0).Areas[0].Frames);
            s.Begin(1, 2.5f, 4f, 0, 0);
            Assert.Empty(s.Snapshot(0, 0).Areas);
        }

        [Fact]
        public void ConsentOffWritesNothingIntoWhatIsSent()
        {
            string text = AttemptFormat.Write(AttemptWith(Sample()));
            Assert.True(PerfSummary.Has(text));
            string sent = PerfSummary.Strip(text);
            Assert.False(PerfSummary.Has(sent));
            Assert.DoesNotContain("perf", sent);
            string log = AttemptChain.WithReport("forest-attempt 2\n", "report\n", "");
            Assert.DoesNotContain("[perf]", log);
        }
    }
}
