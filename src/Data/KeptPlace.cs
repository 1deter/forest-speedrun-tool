using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // One cave cannibal put back at its captured place, watched for a few
    // seconds of running time: when is it to be set back there?
    //
    // Seen in game (T-2603): after a RESTART with a Full load two of three
    // stood about 27 m over their places, and after leaving a replay they
    // stood there until our one fix-up 4.5 s later. The game gives a pale
    // one that sleeps in a cave a place of its own as it falls asleep
    // (docs/fsm/mutant-action_sleepingFSM.txt, setGravity: setCeilingPos),
    // whenever that is, so one look at a fixed moment can come too early.
    //
    // Asleep it cannot walk: away from its place it was moved. Awake it may
    // go where it likes, but not straight up.
    // ------------------------------------------------------------------
    public sealed class KeptPlace
    {
        /// Seconds of running time it is watched.
        public const float For = 20f;
        private const float Off = 1f;      // m: further off its place than this, asleep = moved
        private const float Up = 5f;       // m over its place, and
        private const float Beside = 8f;   // m beside it at most: lifted, asleep or not

        private readonly bool _sleeper;
        private bool _rested, _left;

        /// How often it was set back, when first and last, the furthest up it was, asleep the first time.
        public int Times { get; private set; }
        public float First { get; private set; }
        public float Last { get; private set; }
        public float Highest { get; private set; }
        public bool FirstAsleep { get; private set; }

        /// `sleeper`: asleep at the capture.
        public KeptPlace(bool sleeper) { _sleeper = sleeper; }

        /// One frame, `ran` s after it was put there: `beside` and `up` = metres off its place. True: set it back.
        public bool Step(float ran, bool asleep, float beside, float up)
        {
            if (ran > For) return false;
            bool back = up > Up && beside < Beside;
            if (_sleeper && !_left)
            {
                if (!asleep) _left = _rested;   // slept on its place and woke: its own way from here on
                else if (beside > Off || Math.Abs(up) > Off) back = true;
                else _rested = true;
            }
            if (!back) return false;
            if (Times == 0) { First = ran; FirstAsleep = asleep; }
            Times++;
            Last = ran;
            if (up > Highest) Highest = up;
            return true;
        }
    }
}
