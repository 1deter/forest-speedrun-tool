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
        /// the one before (a read that happened closes the window itself, once). A level inside the window (a
        /// focused box, an open list, a typed value, an Edit HUD page) goes first and is not asked here.
        public static bool WindowTakesEsc(bool modeOn, bool keyWentDown, int gameReadFrame, int nowFrame)
        {
            return modeOn && keyWentDown && !OptionRows.Fresh(gameReadFrame, nowFrame, 1);
        }

        /// True when the game must not see Esc / Back now. `overlayUp`: the overlay is shown
        /// (a panel, the window by F2 or /, or open in the pause menu) - its own Esc ladder
        /// then takes the press as before, and the mode (which ignores Esc under a panel)
        /// keeps running (T-0817 checker).
        public static bool Hides(bool overlayUp, bool modeOnNow, int lastOnFrame, int nowFrame)
        {
            if (overlayUp) return false;
            return modeOnNow || OptionRows.Fresh(lastOnFrame, nowFrame, Lapse);
        }
    }
}
