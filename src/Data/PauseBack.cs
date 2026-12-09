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
        /// game's list (author, 2026-12-09: the list). The one place to
        /// change it.
        public static readonly bool ReopenInOverlay = false;

        public bool OverlayOpen { get; private set; }

        public void Open() { OverlayOpen = true; }

        public PauseBackStep Press(bool textBoxFocused)
        {
            if (!OverlayOpen) return PauseBackStep.Pass;
            if (textBoxFocused) return PauseBackStep.LeaveTextBox;
            OverlayOpen = false;
            return PauseBackStep.CloseOverlay;
        }

        /// The overlay was closed some other way (its own close button, F2).
        public void Closed() { OverlayOpen = false; }

        /// The pause menu went away. True when the game's list has to be
        /// brought back for the next time it opens.
        public bool MenuClosed()
        {
            if (!OverlayOpen) return false;
            if (ReopenInOverlay) return false;
            OverlayOpen = false;
            return true;
        }
    }
}
