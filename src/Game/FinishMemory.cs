using System;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using BepInEx.Logging;
using ForestOverlay.Data;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // What the frame of a finish does to the memory, step by step (T-1237:
    // on the PC most finishes had a garbage collection, and no large saving
    // moved it). Dev build only. Two log lines a finish: each step's time
    // and in which one a collection ran, the heap before and after; then
    // the same for the two seconds that follow. With the allocation
    // tracker counting (Debug views) also each step's bytes and every
    // block of 32 KB or more. Reads only.
    // ------------------------------------------------------------------
    public static class FinishMemory
    {
        private const double Follow = 2000.0;   // ms after the finish the second line covers

        [DllImport("mono.dll")] private static extern long mono_gc_get_heap_size();

        private static readonly StringBuilder Line = new StringBuilder();
        private static readonly Stopwatch Clock = new Stopwatch();
        private static double _last, _over;
        private static long _bytes, _collectedAt = -1;
        private static int _gc, _gcSeen = -1, _large;
        private static bool _following;

        private static bool Exact { get { return AllocationTracker.Counting; } }

        /// Every frame: when the last collection was, and the second line.
        public static void Tick(ManualLogSource log)
        {
            Collected();
            if (!_following || Clock.Elapsed.TotalMilliseconds < _over + Follow) return;
            _following = false;
            Line.Length = 0;
            Line.Append("Finish memory, the 2 s after:");
            Step("all frames");
            Heap("; heap ");
            log.LogInfo(Line.ToString());   // log: Finish memory
        }

        // _collectedAt: the byte count at the last collection; -1 = the tracker has not counted since.
        private static void Collected()
        {
            int gc = GC.CollectionCount(0);
            if (!Exact) _collectedAt = -1;
            else if (gc != _gcSeen) _collectedAt = AllocationTracker.MainBytesEver;
            _gcSeen = gc;
        }

        public static void Begin()
        {
            Collected();
            if (!Clock.IsRunning) Clock.Start();
            _following = false;
            Line.Length = 0;
            Line.Append("Finish memory:");
            Heap(" heap ");
            if (_collectedAt >= 0) Line.Append(", ").Append(StepBytes.Mb(AllocationTracker.MainBytesEver - _collectedAt)).Append(" MB asked for since the last collection");
            Line.Append(';');
            _gc = GC.CollectionCount(0);
            From();
        }

        /// What was done since the last mark was `step`.
        public static void Mark(string step)
        {
            Step(step);
            Line.Append(',');
            From();   // the line itself is not the next step's
        }

        public static void End(ManualLogSource log)
        {
            Step("the rest");
            Heap("; heap ");
            log.LogInfo(Line.ToString());   // log: Finish memory
            From();
            _over = _last;
            _following = true;
        }

        private static void From()
        {
            _last = Clock.Elapsed.TotalMilliseconds;
            _bytes = AllocationTracker.MainBytesEver;
            _large = AllocationTracker.LargeSeen;
        }

        private static void Step(string name)
        {
            double ms = Clock.Elapsed.TotalMilliseconds - _last;
            long bytes = AllocationTracker.MainBytesEver - _bytes;
            int now = GC.CollectionCount(0), gc = now - _gc, large = AllocationTracker.LargeSeen;
            _gc = now;   // not read again later: one in between counts for the next step
            Line.Append(' ').Append(name).Append(' ').Append(ms.ToString("0.0", CultureInfo.InvariantCulture)).Append(" ms");
            if (gc > 0) Line.Append(" GC x").Append(gc);
            if (!Exact) return;
            Line.Append(' ').Append(bytes / 1024).Append(" KB");
            if (large > _large) Line.Append(" (").Append(AllocationTracker.LargeSince(_large)).Append(')');
        }

        private static void Heap(string before)
        {
            Line.Append(before).Append(StepBytes.Mb(GC.GetTotalMemory(false))).Append(" of ");
            Line.Append(HeapSize()).Append(" MB");
        }

        /// The heap's size in MB, used or not; "?" when this mono.dll does not give it.
        public static string HeapSize()
        {
            try { return StepBytes.Mb(mono_gc_get_heap_size()); }
            catch (Exception) { return "?"; }
        }
    }
}
