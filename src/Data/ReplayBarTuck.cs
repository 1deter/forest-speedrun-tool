namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // When the replay bar and its key row are up, and when they step aside
    // (T-1601; author 2026-12-23: the game's bottom-left lines keep their
    // place, the bar gets out of their way). As a video player's controls:
    // up when the replay is first seen (First seconds, a long key row to
    // read), for After seconds from any replay key, and for as long as
    // something holds them (the freed cursor, a drag on the timeline, the
    // run's end); then they fade out over Fade seconds, paused or playing -
    // a paused frame is where the runner's lines are read. They come up at
    // once, never faded in. Auto-hide off (Views > REPLAY): always up.
    // Times are the caller's clock (unscaled seconds). Pure, tested;
    // PracticeRunModule.ReplayBar draws by it.
    // ------------------------------------------------------------------
    public sealed class ReplayBarTuck
    {
        public const float First = 5f, After = 3f, Fade = 0.3f;

        private bool _seen;
        private float _until;

        /// A new replay: nothing seen yet.
        public void Reset() { _seen = false; _until = 0f; }

        /// The bar can be seen now and could not before: the replay began (after its
        /// load), or the window over it closed.
        public void Seen(float now)
        {
            Keep(now, _seen ? After : First);
            _seen = true;
        }

        /// A replay key was pressed.
        public void Touch(float now) { if (_seen) Keep(now, After); }

        /// How much of the bar shows: 1 up, 0 away, between while it fades out. `hold`:
        /// something keeps it up now. Before the first Seen it is up (the load).
        public float Alpha(float now, bool autoHide, bool hold)
        {
            if (!_seen) return 1f;
            if (!autoHide || hold) { Keep(now, After); return 1f; }
            if (now <= _until) return 1f;
            float a = 1f - (now - _until) / Fade;
            return a > 0f ? a : 0f;
        }

        /// How much of the runner's bottom-left lines shows (T-1608): none under the bar, which they would be
        /// drawn through, all where no bar is `drawn` (the HUD hidden, a window open), between as it fades.
        public static float Lines(float bar, bool drawn) { return drawn ? 1f - bar : 1f; }

        private void Keep(float now, float seconds)
        {
            if (!_seen || now + seconds > _until) _until = now + seconds;
        }
    }
}
