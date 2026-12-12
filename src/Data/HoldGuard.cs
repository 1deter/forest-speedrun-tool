using System;
using System.Globalization;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Hold to restart (T-0516, author 2026-12-01 / 12-12): past AfterSeconds
    // into an attempt, a key that throws the attempt away (the practice
    // file's restart, the run file's F7 and Abort run) fires only once it
    // has been held HoldSeconds; under that a tap fires as always. A ring
    // on screen shows Progress while the key is held; let go early and
    // nothing happens (the ring drains away in DrainSeconds).
    //
    // Whether the attempt is long enough is decided when the key goes
    // down. A full hold fires once: the next one needs a new key press.
    // HoldSeconds 0 turns the guard off (every press is a tap).
    // ------------------------------------------------------------------
    public sealed class HoldGuard
    {
        /// The ring's drain after an early release, in seconds.
        public const float DrainSeconds = 0.12f;

        public float AfterSeconds = 30f;
        public float HoldSeconds = 0.5f;

        private bool _holding;
        private float _held;
        private float _drain;

        /// The key is down and its hold is counting.
        public bool Holding { get { return _holding; } }

        /// The ring's fill, 0..1: the hold, or the drain after an early release.
        public float Progress
        {
            get
            {
                if (_holding) return HoldSeconds > 0f ? Clamp01(_held / HoldSeconds) : 1f;
                return _drain;
            }
        }

        /// True when a press `attemptSeconds` into the attempt (negative:
        /// no attempt running) must be held.
        public bool Guarded(double attemptSeconds)
        {
            return HoldSeconds > 0f && attemptSeconds >= 0 && attemptSeconds >= AfterSeconds;
        }

        /// One frame: `down` the key went down this frame, `held` it is down
        /// now, `attemptSeconds` how far into the attempt (negative: none),
        /// `dt` the real time since the last frame. True when the key's
        /// action fires this frame.
        public bool Step(bool down, bool held, double attemptSeconds, float dt)
        {
            if (dt < 0f) dt = 0f;
            if (_holding)
            {
                if (!held)
                {
                    _drain = Progress;
                    _holding = false;
                    _held = 0f;
                    return false;
                }
                _held += dt;
                if (_held < HoldSeconds) return false;
                _holding = false;
                _held = 0f;
                _drain = 0f;
                return true;
            }

            if (_drain > 0f)
            {
                _drain -= dt / DrainSeconds;
                if (_drain < 0f) _drain = 0f;
            }
            if (!down) return false;
            if (!Guarded(attemptSeconds)) return true;
            _holding = true;
            _held = 0f;
            _drain = 0f;
            return false;
        }

        /// Drops a hold in progress (keys suspended by a rebind, a capture).
        public void Cancel()
        {
            _holding = false;
            _held = 0f;
            _drain = 0f;
        }

        /// Restart from checkpoint's clock for the hold (author 2026-12-12):
        /// the time played since the checkpoint's own time, not since the
        /// run's start. Still short of the checkpoint (a fresh attempt), the
        /// run's own clock, as F7's (pending the author's pick, T-0516).
        /// Negative (a tap fires) with no running timer.
        public static long SinceCheckpointMs(long timerMs, float checkpointSeconds)
        {
            if (timerMs < 0) return -1;
            long since = timerMs - (long)Math.Round(checkpointSeconds * 1000.0);
            return since < 0 ? timerMs : since;
        }

        /// The settings' steps (Settings > Keys): seconds into an attempt,
        /// and the hold (0: off, every press a tap).
        public static readonly float[] AfterSteps = { 0f, 5f, 10f, 15f, 20f, 30f, 45f, 60f, 90f, 120f, 180f, 300f };
        public static readonly float[] HoldSteps = { 0f, 0.25f, 0.5f, 0.75f, 1f, 1.5f, 2f };

        /// The step `dir` (-1 / +1) from the one nearest `now`.
        public static float StepFrom(float[] steps, float now, int dir)
        {
            int at = 0;
            for (int i = 1; i < steps.Length; i++)
                if (Math.Abs(steps[i] - now) < Math.Abs(steps[at] - now)) at = i;
            at += dir;
            if (at < 0) at = 0;
            if (at > steps.Length - 1) at = steps.Length - 1;
            return steps[at];
        }

        /// "30 s", "0.5 s", "1.5 s": a setting's value for its label.
        public static string Seconds(float s)
        {
            return s.ToString("0.##", CultureInfo.InvariantCulture) + " s";
        }

        private static float Clamp01(float v) { return v < 0f ? 0f : v > 1f ? 1f : v; }
    }
}
