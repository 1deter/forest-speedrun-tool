namespace ForestOverlay.Data
{
    /// When the overlay reads the game's own loading screen for the new-game
    /// start's cover, and which read it keeps (T-0949, author 2026-12-19: the
    /// cover should look like the game's loading screen, not black / loading
    /// screen / black). While the title's loading screen shows under a start,
    /// the screen is read once Settle seconds after it came up and every Every
    /// seconds after. The brightest read is kept (PR 84 round 1, tester: the
    /// screen starts black for seconds and its logo is revealed by a sweep, so
    /// the latest read was black or a logo with one letter lit); a read darker
    /// than MinMean is never kept. Real seconds (realtimeSinceStartup).
    public sealed class CoverFrame
    {
        /// Seconds after the loading screen came up before the first read: the
        /// title menu goes within 2.5 s of the click (ux review), and the
        /// screen is black for its first ~5 s anyway (PR 84 round 1).
        public const float Settle = 2.5f;
        public const float Every = 0.5f;

        /// Points sampled for a read's brightness: a Cols x Rows grid.
        public const int Cols = 32, Rows = 18, Samples = Cols * Rows;

        /// The least mean r+g+b (0..3) a kept read has: below it is black.
        public const float MinMean = 0.01f;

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

        /// Sample i's pixel column in a width-wide screen (cell centres).
        public static int SampleX(int i, int width)
        {
            return (int)(((i % Cols) + 0.5f) * width / Cols);
        }

        /// Sample i's pixel row in a height-high screen (cell centres).
        public static int SampleY(int i, int height)
        {
            return (int)(((i / Cols) + 0.5f) * height / Rows);
        }

        public static float Mean(float[] samples)
        {
            if (samples == null || samples.Length == 0) return 0f;
            float sum = 0f;
            for (int i = 0; i < samples.Length; i++) sum += samples[i];
            return sum / samples.Length;
        }

        /// What a kept read's brightness counts as when a new start's loading
        /// screen comes up: lowered, so a read of this start that is nearly as
        /// bright replaces it (a bad bright read never stays for the session),
        /// while the black and the fade-in of the screen's start never do.
        public static float NewStart(float kept)
        {
            return kept * 0.8f;
        }

        /// A read of mean brightness mean replaces the kept one (kept: its
        /// mean, or below 0 for none) when it is brighter and not black.
        public static bool Keeps(float mean, float kept)
        {
            return mean >= MinMean && mean > kept;
        }
    }
}
