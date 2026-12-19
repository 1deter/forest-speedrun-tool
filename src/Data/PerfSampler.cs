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
    // Every frame over the threshold is a row until the cap; a load is the
    // stretch the game's load flag is down.
    // ------------------------------------------------------------------
    public sealed class PerfSampler
    {
        public const int AreaSurface = 0, AreaEndgame = 1, AreaCave = 2;
        public static readonly int AreaCount = AreaCave + EventNames.Caves.Length;
        public const int MaxSplitRows = 64, MaxLoads = 64;

        public const int CauseSceneLoad = 1, CauseSceneUnload = 2, CauseGc = 4, CauseLoad = 8, CauseUnloadAssets = 16, CauseForcedGc = 32;
        public const int LoadPlain = 0, LoadNewGame = 1, LoadCave = 2, LoadEndgame = 3;

        private static readonly string[] AreaNames = MakeAreaNames();
        private static readonly string[] CauseNames = MakeCauseNames();
        private static readonly string[] LoadNames = { "load", "newgame", "cave", "endgame" };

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

            public void Add(float dt, float threshold)
            {
                Frames++;
                TotalMs += dt;
                if (dt > Worst) Worst = dt;
                if (dt >= threshold) Over++;
                Hist[PerfSummary.Bucket(dt)]++;
            }

            public void Clear()
            {
                Frames = 0; Over = 0; TotalMs = 0.0; Worst = 0f;
                Array.Clear(Hist, 0, Hist.Length);
            }
        }

        private readonly Bin[] _areas = new Bin[AreaCount];
        private Bin[] _splits = new Bin[0];
        private int _split;

        private readonly long[] _hitchMs = new long[PerfSummary.HitchCap];
        private readonly float[] _hitchLen = new float[PerfSummary.HitchCap];
        private readonly float[] _hitchX = new float[PerfSummary.HitchCap];
        private readonly float[] _hitchY = new float[PerfSummary.HitchCap];
        private readonly float[] _hitchZ = new float[PerfSummary.HitchCap];
        private readonly short[] _hitchArea = new short[PerfSummary.HitchCap];
        private readonly byte[] _hitchCause = new byte[PerfSummary.HitchCap];
        private int _hitches, _lost;

        private readonly long[] _loadMs = new long[MaxLoads];
        private readonly float[] _loadLen = new float[MaxLoads];
        private readonly byte[] _loadKind = new byte[MaxLoads];
        private int _loads;
        private bool _inLoad;
        private long _loadEndMs;
        private double _loadAccum;
        private int _loadHint, _loadFromArea;

        private double _clockMs;
        private float _hitchThreshold = PerfSummary.DefaultHitchMs;
        private int _gc0, _gcLast;
        private double _gcPauseMs;
        private long _heap0;

        public PerfSampler()
        {
            for (int i = 0; i < _areas.Length; i++) _areas[i] = new Bin();
        }

        public bool Active { get; private set; }

        /// Starts a summary: `splitRows` split rows (the run's checkpoints and its end), the
        /// frame threshold in ms, the heap now (KB) and the GC count now.
        public void Begin(int splitRows, float hitchMs, long heapKb, int gcCount)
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
            _hitches = 0; _lost = 0; _loads = 0; _inLoad = false;
            _clockMs = 0.0;
            _hitchThreshold = hitchMs > 0f ? hitchMs : PerfSummary.DefaultHitchMs;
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

            _areas[area].Add(dt, _hitchThreshold);
            _splits[_split].Add(dt, _hitchThreshold);

            if (f.GcCount != _gcLast)
            {
                _gcLast = f.GcCount;
                _gcPauseMs += dt;   // the frame a collection ran in is about its pause (PerfMonitor's reading)
            }

            if (dt >= _hitchThreshold)
            {
                if (_hitches < PerfSummary.HitchCap)
                {
                    int i = _hitches++;
                    _hitchMs[i] = runMs; _hitchLen[i] = dt; _hitchArea[i] = (short)area;
                    _hitchX[i] = f.X; _hitchY[i] = f.Y; _hitchZ[i] = f.Z;
                    _hitchCause[i] = (byte)(f.Causes & 63);
                }
                else _lost++;
            }

            // A load is the frames the game's flag was down: its length is their time.
            if (f.InLoad)
            {
                if (!_inLoad) { _inLoad = true; _loadAccum = 0.0; _loadHint = f.LoadHint; _loadFromArea = area; }
                _loadAccum += dt;
                _loadEndMs = runMs;
            }
            else if (_inLoad)
            {
                _inLoad = false;
                if (_loads < MaxLoads)
                {
                    int kind = _loadHint;
                    if (kind == LoadPlain)
                    {
                        if (area == AreaEndgame || _loadFromArea == AreaEndgame) kind = LoadEndgame;
                        else if (area != _loadFromArea) kind = LoadCave;
                    }
                    _loadMs[_loads] = _loadEndMs; _loadLen[_loads] = (float)_loadAccum; _loadKind[_loads] = (byte)kind;
                    _loads++;
                }
            }
        }

        /// The summary so far (allocates; once a run). The caller adds the system and settings.
        public PerfSummary Snapshot(long heapKbNow, int gcCountNow)
        {
            PerfSummary s = new PerfSummary();
            s.HitchMs = _hitchThreshold;
            for (int a = 0; a < _areas.Length; a++)
            {
                Bin b = _areas[a];
                if (b.Frames == 0) continue;
                PerfStat st = Stat(AreaNames[a], b);
                st.Hist = (int[])b.Hist.Clone();
                s.Areas.Add(st);
            }
            for (int r = 0; r < _splits.Length; r++)
            {
                if (_splits[r].Frames == 0) continue;
                s.Splits.Add(Stat(r.ToString(System.Globalization.CultureInfo.InvariantCulture), _splits[r]));
            }
            for (int i = 0; i < _hitches; i++)
            {
                PerfHitch h = new PerfHitch();
                h.RunMs = _hitchMs[i]; h.LengthMs = _hitchLen[i]; h.Area = AreaNames[_hitchArea[i]];
                h.X = _hitchX[i]; h.Y = _hitchY[i]; h.Z = _hitchZ[i]; h.Cause = CauseNames[_hitchCause[i]];
                s.Hitches.Add(h);
            }
            s.Lost = _lost;
            for (int i = 0; i < _loads; i++)
            {
                PerfLoad l = new PerfLoad();
                l.Kind = LoadNames[_loadKind[i]]; l.RunMs = _loadMs[i]; l.LengthMs = _loadLen[i];
                s.Loads.Add(l);
            }
            s.HasGc = true;
            s.GcCount = gcCountNow - _gc0;
            s.GcPauseMs = _gcPauseMs;
            s.HeapStartKb = _heap0;
            s.HeapEndKb = heapKbNow;
            return s;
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
