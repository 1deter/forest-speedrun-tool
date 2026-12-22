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

        // Beside the runner in a live run the body is solid enough to block
        // the view (every run starts inside its ghost): gone up to NearGone
        // metres from the camera, whole again from NearWhole.
        public const float NearGone = 2.5f;
        public const float NearWhole = 6f;

        /// The ghost's share of its opacity for a camera `from` its recorded
        /// position (camera minus ghost): measured to the body, not to its centre.
        public static float NearFade(Vector3 from)
        {
            float up = Math.Max(0f, Math.Abs(from.y) - FeetBelow);
            float d = (float)Math.Sqrt(from.x * from.x + from.z * from.z + up * up);
            float f = (d - NearGone) / (NearWhole - NearGone);
            return f < 0f ? 0f : (f > 1f ? 1f : f);
        }

        /// From here up the figure is drawn with the game's own materials;
        /// below, see-through ones.
        public const float SolidFrom = 0.995f;
        /// Below this it is not drawn at all.
        public const float GoneBelow = 0.01f;
    }
}
