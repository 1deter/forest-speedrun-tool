using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The Practice tab's ONLINE page, the pure parts (T-0762 stage 3; mock
    // docs/mocks/T-0712-practice.html rev 9, `online`): which word the
    // spot's action carries, the list's order, and the best splits shown
    // beside a spot's top times. Pure: linked into the tests.
    // ------------------------------------------------------------------
    public static class OnlineSpots
    {
        /// DOWNLOAD is offered: no copy of the shared spot is here (`added`: a read-only one in website.txt)
        /// and it is not in the runner's own list now (`mine`). What is here follows by itself, both ways:
        /// a copy takes the website's changes (T-0983), the runner's own spot sends its own (T-1321).
        public static bool CanDownload(bool added, bool mine)
        {
            return !added && !mine;
        }

        /// ENTER on the ONLINE page takes the picked spot's action (the bottom line's ENTER cap): only
        /// when it is the Return / Enter key, no confirm box is open and no field has the keys.
        public static bool EnterTakesAction(bool onlinePage, bool isEnterKey, bool confirmOpen, bool typing)
        {
            return onlinePage && isEnterKey && !confirmOpen && !typing;
        }

        /// A DOWNLOAD of `fetched` ended: its copy becomes the pick when that shared spot
        /// is still the one picked on ONLINE (T-0833).
        public static bool FollowsCopy(string fetched, string picked)
        {
            return fetched != null && picked != null && string.Equals(fetched, picked, System.StringComparison.OrdinalIgnoreCase);
        }

        /// A picked spot that is a downloaded copy needs ONLINE opened on it: LOCAL shows, or
        /// another shared spot is the one picked there (T-2870).
        public static bool OpensFor(bool copy, bool online, string picked, string id)
        {
            return copy && (!online || !FollowsCopy(id, picked));
        }

        /// The shared spots by name (case ignored), the site's order kept for equal names: indices into `names`.
        public static void ByName(IList<string> names, List<int> into)
        {
            into.Clear();
            for (int i = 0; i < names.Count; i++) into.Add(i);
            // insertion sort: a few hundred spots at most, and no comparer allocation
            for (int i = 1; i < into.Count; i++)
            {
                int v = into[i];
                int j = i - 1;
                while (j >= 0 && string.Compare(names[into[j]], names[v], StringComparison.OrdinalIgnoreCase) > 0) { into[j + 1] = into[j]; j--; }
                into[j + 1] = v;
            }
        }

        /// A name each to type (T-2195): the spot's, with its id behind it when another has the same or it has none.
        public static List<string> Named(IList<string> names, IList<string> ids)
        {
            Dictionary<string, int> count = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < names.Count; i++)
            {
                int n;
                count.TryGetValue((names[i] ?? "").Trim(), out n);
                count[(names[i] ?? "").Trim()] = n + 1;
            }
            List<string> l = new List<string>(names.Count);
            for (int i = 0; i < names.Count; i++)
            {
                string name = (names[i] ?? "").Trim();
                l.Add(name.Length == 0 ? ids[i] : count[name] > 1 ? name + " " + ids[i] : name);
            }
            return l;
        }

        /// The best splits of a spot: the fastest runner's cumulative times, one per row (the last is the
        /// end). NaN where the board has none (a run saved before split times were, or another row count).
        public static float[] TopSplits(IList<BoardEntry> board, int rows)
        {
            float[] best = new float[Math.Max(0, rows)];
            for (int i = 0; i < best.Length; i++) best[i] = float.NaN;
            if (board == null || board.Count == 0 || rows <= 0) return best;
            BoardEntry top = board[0];
            for (int i = 1; i < board.Count; i++) if (board[i].Duration < top.Duration) top = board[i];
            for (int r = 0; r < rows; r++)
            {
                if (r == rows - 1) best[r] = top.Duration;
                else if (top.Splits.Length == rows && !float.IsInfinity(top.Splits[r])) best[r] = top.Splits[r];
            }
            return best;
        }

        /// The board's rows fastest first, one per runner: the site hands each runner's best, but a list
        /// out of order is put right here. `into` holds indices into `board`.
        public static void Ranked(IList<BoardEntry> board, List<int> into)
        {
            into.Clear();
            if (board == null) return;
            for (int i = 0; i < board.Count; i++) into.Add(i);
            for (int i = 1; i < into.Count; i++)
            {
                int v = into[i];
                int j = i - 1;
                while (j >= 0 && board[into[j]].Duration > board[v].Duration) { into[j + 1] = into[j]; j--; }
                into[j + 1] = v;
            }
        }
    }
}
