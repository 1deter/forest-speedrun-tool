using System;

namespace ForestOverlay.Data
{
    /// What the game reads of the runner's input while the new-game start's
    /// cover is up (T-0947, author 2026-12-19: mouse movement under the
    /// cover turned the camera, so control came facing somewhere the runner
    /// never saw). The look axes are held at 0: the camera's source is
    /// TheForest.Utils.Input.GetAxis("Mouse X" / "Mouse Y")
    /// (SimpleMouseRotator.GetInput, MouseLook.LookRotation - game-notes
    /// *Mouse and keys as Unity sees them*), and Esc's button-down
    /// (BlocksDown); every other action reads as the game has it, and nothing
    /// changes outside the cover.
    public static class CoverInput
    {
        /// The look axes, as the game names them.
        public static bool IsLook(string axis)
        {
            return string.Equals(axis, "Mouse X", StringComparison.Ordinal)
                || string.Equals(axis, "Mouse Y", StringComparison.Ordinal);
        }

        /// A button whose button-down reads false under the cover: Esc, which
        /// opens the pause menu behind the loading screen and hangs the start
        /// (T-0949; research 2026-12-19: vanilla's own loading screen has the
        /// same hole). Every other button reads as the game has it - in the
        /// plane and the wake-up the game itself ignores them until control.
        public static bool BlocksDown(string button)
        {
            return string.Equals(button, "Esc", StringComparison.Ordinal);
        }

        /// The value the game gets for axis: 0 for a look axis while covered,
        /// else the value it read.
        public static float Read(string axis, float value, bool covered)
        {
            return covered && IsLook(axis) ? 0f : value;
        }
    }
}
