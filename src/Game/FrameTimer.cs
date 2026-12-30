using ForestOverlay.Core;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Feeds Data/FrameTimeline from the frame's marks: our FixedUpdate,
    // Update and LateUpdate, every camera's OnPreCull / OnPostRender
    // (Camera.onPreCull / onPostRender, static callbacks - no patch), and
    // WaitForEndOfFrame. The frame's start comes from Time.unscaledTime,
    // which Unity sets at the start of the frame on the same clock as
    // realtimeSinceStartup: at our first callback, `realtimeSinceStartup -
    // unscaledTime` is how long ago the frame began (float seconds, so
    // ~30 us of rounding per frame at 500 s of uptime - it averages out).
    //
    // Always on: a few clock reads a frame, nothing allocated. The per-camera
    // marks (Camera.onPreCull / onPostRender, one pair per camera a frame) are
    // off unless CameraHooks is set - the practice file and the Dev build set it;
    // an official run (run file alone) keeps only the frame-start, Update,
    // LateUpdate and end-of-frame marks (T-0869: the pair ran ~0.26 ms a frame
    // slower, the camera hooks the suspect). The four phases need no camera
    // marks: render = LateUpdate to end of frame, cameras and OnGUI together. PerfMonitor writes its `Frame (30 s):` line beside the
    // Perf line; Snapshot() reads a short window for the bridge.
    // ------------------------------------------------------------------
    public sealed class FrameTimer : MonoBehaviour
    {
        public static readonly Data.FrameTimeline Timeline = new Data.FrameTimeline();
        public static BepInEx.Logging.ManualLogSource Log;
        /// Called at every end of frame (RenderProbe's tests); += / -=.
        public static Action EndOfFrameHook;

        /// The load test (Developer tab, Benchmarks): this many ms of busy work on the
        /// main thread every frame. Main thread the limit = the frame grows
        /// by it; the render thread the limit = it grows less (the main
        /// thread had been waiting for it, inside the first cameras).
        public static double TestLoadMs;
        private static FrameTimer _instance;

        /// Memory clean-ups counted at the last end of frame, and those between the two ends before now: a whole
        /// frame's, whoever runs in it and whenever (WatchCost).
        public static int CleanUpsAtEnd = GC.CollectionCount(0), CleanUpsInLast;

        /// Dev (bridge, T-0072): every frame at least this long is kept
        /// (its length and frame number) until Spikes() reads them - what
        /// one action costs frame by frame, which a 30 s worst cannot say.
        public static float SpikeMs = 25f;
        private const int SpikeCap = 64;
        private static readonly int[] _spikeFrame = new int[SpikeCap];
        private static readonly float[] _spikeLen = new float[SpikeCap];
        private static readonly bool[] _spikeCleaned = new bool[SpikeCap];   // a memory clean-up fell into it
        private static int _spikes, _spikesLost;
        /// What ran in a frame, by its number ("" = not known): the game
        /// profiler's long calls while it is on (Dev), for Spikes().
        public static Func<int, string> SpikeDetail;

        private static bool _cameraHooks;
        /// The per-camera marks (the Frame line's camera breakdown). Off in the run file alone.
        public static bool CameraHooks
        {
            get { return _cameraHooks; }
            set
            {
                if (_cameraHooks == value) return;
                _cameraHooks = value;
                if (_instance != null && _instance.isActiveAndEnabled) _instance.Hook(value);
            }
        }

        private Camera.CameraCallback _pre, _post;
        private bool _hooked;
        private float _snapshotStart;

        /// A camera of ours the monitor does not count (the practice file's preview camera).
        public static Camera IgnoreCamera;

        public static void Install(GameObject host)
        {
            if (_instance == null && host != null) _instance = host.AddComponent<FrameTimer>();
        }

        private void OnEnable()
        {
            try
            {
                Hook(_cameraHooks);
                StartCoroutine(Ends());
            }
            catch (Exception) { }
        }

        private void OnDisable()
        {
            try { Hook(false); }
            catch (Exception) { }
        }

        private void Hook(bool on)
        {
            if (on == _hooked) return;
            if (on)
            {
                if (_pre == null) { _pre = OnCameraPreCull; _post = OnCameraPostRender; }
                Camera.onPreCull += _pre;
                Camera.onPostRender += _post;
            }
            else
            {
                Camera.onPreCull -= _pre;
                Camera.onPostRender -= _post;
            }
            _hooked = on;
        }

        private IEnumerator Ends()
        {
            WaitForEndOfFrame end = new WaitForEndOfFrame();
            while (true)
            {
                yield return end;
                Timeline.EndOfFrame(Stopwatch.GetTimestamp());
                int cleanUps = GC.CollectionCount(0);
                CleanUpsInLast = cleanUps - CleanUpsAtEnd;
                CleanUpsAtEnd = cleanUps;
                Action hook = EndOfFrameHook;
                if (hook != null)
                {
                    try { hook(); }
                    catch (Exception) { }
                }
            }
        }

        private void FixedUpdate()
        {
            try
            {
                long now = Stopwatch.GetTimestamp();
                MarkStart(now);
                Timeline.FixedStep(now);
            }
            catch (Exception ex) { Lifecycle.Fail("FrameTimer.FixedUpdate", ex); }
        }

        private void Update()
        {
            try
            {
                long now = Stopwatch.GetTimestamp();
                MarkStart(now);
                Timeline.Update(now);
                float dt = Time.unscaledDeltaTime * 1000f;
                if (dt >= SpikeMs)
                {
                    if (_spikes < SpikeCap) { _spikeFrame[_spikes] = Time.frameCount - 1; _spikeLen[_spikes] = dt; _spikeCleaned[_spikes] = CleanUpsInLast > 0; _spikes++; }
                    else _spikesLost++;
                }
                // The load test: a fixed cost on the main thread, inside the
                // "Update to LateUpdate" phase (Diagnostics, off by default).
                if (TestLoadMs > 0.0)
                {
                    long until = now + (long)(TestLoadMs * Stopwatch.Frequency / 1000.0);
                    while (Stopwatch.GetTimestamp() < until) { }
                }
            }
            catch (Exception ex) { Lifecycle.Fail("FrameTimer.Update", ex); }
        }

        private void LateUpdate()
        {
            try
            {
                Timeline.LateUpdate(Stopwatch.GetTimestamp());
            }
            catch (Exception ex) { Lifecycle.Fail("FrameTimer.LateUpdate", ex); }
        }

        /// The frame's start, if our first callback of it has not marked it yet (the plugin's
        /// Update may run before FrameTimer's); a second call in a frame does nothing.
        public static void MarkFrameStart()
        {
            if (_instance == null) return;
            try { MarkStart(Stopwatch.GetTimestamp()); }
            catch (Exception) { }
        }

        // The frame's start, before our first callback of the frame.
        private static void MarkStart(long now)
        {
            double ago = (double)Time.realtimeSinceStartup - Time.unscaledTime;
            if (ago < 0.0) ago = 0.0;
            Timeline.FrameStart(now - (long)(ago * Stopwatch.Frequency), now);
        }

        private static void OnCameraPreCull(Camera cam)
        {
            if (cam != null && ReferenceEquals(cam, IgnoreCamera)) return;
            long now = Stopwatch.GetTimestamp();
            Timeline.PreCull(Slot(cam), now);
        }

        private static void OnCameraPostRender(Camera cam)
        {
            if (cam != null && ReferenceEquals(cam, IgnoreCamera)) return;
            long now = Stopwatch.GetTimestamp();
            Timeline.PostRender(Slot(cam), now);
        }

        private static int Slot(Camera cam)
        {
            if (cam == null) return -1;
            int id = cam.GetInstanceID();
            int slot = Timeline.CameraSlot(id);
            if (slot >= 0) return slot;
            string name;
            try { name = cam.name; }
            catch (Exception) { name = "?"; }
            return Timeline.AddCamera(id, name);
        }

        /// Dev (bridge): the frames of at least SpikeMs since the last call
        /// ("M ms (frame N)", the frame that took them; "(frame N, memory clean-up)" where one fell into it), then a new list.
        public static string Spikes()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.Append(_spikes + _spikesLost).Append(" frame(s) of ").Append(SpikeMs.ToString("0")).Append(" ms or more");
            for (int i = 0; i < _spikes; i++)
            {
                string ran = SpikeDetail != null ? SpikeDetail(_spikeFrame[i]) : "";
                sb.Append(i == 0 ? ": " : ", ").Append(_spikeLen[i].ToString("0")).Append(" ms (frame ").Append(_spikeFrame[i])
                  .Append(_spikeCleaned[i] ? ", memory clean-up" : "")
                  .Append(ran.Length > 0 ? ": " + ran : "").Append(')');
            }
            if (_spikesLost > 0) sb.Append(", ").Append(_spikesLost).Append(" more not kept");
            _spikes = _spikesLost = 0;
            string text = sb.ToString();
            if (Log != null) Log.LogInfo("Spikes: " + text);
            return text;
        }

        /// Dev (bridge): the window since the last call, as text (and in
        /// the log - the bridge shortens long replies), then a new window. `call ... FrameSnapshot`, `wait 5`, again. Resets
        /// the Perf line's window too (it shares the counters).
        public static string Snapshot()
        {
            float now = Time.unscaledTime;
            float seconds = _instance != null ? now - _instance._snapshotStart : 0f;
            List<string> lines = Timeline.Report(seconds, Stopwatch.Frequency, 16);
            Timeline.Reset();
            if (Log != null)
                for (int i = 0; i < lines.Count; i++) Log.LogInfo((i == 0 ? "Snapshot " : "  ") + lines[i]);   // log: Snapshot
            if (_instance != null) _instance._snapshotStart = now;
            return lines.Count == 0 ? "no frames" : string.Join("\n", lines.ToArray());
        }
    }
}
