using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Fullbright's slider (T-0451): 0 - 100 to the strength of the white
    // light put on everything. The eye reads brightness as steps of ratio, so
    // the slider is exponential: every 10 points are the same step. Live on
    // 2026-12-22 (tasks/notes/pc-2026-12-22d, -tester-1f): 0.032, the default,
    // reads well at night, in a cave and in the lab; 0.2 is burnt out and
    // 0.08 glaring, 0.005 too dim in a cave. The light is added to the
    // game's (Game/Fullbright), so 0 still helps. Pure, tested.
    // ------------------------------------------------------------------
    public static class BrightLevel
    {
        public const float Min = 0f, Max = 100f, Default = 60f;

        /// The strengths at the slider's ends.
        public const float Weakest = 0.012f, Strongest = 0.06f;

        public static float Strength(float slider)
        {
            float t = float.IsNaN(slider) ? 0f : Math.Max(Min, Math.Min(Max, slider)) / Max;
            return Weakest * (float)Math.Pow(Strongest / Weakest, t);
        }
    }
}
