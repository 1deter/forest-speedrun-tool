using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // Seconds of real time that passed while the game's time ran (time
    // scale above 0). For a window that waits, in real time, for something
    // the game does in game time (a restore's enemy setup hold, its pickup
    // watchers, a sleeper's wake-up): real time as before (a load runs at
    // scale 0.1), but it does not run out while time stands - the wait
    // for the first move (T-1179) or the pause menu.
    //
    // Ticked once a frame by SavestateModule.Tick; a reader ticks it too,
    // so a frame is never counted twice and a reader is never a frame
    // behind. Frames in which nobody asks are not lost while that module
    // ticks.
    // ------------------------------------------------------------------
    public static class RanClock
    {
        private static float _now;
        private static int _frame = -1;

        /// Below 1 while a replay runs the game slower (Game/WorldPace,
        /// T-1216): the game's own waits take that much longer then.
        public static float Rate = 1f;

        public static float Now
        {
            get { Tick(); return _now; }
        }

        public static void Tick()
        {
            int frame = Time.frameCount;
            if (frame == _frame) return;
            _frame = frame;
            if (Time.timeScale > 0f) _now += Time.unscaledDeltaTime * Rate;
        }
    }
}
