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

        /// -1 when `query` does not match `label`; an empty query matches everything (0).
        public static int Score(string query, string label)
        {
            if (string.IsNullOrEmpty(query)) return 0;
            if (string.IsNullOrEmpty(label)) return -1;
            int li = 0, score = 0, last = -1;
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
