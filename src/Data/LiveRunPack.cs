using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Packs a run while it is played (T-1234), so that at its end only the
    // last seconds are left to do: writing out and packing two hours at the
    // finish took seconds of a frozen game, and until then nothing of the
    // run was anywhere but in memory as numbers.
    //
    // It works in passes over the attempt's lists (Data/AttemptLines), a
    // piece at a time: some lines written, then packed, as long as the
    // frame's share lasts. A short run is not worth it: it is saved as text
    // at its end and packed after, as before (AttemptStore).
    // ------------------------------------------------------------------
    public sealed class LiveRunPack
    {
        /// Position samples (30 a second) before it begins.
        public const int From = 20 * 30;
        /// Samples between two passes. Lines of one kind pack best together; what waits is left for the finish.
        public const int PerPass = 6 * 30;
        private const int Piece = 512;      // bytes written before they are packed

        private readonly Attempt _run;
        private readonly AttemptLines _lines;
        private readonly RunText _text = new RunText(8 * 1024);
        private RunPack _pack;
        private bool _inPass, _failed;

        public LiveRunPack(Attempt run)
        {
            _run = run;
            _lines = new AttemptLines(run);
        }

        public Attempt Run { get { return _run; } }

        /// Whether enough of the run is packed for Finish to be quicker than writing it as text.
        public bool Begun { get { return _pack != null; } }

        /// There is something to do now.
        public bool Waits
        {
            get
            {
                if (_failed) return false;
                if (_pack == null) return _run.Samples.Count >= From;
                return _inPass || !_pack.Hungry || _lines.NewSamples >= PerPass;
            }
        }

        /// Works for about `ms`.
        public void Go(double ms)
        {
            if (!Waits) return;
            if (_pack == null) _pack = RunPack.PackingAsItComes();
            long until = System.Diagnostics.Stopwatch.GetTimestamp() + (long)(ms * System.Diagnostics.Stopwatch.Frequency / 1000d);
            do
            {
                if (_pack.Hungry)
                {
                    if (!_inPass && _lines.NewSamples < PerPass) return;
                    _inPass = !Write(Piece, false);
                }
                double left = (until - System.Diagnostics.Stopwatch.GetTimestamp()) * 1000d / System.Diagnostics.Stopwatch.Frequency;
                if (left <= 0) return;
                _pack.Go(left);
            }
            while (System.Diagnostics.Stopwatch.GetTimestamp() < until);
        }

        private bool Write(int bytes, bool last)
        {
            _text.Clear();
            bool through = _lines.Some(_text, bytes, last);
            _pack.Feed(_text.Bytes, _text.Length);
            return through;
        }

        /// The run is over (its Header is known): the rest, at once.
        public RunParts Finish()
        {
            // The pass that was under way, then one for what came in the sections it had passed.
            if (_inPass) while (!Write(1 << 15, true)) _pack.Go(0);
            while (!Write(1 << 15, true)) _pack.Go(0);
            _pack.NoMore();
            _pack.Go(0);
            if (_pack.Error != null) throw new FormatException(_pack.Error);
            RunParts r = new RunParts();
            r.Head = AttemptFormat.Header(_run);
            r.Recording = _pack.Result;
            r.Tail = AttemptFormat.Tail(_run);
            return r;
        }

        /// The run is not kept.
        public void Drop() { if (_pack != null) _pack.Drop(); _pack = null; }

        /// Something went wrong: it is not tried again for this run.
        public void Fail() { _failed = true; Drop(); }
    }
}
