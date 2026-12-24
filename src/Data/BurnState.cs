using System.Globalization;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // How far a plant has burnt, as the state of its WorldMark.Burn
    // ("fire,<used>,<whole>,<rate>": seconds burnt then, seconds until it is
    // burnt down, and how fast it goes on, 0 while the game stands) or
    // WorldMark.Gone: it burns no more. Between two marks it goes on evenly,
    // so a plant that burns undisturbed is one mark and its end (T-2292).
    // ------------------------------------------------------------------
    public struct BurnState
    {
        /// The game is done at 0.99 of the whole (IL, FireDamage.Update).
        public const float Full = 0.99f;
        /// So far from what the last mark says, in seconds, is a new mark.
        public const float Off = 0.25f;

        public float Used, Whole, Rate;

        public string Write()
        {
            return "fire," + N(Used) + "," + N(Whole) + "," + N(Rate);
        }

        /// False for "gone" and for text this version does not read.
        public static bool TryRead(string text, out BurnState s)
        {
            s = new BurnState();
            string[] p = (text ?? "").Split(',');
            return p.Length == 4 && p[0] == "fire" && F(p[1], out s.Used) && F(p[2], out s.Whole) && F(p[3], out s.Rate) && s.Whole > 0f;
        }

        /// Seconds burnt, `after` seconds past the mark.
        public float UsedAt(float after) { return Used + (after > 0f ? after * Rate : 0f); }

        /// 0 to 0.99: what the game writes as _BurnAmount.
        public float ShareAt(float after)
        {
            float v = UsedAt(after) / Whole;
            return v < 0f ? 0f : v > Full ? Full : v;
        }

        private static string N(float v) { return v.ToString("0.##", CultureInfo.InvariantCulture); }

        private static bool F(string s, out float v)
        {
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && !float.IsNaN(v) && !float.IsInfinity(v);
        }
    }
}
