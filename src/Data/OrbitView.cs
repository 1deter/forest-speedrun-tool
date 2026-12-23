using System;
using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The replay's third person view (author, 2026-12-22: "move your camera
    // pivoted and centered on the player, with zooming in/out DOES NOT SHIFT
    // CAMERA AUTOMATICALLY"): the camera on a sphere around the ghost. The
    // ghost's position moves it; the angle and the distance are the viewer's
    // alone. A replay opens it behind the runner; the zoom stays from replay
    // to replay. No wall test: pulling it in would be a zoom nobody asked for.
    // The website's Follow is the same rule (site map3d.js). Pure, tested.
    // ------------------------------------------------------------------
    public sealed class OrbitView
    {
        /// Metres. The body is 4.7 high (GhostBody): all of it is in view from 7.
        public const float DefaultDistance = 7f, MinDistance = 2f, MaxDistance = 60f;
        /// One notch of the wheel.
        public const float ZoomStep = 1.15f;
        /// Looking down at the runner when it opens.
        public const float DefaultPitch = 17f;
        /// The centre above the recorded position (the body's middle): the chest.
        public const float Above = 0.9f;
        private const float MaxPitch = 89f;

        public float Pitch = DefaultPitch, Yaw, Distance = DefaultDistance;
        private bool _set;

        /// The next Around opens behind the runner again (a new replay).
        public void Forget() { _set = false; }

        /// The mouse's move in degrees (right and up positive).
        public void Turn(float right, float up)
        {
            Yaw = ReplayCamera.Wrap180(Yaw + right);
            Pitch = Math.Max(-MaxPitch, Math.Min(MaxPitch, Pitch - up));
        }

        /// The wheel's notches: up is closer.
        public void Zoom(float notches)
        {
            if (notches == 0f) return;
            Distance = Math.Max(MinDistance, Math.Min(MaxDistance, Distance * (float)Math.Pow(ZoomStep, -notches)));
        }

        /// The camera `distance` from the chest of a ghost at `p`, looking at it at these angles.
        public static CamPose At(Vector3 p, float pitch, float yaw, float distance)
        {
            CamPose c;
            c.Position = p + new Vector3(0f, Above, 0f) - ReplayCamera.Direction(pitch, yaw) * distance;
            c.Pitch = pitch;
            c.Yaw = yaw;
            return c;
        }

        /// The camera for the ghost at `g`: only the first call of a replay reads its facing.
        public CamPose Around(GhostPose g)
        {
            if (!_set) { _set = true; Yaw = g.Yaw; Pitch = DefaultPitch; }
            return At(g.P, Pitch, Yaw, Distance);
        }
    }
}
