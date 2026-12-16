namespace ForestOverlay.Data
{
    /// What is on screen under the overlay, for the HUD's gate.
    public enum HudScreen
    {
        /// The world: every HUD piece draws.
        Play,
        /// The game's loading screen (Game/GameLoading.Now away from the title).
        Load,
        /// The title screen (the game's "loading" is true there too).
        Title,
        /// The new-game start's black cover (T-0595).
        Cover,
    }

    /// The HUD's pieces as the gate tells them apart.
    public enum HudPiece
    {
        /// The HUD's title line: FOREST OVERLAY, the version, PRACTICE.
        Title,
        /// Run mode's code box (with NOT VALID and its reason under it).
        RunCode,
        /// The timer panel (splits and clock).
        Timer,
        /// Everything else: the HUD column's values, placed values, the other screen pieces.
        Other,
    }

    // When the world is not on screen, most of the HUD hides (T-0604, author
    // 2026-12-09 and 2026-12-12): a load, the new-game start's black cover,
    // the whole title screen. Narrowed by the closing review of the UI pass
    // (author, 2026-12-16, T-0712 rounds 7-9, T-0779): in a run a loading
    // screen keeps the title line, the run code and the timer (a video needs
    // the code and the clock on every frame; the title names the tool); the
    // title screen shows nothing unless a run is still active, then the code
    // and the timer only. The version line beside the game's build number
    // (TitleLine) is the title screen's one line of ours. The F2 window and
    // notices ignore this.
    public static class HudGate
    {
        /// Which screen is up. loading: Game/GameLoading.Now (a loading
        /// screen, the title screen); atTitle: the title scene is the active
        /// one; startCover: the new-game start's black cover is up.
        public static HudScreen ScreenOf(bool loading, bool atTitle, bool startCover)
        {
            if (startCover) return HudScreen.Cover;
            if (atTitle) return HudScreen.Title;
            return loading ? HudScreen.Load : HudScreen.Play;
        }

        /// Whether `piece` draws. runActive: run mode is on (RunMode.Active);
        /// editingHud: the HUD editor is open - the runner is placing the
        /// HUD, so it draws wherever they are (the editor opens from the
        /// title screen's menu too). The cover hides every piece, as before.
        public static bool Shows(HudScreen screen, bool runActive, bool editingHud, HudPiece piece)
        {
            if (editingHud) return true;
            switch (screen)
            {
                case HudScreen.Play: return true;
                case HudScreen.Load: return runActive && piece != HudPiece.Other;
                case HudScreen.Title: return runActive && (piece == HudPiece.RunCode || piece == HudPiece.Timer);
                default: return false;
            }
        }

        /// The world is not on screen, so the HUD's ordinary pieces (Other)
        /// do not draw.
        public static bool WorldHidden(HudScreen screen, bool editingHud)
        {
            return !editingHud && screen != HudScreen.Play;
        }

        /// The version line beside the title's build number (the game's menu
        /// draws it, Game/TitleBuildLabel, so it exists only with the menu)
        /// is shown only while the HUD is hidden there (in the editor the
        /// HUD's own title line shows), and never with the overlay switched
        /// off. Never top left: the HUD's title line does not draw there.
        public static bool TitleLine(bool worldHidden, bool overlayVisible)
        {
            return worldHidden && overlayVisible;
        }
    }
}
