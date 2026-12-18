namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The Practice tab reads its own save-spot key while it is shown
    // (T-0940; author, 2026-12-18). HotkeyGate holds practice.saveSpot back
    // with the window open, so the tab reads the key itself; with the window
    // closed the tab is not drawn and HotkeyMap fires it, so it never fires
    // twice. Pure; PracticeModule.DrawTab asks it for each KeyDown.
    // ------------------------------------------------------------------
    public static class SaveKeyRule
    {
        /// True when the shown tab's KeyDown makes a spot: in play (there is a place to stand),
        /// the KeyDown is the bound key pressed this frame (not an OS key repeat), no text goes into a box and no confirm box is open.
        public static bool TabReads(bool inPlay, bool isBoundKey, bool typing, bool modalOpen)
        {
            return inPlay && isBoundKey && !typing && !modalOpen;
        }
    }
}
