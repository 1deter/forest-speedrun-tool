namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // A destroying action asks twice (docs/ux.md check 15): the first
    // click arms it (the word turns into a yellow SURE?), a second click
    // within Seconds does it; no second click and it lapses back. Times
    // are Time.unscaledTime, passed in so this stays pure (T-0782: the
    // held problem reports' DELETE).
    // ------------------------------------------------------------------
    public sealed class SecondClick
    {
        public const float Seconds = 3f;

        private float _until = -1f;

        /// True while a second click would act.
        public bool Armed(float now) { return now <= _until; }

        /// A click: true = act now (it was armed); false = it arms (or re-arms after a lapse).
        public bool Click(float now)
        {
            if (Armed(now)) { _until = -1f; return true; }
            _until = now + Seconds;
            return false;
        }

        /// Back to unarmed (another answer was given, or the row went away).
        public void Disarm() { _until = -1f; }
    }
}
