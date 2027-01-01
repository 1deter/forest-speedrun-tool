using UnityEngine;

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
        /// floor as models. The open sea's bed is at 0 too, so the place counts as well: the pit
        /// is centred near (161, 52), and the nearest sea is far outside this radius.
        private const float PitHeight = 1f, PitX = 161f, PitZ = 52f, PitRadius = 300f;

        public static bool InSinkhole(float terrainHeight, float x, float z)
        {
            float dx = x - PitX, dz = z - PitZ;
            return terrainHeight <= PitHeight && dx * dx + dz * dz < PitRadius * PitRadius;
        }

        public static bool InCave(float terrainHeight, float y, bool inCaves)
        {
            return terrainHeight - y > (inCaves ? DepthInCaves : DepthFromSurface);
        }

        /// A player loaded onto the surface at `at` dropped through the open terrain meanwhile: below it, hardly to the side.
        public static bool Dropped(Vector3 at, Vector3 now)
        {
            float dx = now.x - at.x, dz = now.z - at.z;
            return at.y - now.y > 0.3f && dx * dx + dz * dz < 4f;
        }

        /// A place on the surface needs the terrain solid. In the sinkhole it is left as it is:
        /// falling in, the game turned it off, and a solid one would stop the player at height 0.
        public static bool NeedsSolidGround(float terrainHeight, float x, float y, float z, bool inCaves)
        {
            return !InSinkhole(terrainHeight, x, z) && !InCave(terrainHeight, y, inCaves);
        }
    }
}
