namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // When the game's own menus may read input again (T-0634).
    //
    // The game's menus (NGUI) read the mouse by themselves, whatever the
    // overlay draws over them: a click in an open overlay window was also
    // a click on the menu button under it (BACK at the title screen sat on
    // EXIT TO WINDOWS and quit the game). So while a window is open they
    // read nothing (Game/MenuShield), and after it closes they stay shut
    // out until every mouse button is up and the frame of the release is
    // over - the press that closed the window is then never theirs, and a
    // press they did not see begin can not end as their click.
    // ------------------------------------------------------------------
    public sealed class ClickShield
    {
        /// True from the first frame a window was open until the shield lets go.
        public bool Armed { get; private set; }

        /// Once a frame. open: an overlay window is open; held: a mouse button is
        /// down; released: a mouse button went up this frame. True while the
        /// game's menus must not read input.
        public bool Frame(bool open, bool held, bool released)
        {
            if (open) { Armed = true; return true; }
            if (!Armed) return false;
            if (held || released) return true;
            Armed = false;
            return false;
        }
    }
}
