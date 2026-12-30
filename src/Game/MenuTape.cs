using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Keeps what the overlay drew over the game's options pages in a timed
    // run (T-2256; Core/DrawTape, Data/DrawTrack). The game's own pieces it
    // draws over are off then, so Game/UiWatch does not have them.
    //
    // COST: only while the pause menu is open. The marks of the frame are compared
    // with the last ones; they are written, at most 30 times a second, when one changed.
    // ------------------------------------------------------------------
    public static class MenuTape
    {
        private const float Step = 1f / 30f;

        private static DrawTrack _set;
        private static float _last;
        private static bool _up;

        /// RunRecorder.PropSource, at the end of the frame, after MenuWatch: it says whether the menu is open.
        public static void Read(RunRecorder run, float t, bool full)
        {
            if (!MenuWatch.PauseOpen && !_up) return;
            DrawTrack set = run.Drawn();
            if (set == null) return;
            if (!ReferenceEquals(set, _set)) { _set = set; _last = -1f; _up = false; }
            if (!MenuWatch.PauseOpen)
            {
                if (_up) set.Set(t, null);
                _up = false;
                return;
            }
            DrawTape.Wanted();
            _up = true;
            if (t < _last + Step) return;
            List<DrawMark> now = DrawTape.Marks;
            if (!set.Differs(now)) return;
            _last = t;
            set.Set(t, now);
        }
    }
}
