namespace ForestOverlay.Game
{
    // Pure (linked into the tests). T-0532.
    public static class LayerRocks
    {
        /// A pooled clone the player's own GreebleLayer spawned: a rock
        /// under Pooling/Pool_PickUps (Rock_High(Clone)00N, Rock_Low(Clone);
        /// game-notes *Placed pickups across a load*). These land anew on
        /// every spawn, so a surplus of one is no sign something was taken.
        /// Felled-tree logs (Pool_PickUps/Log(Clone)) are not matched.
        public static bool IsLayerRock(string path)
        {
            if (path == null) return false;
            int pool = path.IndexOf("Pool_PickUps/", System.StringComparison.Ordinal);
            if (pool < 0) return false;
            return path.IndexOf("Rock", pool + 13, System.StringComparison.Ordinal) == pool + 13;
        }
    }
}
