using System;

namespace ForestOverlay.Data
{
    /// A thing of the game's held a little off its own place for a while, along one axis,
    /// and put back exactly (Game/DialShow: the dial moved up while the replay bar shows,
    /// T-2652). How far may change every frame. The game may place it again meanwhile (a
    /// new screen size): that place is then its own, the one to go back to. Pure, tested.
    public sealed class Lifted
    {
        private bool _on;
        private float _home, _set;

        public bool On { get { return _on; } }

        /// How far off its own place it was last set.
        public float By { get { return _on ? _set - _home : 0f; } }

        /// It is held and `at`, where it is, is where it was last put: nothing has placed it since.
        public bool Holds(float at) { return _on && Same(at, _set); }

        /// How many checks in a row found it placed by something else since it was put
        /// (Seen). Once: a new screen size. Every frame: the game holds it itself, and
        /// what is put there cannot be counted on to be what is drawn.
        public int Replaced { get { return _replaced; } }
        private int _replaced;

        /// Before At, each frame while held: counts whether what was put is still there.
        public void Seen(float at)
        {
            if (!_on) { _replaced = 0; return; }
            _replaced = Same(at, _set) ? 0 : _replaced + 1;
        }

        /// The value to set now, `at` being where it is, to stand `by` off its own place.
        /// Call every frame while held.
        public float At(float at, float by)
        {
            if (!_on || !Same(at, _set)) _home = at;
            _on = true;
            _set = _home + by;
            return _set;
        }

        /// The value to set on the way out: its own place, or `at` when it is not where it
        /// was put (never held, or the game has placed it again).
        public float Back(float at)
        {
            bool ours = _on && Same(at, _set);
            _on = false;
            return ours ? _home : at;
        }

        /// The thing is gone (a load): nothing to put back.
        public void Forget() { _on = false; _replaced = 0; }

        private static bool Same(float a, float b)
        {
            return Math.Abs(a - b) <= 0.0001f * Math.Max(1f, Math.Abs(b));
        }
    }
}
