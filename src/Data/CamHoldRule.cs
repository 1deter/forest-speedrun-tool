namespace ForestOverlay.Data
{
    /// When the inventory's camera hold acts (T-1020): the row is on, no hold
    /// is open already, and the game really switched the camera off (when it
    /// left it on there is nothing to hold).
    public static class CamHoldRule
    {
        public static bool ShouldHold(bool rowOn, bool alreadyHeld, bool cameraPresent, bool cameraEnabled)
        {
            return rowOn && !alreadyHeld && cameraPresent && !cameraEnabled;
        }

        /// The terrain layer (26, as Game/CameraTrim.TerrainLayerBit).
        public const int TerrainBit = 1 << 26;

        /// The mask the camera keeps while held: the terrain layer only, and only if the
        /// camera drew it before (not in a cave, where CameraTrim takes it out). Unity drops
        /// the grass patches after ~100 frames with no camera drawing the terrain; their
        /// rebuild was the ~128 ms close frame. A mask of 0 only moved that cost, the terrain
        /// alone keeps the patches and leaves world renderers invisible as vanilla does
        /// (PC live tries 2026-12-20, tasks/notes/T-1020.md variant c2).
        public static int HeldMask(int savedMask)
        {
            return savedMask & TerrainBit;
        }
    }
}
