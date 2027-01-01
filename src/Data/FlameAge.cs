using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // How old the flames of a replay's fire are (I-1564). A fire's copy is
    // switched on at the moment of the run the replay stands at; its flames
    // and smoke then grow by the game's time. After a jump on the bar they
    // are too young, and paused they never come at all: they are to be
    // made as old as the run says whenever the two are apart.
    // ------------------------------------------------------------------
    public struct FlameAge
    {
        public const float Grown = 5f;     // seconds: it looks the same from then on
        private const float Apart = 0.5f;
        private const float Newly = 0.1f;  // lit just now: it grows by itself
        private const float Frame = 0.05f; // it is first seen up to a frame after it was lit

        /// What a particle system is to be worked out to, in the seconds it counts itself (Unity's Simulate leaves its
        /// simulationSpeed out), to look as after `lit` seconds of the run. Once its first particles have died (`life`, in
        /// its own seconds) it looks the same from then on; one that ends (`until`: how long it makes particles, 0 = it
        /// loops) goes on to its last one's death. A molotov's: full at 2 s, no new ones after 5, out at 7 (live, T-2283).
        public static float Own(float lit, float speed, float life, float until)
        {
            return Math.Min(Math.Max(0f, lit) * (speed > 0.01f ? speed : 1f), Math.Max(0f, until) + Math.Max(0f, life) + 1f);
        }

        /// The seconds of the run from which it looks the same for good.
        public static float Settled(float speed, float life, float until)
        {
            return until > 0f ? Math.Max(Grown, (until + Math.Max(0f, life) + 1f) / (speed > 0.01f ? speed : 1f)) : Grown;
        }

        private bool _on;
        private float _age;

        /// It is not seen: it begins anew when it is again.
        public void Off() { _on = false; }

        /// In each frame it is seen: lit for `lit` seconds of the run, `passed` of the game's time since the last frame.
        /// True = its flames are to be made `lit` seconds old, Grown at most.
        public bool Wrong(ref float lit, float passed) { return Wrong(ref lit, passed, Grown); }

        /// The same, for one that changes until `settled` (Settled).
        public bool Wrong(ref float lit, float passed, float settled)
        {
            lit = Math.Max(0f, Math.Min(lit, settled));
            _age = _on ? Math.Min(_age + passed, settled) : 0f;
            _on = true;
            float off = Math.Abs(lit - _age);
            // One that has hardly any is told at once: nobody waits half a second in a pause for it.
            if (off <= Apart && !(_age < Newly && lit >= Newly && off > Frame)) return false;
            _age = lit;
            return true;
        }
    }
}
