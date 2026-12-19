namespace ForestOverlay.Data
{
    /// How far the cover's logo is lit (T-0949, author 2026-12-19: "a sweep
    /// would be ideal - so it feels true to vanilla's UX ... a progress bar
    /// moving along accurately with a load"). A start has three stages under
    /// the cover: the hop to the title (from in game only), the game's load
    /// (title screen, scene, LoadCam) and the rest (plane, crash, wake-up,
    /// to control). Each owns a share of the bar by how long it took last
    /// time (Defaults before the first start). The load stage follows the
    /// game's own LoadingProgress.Progress (0..1, what the game's bar shows);
    /// the hop and the rest follow real time against last time's length,
    /// held short of full until control. The bar never moves back and eases
    /// toward its target as the game's does.
    public static class LoadingSweep
    {
        public const int Hop = 0, Load = 1, Rest = 2;

        /// Seconds before any start was measured (research 2026-12-19: a
        /// load ~4.4 s; control ~13 s after the click from in game).
        public const float DefaultHop = 2f, DefaultLoad = 4.5f, DefaultRest = 7f;

        /// The most a time-based stage reaches before it ends.
        public const float Hold = 0.97f;

        /// The part of the logo lit at bar 0: the game's bar covers the F's
        /// stem there (24 of the logo's 386 px).
        public const float LitAtZero = 24f / 386f;

        /// Per-second ease rate toward the target.
        public const float Ease = 6f;

        /// A stage's length kept for the next start: the measured one, unless
        /// it is over MaxFactor x the default (a start paused under the cover,
        /// a timeout): then the last kept one stays (the default before any).
        public const float MaxFactor = 3f;

        public static float Learn(float kept, float measured, float defaultLength)
        {
            if (measured > 0f && measured <= defaultLength * MaxFactor) return measured;
            return kept;
        }

        /// The bar (0..1) a stage's fraction (0..1) stands for.
        public static float Target(int stage, float fraction, float hop, float load, float rest)
        {
            if (hop < 0f) hop = 0f;
            if (load <= 0f) load = DefaultLoad;
            if (rest <= 0f) rest = DefaultRest;
            float total = hop + load + rest;
            float a = hop / total, b = (hop + load) / total;
            float f = Clamp01(fraction);
            switch (stage)
            {
                case Hop: return a * f;
                case Load: return a + (b - a) * f;
                default: return b + (1f - b) * f;
            }
        }

        /// A time-based stage's fraction: elapsed against the expected length.
        public static float TimeFraction(float elapsed, float expected)
        {
            if (expected <= 0f) return Hold;
            float f = elapsed / expected;
            return f > Hold ? Hold : (f < 0f ? 0f : f);
        }

        /// One frame of the shown bar toward target: never back, eased.
        public static float Step(float shown, float target, float dt)
        {
            if (target <= shown) return shown;
            float k = dt * Ease;
            if (k > 1f) k = 1f;
            if (k < 0f) k = 0f;
            return shown + (target - shown) * k;
        }

        /// The lit part of the logo's width for bar value v.
        public static float Lit(float v)
        {
            return LitAtZero + (1f - LitAtZero) * Clamp01(v);
        }

        private static float Clamp01(float v)
        {
            return v < 0f ? 0f : (v > 1f ? 1f : v);
        }
    }
}
