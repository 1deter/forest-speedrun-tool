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
    // All of it takes the game's time, which a paused replay has none of
    // after a short jump (a far one is given some): Waits says so (T-2848).
    // ------------------------------------------------------------------
    public sealed class BushWalk
    {
        public enum Step { Follow, Keep, Leave, Stand, Enter, Halt, GoOn }

        public const float JumpFar = 3f;       // metres in one frame: no walk
        public const float JumpLong = 0.9f;    // seconds of the run in one frame (the Forward key: 1)
        public const float StepFar = 1.2f;     // the same over a pause: play begins with two frames' walk (8 m/s, twice the pace, 30 fps: 1.1), more was stepped or dragged
        public const float StepLong = 0.3f;
        public const float Settle = 0.1f;      // the game's seconds it stands unseen
        public const float HoldFor = 2f;       // the game's seconds a bush may still come round it (near views take 0.5 to 1)
        public const float LookBack = 60f;     // seconds of the run
        private const float Trails = 4f;       // seconds: a leap longer ago is out of the listener's speed
        private const float Frame = 1f / 60f;
        public const float FullSpeed = 8f;     // the game's own: m/s that count as 1
        public const float MostSpeed = 1.5f;
        private const float Stride = 0.1f;

        /// The player's body goes on only in the steps of the physics, with nothing between them (game-notes *Player physics
        /// numbers*). Above 60 frames a second their listener so sees frames with a whole step and frames with none, and as it
        /// falls half as fast as it rises it says more than they walk: 1.6 times at 255 frames (I-1322, T-2859: worked out, and it
        /// fits what was read in game; the steps themselves were not watched).
        public const float Physics = 60f;

        /// The run's time at the last step of the physics by `t`, where the player's own listener saw them. Shown at another pace
        /// the steps are as many a second of the watcher's, so that a step takes as many frames as in the run.
        public static float Stepped(float t, float pace = 1f)
        {
            double steps = Physics / (double)pace;
            return (float)(System.Math.Floor(t * steps + 0.001) / steps);
        }

        /// The usual length of a frame, from the last one's: a hitch moves it no further than any other frame.
        public static float Usual(float usual, float frame)
        {
            return frame <= 0f ? usual : Mathf.Clamp(frame, usual / 1.05f, usual * 1.05f);
        }

        // Frames for one step of the physics.
        private static float Share(float fps) { return Mathf.Max(1f, fps / Physics); }

        // MostSpeed as the listener says it at that frame rate: walking evenly it comes to this times the speed.
        private static float Most(float fps) { return MostSpeed * 2f * Share(fps) / (Share(fps) + 1f); }
        public const float Radius = 0.66f, Tall = 4.7f;    // the visitor's: the player's own (live, 2026-12-24)
        private const float Straight = Tall / 2f - Radius;

        /// The player's second collider, on the same object: the head's ball (live, 2026-12-22). A bush bends once for each (T-2859).
        public const float HeadRadius = 0.6f, HeadUp = 1.76f;

        private enum At { Out, Standing, In }
        private At _at;
        private float _t, _now, _leftFixed, _stoodAt, _holdTo;
        private int _ran;
        private bool _stood;
        private Vector3 _p;

        /// The game's time stands, and it is not yet where the runner is: MoveIn of it would bring it there, if there is a bush.
        public bool Waits { get; private set; }
        public const float MoveIn = 0.5f;      // seconds: a step to leave, Settle, two frames and a step to meet the bush, at 15 fps too

        /// A bush that comes up round it now is to take the way the run came in, not the way it stands.
        public bool Held { get { return _at == At.In && _now < _holdTo; } }

        // Only a bush that is just met may take that: the others go by the listener's speed in
        // every frame, and one that lies still would spring up again. So the speed is lent for
        // the step of the physics alone, and stays lent only if a bush took it that can't be told how far it swayed.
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

        /// A bush met it in this step, and can't be told how far it has swayed: it goes by the speed.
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
            _stood = Waits = false;
        }

        /// What to do in this frame. `now` and `fixedNow` are the game's time and the time of its last physics step.
        public Step Next(float t, Vector3 p, float now, float fixedNow)
        {
            bool stands = now <= _now;
            _now = now;
            Waits = stands && (_at != At.In || (p - _p).sqrMagnitude > StepFar * StepFar);   // at another time in one place it lies as it did
            if (stands && _at == At.In)
            {
                // No bush and no listener sees a move now: what was moved shows once the time runs.
                // The listener's speed falls to nothing meanwhile: the first bush it meets then is not to feel that, also
                // one it stepped into in the pause's first frame, before the physics saw it.
                _stood = true;
                _holdTo = now + HoldFor;
                return Step.Keep;
            }
            bool halts = t == _t;
            bool jump = _at != At.Out && Jumps(t, p, _stood);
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
            if (halts)
            {
                // The replay stands and the game's time runs (1.5 s after a far jump, ReplayPace): a bush has swayed as far
                // as in the run by then, and goes on with the replay.
                _stood = true;
                _holdTo = now + HoldFor;
                return Step.Halt;
            }
            // The listener's speed falls to nothing in a pause and grows slowly: neither the next bush nor the time of
            // one that still sways is to feel it.
            if (!_stood) return Step.Follow;
            _holdTo = now + HoldFor;
            _stood = false;
            return Step.GoOn;
        }

        private bool Jumps(float t, Vector3 p, bool stood)
        {
            float far = stood ? StepFar : JumpFar;
            return t < _t - 0.001f || t - _t > (stood ? StepLong : JumpLong) || (p - _p).sqrMagnitude > far * far;
        }

        /// How the run came into a bush it stands in at `t`, by the game's measure: which way and how fast its own listener
        /// said (I-1565), and `swayed`, how far the bush's time has gone since (by that speed, so one who stands holds it).
        /// The bush's trigger is round `middle`; `reach` = its radius and the visitor's, `tall` = how far its straight part goes up and down (a sapling's trunk). False = it is not in there, or was all along.
        public static bool CameIn(IList<RunSample> samples, float t, Vector3 middle, float reach, out Vector3 way, out float speed, out float swayed, float tall = 0f, float fps = Physics)
        {
            way = Vector3.zero;
            speed = swayed = 0f;
            if (samples == null || samples.Count == 0 || !Within(ReplayCamera.PositionAt(samples, t), middle, reach, tall)) return false;
            float stop = Mathf.Max(samples[0].T, t - LookBack), came = t;
            while (came >= stop && Within(ReplayCamera.PositionAt(samples, came), middle, reach, tall)) came -= Stride;
            if (came < stop)
            {
                // Less than a stride into the run it may still have been outside.
                came = stop;
                if (Within(ReplayCamera.PositionAt(samples, came), middle, reach, tall)) return false;
            }
            // It was outside at `came`. The listener is followed from earlier on; an earlier visit is not this one.
            Listener l = new Listener(samples, came, fps);
            float most = Most(fps);
            bool inside = false;
            while (l.Next(t))
            {
                if (inside) { swayed += l.Speed * Frame; continue; }
                if (l.T <= came || !Within(l.At, middle, reach, tall)) continue;
                inside = true;
                way = l.Way;
                speed = Mathf.Min(l.Speed, most);
            }
            if (!inside)
            {
                // It came in since the last of these steps.
                way = l.Way;
                speed = Mathf.Min(l.Speed, most);
            }
            return true;
        }

        /// The same for the head's ball, which comes into a low trigger a little later: `middle`, `reach` and `tall` as for the body.
        public static bool HeadCameIn(IList<RunSample> samples, float t, Vector3 middle, float reach, out Vector3 way, out float speed, out float swayed, float tall = 0f, float fps = Physics)
        {
            return CameIn(samples, t, new Vector3(middle.x, middle.y - HeadUp, middle.z), reach - Radius + HeadRadius, out way, out speed, out swayed, tall - Straight, fps);
        }

        /// In which of a bush's two places the collider `of` stands: 1, 2, or 0 = in none. The bush knows them by their
        /// colliders' numbers, and a number stays written after its collider left (IL, tasks/notes/T-2859.md).
        public static int Place(int of, bool touched, int first, bool firstLeft, bool twice, int second, bool secondLeft)
        {
            if (!touched) return 0;
            if (twice && second == of && !secondLeft) return 2;
            return first == of && !firstLeft ? 1 : 0;
        }

        /// What the runner's own listener said at `t`, at that many frames a second.
        public static float Listened(IList<RunSample> samples, float t, float fps = Physics)
        {
            if (samples == null || samples.Count == 0) return 0f;
            Listener l = new Listener(samples, t, fps);
            while (l.Next(t)) { }
            return Mathf.Min(l.Speed, Most(fps));
        }

        // The visitor stands upright, and a tall trigger too: only what is beyond their straight parts counts of the height.
        private static bool Within(Vector3 p, Vector3 middle, float reach, float tall)
        {
            return Apart(p, middle, tall) < reach * reach;
        }

        /// How far the visitor at `p` is from a trigger's middle, squared.
        public static float Apart(Vector3 p, Vector3 middle, float tall)
        {
            Vector3 d = p - middle;
            d.y = Mathf.Max(0f, Mathf.Abs(d.y) - Straight - tall);
            return d.sqrMagnitude;
        }

        // The game's touchBendingPlayerListener along the run's way (IL, tasks/notes/T-2153-answers.md): its speed trails
        // the runner's, up twice as fast as down, and a leap stays in it for seconds. One step here is one of the physics: a frame
        // in which the runner goes all of it, and the frames after it in which they stand.
        private struct Listener
        {
            private readonly float _frames, _up, _stands;
            private readonly IList<RunSample> _samples;
            private int _i;
            public float T;
            public Vector3 At, Way;
            public float Speed;

            public Listener(IList<RunSample> samples, float from, float fps)
            {
                _frames = Share(fps);
                float share = (1f - (float)System.Math.Exp(-20f * Frame / _frames)) * 0.75f;
                _up = share * 0.25f;
                _stands = (float)System.Math.Pow(1f - share * 0.125f, _frames - 1f);
                _samples = samples;
                T = Mathf.Max(samples[0].T, from - Trails);
                _i = Mathf.Min(ReplayCamera.SampleIndex(samples, T), samples.Count - 1);
                At = ReplayCamera.PositionAt(samples, T);
                Way = Vector3.zero;
                Speed = 0f;
            }

            public bool Next(float to)
            {
                if (T + Frame > to) return false;
                T += Frame;
                while (_i < _samples.Count - 1 && _samples[_i].T < T) _i++;
                Vector3 was = At;
                At = _samples[_i].P;
                if (_i > 0 && _samples[_i].T > T)
                {
                    RunSample a = _samples[_i - 1];
                    At = a.P + (At - a.P) * ((T - a.T) / (_samples[_i].T - a.T));
                }
                Vector3 step = At - was;
                float far = step.magnitude, now = far / Frame * _frames / FullSpeed;
                if (far > 0.0001f) Way = step * (1f / far);
                Speed = (Speed + (now - Speed) * (now < Speed ? _up * 0.5f : _up)) * _stands;
                return true;
            }
        }
    }
}
