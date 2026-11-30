using System;
using System.Globalization;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The zone editor's on-screen legend (T-0521): one row per action - a
    // key cap and one or two words - and one status line (what the next
    // box becomes, the grid). The words live here, pure and tested; the
    // module only draws them. Enter and Esc both leave with the zones
    // kept (every box is saved as it is placed).
    // ------------------------------------------------------------------
    public static class ZoneEditorLegend
    {
        /// The rows, top to bottom. The first (the mouse button) changes
        /// with the step: <see cref="ClickAction"/>.
        public static readonly string[] Keys = { "LMB", "R", "G", "Tab", "Backspace", "Del", "WASD", "Enter" };
        public static readonly string[] Actions = { "", "Turn grid", "Grid size", "Next zone", "Undo click", "Delete zone", "Fly", "Done" };

        /// What the left click does after <paramref name="clicks"/> clicks.
        public static string ClickAction(int clicks)
        {
            return clicks <= 0 ? "Place corner" : clicks == 1 ? "Opposite corner" : "Set height";
        }

        /// Names a target: -1 start, 0..n-1 a checkpoint, n a new checkpoint, n + 1 the end.
        public static string TargetName(int target, int checkpoints)
        {
            if (target == -1) return "Start";
            if (target == checkpoints + 1) return "End";
            if (target == checkpoints) return "New checkpoint " + (checkpoints + 1);
            return "Checkpoint " + (target + 1);
        }

        public static string GridName(float size)
        {
            return size <= 0f ? "off" : size.ToString("0.#", CultureInfo.InvariantCulture) + " m";
        }

        /// The one status line: "Start  |  Grid 1 m  |  Turn 15 deg".
        public static string Status(int target, int checkpoints, float grid, float yaw)
        {
            return TargetName(target, checkpoints) + "  |  Grid " + GridName(grid) + "  |  Turn " +
                   Math.Round(yaw).ToString(CultureInfo.InvariantCulture) + " deg";
        }
    }
}
