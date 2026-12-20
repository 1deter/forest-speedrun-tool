namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The typing caret blinks like a text field's (T-1013, author QA
    // 2026-12-19 #45: "it should blink like a normal caret to help indicate
    // it can be a typed field"): solid for a moment after a key, so it never
    // vanishes under the letters being typed, then on / off. Pure, tested.
    // ------------------------------------------------------------------
    public static class CaretBlink
    {
        /// Seconds on, then the same off (Windows' default caret rate).
        public const float Half = 0.53f;

        /// True when the caret is drawn at `now`; `lastKey` is when a key last reached the field
        /// (or when typing began).
        public static bool On(float now, float lastKey)
        {
            float t = now - lastKey;
            if (t < Half) return true;
            int phase = (int)(t / Half);
            return phase % 2 == 0;
        }
    }
}
