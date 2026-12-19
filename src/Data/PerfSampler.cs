using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    /// What the sampler is told about one frame (filled once a frame by Core/PerfFeed).
    public struct PerfFrame
    {
        public float DtMs;
        /// PerfSampler.AreaSurface, AreaEndgame, or AreaCave + the cave's index.
        public int Area;
        public float X, Y, Z;
        /// PerfSampler.Cause* bits seen since the last frame.
        public int Causes;
        /// The game is in a load (Scene.FinishGameLoad false).
        public bool InLoad;
        /// A load that starts this frame is of this kind (PerfSampler.Load*), else LoadPlain.
        public int LoadHint;
        public int GcCount;
        /// The frame's split (Data/FrameTimeline.LastPhases, T-0967), ms; HasPhases false = none.
        /// It is the last FINISHED frame at the time PerfFeed runs (an update of the next frame),
        /// the frame the engine's delta time DtMs describes (to within the wait at present,
        /// which the split counts at the head of the frame and the delta at its tail).
        public bool HasPhases, PhysicsStep;
        public float WaitMs, PhysicsMs, ScriptsMs, RenderMs;
    }

    // ------------------------------------------------------------------
    // The collector behind Data/PerfSummary (T-0953): one frame at a time,
    // fixed arrays made at Begin, nothing allocated per frame (tested), no
    // game access - it is handed what a frame was (PerfFrame). Core/PerfFeed
    // makes the frames; the timer and run mode each own a sampler.
    //
    // Per area (surface, endgame, each cave) and per split row it keeps the
    // frame count, the time, the worst frame, the frames over the threshold
    // and a 1 ms histogram (p50 / p99 come from it, and the area's
    // histogram goes in the summary so any threshold can be counted later).
    // A hitch is relative to the machine: a frame over `ratio` x the median
    // of the last ~2 s of frames and at least `minMs` above it. The median
    // comes from a ring of the window's frames and a 0.1 ms histogram of them
    // (a tracked median bucket, moved a step at a time): no allocation, a few
    // operations a frame. Every frame enters the window, hitches too, but is
    // judged against the frames before it. No hitch is called until the window
    // holds WarmMs of frames and WarmFrames of them (a load's first seconds
    // are not judged against nothing). Hitch rows: the first HitchCap hitches
    // get a row each (run order). Past that NOTHING is evicted and nothing is
    // only counted: every later hitch is folded into a burst aggregate
    // (`perf.burst`), because the small hitches are exactly what a stream is
    // made of (author 2026-12-19: one big hitch beats a stream of small ones,
    // so a stream must stay visible). An aggregate is a run of hitches each
    // starting under BurstGapMs after the end (run ms + length) of the last:
    // start, span, count, total, worst, and the first hitch's place and area;
    // causes are OR-ed. Same rule as the site's, so row bursts and aggregates
    // read alike. Evicting rows was dropped (a row evicted would be out of run
    // order and could not join the right aggregate); each aggregate keeps its
    // worst frame instead. MaxBursts aggregates at most (fixed arrays); past
    // that, a hitch still within BurstGapMs of the last aggregate's end
    // joins it (one stream, an honest span), and any other is only tallied
    // (`perf.overflow`: count, total ms, worst ms; no place, no span, so the
    // site never ranks it as a stutter). No hitch is lost and no span is
    // faked; `perf.lost` stays 0 from here. The first aggregate may follow
    // straight on from the last row's burst; the site counts it as its own.
    //
    // Loads (`perf.load` rows), by kind and how each is measured:
    //   newgame, restart, saveload: the stretch the game's load flag
    //     (Scene.FinishGameLoad) is down - only LoadSave.Awake and the title
    //     clear it - so the length is the time of those frames. The kind is
    //     told by Core/PerfFeed when the flag goes down (a death since the
    //     last load = restart, a run start busy = newgame, else saveload;
    //     `load` = unknown, nothing told).
    //   cave, endgame: the game streams these in without the flag, so they
    //     are measured here: the frame the area changes (the cave index from
    //     WorldEvents / LocalPlayer.IsInEndgame, not while a flag-down load
    //     runs) starts a SWAP; it lasts until SettleFrames frames in a row
    //     are back near the median from before the crossing (each at most
    //     2 x it + 2 ms), the settling frames not counted, at most SwapCapMs.
    //     The length is the time of the frames in it (the crossing frame
    //     included), the run ms is where it ended. `cave` is a change of cave
    //     index (in or out), `endgame` a change into or out of the endgame.
    // Loads and swaps share one list of MaxLoads rows.
    //
    // Causes and the GC pause: Core/PerfFeed hands over causes seen in this
    // frame's update and the one before it (the engine's frame time read in
    // an update is the previous frame's length); the GC pause sum takes the
    // longer of the two frames around a collection, as PerfMonitor does.
    // ------------------------------------------------------------------
    public sealed class PerfSampler
    {
        public const int AreaSurface = 0, AreaEndgame = 1, AreaCave = 2;
        public static readonly int AreaCount = AreaCave + EventNames.Caves.Length;
        public const int MaxSplitRows = 64, MaxLoads = 64, MaxBursts = 256;
        /// The median's window: by time, bounded in frames; no hitch before WarmMs and WarmFrames.
        public const double WindowMs = 2000.0, WarmMs = 500.0;
        public const int WindowFrames = 2048, WarmFrames = 30;
        private const float FineMs = 0.1f;
        private const int FineBuckets = 1001;   // 0.1 ms steps to 100 ms, the last = 100 ms and more

        public const int CauseSceneLoad = 1, CauseSceneUnload = 2, CauseGc = 4, CauseLoad = 8, CauseUnloadAssets = 16, CauseForcedGc = 32;
        public const int LoadPlain = 0, LoadNewGame = 1, LoadCave = 2, LoadEndgame = 3, LoadRestart = 4, LoadSave = 5;
        /// A swap ends after this many settled frames in a row, or this long after its start.
        public const int SettleFrames = 10;
        public const double SwapCapMs = 30000.0;

        /// A hitch's dominant phase (PerfFrame split): the biggest of wait, physics, scripts, render.
        public const int PhaseNone = 0, PhaseWait = 1, PhasePhysics = 2, PhaseScripts = 3, PhaseRender = 4;
        private static readonly string[] PhaseNames = { "", "wait", "physics", "scripts", "render" };
        public static string PhaseName(int phase) { return phase >= 0 && phase < PhaseNames.Length ? PhaseNames[phase] : ""; }

        public static int Dominant(ref PerfFrame f)
        {
            if (!f.HasPhases) return PhaseNone;
            int best = PhaseWait; float v = f.WaitMs;
            if (f.PhysicsMs > v) { best = PhasePhysics; v = f.PhysicsMs; }
            if (f.ScriptsMs > v) { best = PhaseScripts; v = f.ScriptsMs; }
            if (f.RenderMs > v) { best = PhaseRender; }
            return best;
        }

        private static readonly string[] AreaNames = MakeAreaNames();
        private static readonly string[] CauseNames = MakeCauseNames();
        private static readonly string[] LoadNames = { "load", "newgame", "cave", "endgame", "restart", "saveload" };

        private static string[] MakeAreaNames()
        {
            string[] n = new string[AreaCount];
            n[AreaSurface] = "surface";
            n[AreaEndgame] = "endgame";
            for (int i = 0; i < EventNames.Caves.Length; i++) n[AreaCave + i] = EventNames.Caves[i];
            return n;
        }

        // Every combination, joined by '+', so a hitch row costs no string.
        private static string[] MakeCauseNames()
        {
            string[] words = { "scene-load", "scene-unload", "gc", "load", "unload-assets", "forced-gc" };
            string[] all = new string[1 << words.Length];
            for (int m = 0; m < all.Length; m++)
            {
                string s = "";
                for (int b = 0; b < words.Length; b++)
                    if ((m & (1 << b)) != 0) s += (s.Length > 0 ? "+" : "") + words[b];
                all[m] = s;
            }
            return all;
        }

        public static string AreaName(int area) { return area >= 0 && area < AreaCount ? AreaNames[area] : AreaNames[AreaSurface]; }
        public static string CauseName(int causes) { return CauseNames[causes & (CauseNames.Length - 1)]; }

        private sealed class Bin
        {
            public int Frames, Over;
            public double TotalMs;
            public float Worst;
            public readonly int[] Hist = new int[PerfSummary.HistBuckets];
            public int PhaseFrames, StepFrames;
            public double Wait, Physics, Scripts, Render;

            public void Add(float dt, bool hitch, ref PerfFrame f)
            {
                if (f.HasPhases)
                {
                    PhaseFrames++;
                    if (f.PhysicsStep) StepFrames++;
                    Wait += f.WaitMs; Physics += f.PhysicsMs; Scripts += f.ScriptsMs; Render += f.RenderMs;
                }
                Frames++;
                TotalMs += dt;
                if (dt > Worst) Worst = dt;
                if (hitch) Over++;
                Hist[PerfSummary.Bucket(dt)]++;
            }

            public void Clear()
            {
                Frames = 0; Over = 0; TotalMs = 0.0; Worst = 0f;
                PhaseFrames = 0; StepFrames = 0; Wait = Physics = Scripts = Render = 0.0;
                Array.Clear(Hist, 0, Hist.Length);
            }
        }

        private readonly Bin[] _areas = new Bin[AreaCount];
        private Bin[] _splits = new Bin[0];
        private int _split;

        private readonly long[] _hitchMs = new long[PerfSummary.HitchCap];
        private readonly float[] _hitchLen = new float[PerfSummary.HitchCap];
        private readonly float[] _hitchMed = new float[PerfSummary.HitchCap];
        private readonly float[] _hitchX = new float[PerfSummary.HitchCap];
        private readonly float[] _hitchY = new float[PerfSummary.HitchCap];
        private readonly float[] _hitchZ = new float[PerfSummary.HitchCap];
        private readonly short[] _hitchArea = new short[PerfSummary.HitchCap];
        private readonly byte[] _hitchCause = new byte[PerfSummary.HitchCap];
        private readonly byte[] _hitchPhase = new byte[PerfSummary.HitchCap];
        private int _hitches;

        // burst aggregates of the hitches past the row cap (see the header)
        private readonly long[] _bStart = new long[MaxBursts];
        private readonly double[] _bSpan = new double[MaxBursts];
        private readonly int[] _bCount = new int[MaxBursts];
        private readonly double[] _bTotal = new double[MaxBursts];
        private readonly float[] _bWorst = new float[MaxBursts];
        private readonly float[] _bX = new float[MaxBursts];
        private readonly float[] _bY = new float[MaxBursts];
        private readonly float[] _bZ = new float[MaxBursts];
        private readonly short[] _bArea = new short[MaxBursts];
        private readonly byte[] _bCause = new byte[MaxBursts];
        private readonly byte[] _bPhase = new byte[MaxBursts];   // of the worst frame
        private int _bursts;
        private int _ovCount;
        private double _ovTotal;
        private float _ovWorst;
        private double _bEnd;   // run ms + length of the last hitch folded

        private readonly long[] _loadMs = new long[MaxLoads];
        private readonly float[] _loadLen = new float[MaxLoads];
        private readonly byte[] _loadKind = new byte[MaxLoads];
        private int _loads;
        private bool _inLoad;
        private long _loadEndMs;
        private double _loadAccum;
        private int _loadHint;

        // an area swap under way (cave / endgame streaming)
        private int _lastArea;
        private bool _inSwap;
        private int _swapKind, _swapSettled;
        private double _swapAccum, _swapPend, _swapSpan, _swapBase;
        private long _swapEndMs;

        // a GC seen, its pause not yet added (the longer of its frame and the next)
        private bool _gcPending;
        private float _gcPendingDt;

        private double _clockMs;
        private float _ratio = PerfSummary.DefaultHitchRatio, _minMs = PerfSummary.DefaultHitchMinMs;

        // the rolling window
        private readonly float[] _winDt = new float[WindowFrames];
        private readonly int[] _fine = new int[FineBuckets];
        private int _winHead, _winCount, _medB, _below;
        private double _winMs;
        private int _gc0, _gcLast;
        private double _gcPauseMs;
        private long _heap0;

        public PerfSampler()
        {
            for (int i = 0; i < _areas.Length; i++) _areas[i] = new Bin();
        }

        public bool Active { get; private set; }

        /// Starts a summary: `splitRows` split rows (the run's checkpoints and its end), the
        /// hitch rule (ratio x median, at least minMs above it), the heap now (KB) and the GC count now.
        public void Begin(int splitRows, float ratio, float minMs, long heapKb, int gcCount)
        {
            if (splitRows < 1) splitRows = 1;
            if (splitRows > MaxSplitRows) splitRows = MaxSplitRows;
            for (int i = 0; i < _areas.Length; i++) _areas[i].Clear();
            if (_splits.Length != splitRows)
            {
                _splits = new Bin[splitRows];
                for (int i = 0; i < splitRows; i++) _splits[i] = new Bin();
            }
            else for (int i = 0; i < _splits.Length; i++) _splits[i].Clear();
            _split = 0;
            _hitches = 0; _bursts = 0; _bEnd = 0.0; _ovCount = 0; _ovTotal = 0.0; _ovWorst = 0f; _loads = 0; _inLoad = false;
            _lastArea = -1; _inSwap = false; _gcPending = false;
            _clockMs = 0.0;
            _ratio = ratio > 1f ? ratio : PerfSummary.DefaultHitchRatio;
            _minMs = minMs >= 0f ? minMs : PerfSummary.DefaultHitchMinMs;
            Array.Clear(_fine, 0, _fine.Length);
            _winHead = 0; _winCount = 0; _winMs = 0.0; _medB = 0; _below = 0;
            _gc0 = gcCount; _gcLast = gcCount; _gcPauseMs = 0.0;
            _heap0 = heapKb;
            Active = true;
        }

        public void End() { Active = false; }

        /// The split row the run is on now (0 = before the first split).
        public void SetSplit(int row)
        {
            if (row < 0) row = 0;
            _split = row < _splits.Length ? row : _splits.Length - 1;
        }

        /// One frame. Nothing is allocated.
        public void Frame(ref PerfFrame f)
        {
            if (!Active) return;
            float dt = f.DtMs;
            if (!(dt >= 0f)) dt = 0f;
            _clockMs += dt;
            long runMs = (long)_clockMs;
            int area = f.Area >= 0 && f.Area < AreaCount ? f.Area : AreaSurface;

            float median = 0f;
            bool hitch = false;
            if (_winMs >= WarmMs && _winCount >= WarmFrames)
            {
                median = _medB >= FineBuckets - 1 ? 100f : (_medB + 0.5f) * FineMs;
                hitch = dt > _ratio * median && dt - median >= _minMs;
            }
            Push(dt);

            _areas[area].Add(dt, hitch, ref f);
            _splits[_split].Add(dt, hitch, ref f);

            // A collection moved the count between two updates; its pause is in the frame measured
            // now or the next (the engine's dt is the previous frame's): the longer of the two.
            if (_gcPending)
            {
                _gcPauseMs += dt > _gcPendingDt ? dt : _gcPendingDt;
                _gcPending = false;
            }
            if (f.GcCount != _gcLast)
            {
                _gcLast = f.GcCount;
                _gcPending = true; _gcPendingDt = dt;
            }

            if (hitch)
            {
                if (_hitches < PerfSummary.HitchCap)
                {
                    int i = _hitches++;
                    _hitchMs[i] = runMs; _hitchLen[i] = dt; _hitchMed[i] = median; _hitchArea[i] = (short)area;
                    _hitchX[i] = f.X; _hitchY[i] = f.Y; _hitchZ[i] = f.Z;
                    _hitchCause[i] = (byte)(f.Causes & 63);
                    _hitchPhase[i] = (byte)Dominant(ref f);
                }
                else Fold(runMs, dt, area, ref f);
            }

            // A load is the frames the game's flag was down: its length is their time.
            if (f.InLoad)
            {
                if (!_inLoad) { _inLoad = true; _loadAccum = 0.0; _loadHint = f.LoadHint; EndSwap(); }
                _loadAccum += dt;
                _loadEndMs = runMs;
                _lastArea = area;   // an area change inside a load is the load's
            }
            else if (_inLoad)
            {
                _inLoad = false;
                AddLoad(_loadHint, _loadEndMs, (float)_loadAccum);
                _lastArea = area;
            }
            else
            {
                Swap(area, dt, runMs, median);
            }
        }

        // A hitch with no row: joins the current aggregate (gap from the last one's end under
        // BurstGapMs), starts the next, or (past MaxBursts) goes in the overflow tally.
        private void Fold(long runMs, float dt, int area, ref PerfFrame f)
        {
            int b = _bursts - 1;
            bool join = b >= 0 && (double)runMs - _bEnd < PerfSummary.BurstGapMs;
            if (!join && _bursts >= MaxBursts)
            {
                // past the aggregate cap: tallied, never merged into a burst it is not part of
                _ovCount++; _ovTotal += dt;
                if (dt > _ovWorst) _ovWorst = dt;
                return;
            }
            if (!join)
            {
                b = _bursts++;
                _bStart[b] = runMs; _bSpan[b] = 0.0; _bCount[b] = 0; _bTotal[b] = 0.0; _bWorst[b] = 0f;
                _bArea[b] = (short)area; _bX[b] = f.X; _bY[b] = f.Y; _bZ[b] = f.Z; _bCause[b] = 0; _bPhase[b] = 0;
                _bEnd = runMs;
            }
            _bCount[b]++;
            _bTotal[b] += dt;
            if (dt > _bWorst[b]) { _bWorst[b] = dt; _bPhase[b] = (byte)Dominant(ref f); }
            _bCause[b] |= (byte)(f.Causes & 63);
            double end = runMs + dt;
            if (end > _bEnd) _bEnd = end;
            _bSpan[b] = _bEnd - _bStart[b];
        }

        private void AddLoad(int kind, long endMs, float len)
        {
            if (_loads >= MaxLoads) return;
            _loadMs[_loads] = endMs; _loadLen[_loads] = len; _loadKind[_loads] = (byte)kind;
            _loads++;
        }

        // The cave / endgame swap (see the header): the crossing frame starts it, settled frames end it.
        private void Swap(int area, float dt, long runMs, float median)
        {
            if (_lastArea >= 0 && area != _lastArea)
            {
                EndSwap();
                _inSwap = true;
                _swapKind = area == AreaEndgame || _lastArea == AreaEndgame ? LoadEndgame : LoadCave;
                _swapBase = median > 0f ? median : (_winCount > 0 ? _winMs / _winCount : dt);
                _swapAccum = dt; _swapPend = 0.0; _swapSettled = 0; _swapSpan = dt; _swapEndMs = runMs;
            }
            else if (_inSwap)
            {
                _swapSpan += dt;
                if (dt <= _swapBase * 2.0 + 2.0)
                {
                    _swapPend += dt;
                    if (++_swapSettled >= SettleFrames) EndSwap();
                }
                else
                {
                    _swapAccum += _swapPend + dt; _swapPend = 0.0; _swapSettled = 0; _swapEndMs = runMs;
                }
                if (_inSwap && _swapSpan >= SwapCapMs) EndSwap();
            }
            _lastArea = area;
        }

        private void EndSwap()
        {
            if (!_inSwap) return;
            _inSwap = false;
            AddLoad(_swapKind, _swapEndMs, (float)_swapAccum);
        }

        private static int FineBucket(float ms)
        {
            if (!(ms >= 0f)) return 0;
            if (ms >= 100f) return FineBuckets - 1;
            return (int)(ms * 10f);
        }

        // The window gets `dt`; frames leave from the old end while it is over WindowMs
        // or full. The median bucket (the (n+1)/2'th frame, counting up) is kept by
        // moving it as far as the counts need.
        private void Push(float dt)
        {
            while (_winCount > 0 && (_winMs + dt > WindowMs || _winCount >= WindowFrames))
            {
                int tail = _winHead - _winCount;
                if (tail < 0) tail += WindowFrames;
                float old = _winDt[tail];
                int ob = FineBucket(old);
                _fine[ob]--;
                if (ob < _medB) _below--;
                _winMs -= old;
                _winCount--;
            }
            int b = FineBucket(dt);
            _winDt[_winHead] = dt;
            _winHead = _winHead + 1 == WindowFrames ? 0 : _winHead + 1;
            _fine[b]++;
            if (b < _medB) _below++;
            _winMs += dt;
            _winCount++;
            int k = (_winCount + 1) / 2;
            while (_below >= k && _medB > 0) { _medB--; _below -= _fine[_medB]; }
            while (_below + _fine[_medB] < k && _medB < FineBuckets - 1) { _below += _fine[_medB]; _medB++; }
        }

        /// The summary so far (allocates; once a run). The caller adds the system and settings.
        public PerfSummary Snapshot(long heapKbNow, int gcCountNow)
        {
            PerfSummary s = new PerfSummary();
            s.HitchRatio = _ratio; s.HitchMinMs = _minMs;
            for (int a = 0; a < _areas.Length; a++)
            {
                Bin b = _areas[a];
                if (b.Frames == 0) continue;
                PerfStat st = Stat(AreaNames[a], b);
                st.Hist = (int[])b.Hist.Clone();
                s.Areas.Add(st);
                PerfPhase ap = Phase(AreaNames[a], b);
                if (ap != null) s.AreaPhases.Add(ap);
            }
            for (int r = 0; r < _splits.Length; r++)
            {
                if (_splits[r].Frames == 0) continue;
                string rowName = r.ToString(System.Globalization.CultureInfo.InvariantCulture);
                s.Splits.Add(Stat(rowName, _splits[r]));
                PerfPhase sp = Phase(rowName, _splits[r]);
                if (sp != null) s.SplitPhases.Add(sp);
            }
            for (int i = 0; i < _hitches; i++)
            {
                PerfHitch h = new PerfHitch();
                h.RunMs = _hitchMs[i]; h.LengthMs = _hitchLen[i]; h.MedianMs = _hitchMed[i]; h.Area = AreaNames[_hitchArea[i]];
                h.X = _hitchX[i]; h.Y = _hitchY[i]; h.Z = _hitchZ[i]; h.Cause = CauseNames[_hitchCause[i]];
                h.Phase = PhaseNames[_hitchPhase[i]];
                // insertion by run time (a replaced row is out of order; at most 500, once a run)
                int at = s.Hitches.Count;
                while (at > 0 && s.Hitches[at - 1].RunMs > h.RunMs) at--;
                s.Hitches.Insert(at, h);
            }
            for (int i = 0; i < _bursts; i++)
            {
                PerfBurst b = new PerfBurst();
                b.StartMs = _bStart[i]; b.SpanMs = (float)_bSpan[i]; b.Count = _bCount[i]; b.TotalMs = (float)_bTotal[i];
                b.WorstMs = _bWorst[i]; b.Area = AreaNames[_bArea[i]]; b.X = _bX[i]; b.Y = _bY[i]; b.Z = _bZ[i];
                b.Cause = CauseNames[_bCause[i]]; b.Phase = PhaseNames[_bPhase[i]];
                s.Bursts.Add(b);
            }
            s.OverflowCount = _ovCount; s.OverflowTotalMs = (float)_ovTotal; s.OverflowWorstMs = _ovWorst;
            for (int i = 0; i < _loads; i++)
            {
                PerfLoad l = new PerfLoad();
                l.Kind = LoadNames[_loadKind[i]]; l.RunMs = _loadMs[i]; l.LengthMs = _loadLen[i];
                s.Loads.Add(l);
            }
            s.HasGc = true;
            s.GcCount = gcCountNow - _gc0;
            s.GcPauseMs = _gcPauseMs + (_gcPending ? _gcPendingDt : 0.0);
            s.HeapStartKb = _heap0;
            s.HeapEndKb = heapKbNow;
            return s;
        }

        private static PerfPhase Phase(string name, Bin b)
        {
            if (b.PhaseFrames == 0) return null;
            PerfPhase p = new PerfPhase();
            p.Name = name; p.Frames = b.PhaseFrames; p.StepFrames = b.StepFrames;
            p.WaitMs = b.Wait; p.PhysicsMs = b.Physics; p.ScriptsMs = b.Scripts; p.RenderMs = b.Render;
            return p;
        }

        private PerfStat Stat(string name, Bin b)
        {
            PerfStat st = new PerfStat();
            st.Name = name; st.Frames = b.Frames; st.TotalMs = b.TotalMs; st.Worst = b.Worst; st.Over = b.Over;
            st.Hist = b.Hist;
            PerfSummary.Finish(st);
            st.Hist = null;
            return st;
        }
    }
}
