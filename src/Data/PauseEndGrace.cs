namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // When the game's pause menu goes off under the overlay, Game/PauseMenuEntry
    // closes the overlay with it (a death, a cutscene, Esc). A resolution change
    // hides the pause menu for a moment too, and the window closed with it
    // (T-0755, I-0143; tester run 39: "the pause ended under the menu" right
    // after Screen.SetResolution). So an end is acted on only once the menu has
    // stayed off for a few frames, and not until AfterResize seconds after the
    // screen's size last changed; if the menu comes back first, nothing closes.
    // ------------------------------------------------------------------
    public sealed class PauseEndGrace
    {
        public const int MinFrames = 10;
        public const float AfterResize = 2f;

        private int _w, _h;
        private float _resizedAt = -1000f;
        private int _offFrame = -1;

        /// Every frame: the screen's size (a change starts the wait).
        public void Screen(int width, int height, float now)
        {
            if (_w != 0 && (width != _w || height != _h)) _resizedAt = now;
            _w = width;
            _h = height;
        }

        /// The menu is off (it was on): true once its end is to be acted on.
        public bool Settled(int frame, float now)
        {
            if (_offFrame < 0) _offFrame = frame;
            if (frame - _offFrame < MinFrames) return false;
            return now - _resizedAt >= AfterResize;
        }

        /// The menu is on (or its end was acted on): the wait starts over.
        /// True when it had been off, waiting (it came back).
        public bool On()
        {
            bool was = _offFrame >= 0;
            _offFrame = -1;
            return was;
        }

        /// The screen's size changed in the last AfterResize seconds, plus `slack`.
        public bool ResizedWithin(float now, float slack) { return now - _resizedAt < AfterResize + slack; }
    }
}
