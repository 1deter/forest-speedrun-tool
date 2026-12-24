namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Which row of the game's Options is lit (T-1970): the one under the
    // pointer, or the one the arrow keys or a pad moved to. Never both. A
    // new row under the key focus with the mouse still is a step of the
    // keys; from then on that row alone is lit until the mouse moves. The
    // game's focus also follows the mouse, so a change while it moves is
    // the mouse's (one it creeps over is lit as a step: the same row).
    // A pad's first step can put the pointer somewhere else by itself (the
    // game takes the mouse away; I-1192): a jump that comes with a step, or
    // right after one, is no hand on the mouse.
    // Pure; Modules/OptionMenusModule asks once a repaint.
    // ------------------------------------------------------------------
    public sealed class FocusLight
    {
        /// The pointer's own light.
        public const int Pointer = -1;
        /// Less than this (px) is a bump of the desk, not a hand on the mouse.
        public const float Bump = 3f;

        /// A pointer that jumps this soon after a step (s) was moved by the game.
        public const float Settle = 0.25f;

        private int _target = -1;
        private float _stepAt = float.NegativeInfinity;
        private bool _keys;
        private float _x = float.NaN, _y;

        /// `target`: what the game's focus is on now (any number of the caller's, -1 for none); the mouse in
        /// screen pixels; `pad`: the game itself says the keys or a pad steer its menus; `now` in seconds.
        /// Returns the target to light, or Pointer.
        public int Step(int target, float mouseX, float mouseY, bool pad, float now)
        {
            float dx = mouseX - _x, dy = mouseY - _y;
            bool first = float.IsNaN(_x), moved = first || dx * dx + dy * dy > Bump * Bump;
            bool step = target != _target && !first && (!moved || pad);
            if (moved) { _x = mouseX; _y = mouseY; }
            if (step) { _keys = true; _stepAt = now; }
            else if (moved && now - _stepAt > Settle) _keys = false;
            _target = target;
            if (target < 0) _keys = false;
            return _keys ? target : Pointer;
        }
    }
}
