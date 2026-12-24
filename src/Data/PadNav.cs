namespace ForestOverlay.Data
{
    /// A gamepad's step in a menu.
    public enum PadKey { None, Up, Down, Accept, Back }

    // ------------------------------------------------------------------
    // A gamepad in the overlay's menus (T-0700): what is held each frame
    // becomes steps. Up / Down step at once and again while held; A and B
    // once per press. What is already held when the menu starts looking (the
    // A that opened it) counts only after it was let go. One step a frame,
    // taken once: the list a press closes never passes it to the menu under
    // it. Pure; Game/PadInput reads the pad.
    // ------------------------------------------------------------------
    public sealed class PadNav
    {
        public const float FirstRepeat = 0.4f, NextRepeat = 0.1f;

        private bool _up, _down, _a, _b;
        private float _repeatAt;
        private PadKey _step;

        /// `fresh`: nobody looked last frame, so what is held is old.
        public void Frame(bool up, bool down, bool a, bool b, float now, bool fresh)
        {
            _step = PadKey.None;
            if (up && down) { up = false; down = false; }
            if (fresh) _repeatAt = float.MaxValue;
            else if (b && !_b) _step = PadKey.Back;
            else if (a && !_a) _step = PadKey.Accept;
            else if ((up && !_up) || (down && !_down)) { _step = up ? PadKey.Up : PadKey.Down; _repeatAt = now + FirstRepeat; }
            else if ((up || down) && now >= _repeatAt) { _step = up ? PadKey.Up : PadKey.Down; _repeatAt = now + NextRepeat; }
            _up = up; _down = down; _a = a; _b = b;
        }

        /// This frame's step, whoever takes it; None once taken.
        public PadKey Peek { get { return _step; } }

        public PadKey Take()
        {
            PadKey k = _step;
            _step = PadKey.None;
            return k;
        }
    }
}
