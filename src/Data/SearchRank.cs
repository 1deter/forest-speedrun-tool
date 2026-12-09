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
    }
}
