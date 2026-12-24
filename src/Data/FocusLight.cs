namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Which row of the game's Options is lit (T-1970): the one under the
    // pointer, or the one the arrow keys or a pad moved to. Never both. A
    // new row under the key focus with the mouse still is a step of the
    // keys; from then on that row alone is lit until the mouse moves. The
    // game's focus also follows the mouse, so a change while it moves is
    // the mouse's (one it creeps over is lit as a step: the same row). Pure; Modules/OptionMenusModule asks once a repaint.
    // ------------------------------------------------------------------
    public sealed class FocusLight
    {
        /// The pointer's own light.
        public const int Pointer = -1;
        /// Less than this (px) is a bump of the desk, not a hand on the mouse.
        public const float Bump = 3f;

        private int _target = -1;
        private bool _keys;
        private float _x = float.NaN, _y;

        /// `target`: what the game's focus is on now (any number of the caller's, -1 for none); the mouse in
        /// screen pixels. Returns the target to light, or Pointer.
        public int Step(int target, float mouseX, float mouseY)
        {
            float dx = mouseX - _x, dy = mouseY - _y;
            bool first = float.IsNaN(_x), moved = first || dx * dx + dy * dy > Bump * Bump;
            if (moved) { _keys = false; _x = mouseX; _y = mouseY; }
            else if (target != _target) _keys = true;
            _target = target;
            if (target < 0) _keys = false;
            return _keys ? target : Pointer;
        }
    }
}
