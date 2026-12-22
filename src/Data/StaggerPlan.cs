namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Which stagger is under way (Game/StaggerReset, T-1063)? Kept pure so it is
    // tested. A hard landing: the game sets jumpLand and the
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

        /// The walk speed enableControllerFreeze sets. Not every slow one:
        /// sitting is 0 and charging 1, which end their own way.
        public static bool Frozen(float walkSpeed)
        {
            float d = walkSpeed - 1.2f;
            return d < 0.001f && d > -0.001f;
        }

        /// Frames the full-body layer's weight is held at 0 after the blast's
        /// animation: more than one, as the game's Update may still have
        /// run on the old state in the first. Few, so no attack is cut.
        public const int LowerFrames = 3;

        /// Frames left after this one; none pass while the blast's state
        /// plays, where the game writes the weight itself.
        public static int LowerLeft(int left, bool exploding)
        {
            return exploding || left <= 0 ? left : left - 1;
        }

        /// The damage FSM's states while a hit plays - not `death`.
        public static bool HitState(string state)
        {
            return state == "gotHit" || state == "rehit" || state == "gotHitFall";
        }
    }
}
