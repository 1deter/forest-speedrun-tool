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

        /// True when the game must not see Esc / Back now.
        public static bool Hides(bool modeOnNow, int lastOnFrame, int nowFrame)
        {
            return modeOnNow || OptionRows.Fresh(lastOnFrame, nowFrame, Lapse);
        }
    }
}
