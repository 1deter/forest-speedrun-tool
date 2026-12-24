namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The game's load and Time.fixedDeltaTime (T-1560). LevelLoader.Load
    // sets it to 9 for the load and puts back the value it found (IL,
    // docs/game-notes.md). A load started inside another finds 9, so 9
    // stays when both are over: physics steps once in 9 s and the player
    // cannot walk, in every later load too (seen in game, e394938e).
    //
    // Two halves: a start waits for the load before it (MayStart), and a
    // step still a load's with no load running goes back to the last one
    // the game was seen playing with (StuckAt).
    // ------------------------------------------------------------------
    public sealed class NestedLoad
    {
        /// The game's own step (60 Hz); low quality physics makes it 1/30.
        public const float Default = 1f / 60f;

        /// Frames without a load before the next one starts.
        public const int ClearFrames = 2;

        private float _playing = Default;
        private int _clear;

        /// The step to put back, or 0 when `step` is one the game plays
        /// with (then it is remembered). Only asked while no load runs.
        public float StuckAt(float step)
        {
            if (step >= 1f) return _playing;
            if (step > 0f) _playing = step;
            return 0f;
        }

        /// A start begins to wait for the load that runs.
        public void Wait() { _clear = 0; }

        /// Each frame of the wait: the load before is over and the start may go.
        public bool MayStart(bool loadUnderWay)
        {
            _clear = loadUnderWay ? 0 : _clear + 1;
            return _clear >= ClearFrames;
        }
    }
}
