using System;
using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The replay's PLAYER view (author, 2026-12-22: "by default it's in first
    // person ... if you scroll out, then obviously you'd get the third person
    // view"): first person until a notch of the wheel out, which opens third
    // person at its closest; a notch in from there is first person again.
    // Third person ("move your camera
    // pivoted and centered on the player, with zooming in/out DOES NOT SHIFT
    // CAMERA AUTOMATICALLY"): the camera on a sphere around the ghost. The
    // ghost's position moves it; the angle and the distance are the viewer's
    // alone. It opens the way the runner faces. No wall test: pulling it in would be a zoom nobody asked for.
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

        /// First person: the camera is the runner's eye.
        public bool Inside { get; private set; }
        /// The part of a notch the border was pushed with: a touchpad sends tenths of one.
        private float _push;

        /// Scrolled this much across the border (a wheel sends whole notches).
        private const float Step = 0.95f;

        public OrbitView() { Inside = true; }

        /// A new replay: first person.
        public void Forget() { _set = false; Inside = true; _push = 0f; }

        /// The wheel's notches this frame, up is closer. True when the view went over the
        /// border between first and third person; the border takes a notch of its own, so
        /// the one that arrives at the closest place never goes on into first person.
        public bool Wheel(float notches)
        {
            if (notches == 0f) return false;
            bool atBorder = Inside ? notches < 0f : notches > 0f && Distance <= MinDistance * 1.001f;
            if (!atBorder) { _push = 0f; if (!Inside) Zoom(notches); return false; }
            _push += Math.Abs(notches);
            if (_push < Step) return false;
            _push = 0f;
            Inside = !Inside;
            if (!Inside) { Distance = MinDistance; _set = false; }
            return true;
        }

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

        /// The camera for the ghost at `g`: only the first call after it opened reads its facing.
        public CamPose Around(GhostPose g)
        {
            if (!_set) { _set = true; Yaw = g.Yaw; Pitch = DefaultPitch; }
            return At(g.Body, Pitch, Yaw, Distance);
        }
    }
}
