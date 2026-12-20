using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // One timed run's (or run mode attempt's) performance summary (T-0953):
    // frame time by area and by split, every hitch with its
    // place and cause, loads, GCs, the PC and the settings that matter. Pure:
    // the plugin's sampler (Core/PerfSampler) fills it, the .run text
    // (Data/AttemptFormat) and the attempt log's `[perf]` section carry it,
    // and the website reads it back with Parse - one file, linked in, so
    // write and parse are tested together.
    //
    // One record a line, `|` separated, InvariantCulture, text fields
    // cleaned of `|` and line breaks. Older readers skip lines they do not
    // know (every line starts with `perf`), so a log with this section never
    // breaks a plugin or a site that predates it. Times are milliseconds.
    //
    //   perf|1|<hitch ratio>|<hitch min ms>
    //                                a hitch: a frame over <ratio> x the median of the last ~2 s of
    //                                frames and at least <min ms> above that median (relative to the machine)
    //   perf.sys|<cpu>|<threads>|<ram MB>|<gpu>|<vram MB>|<gfx api>|<w>x<h>|<fullscreen 0/1>|<vsync>|<fps cap>|<quality>
    //                                SystemInfo only: no serial, no device name
    //   perf.set|<key>=<value>|...   settings that matter (the core limit, each
    //                                performance fix, the game's quality options)
    //   perf.area|<area>|<frames>|<ms total>|<p50>|<p99>|<worst>|<over>
    //                                area: surface, endgame, cave01.., cave (a cave not named)
    //   perf.split|<row>|<frames>|<ms total>|<p50>|<p99>|<worst>|<over>
    //                                the run's split rows (0 = before the first split)
    //   perf.hist|<area>|<counts>    frames per whole millisecond, 0..99 and the last
    //                                = 100 ms or more; comma separated, `z<n>` = n zeros,
    //                                trailing zeros left off. Any threshold can be
    //                                counted from these.
    //   perf.phase|<area>|<frames>|<wait ms>|<physics ms>|<scripts ms>|<render ms>|<physics-step frames>
    //   perf.splitphase|<row>|...    (T-0967) where the main thread's time went, summed over the frames of an
    //                                area / split row (the same fields): wait = blocked at present (GPU or render
    //                                thread behind), physics = input + physics + FixedUpdate of frames with a
    //                                step, scripts = Update, coroutines, animation, LateUpdate (and the start of
    //                                a frame without a step), render = cameras' culling and draw submission,
    //                                image effects, OnGUI. <frames> are the frames that had a split (it is each
    //                                frame's split from Data/FrameTimeline, the frame the engine's delta time of
    //                                the next update describes); the four times add up to about their time.
    //   perf.hitch|<run ms>|<length ms>|<median ms>|<area>|<x>|<y>|<z>|<cause>|<phase>
    //                                a hitch, <median ms> the rolling median then, <run ms> from the
    //                                summary's start; the first HitchCap, in run order (the rest are `perf.burst`); cause: scene-load, scene-unload,
    //                                gc, load, unload-assets, forced-gc (joined by
    //                                `+`), empty = none seen; <phase> (T-0967, may be missing) the biggest part of
    //                                that frame: wait, physics, scripts, render; left off when unknown
    //   perf.burst|<start run ms>|<span ms>|<count>|<total ms>|<worst ms>|<area>|<x>|<y>|<z>|<cause>|<phase>
    //                                the hitches past the row cap, folded into bursts (each starts under
    //                                1000 ms after the end of the one before): when it began, how long it
    //                                lasted (first start to last end), how many hitches, their time added,
    //                                the worst frame, and the first hitch's area / place; causes OR-ed;
    //                                <phase> (T-0967, may be missing): the biggest part of the worst frame
    //   perf.overflow|<count>|<total ms>|<worst ms>
    //                                hitches past the burst cap (MaxBursts) that start over 1000 ms after the last
    //                                burst's end: only tallied (no place, no span, never ranked as a burst)
    //   perf.lost|<n>                hitches neither listed nor in a burst (older plugins: the shortest past the cap)
    //   perf.load|<kind>|<run ms>|<length ms>   a load of the game's (newgame,
    //                                restart, saveload, cave, endgame, load = unknown), at its end
    //   perf.gc|<count>|<pause ms total>|<heap start KB>|<heap end KB>
    //
    // p50 / p99 come from the histogram (a bucket's upper edge, never past the
    // worst frame), so they are good to 1 ms.
    // ------------------------------------------------------------------
    public sealed class PerfStat
    {
        public string Name = "";
        public int Frames;
        public double TotalMs;
        public float P50, P99, Worst;
        public int Over;
        /// perf.hist: HistBuckets counts (areas only); null when not read / not kept.
        public int[] Hist;
    }

    public sealed class PerfHitch
    {
        public long RunMs;
        public float LengthMs;
        /// The rolling median of the frames before it (ms).
        public float MedianMs;
        public string Area = "";
        public float X, Y, Z;
        public string Cause = "";
        /// wait / physics / scripts / render, "" = unknown (a summary from before T-0967).
        public string Phase = "";
    }

    /// Hitches past the row cap folded into one burst (see perf.burst).
    public sealed class PerfBurst
    {
        public long StartMs;
        public float SpanMs, TotalMs, WorstMs;
        public int Count;
        public string Area = "";
        public float X, Y, Z;
        public string Cause = "";
        /// The biggest part of the worst frame (see PerfHitch.Phase).
        public string Phase = "";
    }

    /// Main-thread time by phase over the frames of an area or split row (perf.phase).
    public sealed class PerfPhase
    {
        public string Name = "";
        public int Frames, StepFrames;
        public double WaitMs, PhysicsMs, ScriptsMs, RenderMs;
        public double TotalMs { get { return WaitMs + PhysicsMs + ScriptsMs + RenderMs; } }
    }

    public sealed class PerfLoad
    {
        public string Kind = "load";
        public long RunMs;
        public float LengthMs;
    }

    public sealed class PerfSummary
    {
        public const int Version = 1;
        /// 0..99 ms in whole milliseconds, then one bucket for 100 ms and more.
        public const int HistBuckets = 101;
        /// Hitch rows kept; later hitches go into burst aggregates (MaxBursts, Data/PerfSampler).
        public const int HitchCap = 500;
        /// A hitch starting under this long (ms) after the end of the last is in its burst (the site's rule too).
        public const double BurstGapMs = 1000;
        /// The hitch rule's defaults (config Site.PerfHitchRatio / Site.PerfHitchMinMs).
        public const float DefaultHitchRatio = 2.5f, DefaultHitchMinMs = 4f;

        public const string HeaderKey = "perf", SysKey = "perf.sys", SetKey = "perf.set", AreaKey = "perf.area",
                            SplitKey = "perf.split", HistKey = "perf.hist", HitchKey = "perf.hitch",
                            BurstKey = "perf.burst", PhaseKey = "perf.phase", SplitPhaseKey = "perf.splitphase", OverflowKey = "perf.overflow", LostKey = "perf.lost", LoadKey = "perf.load", GcKey = "perf.gc";

        public float HitchRatio = DefaultHitchRatio, HitchMinMs = DefaultHitchMinMs;

        public bool HasSys;
        public string Cpu = "", Gpu = "", GfxApi = "", Quality = "";
        public int Threads, RamMb, VramMb, Width, Height, Vsync, FpsCap;
        public bool Fullscreen;

        public readonly List<KeyValuePair<string, string>> Settings = new List<KeyValuePair<string, string>>();
        public readonly List<PerfStat> Areas = new List<PerfStat>();
        public readonly List<PerfStat> Splits = new List<PerfStat>();
        public readonly List<PerfPhase> AreaPhases = new List<PerfPhase>();
        public readonly List<PerfPhase> SplitPhases = new List<PerfPhase>();
        public readonly List<PerfHitch> Hitches = new List<PerfHitch>();
        public int Lost;
        /// Hitches past the burst cap, not placed (see perf.overflow).
        public int OverflowCount;
        public float OverflowTotalMs, OverflowWorstMs;
        public readonly List<PerfBurst> Bursts = new List<PerfBurst>();
        public readonly List<PerfLoad> Loads = new List<PerfLoad>();

        public bool HasGc;
        public int GcCount;
        public double GcPauseMs;
        public long HeapStartKb, HeapEndKb;

        // --- the histogram ------------------------------------------------

        /// The bucket of a frame of `ms` milliseconds.
        public static int Bucket(float ms)
        {
            if (!(ms >= 0f)) return 0;
            if (ms >= HistBuckets - 1) return HistBuckets - 1;
            return (int)ms;
        }

        /// The frame time that `q` (0..1) of the frames were at or under, from a
        /// histogram: the bucket's upper edge, never past `worst`. 0 with no frames.
        public static float Percentile(int[] hist, int frames, double q, float worst)
        {
            if (hist == null || frames <= 0) return 0f;
            long target = (long)Math.Ceiling(q * frames);
            if (target < 1) target = 1;
            long seen = 0;
            for (int b = 0; b < hist.Length; b++)
            {
                seen += hist[b];
                if (seen < target) continue;
                if (b >= HistBuckets - 1) return worst;
                float edge = b + 1;
                return edge < worst ? edge : worst;
            }
            return worst;
        }

        /// Frames over `thresholdMs` by the histogram: the buckets from that whole
        /// millisecond up (a threshold between two is rounded down to the one below).
        public static int OverFromHist(int[] hist, float thresholdMs)
        {
            if (hist == null) return 0;
            int n = 0;
            for (int b = Bucket(thresholdMs); b < hist.Length; b++) n += hist[b];
            return n;
        }

        /// Fills a stat's p50 / p99 from its histogram.
        public static void Finish(PerfStat s)
        {
            s.P50 = Percentile(s.Hist, s.Frames, 0.5, s.Worst);
            s.P99 = Percentile(s.Hist, s.Frames, 0.99, s.Worst);
        }

        // --- writing ------------------------------------------------------

        public string Write()
        {
            StringBuilder sb = new StringBuilder(2048);
            Write(sb);
            return sb.ToString();
        }

        public void Write(StringBuilder sb)
        {
            sb.Append(HeaderKey).Append('|').Append(Version.ToString(CultureInfo.InvariantCulture)).Append('|').Append(F2(HitchRatio)).Append('|').Append(F2(HitchMinMs)).Append('\n');
            if (HasSys)
            {
                sb.Append(SysKey).Append('|').Append(Clean(Cpu)).Append('|').Append(I(Threads)).Append('|').Append(I(RamMb))
                  .Append('|').Append(Clean(Gpu)).Append('|').Append(I(VramMb)).Append('|').Append(Clean(GfxApi))
                  .Append('|').Append(I(Width)).Append('x').Append(I(Height)).Append('|').Append(Fullscreen ? '1' : '0')
                  .Append('|').Append(I(Vsync)).Append('|').Append(I(FpsCap)).Append('|').Append(Clean(Quality)).Append('\n');
            }
            if (Settings.Count > 0)
            {
                sb.Append(SetKey);
                for (int i = 0; i < Settings.Count; i++)
                    sb.Append('|').Append(CleanKey(Settings[i].Key)).Append('=').Append(Clean(Settings[i].Value));
                sb.Append('\n');
            }
            for (int i = 0; i < Areas.Count; i++) Stat(sb, AreaKey, Areas[i].Name, Areas[i]);
            for (int i = 0; i < Areas.Count; i++)
                if (Areas[i].Hist != null && Areas[i].Frames > 0)
                    sb.Append(HistKey).Append('|').Append(Clean(Areas[i].Name)).Append('|').Append(HistText(Areas[i].Hist)).Append('\n');
            for (int i = 0; i < Splits.Count; i++) Stat(sb, SplitKey, Splits[i].Name, Splits[i]);
            for (int i = 0; i < AreaPhases.Count; i++) PhaseLine(sb, PhaseKey, AreaPhases[i]);
            for (int i = 0; i < SplitPhases.Count; i++) PhaseLine(sb, SplitPhaseKey, SplitPhases[i]);
            int shown = Math.Min(Hitches.Count, HitchCap);
            for (int i = 0; i < shown; i++)
            {
                PerfHitch h = Hitches[i];
                sb.Append(HitchKey).Append('|').Append(h.RunMs.ToString(CultureInfo.InvariantCulture)).Append('|').Append(F1(h.LengthMs))
                  .Append('|').Append(F1(h.MedianMs)).Append('|').Append(Clean(h.Area)).Append('|').Append(F1(h.X)).Append('|').Append(F1(h.Y)).Append('|').Append(F1(h.Z))
                  .Append('|').Append(Clean(h.Cause));
                if (!string.IsNullOrEmpty(h.Phase)) sb.Append('|').Append(Clean(h.Phase));
                sb.Append('\n');
            }
            int nb = Math.Min(Bursts.Count, 1000);
            for (int i = 0; i < nb; i++)
            {
                PerfBurst b = Bursts[i];
                sb.Append(BurstKey).Append('|').Append(b.StartMs.ToString(CultureInfo.InvariantCulture)).Append('|').Append(F1(b.SpanMs))
                  .Append('|').Append(I(b.Count)).Append('|').Append(F1(b.TotalMs)).Append('|').Append(F1(b.WorstMs)).Append('|').Append(Clean(b.Area))
                  .Append('|').Append(F1(b.X)).Append('|').Append(F1(b.Y)).Append('|').Append(F1(b.Z)).Append('|').Append(Clean(b.Cause));
                if (!string.IsNullOrEmpty(b.Phase)) sb.Append('|').Append(Clean(b.Phase));
                sb.Append('\n');
            }
            if (OverflowCount > 0)
                sb.Append(OverflowKey).Append('|').Append(I(OverflowCount)).Append('|').Append(F1(OverflowTotalMs)).Append('|').Append(F1(OverflowWorstMs)).Append('\n');
            int lost = Lost + (Hitches.Count - shown);
            if (lost > 0) sb.Append(LostKey).Append('|').Append(I(lost)).Append('\n');
            for (int i = 0; i < Loads.Count; i++)
                sb.Append(LoadKey).Append('|').Append(Clean(Loads[i].Kind)).Append('|').Append(Loads[i].RunMs.ToString(CultureInfo.InvariantCulture))
                  .Append('|').Append(F1(Loads[i].LengthMs)).Append('\n');
            if (HasGc)
                sb.Append(GcKey).Append('|').Append(I(GcCount)).Append('|').Append(F1((float)GcPauseMs)).Append('|')
                  .Append(HeapStartKb.ToString(CultureInfo.InvariantCulture)).Append('|').Append(HeapEndKb.ToString(CultureInfo.InvariantCulture)).Append('\n');
        }

        private static void Stat(StringBuilder sb, string key, string name, PerfStat s)
        {
            if (s.Frames <= 0) return;
            sb.Append(key).Append('|').Append(Clean(name)).Append('|').Append(I(s.Frames)).Append('|').Append(F1((float)s.TotalMs))
              .Append('|').Append(F1(s.P50)).Append('|').Append(F1(s.P99)).Append('|').Append(F1(s.Worst)).Append('|').Append(I(s.Over)).Append('\n');
        }

        private static void PhaseLine(StringBuilder sb, string key, PerfPhase p)
        {
            if (p.Frames <= 0) return;
            sb.Append(key).Append('|').Append(Clean(p.Name)).Append('|').Append(I(p.Frames)).Append('|').Append(F1((float)p.WaitMs))
              .Append('|').Append(F1((float)p.PhysicsMs)).Append('|').Append(F1((float)p.ScriptsMs)).Append('|').Append(F1((float)p.RenderMs))
              .Append('|').Append(I(p.StepFrames)).Append('\n');
        }

        /// "0,0,3,z4,12": zeros in runs of two or more as `z<n>`, trailing zeros dropped.
        public static string HistText(int[] hist)
        {
            int last = -1;
            for (int i = 0; i < hist.Length; i++) if (hist[i] != 0) last = i;
            if (last < 0) return "";
            StringBuilder sb = new StringBuilder();
            int at = 0;
            while (at <= last)
            {
                if (sb.Length > 0) sb.Append(',');
                if (hist[at] != 0) { sb.Append(I(hist[at])); at++; continue; }
                int run = 0;
                while (at + run <= last && hist[at + run] == 0) run++;
                if (run >= 2) sb.Append('z').Append(I(run)); else sb.Append('0');
                at += run;
            }
            return sb.ToString();
        }

        /// HistText's text back: HistBuckets counts; null when it is not one.
        public static int[] ParseHist(string text)
        {
            int[] h = new int[HistBuckets];
            if (string.IsNullOrEmpty(text)) return h;
            string[] t = text.Split(',');
            int at = 0;
            for (int i = 0; i < t.Length; i++)
            {
                int n;
                if (t[i].Length > 1 && t[i][0] == 'z')
                {
                    if (!int.TryParse(t[i].Substring(1), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) || n < 0) return null;
                    at += n;
                }
                else
                {
                    if (!int.TryParse(t[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out n) || n < 0) return null;
                    if (at >= HistBuckets) return null;
                    h[at++] = n;
                }
                if (at > HistBuckets) return null;
            }
            return h;
        }

        // --- reading ------------------------------------------------------

        /// Whether a line (of a .run or an attempt log's perf section) is one of these.
        public static bool IsPerfLine(string line)
        {
            if (line == null) return false;
            return line == HeaderKey || line.StartsWith(HeaderKey + "|", StringComparison.Ordinal) ||
                   line.StartsWith(HeaderKey + ".", StringComparison.Ordinal);
        }

        /// The text without its perf lines (what is sent when the runner turned
        /// performance data off). The same text, same line endings, when it has none.
        public static string Strip(string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf(HeaderKey, StringComparison.Ordinal) < 0) return text;
            StringBuilder sb = new StringBuilder(text.Length);
            int at = 0;
            bool any = false;
            while (at < text.Length)
            {
                int end = text.IndexOf('\n', at);
                int next = end < 0 ? text.Length : end + 1;
                string line = text.Substring(at, (end < 0 ? text.Length : end) - at).TrimEnd('\r');
                if (IsPerfLine(line.TrimStart())) any = true;
                else sb.Append(text, at, next - at);
                at = next;
            }
            return any ? sb.ToString() : text;
        }

        /// True when the text has a perf header line.
        public static bool Has(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            return text.StartsWith(HeaderKey + "|", StringComparison.Ordinal) ||
                   text.IndexOf("\n" + HeaderKey + "|", StringComparison.Ordinal) >= 0;
        }

        /// The summary in a text (any other lines are skipped); null when it has no header.
        public static PerfSummary Parse(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            return Parse(text.Replace("\r\n", "\n").Split('\n'));
        }

        /// The summary in a list of lines (any other lines are skipped); null when
        /// there is no header line. A line that is short or has a bad number is skipped.
        public static PerfSummary Parse(IList<string> lines)
        {
            PerfSummary s = null;
            Dictionary<string, int[]> hists = null;
            for (int i = 0; i < lines.Count; i++)
            {
                string line = lines[i].Trim();
                if (!IsPerfLine(line)) continue;
                string[] p = line.Split('|');
                if (p[0] == HeaderKey)
                {
                    int v;
                    if (p.Length < 4 || !int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) continue;
                    if (s == null) s = new PerfSummary();
                    s.HitchRatio = Fl(p[2]); s.HitchMinMs = Fl(p[3]);
                    continue;
                }
                if (s == null) continue;
                switch (p[0])
                {
                    case SysKey:
                        if (p.Length < 12) break;
                        s.HasSys = true;
                        s.Cpu = p[1]; s.Threads = In(p[2]); s.RamMb = In(p[3]); s.Gpu = p[4]; s.VramMb = In(p[5]); s.GfxApi = p[6];
                        int x = p[7].IndexOf('x');
                        if (x > 0) { s.Width = In(p[7].Substring(0, x)); s.Height = In(p[7].Substring(x + 1)); }
                        s.Fullscreen = p[8] == "1"; s.Vsync = In(p[9]); s.FpsCap = In(p[10]); s.Quality = p[11];
                        break;
                    case SetKey:
                        for (int k = 1; k < p.Length; k++)
                        {
                            int eq = p[k].IndexOf('=');
                            if (eq > 0) s.Settings.Add(new KeyValuePair<string, string>(p[k].Substring(0, eq), p[k].Substring(eq + 1)));
                        }
                        break;
                    case AreaKey:
                    case SplitKey:
                        if (p.Length < 8) break;
                        PerfStat st = new PerfStat();
                        st.Name = p[1]; st.Frames = In(p[2]); st.TotalMs = Fl(p[3]); st.P50 = Fl(p[4]); st.P99 = Fl(p[5]);
                        st.Worst = Fl(p[6]); st.Over = In(p[7]);
                        (p[0] == AreaKey ? s.Areas : s.Splits).Add(st);
                        break;
                    case PhaseKey:
                    case SplitPhaseKey:
                        if (p.Length < 8) break;
                        PerfPhase pp = new PerfPhase();
                        pp.Name = p[1]; pp.Frames = In(p[2]); pp.WaitMs = Fl(p[3]); pp.PhysicsMs = Fl(p[4]);
                        pp.ScriptsMs = Fl(p[5]); pp.RenderMs = Fl(p[6]); pp.StepFrames = In(p[7]);
                        (p[0] == PhaseKey ? s.AreaPhases : s.SplitPhases).Add(pp);
                        break;
                    case HistKey:
                        if (p.Length < 3) break;
                        int[] h = ParseHist(p[2]);
                        if (h == null) break;
                        if (hists == null) hists = new Dictionary<string, int[]>();
                        hists[p[1]] = h;
                        break;
                    case HitchKey:
                        if (p.Length < 9) break;
                        PerfHitch ph = new PerfHitch();
                        ph.RunMs = Lo(p[1]); ph.LengthMs = Fl(p[2]); ph.MedianMs = Fl(p[3]); ph.Area = p[4];
                        ph.X = Fl(p[5]); ph.Y = Fl(p[6]); ph.Z = Fl(p[7]); ph.Cause = p[8];
                        ph.Phase = p.Length > 9 ? p[9] : "";
                        s.Hitches.Add(ph);
                        break;
                    case BurstKey:
                        if (p.Length < 11) break;
                        PerfBurst pb = new PerfBurst();
                        pb.StartMs = Lo(p[1]); pb.SpanMs = Fl(p[2]); pb.Count = In(p[3]); pb.TotalMs = Fl(p[4]); pb.WorstMs = Fl(p[5]);
                        pb.Area = p[6]; pb.X = Fl(p[7]); pb.Y = Fl(p[8]); pb.Z = Fl(p[9]); pb.Cause = p[10];
                        pb.Phase = p.Length > 11 ? p[11] : "";
                        s.Bursts.Add(pb);
                        break;
                    case OverflowKey:
                        if (p.Length >= 4) { s.OverflowCount += In(p[1]); s.OverflowTotalMs += Fl(p[2]); if (Fl(p[3]) > s.OverflowWorstMs) s.OverflowWorstMs = Fl(p[3]); }
                        break;
                    case LostKey:
                        if (p.Length >= 2) s.Lost += In(p[1]);
                        break;
                    case LoadKey:
                        if (p.Length < 4) break;
                        PerfLoad pl = new PerfLoad();
                        pl.Kind = p[1]; pl.RunMs = Lo(p[2]); pl.LengthMs = Fl(p[3]);
                        s.Loads.Add(pl);
                        break;
                    case GcKey:
                        if (p.Length < 5) break;
                        s.HasGc = true;
                        s.GcCount = In(p[1]); s.GcPauseMs = Fl(p[2]); s.HeapStartKb = Lo(p[3]); s.HeapEndKb = Lo(p[4]);
                        break;
                }
            }
            if (s != null && hists != null)
                for (int i = 0; i < s.Areas.Count; i++)
                {
                    int[] h;
                    if (hists.TryGetValue(s.Areas[i].Name, out h)) s.Areas[i].Hist = h;
                }
            return s;
        }

        // --- the consent notice (Data/NoticeRules style: short, shown once) ---

        /// The one-time notice's two parts (what, grey why): only for runners who answered the
        /// first-start box before it had the performance row (new installs see the row in that box).
        /// Shown once, before the first send that carries a summary. Settings > General has the switch.
        public const string NoticeWhat = "RUNS NOW SEND PERFORMANCE DATA";
        public const string NoticeWhy = "frame times, stutters and PC model; off in Settings > General";

        /// When the one-time notice shows: collection is on, the runner is not told yet, and no
        /// run clock or run mode attempt is running (never over a run), at the title screen or
        /// once a summary is waiting to be sent (a run just ended; a send is held until it is shown).
        public static bool NoticeDue(bool collecting, bool told, bool clockRunning, bool atTitle, bool summaryWaiting)
        {
            return collecting && !told && !clockRunning && (atTitle || summaryWaiting);
        }

        // --- fields -------------------------------------------------------

        /// A text field as one field: no separators, line breaks or control characters.
        public static string Clean(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            StringBuilder sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                sb.Append(c == '|' || c < ' ' ? ' ' : c);
            }
            return sb.ToString().Trim();
        }

        // A setting's key also has no '='.
        private static string CleanKey(string s) { return Clean(s).Replace('=', ' '); }

        private static string I(int v) { return v.ToString(CultureInfo.InvariantCulture); }
        private static string F2(float v) { return v.ToString("0.0#", CultureInfo.InvariantCulture); }
        private static string F1(float v) { return v.ToString("0.0", CultureInfo.InvariantCulture); }

        private static int In(string s)
        {
            int v;
            int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v);
            return v;
        }

        private static long Lo(string s)
        {
            long v;
            long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v);
            return v;
        }

        private static float Fl(string s)
        {
            float v;
            float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
            return v;
        }
    }
}
