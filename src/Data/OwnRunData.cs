using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The runner's own numbers for a category (T-0545 slice 2, the Runs
    // tab's MY BEST / LAST / AVERAGE / BEST SEGMENTS), from the local
    // attempts of `newgame-<categoryId>`: built from a list of attempts
    // (read on a worker thread) or from the SplitStats the run timer
    // already holds when that segment is the loaded one. Seconds; NaN when
    // there is none. The split arrays are cumulative, `Rows` long, the
    // last row the final time (SplitStats).
    // ------------------------------------------------------------------
    public sealed class OwnRunData
    {
        public int Completed;
        /// The runner's saved runs left out as another route's (the category's start or end changed since,
        /// decisions.md *Only the same route compares*): a best that is not there for that reason says so.
        public int OlderRoute;
        /// Saved runs under the category's segment that did not read (cut short, damaged; T-2542, T-2545): its
        /// numbers are not whole, the list says NOT READ while it has no best (T-2556: the timer's too).
        public int Unread;
        public int Rows = 1;
        public float Best = float.NaN, Last = float.NaN, Average = float.NaN, SumOfBest = float.NaN;
        public float[] BestSplits = SplitStats.Filled(1);
        public float[] LastSplits = SplitStats.Filled(1);
        public float[] AverageSplits = SplitStats.Filled(1);
        public float[] BestSegmentSplits = SplitStats.Filled(1);

        public bool Any { get { return Completed > 0; } }

        /// The segment a new-game category's runs are saved under.
        public static string SegmentId(string categoryId) { return NewGamePrefix + categoryId; }
        private const string NewGamePrefix = "newgame-";

        /// Is `segmentId` one of SegmentId's (a new-game category's), not a spot's?
        public static bool IsNewGame(string segmentId)
        {
            return segmentId != null && segmentId.StartsWith(NewGamePrefix, System.StringComparison.Ordinal);
        }

        /// Where a category's runs are saved, as run mode arms them (T-2555): a category with an official run
        /// spot under the spot's id (SpotStart.Timed), a new-game one under SegmentId (NewGamePick.Timed).
        public static string SegmentFor(RunCategory c)
        {
            if (c == null) return "";
            return SpotStart.HasRunSpot(c) ? c.Spot : SegmentId(c.Id);
        }

        /// A route no run is on: a run-spot category never started in run mode on this install (no kept copy
        /// of its spot), whose spot id holds only practice runs of that spot, never the category's (T-2555).
        public const string NoRoute = "-";

        /// The route a category's runs count on now, as run mode arms it: a new-game category's from the
        /// category alone; a spot category's from its run spot (`keptSpot`: the copy run mode keeps of the
        /// site's .foseg, SpotStart.Read's input; Play writes it before every start), NoRoute without one.
        /// Null only for no category (then no run is left out).
        public static string RouteFor(RunCategory c, string keptSpot)
        {
            if (c == null) return null;
            if (!SpotStart.HasRunSpot(c)) return NewGamePick.Timed(c).RouteFingerprint();
            if (string.IsNullOrEmpty(keptSpot)) return NoRoute;
            string why;
            SegmentBundle b = SegmentBundle.Parse(keptSpot, out why, new List<string>());
            if (b == null || b.Segment == null) return NoRoute;
            return SpotStart.Timed(b.Segment, c).RouteFingerprint();
        }

        /// From the attempts on file (the caller leaves out other runners'
        /// and other routes': Same). The rows are the most checkpoints any
        /// finished one saved, plus the end.
        public static OwnRunData Build(IList<Attempt> attempts)
        {
            int rows = 1;
            for (int i = 0; i < attempts.Count; i++)
            {
                Attempt a = attempts[i];
                if (a != null && a.Completed && a.Splits != null) rows = Math.Max(rows, a.Splits.Length + 1);
            }
            return From(SplitStats.Build(attempts, rows - 1));
        }

        /// The one rule both sides keep (the run timer's LoadAttemptsFor, the Runs tab's own read, T-2554):
        /// an attempt counts on `route` when it carries that route, or none (it predates route tracking).
        /// A null or empty `route` (not known) leaves none out.
        public static bool Same(Attempt a, string route)
        {
            if (route == NoRoute) return false;
            return string.IsNullOrEmpty(route) || a.Route.Length == 0 || a.Route == route;
        }

        /// The one split both sides make of a segment's saved runs (the run timer's LoadAttemptsFor, the Runs
        /// tab's read, T-2554, T-2556): the runner's own on `route` into `own`, other runners' on it into
        /// `others` (null: not kept); returns how many of the runner's own are another route's.
        public static int Pick(IList<Attempt> all, string route, string runner, string previous, List<Attempt> own, List<Attempt> others)
        {
            int older = 0;
            for (int i = 0; i < all.Count; i++)
            {
                Attempt a = all[i];
                bool mine = AttemptOwners.IsOwn(a.RunnerId, runner, previous);
                if (!Same(a, route)) { if (mine && route != NoRoute) older++; continue; }
                if (mine) own.Add(a);
                else if (others != null) others.Add(a);
            }
            return older;
        }

        // What the list's BEST says when there is no time (RunsTabModule, the page's lines go with them).
        public const string NoRunYet = "NO RUN YET", NotRead = "NOT READ", OlderOnly = "OLDER VERSION";

        /// The list's BEST for a category's own numbers (null = still being read): the best's time; with none,
        /// NOT READ when a saved run did not read, OLDER VERSION when the runner's runs are all an older
        /// version's, else NO RUN YET (T-2542, T-2554, T-2556). The same words whichever side read them.
        public static string BestWord(OwnRunData d, bool failed)
        {
            string t = d != null ? CategoryList.BestText(d.Best) : "";
            if (t.Length > 0) return t;
            if (failed || (d != null && d.Unread > 0)) return NotRead;
            return d != null && d.OlderRoute > 0 ? OlderOnly : NoRunYet;
        }

        public static OwnRunData From(SplitStats st)
        {
            OwnRunData d = new OwnRunData();
            if (st == null) return d;
            int rows = Math.Max(1, st.Rows);
            d.Rows = rows;
            d.Completed = st.Completed;
            d.BestSplits = st.PbSplits;
            d.LastSplits = st.LastSplits;
            d.AverageSplits = st.AverageSplits;
            d.BestSegmentSplits = st.BestSegmentSplits;
            if (st.Completed > 0)
            {
                d.Best = st.Pb;
                d.Last = End(st.LastSplits, rows);
                d.Average = End(st.AverageSplits, rows);
                d.SumOfBest = st.SumOfBest;
            }
            return d;
        }

        private static float End(float[] cumulative, int rows)
        {
            return cumulative != null && cumulative.Length >= rows ? cumulative[rows - 1] : float.NaN;
        }
    }
}
