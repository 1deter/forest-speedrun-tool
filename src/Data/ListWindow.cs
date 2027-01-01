using System;

namespace ForestOverlay.Data
{
    /// The scroll of an in-place list (T-0775, for T-0774's list form: a row opens into its
    /// choices in place): at most MaxRows rows shown, whole rows only, the wheel one row, the
    /// lit row kept in view, a group's header (rows that cannot be picked) held in the first
    /// slot while its group is in view. The bar is Core/FlatBar.Paint with First / Shown;
    /// Core/Dropdown reads its press and drag.
    /// Pure; no allocation (the caller's header flags are read, never copied).
    public sealed class ListWindow
    {
        /// The most rows an in-place list shows (ui-pass round 7: a caret line first past six choices; 8 rows).
        public const int MaxRows = 8;

        /// The row in the first slot (before a stuck header takes it).
        public int First;

        public static int Shown(int count) { return Math.Max(0, Math.Min(count, MaxRows)); }
        public static bool Scrolls(int count) { return count > MaxRows; }

        public void Clamp(int count) { First = RowScroll.Clamp(First, count, Shown(count)); }

        /// The wheel: one row per notch; true when the list moved.
        public bool Wheel(float deltaY, int count)
        {
            int was = RowScroll.Clamp(First, count, Shown(count));
            First = RowScroll.Wheel(was, deltaY, count, Shown(count));
            return First != was;
        }

        /// Keeps a row (the lit one) wholly in view: the list moves the least it can.
        public void Reveal(int row, int count, bool[] header)
        {
            Clamp(count);
            if (row < 0 || row >= count || IsShown(row, count, header)) return;
            int max = RowScroll.MaxFirst(count, Shown(count));
            if (row < First) { First = row; while (First > 0 && !IsShown(row, count, header)) First--; }
            else while (First < max && !IsShown(row, count, header)) First++;
        }

        /// Whether a row is drawn (in a slot, not under the stuck header).
        public bool IsShown(int row, int count, bool[] header)
        {
            int shown = Shown(count);
            for (int k = 0; k < shown; k++) if (RowAt(k, count, header) == row) return true;
            return false;
        }

        /// The header held in the first slot: the group of the first row began above it; -1 when none.
        public int StuckHeader(int count, bool[] header)
        {
            if (header == null || !Scrolls(count)) return -1;
            int f = RowScroll.Clamp(First, count, Shown(count));
            if (f <= 0 || f >= count || f >= header.Length || header[f]) return -1;
            for (int h = f - 1; h >= 0; h--) if (h < header.Length && header[h]) return h;
            return -1;
        }

        /// The row drawn in slot k (0..Shown-1): the stuck header in slot 0, else First + k; -1 past the end.
        public int RowAt(int slot, int count, bool[] header)
        {
            int shown = Shown(count);
            if (slot < 0 || slot >= shown) return -1;
            int stuck = StuckHeader(count, header);
            if (slot == 0 && stuck >= 0) return stuck;
            int f = RowScroll.Clamp(First, count, shown);
            int i = f + slot;
            return i < count ? i : -1;
        }
    }
}
