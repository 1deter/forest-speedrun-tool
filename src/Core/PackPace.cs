using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // How long the packing of saved and sent runs (Data/RunPack) may work
    // in a frame (T-1230). At 250 frames a second a frame is 4 ms, so while
    // someone plays it takes 0.05 ms of every third one; a pause menu or a
    // load has time to spare. All packing shares it: the first to ask in a
    // frame gets it.
    // ------------------------------------------------------------------
    public static class PackPace
    {
        private const double PlayMs = 0.05, FreeMs = 3;
        private const int EveryPlayFrame = 3;

        private static int _askedFrame = -1, _givenFrame = -1;
        private static bool _free;

        /// The world stands for a player about to move (the first-move wait, every frame of it): that is
        /// playing, or 3 ms of packing would sit under the first press.
        public static void SomeoneWaits() { _waitFrame = Time.frameCount; }
        private static int _waitFrame = -10;

        /// Nobody plays this frame: the game is paused or loading.
        public static bool Free
        {
            get
            {
                if (_askedFrame != Time.frameCount)
                {
                    _askedFrame = Time.frameCount;
                    _free = (Time.timeScale == 0f && Time.frameCount - _waitFrame > 2) || PerfReads.InLoad();
                }
                return _free;
            }
        }

        /// Milliseconds to work now; 0 = not in this frame.
        public static double Take()
        {
            int frame = Time.frameCount;
            if (_givenFrame == frame || (!Free && frame - _givenFrame < EveryPlayFrame)) return 0;
            _givenFrame = frame;
            return _free ? FreeMs : PlayMs;
        }
    }
}
