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

        /// The mouse wheel (T-0577): the view moves `delta` rows (clamped to
        /// the list) and the selection is pulled inside it, so Enter still
        /// acts on a row the runner sees.
        public static void Scroll(ref int first, ref int selected, int delta, int rows, int count)
        {
            if (rows <= 0 || count <= rows) { first = 0; return; }
            int max = count - rows;
            first += delta;
            if (first < 0) first = 0; else if (first > max) first = max;
            if (selected < first) selected = first;
            else if (selected > first + rows - 1) selected = first + rows - 1;
        }

        /// The rows a list `rows` high draws as matches: one less when the
        /// last row says how many are below (T-0577).
        public static int MatchRows(int rows, int count)
        {
            return count > rows && rows > 1 ? rows - 1 : rows;
        }

        /// Whether the `/` key opens the search menu (T-0576): not while
        /// the search is open, and not while a text box really has the keys.
        /// A keyboard control id left over from a closed window is no box.
        public static bool SlashOpens(bool searching, bool windowOpen, bool boxFocused)
        {
            if (searching) return false;
            return !(windowOpen && boxFocused);
        }

        /// What an Esc the search reads itself does (T-1570). `pausePath`: in the pause menu the game's own
        /// Esc read acts, not this one. `spent`: the same press did something already. `boxFocused`: the box
        /// or the help has the keys, and goes first.
        public static PauseBackStep Esc(bool pausePath, bool spent, bool boxFocused)
        {
            if (pausePath || spent) return PauseBackStep.Pass;
            return boxFocused ? PauseBackStep.LeaveTextBox : PauseBackStep.CloseOverlay;
        }
    }
}
