namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Is a hard landing under way (Game/DeathTools.EndHardLanding,
    // T-1063)? Kept pure so it is tested. The game sets jumpLand and the
    // slow look at the impact and Invokes resetAnimSpine 1 s on; that one
    // clears jumpLand and fades the arms in for 0.5 s more, the look still
    // slow until the end - so the look alone shows the last part.
    // ------------------------------------------------------------------
    public static class StaggerPlan
    {
        /// MainRotator.rotationSpeed as the landing's own end writes it.
        public const float Look = 5f;
        /// ... and as a hard landing sets it.
        public const float SlowLook = 0.55f;

        public static bool Landing(bool jumpLand, bool resetPending, float look)
        {
            float d = look - SlowLook;
            return jumpLand || resetPending || (d < 0.001f && d > -0.001f);
        }
    }
}
