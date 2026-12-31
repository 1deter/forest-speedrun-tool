using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // How long the packing of runs (Data/RunPack) may work in a frame
    // (T-1230). While someone plays it is a small share of the frames'
    // time, saved up until there is enough for a step: at 250 frames a
    // second 0.05 ms of about every third one, at 60 a step of 0.075 ms in
    // each (T-1234). A pause menu or a load has time to spare. All packing
    // shares it: while someone plays, the first to ask in a frame gets it;
    // otherwise two may, so that the uploads need not wait for the disk's.
    // ------------------------------------------------------------------
    public static class PackPace
    {
        private const double Share = 0.0045, LeastMs = 0.05, MostMs = 0.1, FreeMs = 1.5;
        private const int FreeTurns = 2;

        private static int _askedFrame = -1, _turns;
        private static double _saved;
        private static bool _free;

        /// The world stands for a player about to move (the first-move wait, every frame of it with no pause menu open): that is
        /// playing, or 3 ms of packing would sit under the first press.
        public static void SomeoneWaits() { _waitFrame = Time.frameCount; }
        private static int _waitFrame = -10;

        /// Nobody plays this frame: the game is paused or loading.
        public static bool Free { get { Look(); return _free; } }

        private static void Look()
        {
            if (_askedFrame == Time.frameCount) return;
            _askedFrame = Time.frameCount;
            _free = (Time.timeScale == 0f && Time.frameCount - _waitFrame > 2) || PerfReads.InLoad();
            _turns = 0;
            _saved = System.Math.Min(MostMs, _saved + Time.unscaledDeltaTime * 1000d * Share);
        }

        /// Milliseconds to work now; 0 = not in this frame.
        public static double Take()
        {
            Look();
            if (_free) return _turns++ < FreeTurns ? FreeMs : 0;
            if (_saved < LeastMs) return 0;
            double ms = _saved;
            _saved = 0;
            return ms;
        }
    }
}
