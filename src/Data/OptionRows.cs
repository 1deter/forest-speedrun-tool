using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The pure part of the game's option menus as dropdowns (T-0588,
    // docs/mocks/T-0588.html rev 3): which setting flips on one click, the
    // list's rows, which row a point is on. Game/OptionMenus reads the
    // game; this answers.
    // ------------------------------------------------------------------
    public static class OptionRows
    {
        /// A setting with two choices flips on one click; more open a list.
        public static bool IsFlip(int count) { return count == 2; }

        /// The other choice of a two-choice setting; a value not in the list goes to the first.
        public static int Flipped(int index, int count)
        {
            if (count < 1) return -1;
            if (index < 0 || index >= count) return 0;
            return count == 2 ? 1 - index : index;
        }

        /// The game's choices as the dropdown's rows, in the game's own order.
        public static DropdownItem[] Items(IList<string> choices)
        {
            if (choices == null) return new DropdownItem[0];
            DropdownItem[] items = new DropdownItem[choices.Count];
            for (int i = 0; i < items.Length; i++) items[i] = DropdownItem.Option(choices[i] ?? "");
            return items;
        }

        /// The row whose box holds (px, py), -1 for none; boxes are x / y / w / h, rows not
        /// shown are skipped. The first match wins.
        public static int RowAt(float[] x, float[] y, float[] w, float[] h, bool[] shown, int n, float px, float py)
        {
            for (int i = 0; i < n; i++)
                if (shown[i] && px >= x[i] && px < x[i] + w[i] && py >= y[i] && py < y[i] + h[i]) return i;
            return -1;
        }

        /// A row's name for the log: "Option - Vsync" -> "Vsync".
        public static string Name(string objectName)
        {
            if (string.IsNullOrEmpty(objectName)) return "?";
            const string Prefix = "Option - ";
            return objectName.StartsWith(Prefix) ? objectName.Substring(Prefix.Length) : objectName;
        }
    }
}
