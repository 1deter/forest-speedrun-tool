using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // What the game says at its start about the runs sent to speedrun.com
    // (T-1034; docs/mocks/T-1033.html rev 2, ALERTS): VERIFIED once, plain,
    // with the time speedrun.com lists; REJECTED at every start until the
    // run was opened in the Runs tab, or once with the moderator's reason
    // when the Runs tab cannot show it. Pure, tested; the reads and the
    // notices are SrcSendModule.Alerts's.
    // ------------------------------------------------------------------
    public static class SrcAlerts
    {
        /// Most runs read at one start (speedrun.com takes 100 requests a minute): the newest.
        public const int MaxReads = 20;

        public sealed class Alert
        {
            public string What = "", Why = "";
            public readonly List<SentRun> Runs = new List<SentRun>();   // newest last
        }

        /// The runs to ask about at the start: waiting ones, and rejected ones the runner has not opened
        /// (a moderator may have changed it since). Only an attempt's last send counts.
        public static List<SentRun> ToRead(List<SentRun> runs)
        {
            List<SentRun> list = new List<SentRun>();
            for (int i = 0; i < runs.Count; i++)
                if (IsLast(runs, i) && (runs[i].Status == SrcSend.Waiting || (runs[i].Status == SrcSend.Rejected && !runs[i].Told))) list.Add(runs[i]);
            if (list.Count > MaxReads) list.RemoveRange(0, list.Count - MaxReads);
            return list;
        }

        public const int MaxNamed = 3;

        /// The alert about runs with this status the runner does not know of yet, or null. `only`: of those,
        /// the ones to speak of (null: all). `reasons`: each with why it was rejected.
        public static Alert Of(List<SentRun> runs, string status, Predicate<SentRun> only, bool reasons)
        {
            Alert a = new Alert();
            for (int i = 0; i < runs.Count; i++)
                if (runs[i].Status == status && !runs[i].Told && IsLast(runs, i) && (only == null || only(runs[i]))) a.Runs.Add(runs[i]);
            if (a.Runs.Count == 0) return null;
            string word = status == SrcSend.Verified ? "VERIFIED" : "REJECTED";
            a.What = a.Runs.Count > 1 ? a.Runs.Count + " RUNS " + word : "RUN " + word;
            // newest first, as the key opens the newest
            for (int i = 0; i < a.Runs.Count && i < MaxNamed; i++)
            {
                SentRun r = a.Runs[a.Runs.Count - 1 - i];
                string name = Name(r);
                if (reasons && r.Reason.Length > 0) name += (name.Length > 0 ? ": " : "") + r.Reason;
                if (name.Length > 0) a.Why += (a.Why.Length == 0 ? "" : reasons ? "; " : ", ") + name;
            }
            if (a.Runs.Count > MaxNamed && a.Why.Length > 0) a.Why += " and " + (a.Runs.Count - MaxNamed) + " more";
            return a;
        }

        /// "Any% 11:08.500", as much of it as is known (a run sent before T-1034 has neither: "").
        public static string Name(SentRun r)
        {
            return (r.Category + (r.TimerMs > 0 ? " " + RunsBoard.Time(r.TimerMs) : "")).Trim();
        }

        private static bool IsLast(List<SentRun> runs, int i)
        {
            for (int j = i + 1; j < runs.Count; j++) if (runs[j].AttemptId == runs[i].AttemptId) return false;
            return true;
        }

        /// The time speedrun.com ranks a run by (GET /runs/{id}), in ms; 0 when the answer has none.
        public static long ListedMs(string json)
        {
            object v = JsonLite.At(JsonLite.Parse(json), "data", "times", "primary_t");
            return v is double && (double)v > 0 && (double)v < 1e7 ? (long)Math.Round((double)v * 1000.0) : 0;
        }
    }
}
