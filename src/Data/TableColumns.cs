using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // One spacing rule for every table of rows in the menu (author,
    // 2026-12-13, T-0594; decisions.md *One spacing rule for table
    // columns*): a column of numbers or short facts is as wide as its
    // longest text, heading included, plus one preset gap at its right -
    // the last column too, so nothing touches the right edge and every gap
    // between columns is equal. Those columns sit rightmost, the name
    // column leftmost takes the rest. The caller measures the texts (a
    // GUIStyle.CalcSize per table); this is the arithmetic. Pure.
    // ------------------------------------------------------------------
    public static class TableColumns
    {
        /// The preset gap at the right of every measured column (menu units).
        public const float Gap = 28f;

        /// A measured column's width: its longest text + the gap.
        public static float Column(float longestText) { return Math.Max(0f, longestText) + Gap; }

        /// The widest of `texts` (a column's cells and its heading).
        public static float Longest(float[] texts)
        {
            float m = 0f;
            if (texts != null) for (int i = 0; i < texts.Length; i++) if (texts[i] > m) m = texts[i];
            return m;
        }

        /// The name column's width: what the measured columns leave of `total`,
        /// never under `minName`. `columns` are the measured columns' widths (gap included).
        public static float NameWidth(float total, float[] columns, float minName)
        {
            float sum = 0f;
            if (columns != null) for (int i = 0; i < columns.Length; i++) sum += columns[i];
            return Math.Max(minName, total - sum);
        }

        /// A column whose texts may be longer than the page allows (a co-op team's names):
        /// its longest text, but no wider than what `others` (gaps included) and the name
        /// column's own longest text (`names`) leave of `total`; never under `heading`.
        /// Its texts are then cut with Cut.
        public static float CappedColumn(float longestText, float heading, float total, float others, float names)
        {
            float room = total - others - names - Gap;
            return Column(Math.Max(heading, Math.Min(longestText, room)));
        }

        /// `text` cut to a column's width less its gap. Half a unit of slack: (w + Gap) - Gap
        /// can come out just under w, which would cut the longest text that fits.
        public static string Cut(string text, float column, Func<string, float> width)
        {
            return TextCut.Ellipsis(text, column - Gap + 0.5f, width);
        }

        /// The left edge of measured column `i`, given the name column's width.
        public static float EdgeOf(float nameWidth, float[] columns, int i)
        {
            float x = nameWidth;
            for (int k = 0; k < i && k < columns.Length; k++) x += columns[k];
            return x;
        }
    }
}
