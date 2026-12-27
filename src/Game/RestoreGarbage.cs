using System;
using System.Diagnostics;
using System.Text;
using ForestOverlay.Data;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // What a Quick load allocates, step by step (T-0202: ~35 MB and a
    // forced GC a restore). Only while the allocation tracker counts
    // (Debug views, Game/AllocationTracker): each mark reads its
    // main-thread byte count - no cost otherwise. The restore line then
    // ends `garbage (main thread) N MB: <step> N, ...`, and the line a
    // few seconds later says the total since the start and the
    // collections in between. The marks also time the steps, always (a
    // clock read each): the ones of SlowMs and more are named in the
    // restore line (T-1046).
    // ------------------------------------------------------------------
    public static class RestoreGarbage
    {
        private static readonly StepBytes Steps = new StepBytes();
        private static long _startBytes;
        private static int _gcStart;
        private static bool _on;

        private const double SlowMs = 5.0;
        private static readonly Stopwatch Clock = new Stopwatch();
        private static double _stepFrom;
        private static readonly StringBuilder Slow = new StringBuilder();

        /// "greebles 40, plane 31": the slow steps since the last call.
        public static string SlowSteps()
        {
            string s = Slow.ToString();
            Slow.Length = 0;
            return s;
        }

        /// A step begins now, not at the last mark (frames in between).
        public static void StepFrom()
        {
            _stepFrom = Clock.Elapsed.TotalMilliseconds;
            WatchCost.From();
        }

        private static bool On { get { return _on && Counting; } }

        // The allocation tracker is dev tooling (T-0472): in a release build
        // it never counts, and every mark is a no-op.
        private static bool Counting { get { return AllocSeam.Counting; } }
        private static long MainBytesEver { get { return AllocSeam.MainBytesEver; } }

        public static void Begin()
        {
            if (!Clock.IsRunning) Clock.Start();
            Slow.Length = 0;
            StepFrom();
            _on = Counting;
            if (!_on) return;
            _startBytes = MainBytesEver;
            Steps.Begin(_startBytes);
            _gcStart = GC.CollectionCount(0);
        }

        public static void Mark(string step)
        {
            double now = Clock.Elapsed.TotalMilliseconds;
            if (now - _stepFrom >= SlowMs)
                Slow.Append(Slow.Length > 0 ? ", " : "").Append(step).Append(' ').Append((int)(now - _stepFrom + 0.5));
            _stepFrom = now;
            WatchCost.Lap(step);
            if (!On) return;
            Steps.Mark(step, MainBytesEver);
        }

        /// "garbage (main thread) N MB: ..., GC xN" or "".
        public static string Describe()
        {
            if (!On || !Steps.Started) return "";
            return "garbage (main thread) " + Steps.Describe() + ", GC x" + (GC.CollectionCount(0) - _gcStart);
        }

        /// This restore's start, kept by the caller for the line a few
        /// seconds later (the next restore may have begun by then).
        public struct Start
        {
            public bool On;
            public long Bytes;
            public int Gc;
        }

        public static Start Current()
        {
            Start s = new Start();
            s.On = On && Steps.Started;
            s.Bytes = _startBytes;
            s.Gc = _gcStart;
            return s;
        }

        /// Since `start`; "" when the tracker was or is off.
        public static string Since(Start start)
        {
            if (!start.On || !Counting) return "";
            return "garbage (main thread) since the restore started " +
                   StepBytes.Mb(MainBytesEver - start.Bytes) + " MB, GC x" + (GC.CollectionCount(0) - start.Gc);
        }
    }
}
