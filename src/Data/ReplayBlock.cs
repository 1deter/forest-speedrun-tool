namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Which of the game's button reads answer "no" while a replay plays
    // (T-1102, Game/ReplayButtons). The replay holds the block with the
    // frame number each tick, so it lapses by itself on every way out.
    // Pure: in the tests.
    // ------------------------------------------------------------------
    public sealed class ReplayBlock
    {
        private int _frame = -1;

        public void Hold(int frame) { _frame = frame; }

        /// The game reads `button` in `frame`. Held for this frame and the
        /// next (the game's Update may run before the replay's tick). The
        /// menu's own Esc / Back are never blocked.
        public bool Blocks(string button, int frame)
        {
            if (_frame < 0 || frame - _frame > 1) return false;
            return button != "Esc" && button != "Back";
        }
    }
}
