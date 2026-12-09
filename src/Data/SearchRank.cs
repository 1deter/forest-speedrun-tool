using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // The search menu's ranking (T-0482): every label that FuzzyFind
    // matches, best first (ties keep the list's order), at most `max`.
    public static class SearchRank
    {
        public static void Rank(IList<string> labels, string query, List<int> result, int max)
        {
            result.Clear();
            List<int> scores = new List<int>();
            for (int i = 0; i < labels.Count; i++)
            {
                int s = FuzzyFind.Score(query, labels[i]);
                if (s < 0) continue;
                int at = result.Count;
                while (at > 0 && scores[at - 1] > s) at--;   // stable insertion
                result.Insert(at, i);
                scores.Insert(at, s);
            }
            if (result.Count > max) result.RemoveRange(max, result.Count - max);
        }

        /// The selection moved by `delta`, kept inside `count` rows.
        public static int Move(int selected, int delta, int count)
        {
            if (count <= 0) return 0;
            int n = selected + delta;
            return n < 0 ? 0 : (n >= count ? count - 1 : n);
        }

        /// The first row to draw so `selected` is on screen: `first` kept
        /// when the selection is already inside the `rows` shown (T-0577).
        public static int FirstRow(int first, int selected, int rows, int count)
        {
            if (rows <= 0 || count <= rows) return 0;
            if (selected < first) first = selected;
            else if (selected >= first + rows) first = selected - rows + 1;
            int max = count - rows;
            return first < 0 ? 0 : (first > max ? max : first);
        }

        /// Whether the `/` key opens the search menu (T-0576): not while
        /// the search is open, and not while a text box really has the keys.
        /// A keyboard control id left over from a closed window is no box.
        public static bool SlashOpens(bool searching, bool windowOpen, bool boxFocused)
        {
            if (searching) return false;
            return !(windowOpen && boxFocused);
        }
    }
}
