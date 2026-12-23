using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The open tab when the tab row changes under it: an overlay feature
    // ticked on or off adds or takes a tab, and what was kept by its place
    // in the row must follow its tab. Pure, tested.
    // ------------------------------------------------------------------
    public static class TabKeep
    {
        /// Where the tab at `index` of `was` is in `now`; -1 when it is gone (or `index` was none).
        public static int Place<T>(IList<T> was, int index, IList<T> now) where T : class
        {
            if (was == null || now == null || index < 0 || index >= was.Count) return -1;
            T tab = was[index];
            for (int i = 0; i < now.Count; i++)
                if (ReferenceEquals(now[i], tab)) return i;
            return -1;
        }
    }
}
