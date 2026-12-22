namespace ForestOverlay.Data
{
    /// Whether BuildMode.PutAway has anything to put away (T-0987). Opening
    /// the overlay or pause puts Create.CreateMode down but leaves the held
    /// ghost, so the mode flag alone said "nothing out" while the ghost was
    /// still in the hands after a restore (andromeda bridge, then labskip).
    public static class PutAwayGuard
    {
        public static bool Needed(bool createMode, bool hasGhost)
        {
            return createMode || hasGhost;
        }
    }
}
