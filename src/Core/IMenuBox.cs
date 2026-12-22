namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // A box a module draws in the fullscreen menu's units, over the menu
    // (opened from a tab) or alone over the game (opened by a key in play,
    // the window then paused as F2 pauses it). The main window draws it
    // last, holds the menu under it inert, gives it the keys and treats it
    // as a level ESC leaves first (T-1010: the speedrun.com send box,
    // docs/mocks/T-1010.html rev 2).
    // ------------------------------------------------------------------
    public interface IMenuBox
    {
        bool BoxOpen { get; }
        /// Opened by a key in play: the window shows the box alone over the game, and closes with it.
        bool BoxAlone { get; }
        /// The box over a `w` x `h` menu (menu units), its shade included.
        void DrawBox(float w, float h);
        /// Its keys (ENTER, CTRL V), whichever OnGUI gets them; a key it takes is Used.
        void BoxKeys();
        /// ESC or BACK: closed; false while it cannot be left (a send under way).
        bool LeaveBox(string by);
    }
}
