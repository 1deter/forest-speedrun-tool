using System;

namespace ForestOverlay.Data
{
    /// What the game reads of the runner's input while the new-game start's
    /// black cover is up (T-0947, author 2026-12-19: mouse movement under the
    /// cover turned the camera, so control came facing somewhere the runner
    /// never saw). Only the look axes are held at 0: the camera's source is
    /// TheForest.Utils.Input.GetAxis("Mouse X" / "Mouse Y")
    /// (SimpleMouseRotator.GetInput, MouseLook.LookRotation - game-notes
    /// *Mouse and keys as Unity sees them*); every other action reads as the
    /// game has it, and nothing changes outside the cover.
    public static class CoverInput
    {
        /// The look axes, as the game names them.
        public static bool IsLook(string axis)
        {
            return string.Equals(axis, "Mouse X", StringComparison.Ordinal)
                || string.Equals(axis, "Mouse Y", StringComparison.Ordinal);
        }

        /// The value the game gets for axis: 0 for a look axis while covered,
        /// else the value it read.
        public static float Read(string axis, float value, bool covered)
        {
            return covered && IsLook(axis) ? 0f : value;
        }
    }
}
