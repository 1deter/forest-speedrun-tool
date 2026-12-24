using System;
using System.Collections;

namespace ForestOverlay.Data
{
    /// Puts a list the game keeps sorted by a moment back in order in place (T-2290): it looks at the
    /// first alone. Those of one moment stay as they were.
    public static class SortByTime
    {
        /// A piece with `left` seconds has turned by itself in the `since` seconds after its time was set:
        /// setting it again would turn it once more.
        public static bool TurnedSince(float left, float since) { return left <= since; }

        public static void Sort(IList all, Func<object, float> time)
        {
            for (int i = 1; i < all.Count; i++)
            {
                object one = all[i];
                float t = time(one);
                int k = i - 1;
                for (; k >= 0 && time(all[k]) > t; k--) all[k + 1] = all[k];
                all[k + 1] = one;
            }
        }
    }
}
