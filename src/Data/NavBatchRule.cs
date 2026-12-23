namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Is a gathered building-removal batch (Game/PerfPatches) still going
    // to run? It waits in a coroutine of the scene's sceneTracker. A load
    // ends that coroutine without a word, and a later removal that joined
    // the dead batch would never be recalculated: the enemies' paths would
    // keep going round a building that is gone.
    // ------------------------------------------------------------------
    public static class NavBatchRule
    {
        /// `madeBy` / `asking`: the sceneTracker's instance id then and now. `age` and
        /// `wait` in game time, as the batch's own wait.
        public static bool Waiting(int madeBy, int asking, float age, float wait)
        {
            return madeBy == asking && age >= 0f && age <= wait;
        }
    }
}
