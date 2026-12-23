using System;
using System.Text;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The filter line of an open dropdown (T-0512; docs/mocks/T-0512.html
    // rev 2, decisions.md *Filter dropdowns*): a list with more than 6
    // choices has a filter line under the pick; the runner types and the
    // list narrows to the choices that have the typed letters in order,
    // anywhere in them, spaces ignored, case ignored. Only the shown words
    // match (the item's Text, never a hidden name). While letters are typed
    // the list is one flat list, best match first (ties keep the list's
    // order), each choice's group in grey at its right. Pure; the drawing
    // and the keys are Core/Dropdown.
    // ------------------------------------------------------------------
    public static class DropdownFilter
    {
        /// A list with this many choices or fewer has no filter line.
        public const int ShortList = 6;

        /// The filter line takes at most this many letters.
        public const int MaxQuery = 40;

        /// Returned by Score for "no match".
        public const int NoMatch = int.MinValue;

        // The score, in hundredths (the mock's weights): every matched letter
        // 100, +300 on a word start, +200 right after the last matched letter;
        // each skipped letter between two matches costs 2, and the first
        // match costs 1 per letter before it.
        private const int Letter = 100, WordStart = 300, Adjacent = 200, GapCost = 2, LeadCost = 1;

        /// True when the list has more than ShortList choices (headings do not count).
        public static bool HasFilter(DropdownItem[] items)
        {
            if (items == null) return false;
            int n = 0;
            for (int i = 0; i < items.Length; i++)
                if (!items[i].Header && ++n > ShortList) return true;
            return false;
        }

        /// The letters that count in a query: spaces dropped, lower case.
        public static string Letters(string query)
        {
            if (string.IsNullOrEmpty(query)) return "";
            StringBuilder sb = null;
            for (int i = 0; i < query.Length; i++)
            {
                char c = query[i];
                if (char.IsWhiteSpace(c) || c != char.ToLowerInvariant(c))
                {
                    if (sb == null) sb = new StringBuilder(query.Length).Append(query, 0, i);
                    if (!char.IsWhiteSpace(c)) sb.Append(char.ToLowerInvariant(c));
                }
                else if (sb != null) sb.Append(c);
            }
            return sb == null ? query : sb.ToString();
        }

        /// A word starts at the text's start, after a space or punctuation,
        /// and where digits follow a letter ("CAVE10").
        public static bool IsWordStart(string text, int j)
        {
            if (j <= 0) return true;
            char p = text[j - 1], c = text[j];
            if (char.IsWhiteSpace(p)) return true;
            if (!char.IsLetterOrDigit(p)) return true;
            return char.IsDigit(c) && !char.IsDigit(p);
        }

        /// Whether `letters` (from Letters) sit together in `text`, one after
        /// another, spaces in the text skipped ("modax" in "MODERN AXE"); case ignored.
        public static bool Together(string text, string letters)
        {
            int m = letters == null ? 0 : letters.Length;
            if (m == 0) return true;
            if (string.IsNullOrEmpty(text)) return false;
            for (int s = 0; s < text.Length; s++)
            {
                if (char.IsWhiteSpace(text[s])) continue;
                int j = s, k = 0;
                while (j < text.Length && k < m)
                {
                    if (char.IsWhiteSpace(text[j])) { j++; continue; }
                    if (char.ToLowerInvariant(text[j]) != letters[k]) break;
                    j++;
                    k++;
                }
                if (k == m) return true;
            }
            return false;
        }

        // Scratch for Score: the best score ending with letter i on text j, and where letter i-1 sat.
        private static int[] _dp = new int[0], _bk = new int[0];

        /// How well `letters` (from Letters) match `text`: NoMatch when they
        /// are not all in it in order; higher is better. `pos` (may be null,
        /// else at least letters.Length long) gets where each letter matched
        /// in the best alignment. An empty query matches everything with 0.
        public static int Score(string text, string letters, int[] pos)
        {
            int m = letters == null ? 0 : letters.Length;
            if (m == 0) return 0;
            if (string.IsNullOrEmpty(text) || text.Length < m) return NoMatch;
            int n = text.Length;
            if (_dp.Length < m * n) { _dp = new int[m * n]; _bk = new int[m * n]; }

            for (int i = 0; i < m; i++)
            {
                char q = letters[i];
                int row = i * n, prev = (i - 1) * n;
                // The best of dp[i-1][k] + GapCost * k over k <= j - 2 (the gap's cost is then
                // GapCost * (j - 1) less it), carried along j so the whole pass is O(n).
                int runBest = NoMatch, runAt = -1;
                for (int j = 0; j < n; j++)
                {
                    if (i > 0 && j >= 2)
                    {
                        int k = j - 2, v = _dp[prev + k];
                        if (v != NoMatch && (runAt < 0 || v + GapCost * k > runBest)) { runBest = v + GapCost * k; runAt = k; }
                    }
                    _dp[row + j] = NoMatch;
                    _bk[row + j] = -1;
                    if (char.ToLowerInvariant(text[j]) != q) continue;
                    int bonus = Letter + (IsWordStart(text, j) ? WordStart : 0);
                    if (i == 0) { _dp[row + j] = bonus - LeadCost * j; continue; }
                    int best = NoMatch, from = -1;
                    if (runAt >= 0) { best = runBest - GapCost * (j - 1); from = runAt; }
                    if (j >= 1 && _dp[prev + j - 1] != NoMatch)
                    {
                        int adj = _dp[prev + j - 1] + Adjacent;
                        if (from < 0 || adj >= best) { best = adj; from = j - 1; }
                    }
                    if (from >= 0) { _dp[row + j] = best + bonus; _bk[row + j] = from; }
                }
            }

            int last = (m - 1) * n, score = NoMatch, at = -1;
            for (int j = 0; j < n; j++)
                if (_dp[last + j] != NoMatch && (at < 0 || _dp[last + j] > score)) { score = _dp[last + j]; at = j; }
            if (at < 0) return NoMatch;
            if (pos != null)
                for (int i = m - 1, j = at; i >= 0; i--) { pos[i] = j; j = _bk[i * n + j]; }
            return score;
        }

        /// The open list's rows (item indexes) under the pick: with no letters,
        /// the list's own order with its headings (DropdownMath.OverRows); with
        /// letters, only the choices that match, best first, no headings. The
        /// pick is never listed (it sits on top). `scores` is scratch, as long as `rows`.
        public static int Rows(DropdownItem[] items, int selected, string letters, int[] rows, int[] scores)
        {
            if (string.IsNullOrEmpty(letters)) return DropdownMath.OverRows(items, selected, rows);
            int n = 0;
            for (int i = 0; i < items.Length && n < rows.Length; i++)
            {
                if (items[i].Header || i == selected) continue;
                int s = Score(items[i].Text, letters, null);
                if (s == NoMatch) continue;
                // insertion: after every row that scored as well (ties keep the list's order)
                int at = n;
                while (at > 0 && scores[at - 1] < s) { rows[at] = rows[at - 1]; scores[at] = scores[at - 1]; at--; }
                rows[at] = i;
                scores[at] = s;
                n++;
            }
            return n;
        }

        /// The heading an option sits under ("" for none): its group, shown in
        /// grey at its right while letters are typed.
        public static string GroupOf(DropdownItem[] items, int index)
        {
            for (int i = Math.Min(index, items.Length - 1); i >= 0; i--)
                if (items[i].Header) return items[i].Text;
            return "";
        }

        /// The first row that is a choice (not a heading), -1 if none.
        public static int FirstChoice(DropdownItem[] items, int[] rows, int n)
        {
            for (int k = 0; k < n; k++) if (!items[rows[k]].Header) return k;
            return -1;
        }

        /// The lit row after an arrow key: the next choice up (dir < 0) or down,
        /// headings skipped; stays put at either end.
        public static int Step(DropdownItem[] items, int[] rows, int n, int cursor, int dir)
        {
            if (n <= 0) return -1;
            if (cursor < 0 || cursor >= n) return FirstChoice(items, rows, n);
            for (int k = cursor + (dir < 0 ? -1 : 1); k >= 0 && k < n; k += dir < 0 ? -1 : 1)
                if (!items[rows[k]].Header) return k;
            return cursor;
        }

        /// The first row to show so the row `cursor` is in view, `shown` rows at a time.
        public static int Reveal(int first, int cursor, int shown, int n)
        {
            if (cursor < 0 || shown <= 0) return first;
            if (cursor < first) first = cursor;
            else if (cursor >= first + shown) first = cursor - shown + 1;
            return Math.Max(0, Math.Min(first, Math.Max(0, n - shown)));
        }

        /// `text` with the letters at `pos` lit in `colour` (Unity rich text, e.g.
        /// "#e3c300"); neighbouring letters share one tag.
        public static string Lit(string text, int[] pos, int count, string colour)
        {
            if (string.IsNullOrEmpty(text) || pos == null || count <= 0) return text ?? "";
            StringBuilder sb = new StringBuilder(text.Length + count * 24);
            int k = 0;
            for (int j = 0; j < text.Length; j++)
            {
                bool on = k < count && pos[k] == j;
                if (on && (k == 0 || pos[k - 1] != j - 1)) sb.Append("<color=").Append(colour).Append('>');
                sb.Append(text[j]);
                if (on)
                {
                    k++;
                    if (k >= count || pos[k] != j + 1) sb.Append("</color>");
                }
            }
            return sb.ToString();
        }

        /// A lit row (Lit's text) cut to its first `keep` letters with "..."
        /// after them (T-1146): the cut is found on the plain text (TextCut),
        /// then the markup is kept up to it and a colour left open is closed.
        /// Lit's text holds no '<' of its own (a choice with one is drawn
        /// plain), so every '<' starts a tag.
        public static string CutLit(string lit, int keep)
        {
            if (string.IsNullOrEmpty(lit)) return lit ?? "";
            StringBuilder sb = new StringBuilder(lit.Length + 12);
            int shown = 0;
            bool open = false;
            for (int j = 0; j < lit.Length && shown < keep; j++)
            {
                char c = lit[j];
                if (c == '<')
                {
                    int end = lit.IndexOf('>', j);
                    if (end < 0) break;
                    open = j + 1 < lit.Length && lit[j + 1] != '/';
                    sb.Append(lit, j, end - j + 1);
                    j = end;
                    continue;
                }
                sb.Append(c);
                shown++;
            }
            if (open) sb.Append("</color>");
            return sb.Append("...").ToString();
        }

        /// The query after a typed character: letters, digits, spaces and
        /// punctuation are taken (up to MaxQuery); control characters are not.
        public static string Type(string query, char c)
        {
            query = query ?? "";
            if (c == '\0' || char.IsControl(c) || query.Length >= MaxQuery) return query;
            if (c == ' ' && query.Length == 0) return query;
            return query + c;
        }

        /// The query after Backspace.
        public static string Back(string query)
        {
            return string.IsNullOrEmpty(query) ? "" : query.Substring(0, query.Length - 1);
        }
    }
}
