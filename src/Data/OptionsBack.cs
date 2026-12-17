namespace ForestOverlay.Data
{
    public enum OptionsBackStep { Wait, Done, Fallback }

    // ------------------------------------------------------------------
    // Esc on the game's Options page clicks its BACK (T-0894). The click is
    // a SendMessage the build cannot prove without the game, so it checks
    // itself: a few frames after the click Panel - Main must be active again.
    // Back: done. Still not back after the wait: the click did nothing, so
    // the game's own pause close takes over and Esc is never dead.
    // ------------------------------------------------------------------
    public static class OptionsBack
    {
        /// Frames given to the page to come back after the click (NGUI acts on a click within a frame or two).
        public const int Wait = 6;

        public static OptionsBackStep Decide(bool clicked, bool mainBack, int framesWaited)
        {
            if (!clicked) return OptionsBackStep.Fallback;
            if (mainBack) return OptionsBackStep.Done;
            return framesWaited >= Wait ? OptionsBackStep.Fallback : OptionsBackStep.Wait;
        }
    }
}
