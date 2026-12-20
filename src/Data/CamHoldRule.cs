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
    }
}
