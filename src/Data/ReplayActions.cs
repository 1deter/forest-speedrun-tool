using System;
using System.Collections.Generic;
using System.Globalization;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // A replay's actions (T-0783; docs/ui-pass.md *For the builders*, mock
    // docs/mocks/T-0712-modes.html rp / ra / rc, author 2026-12-16 round 4:
    // "merged action marks with a count"): the watched run's recorded events
    // (RunRecorder.RunEvent) as the bar shows them - a repeat of the same
    // action soon after the one before is one mark with a count (PLACED
    // STICK ×3), the last one passed is named beside the clock. Built once
    // per watched run; the lookups by time do not allocate. Pure, tested.
    // ------------------------------------------------------------------
    public static class ReplayActions
    {
        /// The same action again within this many seconds of its mark's first joins
        /// the mark. Measured from the first, not the last: from the last, a steady
        /// stream (87 walkway pieces 2-85 s) chained into one mark at the start (T-0973).
        public const float MergeSeconds = 10f;

        /// One mark: the events from `First`, `Count` of them, at `T` (the first's time).
        public sealed class Group
        {
            public int First, Count;
            public float T, Last;
            public string Kind, Detail;
            /// "PLACED STICK ×3" (the bar), "Placed stick ×3" (a list), "×3" (the mark; "" for one).
            public string Upper, Plain, CountText;
            /// The first's time as the clock reads ("00:09.300").
            public string TimeText;
        }

        /// The marks of `events` (time order) into `into` (cleared first).
        public static void Merge(IList<RunEvent> events, List<Group> into)
        {
            into.Clear();
            if (events == null) return;
            Group g = null;
            for (int i = 0; i < events.Count; i++)
            {
                RunEvent e = events[i];
                if (g != null && Same(g, e) && e.T - g.T <= MergeSeconds)
                {
                    g.Count++;
                    g.Last = e.T;
                    continue;
                }
                if (g != null) Finish(g);
                g = new Group { First = i, Count = 1, T = e.T, Last = e.T, Kind = e.Kind ?? "", Detail = e.Detail ?? "" };
                into.Add(g);
            }
            if (g != null) Finish(g);
        }

        // What reads the same is the same: a skinny cannibal's hit after a regular one's.
        private static bool Same(Group g, RunEvent e)
        {
            if (!string.Equals(g.Kind, e.Kind ?? "", StringComparison.Ordinal)) return false;
            return string.Equals(g.Detail, e.Detail ?? "", StringComparison.Ordinal) || string.Equals(RunAudit.Say(g.Kind, g.Detail), RunAudit.Say(e.Kind, e.Detail), StringComparison.Ordinal);
        }

        private static void Finish(Group g)
        {
            g.Plain = Words(g.Kind, g.Detail);
            g.CountText = g.Count > 1 ? "\u00d7" + g.Count.ToString(CultureInfo.InvariantCulture) : "";
            if (g.Count > 1) g.Plain += " " + g.CountText;
            g.Upper = g.Plain.ToUpperInvariant();
            g.TimeText = ClockText.Clock(g.T);
        }

        /// "Placed stick": the audit's word for the kind, then the detail in lower case after the first word.
        public static string Words(string kind, string detail)
        {
            string label = RunAudit.Label(kind ?? "");
            string say = RunAudit.Say(kind, detail);
            if (say.Length == 0) return label;
            // "Crafted axe" is the item's name: not "Crafted crafted axe".
            if (say.StartsWith(label + " ", StringComparison.OrdinalIgnoreCase)) return say;
            // "Hit by cannibal", not "Hit by an enemy cannibal".
            if (kind == RunAudit.Hit) label = "Hit by";
            return label + " " + say.ToLowerInvariant();
        }

        /// The marks of split `row` (0-based) up to the clock `t`: from the split before's time
        /// (exclusive; the run's start for the first) to this split's (inclusive; the run's end
        /// for the last), at most `max`, the latest kept. `splits` the run's checkpoint times
        /// (trusted only with one per checkpoint: rows - 1, else every action is the last
        /// row's). Writes the first index and returns the count; no allocation.
        public static int OfSplit(List<Group> groups, float[] splits, int rows, int row, float t, int max, out int first)
        {
            first = 0;
            if (groups.Count == 0 || rows <= 0) return 0;
            bool trusted = splits != null && splits.Length == rows - 1;
            float from = float.NegativeInfinity, to = float.PositiveInfinity;
            if (trusted)
            {
                if (row > 0) from = splits[row - 1];
                if (row < rows - 1) to = splits[row];
                if (float.IsNaN(from) || (row < rows - 1 && float.IsNaN(to))) return 0;
            }
            else if (row != rows - 1) return 0;
            if (t < to) to = t;
            int n = 0, last = -1;
            for (int i = 0; i < groups.Count; i++)
            {
                float gt = groups[i].T;
                if (gt <= from) continue;
                if (gt > to) break;
                if (n == 0) first = i;
                n++;
                last = i;
            }
            if (n > max) { first = last - max + 1; n = max; }
            return n;
        }

        /// The last mark at or before `t`, -1 none (binary search; no allocation).
        public static int LastAt(List<Group> groups, float t)
        {
            int lo = 0, hi = groups.Count;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (groups[mid].T <= t) lo = mid + 1; else hi = mid;
            }
            return lo - 1;
        }
    }
}
