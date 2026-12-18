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

        /// The attempt in a fetched run file, or null with the words for the failure.
        public static Attempt Parse(long code, string body, string error, string runner, out string why)
        {
            why = "";
            Attempt a = code == 200 && body != null ? AttemptFormat.Parse(body.Replace("\r\n", "\n").Split('\n')) : null;
            if (a != null && a.Samples.Count >= 2) return a;
            string reason = code == 0 ? (error ?? "no answer") : code == 200 ? "not a run file" : "answer " + code;
            why = "Could not fetch " + runner + "'s run (" + reason + ").";
            return null;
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
