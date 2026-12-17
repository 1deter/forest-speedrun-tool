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
