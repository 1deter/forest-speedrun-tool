namespace ForestOverlay.Data
{
    /// When the overlay keeps a copy of the game's own loading screen for the
    /// new-game start's cover (T-0949, author 2026-12-19: the cover should
    /// look like the game's loading screen, not black / loading screen /
    /// black). While the title's loading screen shows under a start, the
    /// screen is read once Settle seconds after it came up (so the title menu
    /// is gone) and every Every seconds after: the last read is at most Every
    /// old when the cover takes over. Real seconds (realtimeSinceStartup).
    public sealed class CoverFrame
    {
        public const float Settle = 0.3f;
        public const float Every = 0.5f;

        private float _shownSince = -1f, _lastAt = -1f;

        /// Once a repaint: true when the screen is to be read now.
        public bool Due(bool loadingShown, float now)
        {
            if (!loadingShown) { _shownSince = -1f; _lastAt = -1f; return false; }
            if (_shownSince < 0f) { _shownSince = now; return false; }
            if (now - _shownSince < Settle) return false;
            if (_lastAt >= 0f && now - _lastAt < Every) return false;
            _lastAt = now;
            return true;
        }
    }
}
