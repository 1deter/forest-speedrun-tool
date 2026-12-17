using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Edit HUD's item search (T-0752; mock docs/mocks/T-0712-lists.html,
    // Values > +): the typed letters must appear in an item's name in
    // order, case ignored, anywhere in the game's item list. The matched
    // letters are drawn yellow, the list is ranked: a name that starts
    // with the letters, then one with them contiguous at a word start,
    // then contiguous inside a word, then letters spread over the name
    // (fewer jumps first); a shorter name before a longer; then A-Z.
    // Spread letters are listed only while no name holds them together
    // (T-0863). The names searched are runner words (Data/ItemWords).
    // Spaces typed are ignored. Pure; nothing allocates once the lists
    // have grown (the search runs when the text changes, not per frame).
    // ------------------------------------------------------------------
    public static class ItemSearch
    {
        /// The most matches kept (the list shows a window of them).
        public const int MaxResults = 40;

        /// Whether the query's letters appear in `name` in order; `at`
        /// (cleared first, may be null) gets the matched letters' positions.
        /// A contiguous run is preferred over scattered letters, one at a
        /// word start over one inside a word.
        public static bool Match(string query, string name, List<int> at)
        {
            if (at != null) at.Clear();
            if (name == null) return false;
            int q = Letters(query);
            if (q == 0) return true;

            int run = BestRun(query, q, name);
            if (run >= 0)
            {
                if (at != null) FillRun(query, name, run, at);
                return true;
            }
            // Scattered: each letter at its first place after the one before.
            int li = 0;
            int mark = at == null ? 0 : at.Count;
            for (int qi = 0; qi < query.Length; qi++)
            {
                if (query[qi] == ' ') continue;
                char c = char.ToLowerInvariant(query[qi]);
                while (li < name.Length && char.ToLowerInvariant(name[li]) != c) li++;
                if (li >= name.Length) { if (at != null) at.Clear(); return false; }
                if (at != null) at.Add(li);
                li++;
            }
            return true;
        }

        /// Where a contiguous run of the query (spaces left out) starts in the
        /// name, a word start preferred; -1 when there is none.
        private static int BestRun(string query, int q, string name)
        {
            int first = -1;
            for (int s = 0; s + q <= name.Length; s++)
            {
                if (!RunAt(query, name, s)) continue;
                if (IsWordStart(name, s)) return s;
                if (first < 0) first = s;
            }
            return first;
        }

        // The query's letters (spaces skipped) are the name's from `s`, no gap.
        private static bool RunAt(string query, string name, int s)
        {
            int ni = s;
            for (int qi = 0; qi < query.Length; qi++)
            {
                if (query[qi] == ' ') continue;
                if (ni >= name.Length || char.ToLowerInvariant(name[ni]) != char.ToLowerInvariant(query[qi])) return false;
                ni++;
            }
            return true;
        }

        private static void FillRun(string query, string name, int s, List<int> at)
        {
            int n = Letters(query);
            for (int i = 0; i < n; i++) at.Add(s + i);
        }

        private static int Letters(string query)
        {
            if (string.IsNullOrEmpty(query)) return 0;
            int n = 0;
            for (int i = 0; i < query.Length; i++) if (query[i] != ' ') n++;
            return n;
        }

        private static bool IsWordStart(string name, int i)
        {
            return i == 0 || !char.IsLetterOrDigit(name[i - 1]) || (char.IsUpper(name[i]) && char.IsLower(name[i - 1]));
        }

        /// A rank for a name that matched (lower is better); -1 when it does not.
        /// A result's name as capitals for the list (the mock's row.m, T-0912), the same length as `label`
        /// so the matched places still line up; `label` itself when a letter would change the length.
        public static string Caps(string label)
        {
            if (string.IsNullOrEmpty(label)) return label ?? "";
            string up = label.ToUpperInvariant();
            return up.Length == label.Length ? up : label;
        }

        public static int Rank(string query, string name)
        {
            if (name == null) return -1;
            int q = Letters(query);
            if (q == 0) return 0;
            int run = BestRun(query, q, name);
            int cls, jumps = 0;
            if (run >= 0) cls = run == 0 ? 0 : IsWordStart(name, run) ? 1 : 2;
            else
            {
                if (!Match(query, name, Scratch)) return -1;
                cls = 3;
                for (int i = 1; i < Scratch.Count; i++) if (Scratch[i] != Scratch[i - 1] + 1) jumps++;
            }
            return cls * 10000 + jumps * 100 + Math.Min(name.Length, 99);
        }

        [ThreadStatic] private static List<int> _scratch;
        private static List<int> Scratch { get { return _scratch ?? (_scratch = new List<int>()); } }

        /// Fills `into` with the indices into `labels` of the names the query
        /// matches, best first (at most MaxResults), leaving out a label
        /// that is in `exclude` (case ignored; may be null).
        public static void Find(string query, IList<string> labels, IList<string> exclude, List<int> into)
        {
            into.Clear();
            if (labels == null) return;
            List<int> ranks = new List<int>();
            for (int i = 0; i < labels.Count; i++)
            {
                string name = labels[i];
                if (name == null || Has(exclude, name)) continue;
                int r = Rank(query, name);
                if (r < 0) continue;
                // Insert in order (rank, then A-Z); an equal one goes after.
                int at = into.Count;
                while (at > 0 && Before(r, name, ranks[at - 1], labels[into[at - 1]])) at--;
                if (at >= MaxResults) continue;
                into.Insert(at, i);
                ranks.Insert(at, r);
                if (into.Count > MaxResults) { into.RemoveAt(MaxResults); ranks.RemoveAt(MaxResults); }
            }
            // T-0863: once a name holds the letters together, the names that only hold
            // them spread out go ('mod': MODERN AXE, not Marigold or Camcorder).
            if (ranks.Count > 0 && ranks[0] < Spread)
            {
                int keep = 0;
                while (keep < ranks.Count && ranks[keep] < Spread) keep++;
                into.RemoveRange(keep, into.Count - keep);
            }
        }

        // Rank's class 3 (letters spread over the name) starts here.
        private const int Spread = 30000;

        private static bool Before(int ra, string a, int rb, string b)
        {
            if (ra != rb) return ra < rb;
            return string.Compare(a, b, StringComparison.OrdinalIgnoreCase) < 0;
        }

        private static bool Has(IList<string> list, string name)
        {
            if (list == null) return false;
            for (int i = 0; i < list.Count; i++)
                if (string.Equals(list[i], name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
    }
}
