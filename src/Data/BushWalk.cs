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
        public enum Step { Follow, Keep, Leave, Stand, Enter }

        public const float JumpFar = 3f;       // metres in one frame: no walk
        public const float JumpLong = 0.9f;    // seconds of the run in one frame (the Forward key: 1)
        public const float StepFar = 1.2f;     // the same over a pause: play begins with two frames' walk (8 m/s, twice the pace, 30 fps: 1.1), more was stepped or dragged
        public const float StepLong = 0.3f;
        public const float Settle = 0.1f;      // the game's seconds it stands unseen
        public const float HoldFor = 2f;       // the game's seconds a bush may still come round it (near views take 0.5 to 1)
        public const float Reach = 1.2f;       // metres: about where the runner came into the bush they stand in
        public const float Least = 0.3f;       // metres: less is no walk
        public const float LookBack = 60f;     // seconds of the run
        private const float Still = 0.02f;     // metres a stride: it stands
        private const int Strides = 3;         // of standing: it stopped
        private const float Inside = 0.7f;     // metres: about the bush's half
        private const float LeapSpeed = 30f;   // m/s
        private const float Trails = 4f;       // seconds: a leap longer ago is out of the listener's speed
        private const float Frame = 1f / 60f;
        public const float FullSpeed = 8f;     // the game's own: m/s that count as 1
        public const float MostSpeed = 1.5f;
        private const float Stride = 0.1f;

        private enum At { Out, Standing, In }
        private At _at;
        private float _t, _now, _leftFixed, _stoodAt, _holdTo;
        private int _ran;
        private bool _stood;
        private Vector3 _p;

        /// A bush that comes up round it now is to take the way the run came in, not the way it stands.
        public bool Held { get { return _at == At.In && _now < _holdTo; } }

        // Only a bush that is just met may take that: the others go by the listener's speed in
        // every frame, and one that lies still would spring up again. So the speed is lent for
        // the step of the physics alone, and stays lent only if a bush took it.
        private bool _lent, _met;
        private float _own;

        /// Before a step of the physics, `own` the listener's speed. True = lend it the run's.
        public bool Lend(float own)
        {
            _lent = Held;
            _own = own;
            _met = false;
            return _lent;
        }

        /// A bush met it in this step.
        public void Meet() { _met = true; }

        /// After the step. True = give the listener its own speed back.
        public bool Return(out float own)
        {
            own = _own;
            bool back = _lent && !_met;
            _lent = false;
            return back;
        }

        /// It is out of every bush: a new replay, or its object is new.
        public void Reset(float fixedNow)
        {
            _at = At.Out;
            _leftFixed = fixedNow;
            _stood = false;
        }

        /// What to do in this frame. `now` and `fixedNow` are the game's time and the time of its last physics step.
        public Step Next(float t, Vector3 p, float now, float fixedNow)
        {
            bool stands = now <= _now;
            _now = now;
            if (stands && _at == At.In)
            {
                // No bush and no listener sees a move now: what was moved shows once the time runs.
                _stood = true;
                return Step.Keep;
            }
            float far = _stood ? StepFar : JumpFar;
            bool jump = _at != At.Out && (t < _t - 0.001f || t - _t > (_stood ? StepLong : JumpLong) || (p - _p).sqrMagnitude > far * far);
            _t = t;
            _p = p;
            if (jump)
            {
                bool inside = _at == At.In;
                _stood = false;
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
                _ran = stands ? 0 : _ran + 1;
                if (_ran < 2 || now - _stoodAt < Settle) return Step.Stand;
                _at = At.In;
                _holdTo = now + HoldFor;
                return Step.Enter;
            }
            // The listener's speed falls to nothing in a pause and grows slowly: the next bush is not to feel it.
            if (_stood) _holdTo = now + HoldFor;
            _stood = false;
            return Step.Follow;
        }

        /// How the run came to where it is at `t`: which way, and how fast by the game's measure: what the runner's own
        /// listener said as they came in, or at most since (I-1565: the first step of a short walk alone has hardly
        /// any speed). False = it was always there.
        public static bool CameIn(IList<RunSample> samples, float t, out Vector3 way, out float speed)
        {
            way = Vector3.zero;
            speed = 0f;
            if (samples == null || samples.Count == 0) return false;
            Vector3 here = ReplayCamera.PositionAt(samples, t), from = here, after = here;
            int stood = 0;
            float stop = Mathf.Max(samples[0].T, t - LookBack), off = 0f, came = t;
            int i = Mathf.Min(ReplayCamera.SampleIndex(samples, t), samples.Count - 1);
            for (float u = t - Stride; u >= stop && off <= Reach; u -= Stride)
            {
                while (i > 0 && samples[i].T > u && !Leapt(samples, i)) i--;
                // Not past where it was put: the walk since then is how it came, or the leap when there was none.
                bool put = i > 0 && samples[i].T > u;
                if (put && off < Least) { from = samples[i - 1].P; off = (here - from).magnitude; came = samples[i].T; break; }
                if (put) break;
                Vector3 q = ReplayCamera.PositionAt(samples, u);
                float far = (here - q).magnitude;
                stood = (after - q).sqrMagnitude < Still * Still ? stood + 1 : 0;
                after = q;
                // It stopped before the bush and walked in from there. After less than that it only shuffled about
                // inside: the bush still lies as it was come into before.
                if (stood >= Strides && off >= Inside) break;
                if (far <= off + Still) continue;      // the latest moment it was that far off
                off = far;
                from = q;
                came = u;
            }
            if (off < Least) return false;
            way = (here - from) * (1f / off);
            speed = Mathf.Min(Listened(samples, came, t), MostSpeed);
            return true;
        }

        private static bool Leapt(IList<RunSample> samples, int i)
        {
            float far = (samples[i].P - samples[i - 1].P).magnitude;
            return far > JumpFar && far > (samples[i].T - samples[i - 1].T) * LeapSpeed;
        }

        // The game's touchBendingPlayerListener along the run's way (IL, tasks/notes/T-2153-answers.md): its speed trails
        // the runner's, up twice as fast as down, and a leap stays in it for seconds. The most it says from `from` to `to`.
        private static float Listened(IList<RunSample> samples, float from, float to)
        {
            float k = (1f - (float)System.Math.Exp(-20f * Frame)) * 0.75f, speed = 0f, most = 0f;
            float u = Mathf.Max(samples[0].T, from - Trails);
            Vector3 was = ReplayCamera.PositionAt(samples, u);
            while ((u += Frame) <= to)
            {
                Vector3 p = ReplayCamera.PositionAt(samples, u);
                float now = (p - was).magnitude / Frame / FullSpeed;
                speed += (now - speed) * k * (now < speed ? 0.125f : 0.25f);
                was = p;
                if (u >= from && speed > most) most = speed;
            }
            return most;
        }
    }
}
