using System.Collections.Generic;

namespace ForestOverlay.Data
{
    /// What to do about the things on a rack after a load in place (T-2802): the game puts new copies there and leaves the old. Pure (tested).
    public static class RackStep
    {
        public enum Do { Wait, ClearAll, KeepNew, LeaveIt }

        /// The game hangs the new one a few frames after the load; two loads in a row hang two, so it is looked at a little longer.
        public const int SettleFrames = 10;
        public const float MostSeconds = 10f;

        /// A weapon rack's place: `id` what it holds now (0 or below: nothing), `fresh` the game has hung a new copy since the load began,
        /// `frames` how many frames ago that was first seen, `seconds` since the load was through.
        public static Do Slot(int id, bool fresh, int frames, float seconds)
        {
            if (id <= 0) return Do.ClearAll;
            if (fresh) return frames >= SettleFrames ? Do.KeepNew : Do.Wait;
            return seconds >= MostSeconds ? Do.LeaveIt : Do.Wait;
        }

        /// The places that hold another thing than before the load; an empty one, before or now, the game does right itself.
        public static List<int> Swapped(int[] before, int[] now)
        {
            List<int> found = new List<int>();
            if (before == null || now == null) return found;
            for (int i = 0; i < before.Length && i < now.Length; i++)
                if (before[i] > 0 && now[i] > 0 && before[i] != now[i]) found.Add(i);
            return found;
        }

        /// How many places are filled from the first on, up to the first empty one: as many the game fills at a load.
        public static int Leading(int[] items)
        {
            int n = 0;
            while (items != null && n < items.Length && items[n] > 0) n++;
            return n;
        }
    }
}
