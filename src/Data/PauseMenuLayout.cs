using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Where the FOREST OVERLAY entry goes in the game's pause list
    // (T-0482; docs/game-notes.md *How the pause menu is built* > Live).
    //
    // The entry sits one row (52 units) under OPTIONS; every entry lower
    // than OPTIONS moves down one row, except the bottom one (EXIT TO
    // WINDOWS keeps its place, far below). Pure: the names and local ys
    // come in, the new ys go out; Game/PauseMenuEntry applies them.
    // ------------------------------------------------------------------
    public static class PauseMenuLayout
    {
        public const float Row = 52f;
        public const string Options = "Button - Options";
        public const string Bottom = "Button - Exit To Windows";
        public const string EntryName = "Button - ForestOverlay";

        /// The plan for a menu. `names` / `ys` are the list's entries (the
        /// ones switched on). `newYs` gets one y per entry (unchanged ones
        /// as they were); `entryY` is the new entry's. Returns the number
        /// of entries moved, or -1 when nothing is to be done: the entry is
        /// already there, or OPTIONS is not (`why` says which).
        public static int Plan(IList<string> names, IList<float> ys, out float entryY, IList<float> newYs, out string why)
        {
            entryY = 0f;
            why = null;
            newYs.Clear();
            int options = -1;
            for (int i = 0; i < names.Count; i++)
            {
                newYs.Add(ys[i]);
                if (names[i] == EntryName) { why = "already there"; return -1; }
                if (names[i] == Options) options = i;
            }
            if (options < 0) { why = Options + " not found"; return -1; }
            float oy = ys[options];
            entryY = oy - Row;
            int moved = 0;
            for (int i = 0; i < names.Count; i++)
            {
                if (names[i] == Bottom || !(ys[i] < oy)) continue;
                newYs[i] = ys[i] - Row;
                moved++;
            }
            return moved;
        }

        /// The entry's collider: wide enough for the printed word (the
        /// game's is a fixed 300 units, which misses the end of a long
        /// word). Returns the width; the centre is half of it.
        public static float ColliderWidth(float printedWidth)
        {
            float w = printedWidth + 8f;
            return w > 300f ? w : 300f;
        }
    }
}
