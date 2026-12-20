namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The search menu's matcher (T-0482, mode 3: a key such as /, type a
    // few letters, Enter acts). The query's letters must appear in the
    // label in order (case ignored); a lower score is a better match:
    // a prefix beats a word start beats letters spread over the label.
    // Pure; the menu's UI is not built yet.
    // ------------------------------------------------------------------
    public static class FuzzyFind
    {
        /// Letters skipped between two matched letters inside a word, at most.
        public const int MaxGap = 3;

        /// -1 when `query` does not match `label`; an empty query matches everything (0). Every
        /// place the query's first letter appears is tried and the best score kept (T-0958): taken
        /// greedily from the first one only, "god" met the g of "settings GAME PLAYER God mode",
        /// found no o close by and missed the row.
        public static int Score(string query, string label)
        {
            if (string.IsNullOrEmpty(query)) return 0;
            if (string.IsNullOrEmpty(label)) return -1;
            int qi0 = 0;
            while (qi0 < query.Length && query[qi0] == ' ') qi0++;
            if (qi0 == query.Length) return 0;
            char first = char.ToLowerInvariant(query[qi0]);
            int best = -1;
            for (int start = 0; start < label.Length; start++)
            {
                if (char.ToLowerInvariant(label[start]) != first) continue;
                int s = ScoreFrom(query, label, start);
                if (s >= 0 && (best < 0 || s < best)) best = s;
                if (best == 0) break;
            }
            return best;
        }

        // The greedy match with the query's first letter at `start`.
        private static int ScoreFrom(string query, string label, int start)
        {
            int li = start, score = 0, last = -1;
            for (int qi = 0; qi < query.Length; qi++)
            {
                char q = char.ToLowerInvariant(query[qi]);
                if (q == ' ') continue;
                bool found = false;
                for (; li < label.Length; li++)
                {
                    if (char.ToLowerInvariant(label[li]) != q) continue;
                    bool wordStart = li == 0 || !char.IsLetterOrDigit(label[li - 1]);
                    if (last >= 0 && li != last + 1)
                    {
                        // A jump to a word start is fine; a scattered hit with a
                        // big gap is not a match at all (T-0482).
                        if (!wordStart && li - last - 1 > MaxGap) return -1;
                        score += wordStart ? 2 : 5;
                    }
                    else if (last < 0) score += li == 0 ? 0 : (wordStart ? 1 : 4);
                    last = li;
                    li++;
                    found = true;
                    break;
                }
                if (!found) return -1;
            }
            return score;
        }
    }
}
