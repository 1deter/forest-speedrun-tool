using System;
using System.Collections.Generic;
using System.Globalization;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The Practice tab's pure parts (T-0762 stage 1; mock
    // docs/mocks/T-0712-practice.html rev 9): the "Find or create" match,
    // the day bands over a spot's attempts, a spot's best time and the
    // width of the three columns. Pure: linked into the tests.
    // ------------------------------------------------------------------
    public static class SpotFind
    {
        /// The typed letters appear in the spot's name, or its group's, in order (FuzzyFind).
        public static bool Matches(string query, string name, string group)
        {
            if (string.IsNullOrEmpty(query)) return true;
            return FuzzyFind.Score(query, name) >= 0 || FuzzyFind.Score(query, group) >= 0;
        }

        /// ENTER may make a spot: a typed name that no spot already has (case ignored).
        public static bool CanCreate(string query, IList<string> names)
        {
            string q = query == null ? "" : query.Trim();
            if (q.Length == 0) return false;
            for (int i = 0; i < names.Count; i++)
                if (string.Equals(names[i], q, StringComparison.OrdinalIgnoreCase)) return false;
            return true;
        }

        /// The bottom line shows ENTER NEW SPOT HERE: the find line is typing, or lost this very press
        /// to the footer's click (the tab draws before the footer), and ENTER would make a spot.
        public static bool FooterMakesSpot(bool finding, bool pressLatched, bool enterCreates)
        {
            return (finding || pressLatched) && enterCreates;
        }

        /// The latch after one event: it lasts from the press that ended the find through the
        /// release that clicks the footer (a Used MouseDown on the button must not clear it).
        public static bool LatchAfter(bool latched, bool mouseUp)
        {
            return latched && !mouseUp;
        }

        /// ENTER in the find line makes a spot here: a typed name no spot has and nothing listed
        /// matches (`matches` = the spots the letters leave), so ENTER never makes a duplicate or
        /// one when the list already shows what was meant.

        public static bool EnterCreates(string query, int matches, IList<string> names)
        {
            return matches == 0 && CanCreate(query, names);
        }
    }

    public static class OwnRuns
    {
        /// An attempt the Practice tab shows for a spot (TIMES, best time, what CLEAR TIMES removes): the
        /// runner's own, on the spot's current route (a file with no route line counts as current).
        public static bool Shown(Attempt a, string route, Predicate<string> isOwn)
        {
            if (a == null) return false;
            if (a.Route.Length > 0 && a.Route != route) return false;
            return isOwn != null && isOwn(a.RunnerId);
        }
    }

    public static class AttemptDays
    {
        private static readonly string[] Months =
            { "JAN", "FEB", "MAR", "APR", "MAY", "JUN", "JUL", "AUG", "SEP", "OCT", "NOV", "DEC" };

        /// The local day an attempt was recorded; MinValue when its file has no time.
        public static DateTime LocalDay(DateTime recordedUtc)
        {
            if (recordedUtc.Year < 2000) return DateTime.MinValue;
            DateTime u = recordedUtc.Kind == DateTimeKind.Utc ? recordedUtc : DateTime.SpecifyKind(recordedUtc, DateTimeKind.Utc);
            return u.ToLocalTime().Date;
        }

        /// The band over a day's attempts: TODAY, YESTERDAY, "3 OCT", "3 OCT 2025"; "EARLIER" for no time.
        public static string Band(DateTime localDay, DateTime nowLocal)
        {
            if (localDay == DateTime.MinValue) return "EARLIER";
            DateTime today = nowLocal.Date;
            if (localDay == today) return "TODAY";
            if (localDay == today.AddDays(-1)) return "YESTERDAY";
            string s = localDay.Day.ToString(CultureInfo.InvariantCulture) + " " + Months[localDay.Month - 1];
            if (localDay.Year != today.Year) s += " " + localDay.Year.ToString(CultureInfo.InvariantCulture);
            return s;
        }

        /// The attempts newest first (a stable order for equal times): indices into `attempts`.
        public static void NewestFirst(IList<Attempt> attempts, List<int> into)
        {
            into.Clear();
            for (int i = 0; i < attempts.Count; i++) into.Add(i);
            // insertion sort: a spot's attempts are tens, and no closure / comparer allocation
            for (int i = 1; i < into.Count; i++)
            {
                int v = into[i];
                DateTime t = attempts[v].RecordedUtc;
                int j = i - 1;
                while (j >= 0 && attempts[into[j]].RecordedUtc < t) { into[j + 1] = into[j]; j--; }
                into[j + 1] = v;
            }
        }
    }

    public static class SpotBest
    {
        /// The quickest finished attempt's time; NaN with none.
        public static float Best(IList<Attempt> attempts)
        {
            float best = float.NaN;
            for (int i = 0; i < attempts.Count; i++)
            {
                Attempt a = attempts[i];
                if (!a.Completed || a.Duration <= 0f) continue;
                if (float.IsNaN(best) || a.Duration < best) best = a.Duration;
            }
            return best;
        }

        /// The quickest finished attempt recorded before attempt `index` (its RecordedUtc is
        /// earlier); NaN with none. What a time's DELTA is read against.
        public static float BestBefore(IList<Attempt> attempts, int index)
        {
            DateTime at = attempts[index].RecordedUtc;
            float best = float.NaN;
            for (int i = 0; i < attempts.Count; i++)
            {
                Attempt a = attempts[i];
                if (i == index || !a.Completed || a.Duration <= 0f || a.RecordedUtc >= at) continue;
                if (float.IsNaN(best) || a.Duration < best) best = a.Duration;
            }
            return best;
        }

        /// The spot's gold segments, row by row (checkpoints, then the end; NaN where none),
        /// from its checkpoint restarts and unfinished runs alone: what TIMES shows for a spot
        /// with golds and no attempts (T-0844).
        public static float[] Golds(int checkpoints, IList<PracticeSegment> segments, IList<UnfinishedAttempt> unfinished, string route)
        {
            SplitStats st = SplitStats.Build(new Attempt[0], checkpoints);
            if (segments != null && segments.Count > 0) PracticeGolds.Apply(st, segments, route);
            PracticeGolds.ApplyUnfinished(st, unfinished, route);
            return st.BestSegments;
        }

        /// An attempt's time at split row `row` of `rows` (the last row is the end): NaN when it
        /// has none there (recorded before split times were saved, or not reached).
        public static float SplitAt(Attempt a, int row, int rows)
        {
            if (a == null || !a.Completed) return float.NaN;
            if (row == rows - 1) return a.Duration;
            return a.Splits != null && row >= 0 && row < a.Splits.Length ? a.Splits[row] : float.NaN;
        }
    }

    public static class PracticeLayout
    {
        /// The picked spot's pane (the T-0712 practice mock, T-0898): it starts at `paneX`, is at most
        /// `maxW` wide (the mock's 1124 px, clear of the attempts' bar), and holds two equal frames with
        /// `gap` between them (the rule sits in the middle of that gap).
        public static void Frames(float width, float paneX, float maxW, float gap, out float paneW, out float frameW, out float editX)
        {
            paneW = Math.Min(Math.Max(0f, width - paneX), maxW);
            frameW = Math.Max(0f, (paneW - gap) / 2f);
            editX = paneX + frameW + gap;
        }
    }
}
