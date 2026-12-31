using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Which of the watcher's suitcases the run opened after the runner had
    // pushed it off its place (T-2850). Nothing records the push: known is
    // where it stood as it was opened, and what stands about there now.
    //
    // Better none than the wrong one: the nearest of its kind counts only
    // within Most, and only when no other of the kind within Most stands less
    // than twice as far. A zone may put its things up one by one, so the same
    // answer is wanted for a second (Wait).
    // ------------------------------------------------------------------
    public static class ShovedPick
    {
        public const float Most = 4f;      // metres; seen on the PC: up to 3.2
        public const float Wait = 1f;      // seconds

        /// The one of these distances (metres) that is it, or -1.
        public static int Of(IList<float> away)
        {
            int best = -1;
            float next = float.MaxValue;
            for (int i = 0; i < away.Count; i++)
            {
                if (best < 0 || away[i] < away[best])
                {
                    if (best >= 0) next = away[best];
                    best = i;
                }
                else if (away[i] < next) next = away[i];
            }
            if (best < 0 || away[best] > Most) return -1;
            return next > Most || next >= 2f * away[best] ? best : -1;
        }
    }
}
