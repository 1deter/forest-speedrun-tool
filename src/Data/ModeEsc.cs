namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Esc belongs to an in-world mode (freecam, the zone editor, a replay:
    // ESC DONE) while it is on and for the frames right after it ends, so
    // the game's own Esc read does not open the pause menu as the mode
    // closes (T-0817: the mode's Update and the game's PlayerInventory
    // .Update read the same press in one frame, in either order).
    // ------------------------------------------------------------------
    public static class ModeEsc
    {
        /// Frames after the last frame a mode was seen on that its Esc still belongs to it.
        public const int Lapse = 2;

        /// The window takes a real Esc itself when the game never read it (T-0903): an in-world mode is on (a replay's
        /// pause menu: the game's Esc read did not run - bridge sweep 2026-12-17 - so nothing closed the window), the
        /// key went down this frame (not a held key's repeat), and the game's Esc read was not seen this frame or
        /// the one before (a read that happened closes the window itself, once). Not the whole ladder: in the
        /// pause the window asks WindowEscInPause, which puts a level first.
        public static bool WindowTakesEsc(bool modeOn, bool keyWentDown, int gameReadFrame, int nowFrame)
        {
            return modeOn && keyWentDown && !OptionRows.Fresh(gameReadFrame, nowFrame, 1);
        }

        /// The same ladder as the game's own Esc in the pause (PauseBack.Press) for the Esc the window takes itself:
        /// Pass = the game read it (or no mode): its path acts; LeaveTextBox = a level is open (a focused box, an open
        /// list, a typed value, a tab's page): it steps out first; CloseOverlay = BACK (T-0903).
        public static PauseBackStep WindowEscInPause(bool modeOn, bool keyWentDown, int gameReadFrame, int nowFrame, bool levelOpen)
        {
            if (!WindowTakesEsc(modeOn, keyWentDown, gameReadFrame, nowFrame)) return PauseBackStep.Pass;
            return levelOpen ? PauseBackStep.LeaveTextBox : PauseBackStep.CloseOverlay;
        }

        /// The mode's own Esc: the key went down with no panel or pause menu open in this frame or the one
        /// before (`panelFrame`: the last frame one was). Else the press is the one that closed it.
        public static bool EndsMode(bool keyWentDown, int panelFrame, int nowFrame)
        {
            return keyWentDown && !OptionRows.Fresh(panelFrame, nowFrame, 1);
        }

        /// True when the game must not see Esc / Back now. `overlayUp`: the overlay is shown
        /// (a panel, the window by F2 or /, or open in the pause menu) - its own Esc ladder
        /// then takes the press as before, and the mode (which ignores Esc under a panel)
        /// keeps running (T-0817 checker). `pauseOpen`: the game's own pause list is up over the
        /// mode (the overlay closed back to it): Esc is the game's, which closes the list (T-0451).
        public static bool Hides(bool overlayUp, bool pauseOpen, bool modeOnNow, int lastOnFrame, int nowFrame)
        {
            if (overlayUp || pauseOpen) return false;
            return modeOnNow || OptionRows.Fresh(lastOnFrame, nowFrame, Lapse);
        }
    }
}
