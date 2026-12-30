using System;
using System.Collections;
using System.Diagnostics;
using System.Threading;
using BepInEx.Logging;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // One piece of a coroutine's work done off the main thread (T-2651):
    //   OnWorker w = new OnWorker(delegate { ... });
    //   while (!w.Done) yield return null;
    // The work touches files and texts only: nothing of Unity or the game, and
    // no log. What it throws is in Error (thrown there it would end the game).
    // ------------------------------------------------------------------
    public sealed class OnWorker
    {
        private readonly Action _work;
        private volatile bool _done;

        public bool Done { get { return _done; } }
        /// Read once Done.
        public Exception Error { get; private set; }

        public OnWorker(Action work)
        {
            _work = work;
            ThreadPool.QueueUserWorkItem(Run);
        }

        private void Run(object state)
        {
            try { _work(); }
            catch (Exception e) { Error = e; }
            finally { _done = true; }
        }

#if DEV
        /// A coroutine's longest stretch on the main thread, said once it ends: the frame's number stands
        /// beside FrameTimer's Spikes. A coroutine it starts counts only up to its own first wait.
        public static IEnumerator Longest(IEnumerator steps, string name, Func<string> at, ManualLogSource log)
        {
            double most = 0.0;
            int frame = 0;
            string part = "";
            for (;;)
            {
                long from = Stopwatch.GetTimestamp();
                bool more = steps.MoveNext();
                double ms = (Stopwatch.GetTimestamp() - from) * 1000.0 / Stopwatch.Frequency;
                if (ms > most) { most = ms; frame = Time.frameCount; part = at(); }
                if (!more) break;
                yield return steps.Current;
            }
            log.LogInfo("Upload: " + name + ": the longest step on the main thread " + most.ToString("0.0") + " ms (frame " + frame + ", " + part + ").");
        }
#endif
    }
}
