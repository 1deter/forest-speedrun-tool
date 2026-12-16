using UnityEngine;

namespace ForestOverlay.Game
{
    /// When the last savestate restore ended (Time.unscaledTime; negative:
    /// none this session). The 100% pick-up notice stays quiet for a few
    /// seconds after one: a restore changes the inventory without a pick-up
    /// (T-0752, Data/PickupGate).
    public static class RestoreClock
    {
        public static float EndedAt = -1f;

        public static void Ended() { EndedAt = Time.unscaledTime; }
    }
}
