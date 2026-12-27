using System;
using System.Diagnostics;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Where the long frames of a WATCH go (T-2614): one line once the
    // replay has played for SettleFor. 259 to 589 ms were measured on the
    // PC, by the frame alone, which does not say what ran in it.
    //
    // A part runs from From() or the lap before it to Lap(name). Laps share
    // one clock, so none counts twice, and one that began in an earlier
    // frame counts from this frame's start. RestoreGarbage's marks are laps
    // too: a load's steps come by their own names.
    // Off (every call returns at once) but from the click to the line.
    // ------------------------------------------------------------------
    public static class WatchCost
    {
        private const float SettleFor = 1.5f, AtMost = 60f;

        private static readonly SlowFrames Frames = new SlowFrames();
        private static readonly double PerMs = 1000.0 / Stopwatch.Frequency;
        private static ManualLogSource _log;
        private static bool _on, _playing;
        private static long _last;
        private static int _cleanUps, _cleanUpsAtTick;
        private static float _until;

        public static void Begin(ManualLogSource log)
        {
            _log = log;
            _on = true;
            _playing = false;
            _until = Time.realtimeSinceStartup + AtMost;
            _cleanUpsAtTick = GC.CollectionCount(0);
            Frames.Begin("before the load");
            From();
        }

        public static void Stage(string what) { if (_on) Frames.Stage = what; }

        /// The camera is on: what follows is told of for a moment, then the line.
        public static void Playing()
        {
            if (!_on) return;
            _playing = true;
            Frames.Stage = "playing";
            _until = Time.realtimeSinceStartup + SettleFor;
        }

        public static void From()
        {
            if (!_on) return;
            _last = Stopwatch.GetTimestamp();
            _cleanUps = GC.CollectionCount(0);
        }

        public static void Lap(string name)
        {
            if (!_on) return;
            long now = Stopwatch.GetTimestamp();
            int cleanUps = GC.CollectionCount(0);
            // No longer than this frame has run.
            double ms = Math.Min((now - _last) * PerMs, Math.Max(0.0, (Time.realtimeSinceStartup - Time.unscaledTime) * 1000.0));
            Frames.Add(Time.frameCount, name, ms, cleanUps - _cleanUps);
            _last = now;
            _cleanUps = cleanUps;
        }

        /// Every frame, from the module's Tick: how long the frame before was.
        public static void Tick()
        {
            if (!_on) return;
            int cleanUps = GC.CollectionCount(0), frame = Time.frameCount - 1;
            if (Frames.Close(frame, Time.unscaledDeltaTime * 1000f, cleanUps - _cleanUpsAtTick))
            {
                float wait, physics, scripts, render;
                bool step;
                FrameTimer.MarkFrameStart();
                if (FrameTimer.Timeline.LastPhases(Stopwatch.Frequency, out wait, out physics, out scripts, out render, out step))
                    Frames.Phases(frame, "scripts " + scripts.ToString("0") + ", physics " + physics.ToString("0") + ", drawing " + render.ToString("0") + ", waiting " + wait.ToString("0"));
            }
            _cleanUpsAtTick = cleanUps;
            if (Time.realtimeSinceStartup >= _until) End();
        }

        /// A replay ends: the line now, unless the one that ends made way for the one that is timed.
        public static void Left() { if (_playing) End(); }

        /// The line now: its time is over, or no replay comes.
        public static void End()
        {
            if (!_on) return;
            _on = false;
            if (_log == null || Frames.Count == 0) return;
            _log.LogInfo("Replay start: " + Frames.Count + " frame(s) of " + SlowFrames.LongMs.ToString("0") + " ms or more, the longest first, ms: " + Frames.Describe() + ".");
        }
    }
}
