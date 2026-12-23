namespace ForestOverlay.Data
{
    /// What a teleport's destination asks of the player's cave state, from the terrain's height
    /// above its base there. PlayerTeleport acts on it.
    public static class CaveRules
    {
        /// How far under the terrain a place is in a cave, seen from the surface / from a cave
        /// (the game's own teleport, LocalPlayer.Goto).
        public const float DepthFromSurface = 6f, DepthInCaves = 3f;

        /// The sinkhole is a pit in the terrain down to its base, height 0, with its real walls and
        /// floor as models; so is the sea bed around the island. Below this there is no ground to
        /// stand on.
        public const float PitHeight = 1f;

        public static bool InCave(float terrainHeight, float y, bool inCaves)
        {
            return terrainHeight - y > (inCaves ? DepthInCaves : DepthFromSurface);
        }

        /// A place on the surface needs the terrain solid. In the sinkhole it is left as it is:
        /// falling in, the game turned it off, and a solid one would stop the player at height 0.
        public static bool NeedsSolidGround(float terrainHeight, float y, bool inCaves)
        {
            return terrainHeight > PitHeight && !InCave(terrainHeight, y, inCaves);
        }
    }
}
