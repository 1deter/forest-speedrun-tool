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
        /// its own seconds) it looks the same from then on.
        public static float Own(float lit, float speed, float life)
        {
            return Math.Min(Math.Max(0f, lit) * (speed > 0.01f ? speed : 1f), Math.Max(0f, life) + 1f);
        }

        private bool _on;
        private float _age;

        /// It is not seen: it begins anew when it is again.
        public void Off() { _on = false; }

        /// In each frame it is seen: lit for `lit` seconds of the run, `passed` of the game's time since the last frame.
        /// True = its flames are to be made `lit` seconds old, Grown at most.
        public bool Wrong(ref float lit, float passed)
        {
            lit = Math.Max(0f, Math.Min(lit, Grown));
            _age = _on ? Math.Min(_age + passed, Grown) : 0f;
            _on = true;
            float off = Math.Abs(lit - _age);
            // One that has hardly any is told at once: nobody waits half a second in a pause for it.
            if (off <= Apart && !(_age < Newly && lit >= Newly && off > Frame)) return false;
            _age = lit;
            return true;
        }
    }
}
