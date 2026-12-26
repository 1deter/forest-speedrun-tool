using System;
using System.Collections;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The game's cannibal family setup, asked for in a cave, waits 3 s of
    // game time before it does anything, then sends every cannibal away and
    // starts the families over. A savestate put back in those 3 s (a replay
    // left while or just after its cave start loaded) had its own cannibals
    // sent away by it once the player moved (T-2518).
    //
    // This runs the setup's steps as they are, except for that wait: a
    // restore can end the setup there (Drop: it has done nothing yet) or
    // have it go on at once (Hurry). The wait is its first step when that
    // step waits for something; on the surface the first step waits for
    // nothing but the next frame, and is passed on untouched.
    // ------------------------------------------------------------------
    public sealed class SetupWait : IEnumerator
    {
        public const float Seconds = 3f;
        /// Game time from its work's begin until the ones it sends away are gone (despawnGo: a second).
        public const float Leaving = 1.5f;

        private static readonly List<SetupWait> Waits = new List<SetupWait>();
        private static readonly List<SetupWait> Running = new List<SetupWait>();   // begun, not at its end, the waiting ones too

        private readonly IEnumerator _setup;
        private readonly Func<float> _time;   // game time
        private readonly Func<int> _frame;
        private bool _begun, _waiting, _dropped, _hurried;
        private float _since, _workedAt;
        private int _seen;

        public SetupWait(IEnumerator setup, Func<float> time, Func<int> frame)
        {
            _setup = setup;
            _time = time;
            _frame = frame;
        }

        public object Current { get; private set; }

        /// The setup has run to its end, or was dropped.
        public bool Done { get; private set; }

        /// Nothing more goes because of it. It can stay open long after: it waits until no cannibal is left at
        /// all, and one that came in that second (a rebuilt family's) holds it for as long as it lives.
        public bool Through { get { return Done || (_begun && !_waiting && _time() - _workedAt >= Leaving); } }

        public bool MoveNext()
        {
            if (Done) return false;
            _seen = _frame();
            if (_waiting)
            {
                if (_dropped) return End();
                if (!_hurried && _time() - _since < Seconds) return true;
                _waiting = false;
                Waits.Remove(this);
                _workedAt = _time();
                return Step();
            }
            bool first = !_begun;
            _begun = true;
            if (first)
            {
                Running.Add(this);
                _workedAt = _time();
            }
            if (!Step()) return false;
            if (!first || Current == null) return true;
            _waiting = true;
            _since = _time();
            Waits.Add(this);
            Current = null;   // looked at every frame
            return true;
        }

        private bool Step()
        {
            bool more;
            try { more = _setup.MoveNext(); }
            catch (Exception) { End(); throw; }
            if (!more) return End();
            Current = _setup.Current;
            return true;
        }

        private bool End()
        {
            Done = true;
            _waiting = false;
            Current = null;
            Waits.Remove(this);
            Running.Remove(this);
            return false;
        }

        public void Reset() { throw new NotSupportedException(); }

        /// The ones waiting now are not to run. Returns how many.
        public static int Drop(int frame)
        {
            Prune(frame);
            for (int i = 0; i < Waits.Count; i++) Waits[i]._dropped = true;
            return Waits.Count;
        }

        /// Every one that has begun and is not through, added to `into`: past its wait it sends the cannibals
        /// away, a second long, and nothing put back meanwhile stays (T-2603).
        public static void Unfinished(int frame, List<SetupWait> into)
        {
            Prune(frame);
            for (int i = 0; i < Running.Count; i++) if (!Running[i]._dropped && !Running[i].Through) into.Add(Running[i]);
        }

        /// The rest of the wait is left out: it goes on in its next frame.
        public void Hurry() { _hurried = true; }

        // One whose scene went with a load is never stepped again.
        private static void Prune(int frame)
        {
            Prune(Waits, frame);
            Prune(Running, frame);
        }

        private static void Prune(List<SetupWait> list, int frame)
        {
            for (int i = list.Count - 1; i >= 0; i--)
                if (frame - list[i]._seen > 2 || frame < list[i]._seen) list.RemoveAt(i);
        }
    }
}
