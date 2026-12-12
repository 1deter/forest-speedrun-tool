namespace ForestOverlay.Data
{
    // The world is not on screen, so no HUD piece draws (T-0604, author
    // 2026-12-09 and 2026-12-12): a load (the game's loading screen), the
    // new-game start's black cover, and the whole title screen - the game's
    // "loading" is true there and from launch to the first load, and the
    // author wants the title clean (only the version line stays, beside the
    // game's build number: TitleLine). The F2 window and notices ignore this.
    public static class HudGate
    {
        /// loading: Game/GameLoading.Now (a loading screen, the title
        /// screen); startCover: the new-game start's black cover is up;
        /// editingHud: the HUD editor is open - the runner is placing the
        /// HUD, so it draws wherever they are (the editor opens from the
        /// title screen's menu too).
        public static bool WorldHidden(bool loading, bool startCover, bool editingHud)
        {
            if (editingHud) return false;
            return loading || startCover;
        }

        /// The version line beside the title's build number (the game's menu
        /// draws it, Game/TitleBuildLabel) is shown only while the
        /// HUD is hidden there (in the editor the HUD's own title line
        /// shows), and never with the overlay switched off.
        public static bool TitleLine(bool worldHidden, bool overlayVisible)
        {
            return worldHidden && overlayVisible;
        }
    }
}
