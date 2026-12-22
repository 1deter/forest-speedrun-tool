using System;
using System.Globalization;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The flying speed of freecam and noclip (T-0451, mock T-0451.html:
    // "SCROLL sets the speed, shown in the list"): one notch of the wheel is
    // one step of a fixed list, in m/s, so the same number comes back on the
    // way down. SHIFT and CTRL multiply it. Pure, tested.
    // ------------------------------------------------------------------
    public static class FlySpeed
    {
        /// The speed freecam always had, and the mock's.
        public const float Default = 12f;

        private static readonly float[] Steps = { 1f, 2f, 3f, 4f, 6f, 8f, 12f, 16f, 24f, 32f, 48f, 64f, 96f };

        public static float Min { get { return Steps[0]; } }
        public static float Max { get { return Steps[Steps.Length - 1]; } }

        /// The speed after the wheel moved by `scroll` (Input.mouseScrollDelta.y): one step per
        /// notch, at least one for any movement; it stops at the ends.
        public static float Scrolled(float speed, float scroll)
        {
            if (scroll == 0f || float.IsNaN(scroll)) return speed;
            int notches = Math.Max(1, (int)Math.Round(Math.Min(Math.Abs(scroll), Steps.Length)));
            int at = Nearest(speed) + (scroll > 0f ? notches : -notches);
            return Steps[Math.Max(0, Math.Min(Steps.Length - 1, at))];
        }

        private static int Nearest(float speed)
        {
            int best = 0;
            for (int i = 1; i < Steps.Length; i++)
                if (Math.Abs(Steps[i] - speed) < Math.Abs(Steps[best] - speed)) best = i;
            return best;
        }

        /// The grey number after SPEED: "12".
        public static string Text(float speed) { return speed.ToString("0.#", CultureInfo.InvariantCulture); }
    }
}
