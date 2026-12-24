using System.Collections.Generic;
using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // How the runner's place in a replay goes through the bushes (T-2153):
    // a bush takes how fast and which way somebody comes in once, as they
    // come in, and lets go only when they walk out. So after a jump on the
    // bar the visitor (Game/BushVisitor) first leaves for good, then stands
    // unseen at the new place for a moment, and comes in the way the run
    // did; a bush that comes up round it a little later still gets that.
    // ------------------------------------------------------------------
    public sealed class BushWalk
    {
        public enum Step { Follow, Leave, Stand, Enter }

        public const float JumpFar = 3f;       // metres in one frame: no walk
        public const float JumpLong = 0.9f;    // seconds of the run in one frame (the Forward key: 1)
        public const float Settle = 0.1f;      // the game's seconds it stands unseen
        public const float HoldFor = 2f;       // the game's seconds a bush may still come round it (near views take 0.5 to 1)
        public const float Reach = 1.2f;       // metres: about where the runner came into the bush they stand in
        public const float LookBack = 60f;     // seconds of the run
        public const float FullSpeed = 8f;     // the game's own: m/s that count as 1
        public const float MostSpeed = 1.5f;
        private const float Stride = 0.1f;

        private enum At { Out, Standing, In }
        private At _at;
        private float _t, _now, _leftFixed, _stoodAt, _holdTo;
        private int _ran;
        private bool _stood;
        private Vector3 _p;

        /// Whoever meets it now takes the way the run came in, not the way it stands or leapt here.
        public bool Held { get { return _at == At.In && _now < _holdTo; } }

        /// It is out of every bush: a new replay, or its object is new.
        public void Reset(float fixedNow)
        {
            _at = At.Out;
            _leftFixed = fixedNow;
        }

        /// What to do in this frame. `now` and `fixedNow` are the game's time and the time of its last physics step.
        public Step Next(float t, Vector3 p, float now, float fixedNow)
        {
            bool stands = now <= _now, moved = t != _t || (p - _p).sqrMagnitude > 0f;
            // Stepped or dragged while the game's time stands: no walk either, the listener sees none of it.
            bool jump = _at != At.Out && (t < _t - 0.001f || t - _t > JumpLong || (p - _p).sqrMagnitude > JumpFar * JumpFar || (stands && moved));
            _t = t;
            _p = p;
            _now = now;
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
                if (stands || fixedNow <= _leftFixed) return Step.Leave;
                _at = At.Standing;
                _stoodAt = now;
                _ran = 0;
                return Step.Stand;
            }
            if (_at == At.Standing)
            {
                // Two frames in which time ran: by then the listener has the leap here behind it.
                if (!stands) _ran++;
                if (stands || _ran < 2 || now - _stoodAt < Settle) return Step.Stand;
                _at = At.In;
                _holdTo = now + HoldFor;
                _stood = false;
                return Step.Enter;
            }
            // The listener's speed falls to nothing in a pause: the way goes on as it was.
            if (_stood && !stands) _holdTo = now + HoldFor;
            _stood = stands;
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
