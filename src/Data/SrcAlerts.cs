using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // What the game says at its start about the runs sent to speedrun.com
    // (T-1034; docs/mocks/T-1033.html rev 2, ALERTS): VERIFIED once, plain,
    // with the time speedrun.com lists; REJECTED at every start until the
    // run was opened in the Runs tab. Pure, tested; the reads and the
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

        /// The alert about runs with this status the runner does not know of yet, or null.
        public static Alert Of(List<SentRun> runs, string status)
        {
            Alert a = new Alert();
            for (int i = 0; i < runs.Count; i++)
                if (runs[i].Status == status && !runs[i].Told && IsLast(runs, i)) a.Runs.Add(runs[i]);
            if (a.Runs.Count == 0) return null;
            string word = status == SrcSend.Verified ? "VERIFIED" : "REJECTED";
            if (a.Runs.Count > 1) { a.What = a.Runs.Count + " RUNS " + word; return a; }
            a.What = "RUN " + word;
            a.Why = (a.Runs[0].Category + (a.Runs[0].TimerMs > 0 ? " " + RunsBoard.Time(a.Runs[0].TimerMs) : "")).Trim();
            return a;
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
