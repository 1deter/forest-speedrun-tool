using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Watching an online top time (T-0878): the website's run file (GET
    // /api/runs/{id}/file, the read Compare to already makes) turned into
    // the attempt the local replay plays, and the pick of a top-time row.
    // Pure: linked into the tests.
    // ------------------------------------------------------------------
    public static class OnlineRunFile
    {
        /// Most run files held for watching again (a run is immutable by its id; the oldest goes first).
        public const int CacheCap = 6;

        /// A fetched run (WebRequest.GetRun) when it can be watched, else null with the words for the failure.
        public static Attempt Watchable(Attempt a, string error, string runner, out string why)
        {
            why = "";
            if (a != null && a.Samples.Count >= 2) return a;
            why = "Could not fetch " + runner + "'s run (" + (error ?? "not a run file") + ").";
            return null;
        }

        /// The spot a website run is shown on (T-2662): the one here when it is the version the run was made on
        /// (or the run names none), else the website's copy when that is. Neither: the one here, as before.
        public static Segment SpotOf(Attempt a, Segment here, Segment site)
        {
            string route = a != null ? a.Route ?? "" : "";
            if (route.Length == 0 || (here != null && here.RouteFingerprint() == route)) return here;
            return site != null && site.RouteFingerprint() == route ? site : here;
        }

        /// WATCH asks the website for the run's start state (T-2663): the run is shown on the website's copy `on`,
        /// that names one, and the spot `here` (null: none) does not hold that same state.
        public static bool NeedsStart(Segment on, Segment here, bool hereHasFile)
        {
            if (on == null || ReferenceEquals(on, here) || string.IsNullOrEmpty(on.StartState)) return false;
            return here == null || !hereHasFile || !string.Equals(here.StartState, on.StartState, StringComparison.OrdinalIgnoreCase);
        }

        /// Holds a fetched run; at the cap the oldest one goes first.
        public static void Remember(System.Collections.Generic.Dictionary<long, Attempt> held, System.Collections.Generic.List<long> order, long id, Attempt a)
        {
            if (held.ContainsKey(id)) order.Remove(id);
            while (order.Count >= CacheCap) { held.Remove(order[0]); order.RemoveAt(0); }
            held[id] = a;
            order.Add(id);
        }

        /// A click on a top-time row: picks it, a second click on the picked row lets it go. Rows with
        /// no run on the website (id 0 or less) are not picked.
        public static long Toggle(long picked, long clicked)
        {
            if (clicked <= 0) return picked;
            return picked == clicked ? 0 : clicked;
        }
    }
}
