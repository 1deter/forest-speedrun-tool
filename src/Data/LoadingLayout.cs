namespace ForestOverlay.Data
{
    /// Where the new-game start's cover draws its copy of the game's loading
    /// screen (T-0949, author 2026-12-19: the cover should look like the
    /// game's loading screen). Measured live at 1920x1080 (research note
    /// tasks/notes/T-0949-loading-research.md, game-notes *The game's two
    /// loading screens*): both of the game's UI roots fit the screen's height
    /// only, so every size scales with height / 1080 and sits about the
    /// screen's centre across. The logo is grey with its lit part sweeping in
    /// from the left in yellow (Data/LoadingSweep), the LOADING line pulses as the game's does (alpha 1 -> 0.078 over
    /// 1 s, looped); the hint and its brush stroke are left out (their
    /// texture is not loaded in game).
    public static class LoadingLayout
    {
        public const float RefHeight = 1080f;

        // The logo block (the masked panel): 767-1153 x 459-621 at 1080p.
        public const float LogoLeft = -193f, LogoTop = 459f, LogoW = 386f, LogoH = 162f;

        // The LOADING label: 906-1014 x 678-701 at 1080p; NGUI size 34 at
        // object scale 0.5, 1.336 px a UI unit at 1080p.
        public const float LabelTop = 678f, LabelH = 24f, LabelW = 240f;
        public const float LabelFontPx = 34f * 0.5f * 1.336f;

        /// The logo's lit colour (Sprite - Progress's widget colour).
        public const float LogoR = 0.898f, LogoG = 0.773f, LogoB = 0.004f;

        /// The unlit logo's grey (Sprite - Backing's colour).
        public const float Unlit = 0.133f;

        public const float PulseLow = 0.078f, PulseSeconds = 1f;

        public static float Scale(float screenH)
        {
            return screenH > 0f ? screenH / RefHeight : 1f;
        }

        public static void Logo(float screenW, float screenH, out float x, out float y, out float w, out float h)
        {
            float s = Scale(screenH);
            x = screenW * 0.5f + LogoLeft * s;
            y = LogoTop * s;
            w = LogoW * s;
            h = LogoH * s;
        }

        /// The label's box (text centred across, top-aligned).
        public static void Label(float screenW, float screenH, out float x, out float y, out float w, out float h)
        {
            float s = Scale(screenH);
            w = LabelW * s;
            h = LabelH * s;
            x = screenW * 0.5f - w * 0.5f;
            y = LabelTop * s;
        }

        public static int LabelFontSize(float screenH)
        {
            int px = (int)(LabelFontPx * Scale(screenH) + 0.5f);
            return px < 1 ? 1 : px;
        }

        /// The LOADING line's alpha at real time t (seconds): the game's
        /// TweenAlpha, Loop style (restarts at 1 each second).
        public static float LabelAlpha(float t)
        {
            if (t < 0f) t = 0f;
            float f = t / PulseSeconds;
            f -= (float)System.Math.Floor(f);
            return 1f - (1f - PulseLow) * f;
        }
    }
}
