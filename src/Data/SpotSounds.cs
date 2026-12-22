namespace ForestOverlay.Data
{
    /// When a timed spot's checkpoint sound plays (T-1055). It waits a
    /// moment after the split: the last checkpoint and the finish can land
    /// one frame apart, and then only the finish's sound plays. The wait
    /// is two frames and 50 ms, whichever is longer: triggers are read in
    /// physics steps (1/60 s, 1/30 s with the game's low-quality physics;
    /// docs/game-notes.md), so at a high frame rate two frames alone are
    /// shorter than one step.
    public static class SpotSounds
    {
        public const int HoldFrames = 2;
        public const float HoldSeconds = 0.05f;

        /// The waiting checkpoint sound plays now: `frames` and `seconds`
        /// have passed since its split.
        public static bool CheckpointDue(int frames, float seconds)
        {
            return frames >= HoldFrames && seconds >= HoldSeconds;
        }
    }
}
