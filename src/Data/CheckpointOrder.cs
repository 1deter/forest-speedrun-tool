using System.Collections.Generic;

namespace ForestOverlay.Data
{
    /// Reordering a spot's checkpoints (the Practice tab's EDIT frame, T-0762 stage 2): the triggers,
    /// their split names and their hidden marks move together. The names and marks lists may be
    /// shorter than the checkpoints (a spot saved with none); they are padded first.
    public static class CheckpointOrder
    {
        /// Swaps checkpoints `i` and `j`. False (nothing changes) when either is outside the list.
        public static bool Swap(List<Trigger> checkpoints, List<string> names, List<bool> hidden, int i, int j)
        {
            if (checkpoints == null || i < 0 || j < 0 || i >= checkpoints.Count || j >= checkpoints.Count) return false;
            while (names.Count < checkpoints.Count) names.Add("");
            while (hidden.Count < checkpoints.Count) hidden.Add(false);
            Trigger t = checkpoints[i]; checkpoints[i] = checkpoints[j]; checkpoints[j] = t;
            string n = names[i]; names[i] = names[j]; names[j] = n;
            bool h = hidden[i]; hidden[i] = hidden[j]; hidden[j] = h;
            return true;
        }
    }
}
