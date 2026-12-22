using System;
using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The ghost as the player's own model (T-0979): the numbers of the
    // game's body and what a run without the recorded animation still tells
    // about it. Pure; the model itself is Game/ArmsReplica.
    //
    // The recorded position is the CENTRE of the player's capsule (4.7 high
    // standing), not the feet: the body hangs 2.35 under it (game-notes *A
    // copy of the player's body*).
    // ------------------------------------------------------------------
    public static class GhostBody
    {
        /// The body's height standing, and its feet under the recorded position.
        public const float Height = 4.7f;
        public const float FeetBelow = Height * 0.5f;

        /// The body's top over the recorded position crouched (the 3 m
        /// capsule, centre -0.85); standing it is FeetBelow.
        public const float CrouchedTop = 0.65f;

        /// How far round its middle the body touches a zone (T-1288,
        /// Data/PlayerBody): the game's own capsule radius, which is where the
        /// model ends in front as well (measured 2026-12-22: at a sprint the
        /// toe joint reaches 0.53, the hands 0.13, the head stays behind).
        public const float TouchRadius = 0.66f;

        /// The run lines are drawn at the feet, LineAbove over them (the
        /// author, 2026-12-22: at the capsule's centre they sat by the
        /// camera and got in the way). Crouched the feet stay at FeetBelow
        /// (the 3 m capsule's centre is -0.85; game-notes *The axe ground
        /// smash*). LineAbove keeps the line off the ground, as the Views
        /// preview's sample path (PreviewRigMath.PathWorld).
        public const float LineAbove = 0.12f;
        public const float LineDrop = FeetBelow - LineAbove;

        /// Feet sunk into the ground (beach sand: ~0.24 m, PC tester
        /// 2026-12-22) would put a line drawn at the feet under it: where the
        /// terrain is above the feet by at most SinkMax, the line is kept
        /// LineAbove over the terrain instead. More than that the terrain is
        /// a roof (a cave under the island), and terrain under the feet (a
        /// building, water, a slope's lower side) changes nothing.
        public const float SinkMax = 0.5f;

        /// A recorded centre height raised so its line (drawn LineDrop under
        /// it) stays LineAbove over `ground` (NaN: no terrain known).
        public static float OverGround(float centreY, float ground)
        {
            if (float.IsNaN(ground)) return centreY;
            float sunk = ground - (centreY - FeetBelow);
            return sunk > 0f && sunk <= SinkMax ? ground + FeetBelow : centreY;
        }

        /// The horizontal speed at which the game's `overallSpeed` reads 1
        /// (live: 6.4 m/s = 1.12, 12.8 m/s = 2.24).
        public const float SpeedUnit = 5.71f;
        /// The speed floats never get past this (a teleport in the path).
        public const float MaxGait = 2.5f;

        /// The animator's speed floats at `t` from the path alone, for a run
        /// with no recorded animation: overall, forward (negative = backwards)
        /// and sideways (right positive) of the facing `yaw`. Averaged over
        /// ReplayCamera.HeadingWindow each side, as the game smooths its own.
        public static void Gait(Attempt a, float t, float yaw, out float overall, out float forward, out float side)
        {
            overall = 0f; forward = 0f; side = 0f;
            if (a == null || a.Samples.Count < 2) return;
            float from = Math.Max(a.Samples[0].T, t - ReplayCamera.HeadingWindow);
            float to = Math.Min(a.Samples[a.Samples.Count - 1].T, t + ReplayCamera.HeadingWindow);
            float dt = to - from;
            if (dt < 0.02f) return;
            Vector3 d = (ReplayCamera.PositionAt(a.Samples, to) - ReplayCamera.PositionAt(a.Samples, from)) * (1f / (dt * SpeedUnit));
            d.y = 0f;
            float len = d.magnitude;
            if (len > MaxGait) { d = d * (MaxGait / len); len = MaxGait; }
            Vector3 f = ReplayCamera.Forward(yaw), r = ReplayCamera.Right(yaw);
            overall = len;
            forward = d.x * f.x + d.z * f.z;
            side = d.x * r.x + d.z * r.z;
        }

        // Beside the runner in a live run the body blocks the view (every run
        // starts inside its ghost), so it is not drawn near the camera. Two
        // distances (m), or it would flicker at one.
        public const float NearGone = 4.5f;
        public const float NearWhole = 6f;

        /// The ghost is drawn for a camera `from` its recorded position (camera
        /// minus ghost); `shown`: it was the last time. Measured to the body,
        /// not to its centre.
        public static bool NearShown(bool shown, Vector3 from)
        {
            float up = Math.Max(0f, Math.Abs(from.y) - FeetBelow);
            float d = (float)Math.Sqrt(from.x * from.x + from.z * from.z + up * up);
            return d > (shown ? NearGone : NearWhole);
        }

        /// From here up the figure has the game's own look; below, a tint.
        public const float SolidFrom = 0.995f;
        /// Below this it is not drawn at all.
        public const float GoneBelow = 0.01f;

        /// What the ghost's colours are multiplied by at an opacity (linear
        /// light): nothing changed at 1, a cold blue towards 0. It stays solid:
        /// see-through cannot be drawn against the game's sky.
        public static Vector3 Tint(float opacity)
        {
            float k = opacity >= SolidFrom ? 0f : 1f - Math.Max(0f, opacity);
            return new Vector3(1f - 0.8f * k, 1f - 0.25f * k, 1f + 0.8f * k);
        }
    }
}
