namespace ForestOverlay.Data
{
    // The world is not on screen, so no HUD piece draws (T-0604, author
    // 2026-12-09): a load (the game's loading screen) or the new-game
    // start's black cover. The F2 window and notices ignore this.
    public static class HudGate
    {
        public static bool WorldHidden(bool loading, bool startCover)
        {
            return loading || startCover;
        }
    }
}
