using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The practice-setup commands of the live test bridge (T-0500): their
    // arguments and the golds text. Pure, so it is tested; the commands
    // live in Modules/BridgeModule. They are commands of the bridge's own,
    // not calls on the overlay's object, so a live session may use them
    // while Data/LiveGuard still refuses that object.
    // ------------------------------------------------------------------
    public static class BridgeSetup
    {
        public const int MaxSpotName = 60;

        /// on / off / true / false / yes / no / 1 / 0, any case.
        public static bool TryParseSwitch(string text, out bool value)
        {
            value = false;
            if (text == null) return false;
            switch (text.Trim().ToLowerInvariant())
            {
                case "on": case "true": case "yes": case "1": value = true; return true;
                case "off": case "false": case "no": case "0": value = false; return true;
            }
            return false;
        }

        /// `newspot <name...>`: the words joined, trimmed, 60 characters at
        /// most; empty when none (the caller then names it by the time).
        public static string SpotName(IList<string> args)
        {
            if (args == null || args.Count == 0) return "";
            string[] parts = new string[args.Count];
            args.CopyTo(parts, 0);
            string name = string.Join(" ", parts).Trim();
            if (name.Length > MaxSpotName) name = name.Substring(0, MaxSpotName).TrimEnd();
            return name;
        }

        /// The index of the entry `query` names: an exact id or title first,
        /// then a unique prefix, then a unique substring (any case); -1 when
        /// none or when several match.
        public static int MatchName(IList<string> ids, IList<string> titles, string query)
        {
            if (query == null) return -1;
            query = query.Trim();
            if (query.Length == 0 || ids == null || titles == null) return -1;
            int n = Math.Min(ids.Count, titles.Count);

            for (int i = 0; i < n; i++)
                if (Eq(ids[i], query) || Eq(titles[i], query)) return i;
            int found = -1;
            for (int i = 0; i < n; i++)
            {
                if (!StartsWith(ids[i], query) && !StartsWith(titles[i], query)) continue;
                if (found >= 0) return -1;
                found = i;
            }
            if (found >= 0) return found;
            for (int i = 0; i < n; i++)
            {
                if (!Has(ids[i], query) && !Has(titles[i], query)) continue;
                if (found >= 0) return -1;
                found = i;
            }
            return found;
        }

        private static bool Eq(string a, string b) { return a != null && string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }
        private static bool StartsWith(string a, string b) { return a != null && a.StartsWith(b, StringComparison.OrdinalIgnoreCase); }
        private static bool Has(string a, string b) { return a != null && a.IndexOf(b, StringComparison.OrdinalIgnoreCase) >= 0; }

        /// The selected spot's records as text, one line each: the spot, its
        /// PB, the sum of best, its attempts, and the gold of every split.
        /// `stats` null = a spot that is not timed.
        public static List<string> GoldsText(Segment s, SplitStats stats, int started, int finished)
        {
            List<string> o = new List<string>();
            o.Add("spot '" + s.Id + "' '" + s.Name + "'" + (s.IsTimed ? "" : " (not timed)"));
            if (stats == null) return o;
            o.Add("PB " + SplitTable.Time(stats.Pb, 3) + ", sum of best " + SplitTable.Time(stats.SumOfBest, 3));
            o.Add("attempts " + started + " (" + finished + " finished)");
            for (int i = 0; i < stats.Rows; i++)
            {
                float gold = i < stats.BestSegments.Length ? stats.BestSegments[i] : float.NaN;
                string line = "gold " + (i + 1) + " '" + s.SplitName(i) + "' " + SplitTable.Time(gold, 3);
                if (i < stats.PbSplits.Length) line += "  (PB split " + SplitTable.Time(stats.PbSplits[i], 3) + ")";
                o.Add(line);
            }
            return o;
        }

        /// The answer of a switch command: the value before the change.
        public static string SwitchAnswer(string what, bool before, bool after)
        {
            return what + " " + Word(before) + (before == after ? " (unchanged)" : " -> " + Word(after));
        }

        public static string Word(bool on) { return on ? "on" : "off"; }
    }
}
