namespace ForestOverlay.Data
{
    /// What to do with a mouse the overlay locked for a view it flew (T-1285).
    public enum MouseHandback { Wait, Free, Leave }

    // ------------------------------------------------------------------
    // A flown view (freecam, a replay, the zone editor) keeps the pointer
    // locked. When it ends, who has the mouse next? In play the game's own
    // unlock of the player locks it, as it should be. At the title screen
    // there is no player to unlock, so nothing ever freed it again (author,
    // 2026-12-22: "i can't use the mouse any more"). Decided by where the
    // runner is, not by what the mouse was before: a load or a quit in
    // between makes that memory wrong.
    // ------------------------------------------------------------------
    public static class CursorHandback
    {
        /// `flying`: a view still holds it. `atTitle`; `menuOpen`: the pause menu, the inventory or
        /// the book. `inPlay`: the game's player is there. Wait = asked again next frame (a load).
        public static MouseHandback Next(bool flying, bool atTitle, bool menuOpen, bool inPlay)
        {
            if (flying) return MouseHandback.Wait;
            if (atTitle || menuOpen) return MouseHandback.Free;
            return inPlay ? MouseHandback.Leave : MouseHandback.Wait;
        }
    }
}
