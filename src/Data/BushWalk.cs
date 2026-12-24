using System.Collections.Generic;
using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // How the runner's place in a replay goes through the bushes (T-2153):
    // a bush takes how fast and which way somebody comes in once, as they
    // come in, and lets go only when they walk out. So after a jump on the
    // bar the visitor (Game/BushVisitor) first leaves for good, then stands
    // unseen at the new place until the bushes there have come, and comes in
    // the way the run did.
    // ------------------------------------------------------------------
    public sealed class BushWalk
    {
        public enum Step { Follow, Leave, Stand, Enter }

        public const float JumpFar = 3f;       // metres in one frame: no walk
        public const float JumpLong = 1f;      // seconds of the run in one frame
        public const float Settle = 0.4f;      // the game's seconds until the bushes round a new place are there (a guess, T-2153.md step 4)
        public const float Reach = 1.2f;       // metres: about where the runner came into the bush they stand in
        public const float LookBack = 60f;     // seconds of the run
        public const float FullSpeed = 8f;     // the game's own: m/s that count as 1
        public const float MostSpeed = 1.5f;
        private const float Stride = 0.1f;

        private enum At { Out, Standing, In }
        private At _at;
        private float _t, _leftFixed, _stoodAt;
        private Vector3 _p;

        /// It is out of every bush: a new replay, or its object is new.
        public void Reset(float fixedNow)
        {
            _at = At.Out;
            _leftFixed = fixedNow;
        }

        /// What to do in this frame. `now` and `fixedNow` are the game's time and the time of its last physics step.
        public Step Next(float t, Vector3 p, float now, float fixedNow)
        {
            bool jump = _at != At.Out && (t < _t - 0.001f || t - _t > JumpLong || (p - _p).sqrMagnitude > JumpFar * JumpFar);
            _t = t;
            _p = p;
            if (jump)
            {
                bool inside = _at == At.In;
                _at = At.Out;
                _leftFixed = fixedNow;
                if (inside) return Step.Leave;
            }
            if (_at == At.Out)
            {
                // A step of the physics has to see it far off, or the bush never hears that it left.
                if (fixedNow <= _leftFixed) return Step.Leave;
                _at = At.Standing;
                _stoodAt = now;
                return Step.Stand;
            }
            if (_at == At.Standing)
            {
                if (now - _stoodAt < Settle) return Step.Stand;
                _at = At.In;
                return Step.Enter;
            }
            return Step.Follow;
        }

        /// How the run came to where it is at `t`: which way, and how fast by the game's measure. False = it was always there.
        public static bool CameIn(IList<RunSample> samples, float t, out Vector3 way, out float speed)
        {
            way = Vector3.zero;
            speed = 0f;
            if (samples == null || samples.Count == 0) return false;
            Vector3 here = ReplayCamera.PositionAt(samples, t), after = here;
            float stop = Mathf.Max(samples[0].T, t - LookBack);
            for (float u = t - Stride; u >= stop; u -= Stride)
            {
                Vector3 q = ReplayCamera.PositionAt(samples, u);
                float far = (here - q).magnitude;
                if (far > Reach)
                {
                    way = (here - q) * (1f / far);
                    speed = Mathf.Min((after - q).magnitude / Stride / FullSpeed, MostSpeed);
                    return true;
                }
                after = q;
            }
            return false;
        }
    }
}
