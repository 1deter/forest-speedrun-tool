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
        /// The new-game start's cover (T-0595).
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
    // 2026-12-09 and 2026-12-12): a load, the new-game start's cover,
    // the whole title screen. Narrowed by the closing review of the UI pass
    // (author, 2026-12-16, T-0712 rounds 7-9, T-0779): in a run a loading
    // screen keeps the title line, the run code and the timer (a video needs
    // the code and the clock on every frame; the title names the tool); the
    // title screen shows nothing unless an attempt is still open, then the
    // code and the timer only. "In a run" is an attempt open (InAttempt):
    // between attempts - after a reset, a death, a finish - run mode is on
    // but a load or the title shows only the version line, as outside run
    // mode (forest-ux I-0185). The version line beside the game's build number
    // (TitleLine) is the title screen's one line of ours. The F2 window and
    // notices ignore this.
    public static class HudGate
    {
        /// Whether the overlay's OnGUI runs with Unity's layout pass
        /// (useGUILayout). optimise: PerfPatches' fix 1 is on (no pass
        /// unless needed); windowShown: one of our windows or a notice shows
        /// (GUI.Window needs it); coverUp: the new-game start's cover is up or
        /// about to be - with the pass off our OnGUI draws under the game's
        /// IMGUI, and the opening's black fade covered it (T-0949, gotcha 134).
        public static bool NeedsLayout(bool optimise, bool windowShown, bool coverUp)
        {
            return !optimise || windowShown || coverUp;
        }

        /// Which screen is up. loading: Game/GameLoading.Now (a loading
        /// screen, the title screen); atTitle: the title scene is the active
        /// one; startCover: the new-game start's cover is up.
        public static HudScreen ScreenOf(bool loading, bool atTitle, bool startCover)
        {
            if (startCover) return HudScreen.Cover;
            if (atTitle) return HudScreen.Title;
            return loading ? HudScreen.Load : HudScreen.Play;
        }

        /// The game's loading screen is up: it stays up until a frame after Scene.FinishGameLoad,
        /// seconds after the player exists (PC read 2026-12-22). At the title Game/GameLoading.Now
        /// reads true while idle too, so there only a load under way counts (`operationRunning`:
        /// the scene load, or the title's loading screen shown from the slot's pick on; a load
        /// from the title shows the title scene for its first seconds). A restart then is
        /// refused (T-1139).
        public static bool LoadScreenUp(bool loading, bool atTitle, bool operationRunning)
        {
            return loading && (!atTitle || operationRunning);
        }

        /// An attempt is open: run mode is on (RunMode.Active) and an attempt
        /// started and has not ended (RunMode.AttemptOpen; a reset, a death, a
        /// finish, an abort or the title screen closes it). Shows' inAttempt.
        public static bool InAttempt(bool runActive, bool attemptOpen)
        {
            return runActive && attemptOpen;
        }

        /// Whether `piece` draws. inAttempt: an attempt is open (InAttempt);
        /// editingHud: the HUD editor is open - the runner is placing the
        /// HUD, so it draws wherever they are (the editor opens from the
        /// title screen's menu too). The cover hides every piece, as before.
        public static bool Shows(HudScreen screen, bool inAttempt, bool editingHud, HudPiece piece)
        {
            return Shows(screen, inAttempt, editingHud, false, piece);
        }

        /// inMode: an in-world mode that hides the HUD is on (the zone editor,
        /// freecam; T-0810, mock T-0712-modes): only the title line (with its
        /// PRACTICE marker, rule 12) and the run code draw.
        public static bool Shows(HudScreen screen, bool inAttempt, bool editingHud, bool inMode, HudPiece piece)
        {
            if (editingHud) return true;
            if (inMode && piece != HudPiece.Title && piece != HudPiece.RunCode) return false;
            switch (screen)
            {
                case HudScreen.Play: return true;
                case HudScreen.Load: return inAttempt && piece != HudPiece.Other;
                case HudScreen.Title: return inAttempt && (piece == HudPiece.RunCode || piece == HudPiece.Timer);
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
