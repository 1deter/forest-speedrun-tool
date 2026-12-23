namespace ForestOverlay.Data
{
    /// What an Esc press (or the gamepad's Back) does while the overlay is
    /// open inside the pause menu.
    public enum PauseBackStep
    {
        /// The overlay is not open: the game gets the press as it is.
        Pass,
        /// A text box has focus: the press only leaves the box.
        LeaveTextBox,
        /// Back one level: the overlay closes, the game's list comes back.
        CloseOverlay
    }

    // ------------------------------------------------------------------
    // The Esc state machine of the pause entry (T-0482; author,
    // 2026-12-09: one press goes back one level, like the game's other
    // sub-frames; a focused text box takes the first Esc).
    //
    // The game's own Esc closes the whole menu (PlayerInventory.Update),
    // so while the overlay is open Game/PauseMenuEntry hides the press
    // from the game and asks this what to do instead.
    // ------------------------------------------------------------------
    public sealed class PauseBack
    {
        /// If the menu closes while the overlay is open: true reopens it
        /// in the overlay (as the game does for OPTIONS), false at the
        /// game's list (author, 2026-12-09: in the overlay, where the
        /// runner was). The one place to change it.
        public static readonly bool ReopenInOverlay = true;

        public bool OverlayOpen { get; private set; }

        /// The menu closed with the overlay open: the next open goes
        /// straight back into it.
        public bool ReopenPending { get; private set; }

        public void Open() { OverlayOpen = true; ReopenPending = false; PausedByUs = false; }

        /// F2 paused the game itself (T-0622): the menu is open over a pause the
        /// overlay made, so BACK / Esc close the menu AND unpause - there is no
        /// pause list to go back to. False when the overlay was opened from the
        /// pause menu's own entry (BACK then goes back to the list).
        public bool PausedByUs { get; private set; }

        /// F2 opened the menu over a pause the overlay just made. True when it takes the
        /// place of a pending reopen: the game's list is still out from that opening, so
        /// finding it out does not mean the game left it out.
        public bool OpenPaused()
        {
            bool reopened = ReopenPending;
            OverlayOpen = true;
            ReopenPending = false;
            PausedByUs = true;
            return reopened;
        }

        /// An in-world mode takes the screen from the open overlay (the zone editor,
        /// T-0809): its close ends the pause too, as F2's does - the game's
        /// menu must not stay over the world. Nothing while the overlay is shut.
        public void ToGame() { if (OverlayOpen) PausedByUs = true; }

        /// Reads and clears PausedByUs: true once, when the menu closes and the pause is to end.
        public bool TakePausedByUs() { bool b = PausedByUs; PausedByUs = false; return b; }

        public PauseBackStep Press(bool textBoxFocused)
        {
            if (!OverlayOpen) return PauseBackStep.Pass;
            if (textBoxFocused) return PauseBackStep.LeaveTextBox;
            OverlayOpen = false;
            return PauseBackStep.CloseOverlay;
        }

        /// The overlay was closed some other way (its own close button, F2).
        public void Closed() { OverlayOpen = false; ReopenPending = false; }

        /// The pause menu went away. True when the game's list has to be
        /// brought back for the next time it opens.
        public bool MenuClosed()
        {
            if (!OverlayOpen) return false;
            OverlayOpen = false;
            if (PausedByUs) return false;   // F2's pause ended some other way: nothing to reopen, no list to bring back
            if (ReopenInOverlay) { ReopenPending = true; return false; }
            return true;
        }

        /// The pause menu opened. True when it must open straight back in
        /// the overlay (the overlay is then open again, as after a click).
        public bool MenuOpened()
        {
            if (!ReopenPending) return false;
            ReopenPending = false;
            OverlayOpen = true;
            return true;
        }
    }
}
