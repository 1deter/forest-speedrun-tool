namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // When a save load's half-second wait may run at full speed
    // (Game/LoadWaitSpeed, T-0793): only at the scale the game's load set
    // (0.1 - anything else is someone else's: the pause menu's 0, a slow
    // motion, a fast-forward) and only in single player (a Bolt client
    // takes the same wait for its own reasons). Pure: tested.
    // ------------------------------------------------------------------
    public static class LoadWait
    {
        public const float LoadScale = 0.1f;

        public static bool ShouldRaise(float timeScale, bool multiplayer)
        {
            if (multiplayer) return false;
            float d = timeScale - LoadScale;
            return d > -0.001f && d < 0.001f;
        }
    }
}
