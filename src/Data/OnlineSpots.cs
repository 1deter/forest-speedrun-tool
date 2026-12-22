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
    public enum OnlineAction
    {
        /// The spot is not here yet: ENTER DOWNLOAD.
        Download,
        /// A read-only copy is here (or the runner's own spot has a website copy): ENTER UPDATE.
        Update,
        /// The id is in the runner's own list and is not theirs on the site: nothing to take.
        None,
    }

    public static class OnlineSpots
    {
        /// What ENTER does on a shared spot. `added`: a read-only copy is in website.txt; `mine`: the id is
        /// in the runner's own list now (not as it was when the site's list was read); `owner`: the site's
        /// spot is the runner's own. With no local copy of either kind it is DOWNLOAD, the owner's too.
        public static OnlineAction ActionFor(bool added, bool mine, bool owner)
        {
            if (mine) return owner ? OnlineAction.Update : OnlineAction.None;
            return added ? OnlineAction.Update : OnlineAction.Download;
        }

        /// A downloaded copy follows the website by itself (T-0983): no button for its UPDATE. The runner's
        /// own spot (`mine`) still asks in the confirm box, so its UPDATE stays a click.
        public static bool UpdatesItself(OnlineAction action, bool mine)
        {
            return action == OnlineAction.Update && !mine;
        }

        /// ENTER on the ONLINE page takes the picked spot's action (the bottom line's ENTER cap): only
        /// when it is the Return / Enter key, no confirm box is open and no field has the keys.
        public static bool EnterTakesAction(bool onlinePage, bool isEnterKey, bool confirmOpen, bool typing)
        {
            return onlinePage && isEnterKey && !confirmOpen && !typing;
        }

        /// A DOWNLOAD / UPDATE of `fetched` ended: its copy becomes the pick when that shared spot
        /// is still the one picked on ONLINE (T-0833; an update replaces the copy, so the old pick is stale).
        public static bool FollowsCopy(string fetched, string picked)
        {
            return fetched != null && picked != null && string.Equals(fetched, picked, System.StringComparison.OrdinalIgnoreCase);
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
