namespace ForestOverlay.Data
{
    /// What a weapon's numbers are without its upgrades, before a load lays the saved ones on (T-2511;
    /// Game/WeaponNumbers). The game adds them to what the weapon has and never resets it, so a Quick load,
    /// which keeps the weapon, made it stronger each time.
    public static class WeaponBase
    {
        /// Not known: that number stays.
        public const float Unknown = float.NaN;

        /// The numbers to go back to, or null: leave the weapon and its counters.
        /// `kept`: noted earlier in this scene without upgrades. `upgraded`: the live counters have some for it.
        /// `bases`: the game's own base values (Unknown where it has none), 0 damage first = never set.
        public static float[] Of(float[] kept, bool upgraded, float[] now, float[] bases)
        {
            if (kept != null) return kept;
            if (!upgraded) return (float[])now.Clone();
            return bases.Length > 0 && bases[0] > 0f ? bases : null;
        }

        /// Writes `to` into `now` where known; how many differed.
        public static int Set(float[] now, float[] to)
        {
            int n = 0;
            for (int i = 0; i < now.Length && i < to.Length; i++)
            {
                if (float.IsNaN(to[i]) || now[i] == to[i]) continue;
                now[i] = to[i];
                n++;
            }
            return n;
        }
    }
}
