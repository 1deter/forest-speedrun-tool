using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The replay camera's and the ghost figure's maths (docs/run-audit-
    // and-replays.md part 2: the "grenade camera", first-person replays, a
    // ghost with a body). Pure: Vector3 arithmetic and System.Math only, so
    // the tests run it with the Vector3 / Mathf shim. The game side
    // (Modules/PracticeRunModule.Camera, Game/DebugDraw) reads a pose here
    // and places the game's own camera through the freecam's handling.
    //
    // Angles are Unity's: yaw 0 = +z, 90 = +x; pitch positive = looking
    // down. A rotation by yaw maps local (x right, y up, z forward) to
    // (x cos + z sin, y, -x sin + z cos).
    // ------------------------------------------------------------------

    /// Where the ghost is at a replay time, and where it looked.
    public struct GhostPose
    {
        public Vector3 P;
        public float Yaw;
        public float Pitch;
        /// The view's height above P (the recorded one, else DefaultEye).
        public float Eye;
        /// False: the run has no look track - Yaw is where it moved, Pitch 0.
        public bool HasLook;
    }

    /// A camera pose: position and look angles (no roll).
    public struct CamPose
    {
        public Vector3 Position;
        public float Pitch;
        public float Yaw;
    }

    /// The three views (author, 2026-12-22), in the bar's and the page's order. FirstPerson is the
    /// default. ThirdPerson (Data/OrbitView) is turned and zoomed by the viewer and never by itself.
    /// Free (T-0344): the viewer flies the camera while the replay plays.
    public enum ReplayView { FirstPerson, ThirdPerson, Free }

    public static class ReplayCamera
    {
        public const float DefaultEye = 1.6f;
        /// A person in metres: the wire figure's proportions and the preview's sample.
        public const float DefaultHeight = 1.8f;

        // Heading of a run with no look track: where it moved over this
        // window; a move shorter than MinHeadingMove keeps the last yaw.
        public const float HeadingWindow = 0.25f;
        public const float MinHeadingMove = 0.05f;

        /// A target further than this from the camera is cut to, not
        /// flown to (a seek, a mode change, a teleport in the run).
        public const float SnapDistance = 60f;

        private const float Deg = (float)(180.0 / Math.PI);
        private const float Rad = (float)(Math.PI / 180.0);

        // --- angles ------------------------------------------------------------

        /// An angle in (-180, 180].
        public static float Wrap180(float a)
        {
            a %= 360f;
            if (a > 180f) a -= 360f;
            if (a <= -180f) a += 360f;
            return a;
        }

        /// The shortest turn from `from` to `to`.
        public static float DeltaAngle(float from, float to) { return Wrap180(to - from); }

        public static float LerpAngle(float a, float b, float f) { return a + DeltaAngle(a, b) * f; }

        /// The horizontal forward of a yaw.
        public static Vector3 Forward(float yaw)
        {
            double y = yaw * Rad;
            return new Vector3((float)Math.Sin(y), 0f, (float)Math.Cos(y));
        }

        /// The horizontal right of a yaw.
        public static Vector3 Right(float yaw)
        {
            double y = yaw * Rad;
            return new Vector3((float)Math.Cos(y), 0f, -(float)Math.Sin(y));
        }

        /// The view direction of a pitch / yaw.
        public static Vector3 Direction(float pitch, float yaw)
        {
            double p = pitch * Rad, y = yaw * Rad;
            float c = (float)Math.Cos(p);
            return new Vector3(c * (float)Math.Sin(y), -(float)Math.Sin(p), c * (float)Math.Cos(y));
        }

        /// The angles that look from `from` at `to` (unchanged when they are the same point).
        public static void LookAt(Vector3 from, Vector3 to, ref float pitch, ref float yaw)
        {
            Vector3 d = to - from;
            float flat = (float)Math.Sqrt(d.x * d.x + d.z * d.z);
            if (flat < 1e-4f && Math.Abs(d.y) < 1e-4f) return;
            if (flat >= 1e-4f) yaw = (float)Math.Atan2(d.x, d.z) * Deg;
            pitch = -(float)Math.Atan2(d.y, flat) * Deg;
        }

        // --- the ghost at a time ---------------------------------------------------

        /// The first sample index with T >= t (Count when none).
        public static int SampleIndex(IList<RunSample> s, float t)
        {
            int lo = 0, hi = s.Count;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (s[mid].T < t) lo = mid + 1; else hi = mid;
            }
            return lo;
        }

        private static int LookIndex(IList<LookSample> s, float t)
        {
            int lo = 0, hi = s.Count;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (s[mid].T < t) lo = mid + 1; else hi = mid;
            }
            return lo;
        }

        /// The run's last time: its duration, else its last sample's. The
        /// last sample can sit a frame before the finish (T-0297: 11.186
        /// vs a run of 11.197); past it the pose holds the last sample.
        public static float EndOf(Attempt a)
        {
            if (a == null || a.Samples.Count == 0) return 0f;
            return a.Duration > 0f ? a.Duration : a.Samples[a.Samples.Count - 1].T;
        }

        /// Position at t, interpolated; t is clamped to the run.
        public static Vector3 PositionAt(IList<RunSample> s, float t)
        {
            if (s == null || s.Count == 0) return Vector3.zero;
            int i = SampleIndex(s, t);
            if (i <= 0) return s[0].P;
            if (i >= s.Count) return s[s.Count - 1].P;
            float span = s[i].T - s[i - 1].T;
            float f = span <= 0f ? 1f : (t - s[i - 1].T) / span;
            return s[i - 1].P + (s[i].P - s[i - 1].P) * f;
        }

        /// The ghost at t: position, and the recorded look (interpolated, the
        /// short way round) - or, with no look track, the way it moved
        /// (`lastYaw` while it stands still), pitch 0 and the default eye.
        public static bool PoseAt(Attempt a, float t, float lastYaw, out GhostPose pose)
        {
            pose = default(GhostPose);
            if (a == null || a.Samples.Count == 0) return false;
            float end = EndOf(a);
            if (t > end) t = end;
            if (t < 0f) t = 0f;
            pose.P = PositionAt(a.Samples, t);

            if (a.Looks.Count > 0)
            {
                int i = LookIndex(a.Looks, t);
                LookSample l;
                if (i <= 0) l = a.Looks[0];
                else if (i >= a.Looks.Count) l = a.Looks[a.Looks.Count - 1];
                else
                {
                    LookSample l0 = a.Looks[i - 1], l1 = a.Looks[i];
                    float span = l1.T - l0.T;
                    float f = span <= 0f ? 1f : (t - l0.T) / span;
                    l.T = t;
                    l.Yaw = LerpAngle(l0.Yaw, l1.Yaw, f);
                    l.Pitch = l0.Pitch + (l1.Pitch - l0.Pitch) * f;
                    l.Eye = l0.Eye + (l1.Eye - l0.Eye) * f;
                }
                pose.Yaw = Wrap180(l.Yaw);
                pose.Pitch = l.Pitch;
                pose.Eye = l.Eye;
                pose.HasLook = true;
                return true;
            }

            pose.Yaw = HeadingAt(a, t, lastYaw);
            pose.Pitch = 0f;
            pose.Eye = DefaultEye;
            return true;
        }

        /// Where the run moved around t (horizontal), else `lastYaw`.
        public static float HeadingAt(Attempt a, float t, float lastYaw)
        {
            Vector3 p0 = PositionAt(a.Samples, t - HeadingWindow);
            Vector3 p1 = PositionAt(a.Samples, t + HeadingWindow);
            float dx = p1.x - p0.x, dz = p1.z - p0.z;
            if (dx * dx + dz * dz < MinHeadingMove * MinHeadingMove) return lastYaw;
            return (float)Math.Atan2(dx, dz) * Deg;
        }

        /// The wire figure's height from its feet (GhostBody.FeetBelow under
        /// the recorded position): the recorded eye + the top of the head (a
        /// crouch is shorter), else the body's.
        public static float FigureHeight(GhostPose g)
        {
            if (!g.HasLook) return GhostBody.Height;
            float h = GhostBody.FeetBelow + g.Eye + 0.33f;
            return h < 2.4f ? 2.4f : (h > 5f ? 5f : h);
        }

        // --- the camera views ------------------------------------------------------

        /// At the ghost's eye, with its recorded look.
        public static CamPose FirstPerson(GhostPose g)
        {
            CamPose c;
            c.Position = g.P + new Vector3(0f, g.HasLook ? g.Eye : DefaultEye, 0f);
            c.Pitch = Math.Max(-89f, Math.Min(89f, g.Pitch));
            c.Yaw = g.Yaw;
            return c;
        }

        // --- smoothing -----------------------------------------------------------

        /// The share of the way to a target covered in dt at `rate` per
        /// second - frame-rate independent (1 - e^(-rate dt)).
        public static float Alpha(float rate, float dt)
        {
            if (rate <= 0f) return 1f;
            if (dt <= 0f) return 0f;
            return 1f - (float)Math.Exp(-rate * dt);
        }

        /// Moves `current` toward `target`; a target further than
        /// SnapDistance (or a rate of 0) is taken at once.
        public static CamPose Smooth(CamPose current, CamPose target, float rate, float dt)
        {
            if (rate <= 0f || (target.Position - current.Position).sqrMagnitude > SnapDistance * SnapDistance) return target;
            float f = Alpha(rate, dt);
            CamPose c;
            c.Position = current.Position + (target.Position - current.Position) * f;
            c.Pitch = current.Pitch + (target.Pitch - current.Pitch) * f;
            c.Yaw = Wrap180(LerpAngle(current.Yaw, target.Yaw, f));
            return c;
        }

        public static string Label(ReplayView v)
        {
            switch (v)
            {
                case ReplayView.ThirdPerson: return "third person";
                case ReplayView.Free: return "free";
                default: return "first person";
            }
        }
    }

    // ------------------------------------------------------------------
    // The replay's own clock: the comparison run played back from any
    // time, paused, stepped and at a slower or faster speed. Real seconds
    // in, run seconds out; stops (paused) at the end.
    // ------------------------------------------------------------------
    public sealed class ReplayClock
    {
        public static readonly float[] Speeds = { 0.1f, 0.25f, 0.5f, 1f, 2f };
        public const int NormalSpeed = 3;

        public float T;
        public float Duration;
        public int SpeedIndex = NormalSpeed;
        public bool Paused;

        public float Speed { get { return Speeds[SpeedIndex]; } }
        public bool AtEnd { get { return T >= Duration; } }

        public void Start(float duration, float at)
        {
            Duration = Math.Max(0f, duration);
            T = Math.Max(0f, Math.Min(Duration, at));
            Paused = false;
        }

        /// Another run from the same time: a replay that stood stays standing (T-1368).
        public void Switch(float duration)
        {
            bool paused = Paused;
            Start(duration, T);
            Paused = paused;
        }

        public void Advance(float realDt)
        {
            if (Paused || realDt <= 0f) return;
            T += realDt * Speed;
            if (T >= Duration) { T = Duration; Paused = true; }
        }

        public void Seek(float delta)
        {
            T = Math.Max(0f, Math.Min(Duration, T + delta));
        }

        /// Play / pause; play at the end starts over.
        public void TogglePause()
        {
            if (Paused && AtEnd) T = 0f;
            Paused = !Paused;
        }

        public void Faster() { if (SpeedIndex < Speeds.Length - 1) SpeedIndex++; }
        public void Slower() { if (SpeedIndex > 0) SpeedIndex--; }
    }

    // ------------------------------------------------------------------
    // The ghost's body as GL lines: a capsule (rings, sides, rounded ends),
    // a head, an arrow out of the chest along its facing, and a short gaze
    // line from the head along its look. Fixed vertex count (MaxVertices),
    // written into a caller's array - no allocation per frame.
    // ------------------------------------------------------------------
    public static class GhostFigure
    {
        private const int Ring = 10;      // segments per body ring
        private const int Arc = 6;        // segments per half circle (even: one point at the pole)
        private const int HeadRing = 8;

        /// Vertices Build writes (line pairs).
        public const int Vertices = 3 * Ring * 2 + 8 + 4 * Arc * 2 + 3 * HeadRing * 2 + 6 + 2;
        public const float ArrowLength = 0.6f;
        public const float GazeLength = 0.5f;

        /// Body radius and head radius for a figure `height` tall.
        public static float BodyRadius(float height) { return 0.28f * height / ReplayCamera.DefaultHeight; }
        public static float HeadRadius(float height) { return 0.13f * height / ReplayCamera.DefaultHeight; }

        /// The figure standing at `feet`, facing `yaw`, looking at `pitch`.
        /// Returns the vertices written (Vertices, or 0 if `v` is too short).
        public static int Build(Vector3 feet, float yaw, float pitch, float height, Vector3[] v)
        {
            if (v == null || v.Length < Vertices) return 0;
            int n = 0;
            double ry = yaw * Math.PI / 180.0;
            float cy = (float)Math.Cos(ry), sy = (float)Math.Sin(ry);

            float r = BodyRadius(height);
            float hr = HeadRadius(height);
            float shoulder = height - 2f * hr - 0.04f * height / ReplayCamera.DefaultHeight;
            float c0 = r, c1 = Math.Max(r, shoulder - r);

            // Rings at the bottom, middle and top of the body's straight part.
            n = Circle(v, n, feet, cy, sy, c0, r, Ring);
            n = Circle(v, n, feet, cy, sy, (c0 + c1) * 0.5f, r, Ring);
            n = Circle(v, n, feet, cy, sy, c1, r, Ring);
            // Four sides.
            for (int k = 0; k < 4; k++)
            {
                float x = k == 0 ? r : k == 2 ? -r : 0f;
                float z = k == 1 ? r : k == 3 ? -r : 0f;
                v[n++] = W(feet, cy, sy, x, c0, z);
                v[n++] = W(feet, cy, sy, x, c1, z);
            }
            // Rounded ends: half circles in the forward and the side plane.
            for (int end = 0; end < 2; end++)
            {
                float centre = end == 0 ? c0 : c1;
                float dirY = end == 0 ? -1f : 1f;
                for (int plane = 0; plane < 2; plane++)
                    for (int s = 0; s < Arc; s++)
                    {
                        double a0 = Math.PI * s / Arc, a1 = Math.PI * (s + 1) / Arc;
                        v[n++] = ArcPoint(feet, cy, sy, centre, r, dirY, plane, a0);
                        v[n++] = ArcPoint(feet, cy, sy, centre, r, dirY, plane, a1);
                    }
            }

            // The head: three circles.
            float hc = height - hr;
            n = Circle(v, n, feet, cy, sy, hc, hr, HeadRing);
            for (int plane = 0; plane < 2; plane++)
                for (int s = 0; s < HeadRing; s++)
                {
                    double a0 = 2.0 * Math.PI * s / HeadRing, a1 = 2.0 * Math.PI * (s + 1) / HeadRing;
                    v[n++] = VerticalPoint(feet, cy, sy, hc, hr, plane, a0);
                    v[n++] = VerticalPoint(feet, cy, sy, hc, hr, plane, a1);
                }

            // The facing arrow, out of the chest.
            float chest = shoulder * 0.75f;
            Vector3 from = W(feet, cy, sy, 0f, chest, r);
            Vector3 tip = W(feet, cy, sy, 0f, chest, r + ArrowLength);
            float barb = ArrowLength * 0.35f;
            v[n++] = from; v[n++] = tip;
            v[n++] = tip; v[n++] = W(feet, cy, sy, barb * 0.6f, chest, r + ArrowLength - barb);
            v[n++] = tip; v[n++] = W(feet, cy, sy, -barb * 0.6f, chest, r + ArrowLength - barb);

            // The gaze: from the head along the look.
            Vector3 head = feet + new Vector3(0f, hc, 0f);
            v[n++] = head;
            v[n++] = head + ReplayCamera.Direction(pitch, yaw) * (hr + GazeLength);
            return n;
        }

        private static Vector3 W(Vector3 feet, float cy, float sy, float x, float y, float z)
        {
            return new Vector3(feet.x + x * cy + z * sy, feet.y + y, feet.z - x * sy + z * cy);
        }

        private static int Circle(Vector3[] v, int n, Vector3 feet, float cy, float sy, float y, float r, int segs)
        {
            for (int s = 0; s < segs; s++)
            {
                double a0 = 2.0 * Math.PI * s / segs, a1 = 2.0 * Math.PI * (s + 1) / segs;
                v[n++] = W(feet, cy, sy, r * (float)Math.Cos(a0), y, r * (float)Math.Sin(a0));
                v[n++] = W(feet, cy, sy, r * (float)Math.Cos(a1), y, r * (float)Math.Sin(a1));
            }
            return n;
        }

        // A point of a half circle below (dirY -1) or above (+1) a ring at
        // height `centre`; plane 0 = the forward plane, 1 = the side plane.
        private static Vector3 ArcPoint(Vector3 feet, float cy, float sy, float centre, float r, float dirY, int plane, double a)
        {
            float h = r * (float)Math.Cos(a);
            float up = dirY * r * (float)Math.Sin(a);
            return plane == 0 ? W(feet, cy, sy, 0f, centre + up, h) : W(feet, cy, sy, h, centre + up, 0f);
        }

        private static Vector3 VerticalPoint(Vector3 feet, float cy, float sy, float centre, float r, int plane, double a)
        {
            float h = r * (float)Math.Cos(a);
            float up = r * (float)Math.Sin(a);
            return plane == 0 ? W(feet, cy, sy, 0f, centre + up, h) : W(feet, cy, sy, h, centre + up, 0f);
        }
    }


    // ------------------------------------------------------------------
    // The on-screen replay bar's maths (T-0369): the timeline's pixel <->
    // time, and the splits the watched run had reached at a replay time
    // (the splits panel and the big timer follow the replay, author
    // 2026-10-16). Pure.
    // ------------------------------------------------------------------
    public static class ReplayBar
    {
        // The replay's binds (T-0776; T-0783 round 5: views by V alone, 1 / 2 / 3 the SPLITS /
        // INPUTS / ACTIONS words, RIGHT CLICK the cursor), PracticeRunModule.Camera's order.
        public const int Pause = 0, Back = 1, Forward = 2, Back5 = 3, Forward5 = 4, FrameBack = 5, FrameForward = 6,
                         Slower = 7, Faster = 8, View = 9, Splits = 10, Inputs = 11, Actions = 12, Cursor = 13;
        public const int KeyCount = 14;

        /// The key row's items after ESC DONE (mock rp): pause, 5 s, 1 s, a frame, the speed, the cursor; FLY's three in the free view; the wheel's zoom in the player view.
        public const int ItemPause = 0, ItemFive = 1, ItemOne = 2, ItemFrame = 3, ItemSpeed = 4, ItemCursor = 5,
                         ItemFly = 6, ItemUpDown = 7, ItemFast = 8, ItemZoom = 9, Items = 10;
        public static readonly string[] Words = { "PAUSE", "5 S", "1 S", "FRAME", "SPEED", "CURSOR", "FLY", "DOWN / UP", "FAST", "ZOOM" };
        public const string PlayWord = "PLAY";

        /// The bar's words with their keys (mock rp): SPLITS / INPUTS / ACTIONS, then the views.
        public static readonly string[] ShowWords = { "SPLITS", "INPUTS", "ACTIONS" };
        public static readonly string[] ViewWords = { "PLAYER", "FREE CAM" };   // author, 2026-12-22; the wheel moves PLAYER between first and third person (OrbitView)

        /// The view's word on the bar and on Views > REPLAY.
        public static int WordOf(ReplayView v) { return v == ReplayView.Free ? 1 : 0; }

        /// Why ACTIONS cannot list the watched run's actions now (forest-ux I-0216), or null: the list
        /// sits under the splits in the timer, so it needs SPLITS on and a run with splits (a
        /// recording has none). Meanwhile ACTIONS greys and the clock line keeps naming the last action.
        public static string ActionsBlocked(bool splitsShown, bool recording, bool timingOn)
        {
            if (!timingOn) return "ACTIONS: Timing is off - Settings > GENERAL.";
            if (recording) return "ACTIONS: a recording has no splits to list its actions under - the last one shows beside the clock.";
            if (!splitsShown) return "ACTIONS lists the actions under the splits: turn SPLITS on first.";
            return null;
        }

        /// Why SPLITS cannot show the watched run's splits (T-1251), or null: they are drawn in the timer,
        /// which is gone with Timing off.
        public static string SplitsBlocked(bool timingOn)
        {
            return timingOn ? null : "SPLITS: Timing is off - Settings > GENERAL.";
        }

        /// Why INPUTS cannot show the watched run's inputs (T-0971), or null: a run saved without
        /// them (older recordings) has nothing to draw, and the live keys are not shown instead.
        public static string InputsBlocked(bool runHasInputs)
        {
            return runHasInputs ? null : "INPUTS: this run has no recorded inputs.";
        }

        /// The Runs tab's replay camera help, from the bound keys (`replay` by the constants
        /// above; `fly`: forward, left, back, right, down, up, fast).
        public static string Help(string[] replay, string[] fly)
        {
            return "Plays the comparison run back and follows its ghost (a recording made here: Recordings, above). " +
                   "Close this window to use the keys: " + K(replay[Pause]) + " play / pause, " +
                   K(replay[Back5]) + " / " + K(replay[Forward5]) + " 5 s back / on (" + K(replay[Back]) + " / " + K(replay[Forward]) + " 1 s), " +
                   K(replay[FrameBack]) + " and " + K(replay[FrameForward]) + " one frame, " +
                   K(replay[Faster]) + " / " + K(replay[Slower]) + " faster / slower, " +
                   K(replay[View]) + " the next view, " + K(replay[Splits]) + " / " + K(replay[Inputs]) + " / " + K(replay[Actions]) +
                   " the splits, inputs and actions, " + K(replay[Cursor]) + " frees the cursor for the bar, Esc stops. " +
                   "At the end " + K(replay[Pause]) + " plays it from the start; the restart key does nothing in a replay. " +
                   "The player view opens in first person: scroll out for third person, where the mouse turns the view around the runner and the wheel zooms; scroll in for first person again. Free cam: " + K(fly[0]) + " " + K(fly[1]) + " " + K(fly[2]) + " " + K(fly[3]) + " fly, " +
                   K(fly[4]) + " / " + K(fly[5]) + " down / up, " + K(fly[6]) + " faster. " +
                   "First person shows where the runner looked, with their arms and held item, for runs recorded from this version on; older runs face where they moved.";
        }

        private static string K(string name) { return string.IsNullOrEmpty(name) ? "-" : name; }

        /// Where x sits along a track from `left`, `width` wide: 0 to 1.
        public static float Fraction(float x, float left, float width)
        {
            if (width <= 0f) return 0f;
            return Math.Max(0f, Math.Min(1f, (x - left) / width));
        }

        /// The replay time under x on the timeline.
        public static float TimeAt(float x, float left, float width, float duration)
        {
            return Fraction(x, left, width) * Math.Max(0f, duration);
        }

        /// The x of replay time t on the timeline (the ends clamp).
        public static float PixelOf(float t, float duration, float left, float width)
        {
            if (duration <= 0f) return left;
            return left + Math.Max(0f, Math.Min(1f, t / duration)) * width;
        }

        /// The watched run's split times as its clock stands: a checkpoint
        /// not reached yet is NaN, the last row is its end. `into` is one
        /// per row (rows = checkpoints + the end), written in place. As
        /// SplitStats.SplitsOf: the checkpoints are trusted only when the
        /// run kept one per checkpoint of this table (rows - 1), else only
        /// its end is known.
        public static void WatchTimes(float[] splits, float duration, float t, float[] into)
        {
            int rows = into.Length;
            bool trusted = splits != null && splits.Length == rows - 1;
            for (int i = 0; i < rows; i++)
            {
                float v = float.NaN;
                if (i == rows - 1) { if (duration > 0f && t >= duration) v = duration; }
                else if (trusted && !float.IsNaN(splits[i]) && splits[i] <= t) v = splits[i];
                into[i] = v;
            }
        }

        /// The watched run's checkpoint times for the timeline's ticks: its
        /// splits when it kept one per checkpoint of a table of `rows`
        /// (rows - 1), else none (the same trust rule as WatchTimes).
        public static float[] TickTimes(float[] splits, int rows)
        {
            return splits != null && splits.Length == rows - 1 ? splits : null;
        }

        /// The row the splits window centres on: the last one that is the
        /// current row or has a time.
        public static int FocusRow(bool[] current, float[] times, int rows)
        {
            int focus = 0;
            for (int r = 0; r < rows && r < times.Length; r++)
                if ((current != null && r < current.Length && current[r]) || !float.IsNaN(times[r])) focus = r;
            return focus;
        }
    }
}
