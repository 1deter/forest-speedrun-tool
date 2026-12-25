using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // A run-spot category's start with the run file alone (T-0638; author
    // 2026-12-12, decisions.md *A run-spot category starts from the quick
    // start's Play*): Play loads the category's official run save through
    // the game's own load. The save comes from the site's copy of the
    // category's community run spot (GET /api/spots/<spot>/foseg, a
    // SegmentBundle with the route's start state), kept on disk for the
    // next start, and is used only when its SHA-256 is the category's
    // `starthash` - the same check the site makes on the attempt's chain.
    //
    // The run is timed as a run spot always was (docs/run-mode.md *A run
    // spot's timer*): the spot's own start trigger (none or a manual one =
    // the first input) and its checkpoints as splits; the category's `end`
    // ends it, as for every official run (T-0536). Pure, tested.
    // ------------------------------------------------------------------
    public static class SpotStart
    {
        /// The category can start from its official run spot: it names the
        /// spot and the start state's hash.
        public static bool HasRunSpot(RunCategory c)
        {
            return c != null && !c.StartsAsNewGame && c.Spot.Length > 0 && c.StartHash.Length > 0;
        }

        /// Why its start is refused, null when it can start: as a new game's
        /// (NewGamePick.BlockedReason), a category whose end or requirement
        /// this version cannot read would end by the wrong rule.
        public static string BlockedReason(RunCategory c)
        {
            if (!HasRunSpot(c)) return "the category has no official run spot";
            return c.Refused.Count > 0 ? NewGamePick.NeedsUpdate : null;
        }

        // RUN NOT STARTED's words for a run spot's start (T-2552): what is wrong and what to do.
        public const string NoRunSpot = "this category has no run spot yet, pick another";
        public const string CopyUnread = "the site's copy of the run spot did not read, try again";
        public const string NoSave = "the site has no game save for this category yet, pick another";
        public const string SaveUnread = "the run spot's game save did not read, try again";
        public const string NotOfficial = "the site's save is not the official one, tell the moderators";

        /// The cache file's name for a category's spot (under run-starts/).
        public static string CacheName(RunCategory c)
        {
            string id = c != null ? c.Spot : "";
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 0; i < id.Length; i++)
            {
                char ch = id[i];
                sb.Append(char.IsLetterOrDigit(ch) || ch == '-' || ch == '_' ? ch : '_');
            }
            return (sb.Length > 0 ? sb.ToString() : "spot") + SegmentBundle.Extension;
        }

        /// From a .foseg as the site serves it: the preset to load and the
        /// segment the run is timed by. Null, with `error` (runner-facing,
        /// no full stop), when it is not the category's official save.
        public static RunPreset Read(string bundleText, RunCategory c, out Segment seg, out string error)
        {
            string detail;
            return Read(bundleText, c, out seg, out error, out detail);
        }

        /// As Read; `error` is the notice's words (what is wrong, what to do, one short line: never a
        /// checksum or a parser's message, T-2552), `detail` the log's (those, "" when none).
        public static RunPreset Read(string bundleText, RunCategory c, out Segment seg, out string error, out string detail)
        {
            seg = null;
            error = null;
            detail = "";
            if (!HasRunSpot(c)) { error = NoRunSpot; return null; }
            string why;
            SegmentBundle b = SegmentBundle.Parse(bundleText, out why, new List<string>());
            if (b == null || b.Segment == null) { error = CopyUnread; detail = why ?? "no segment"; return null; }
            if (string.IsNullOrEmpty(b.StartState)) { error = NoSave; return null; }
            SavestateFile f = SavestateFile.Parse(b.StartState, out why);
            if (f == null) { error = SaveUnread; detail = why ?? ""; return null; }
            if (!f.IsPreset) { error = NotOfficial; detail = "its start is a capture, not a game save"; return null; }
            RunPreset p = RunPreset.From(f);
            if (!string.Equals(p.Hash, c.StartHash, StringComparison.OrdinalIgnoreCase))
            {
                error = NotOfficial;
                detail = "its save is " + Short(p.Hash) + ", the category names " + Short(c.StartHash);
                return null;
            }
            seg = Timed(b.Segment, c);
            p.Name = c.Name;
            return p;
        }

        /// The segment the run is timed by: the spot's start (none or manual =
        /// the first input), its checkpoints, the category's end; named after the
        /// category and the spot's id, its start state the category's hash.
        public static Segment Timed(Segment spot, RunCategory c)
        {
            Segment s = spot ?? new Segment();
            s.Id = c.Spot;
            if (s.Name.Length == 0) s.Name = c.Name;
            s.RunCategory = c.Name;
            s.StartState = c.StartHash;
            if (!s.Start.IsSet || s.Start.Kind == TriggerKind.Manual)
                TriggerParser.Parse("event " + TriggerParser.FirstInput, out s.Start);
            TriggerParser.Parse(c.EndTrigger, out s.End);
            return s;
        }

        /// A copy of `src` (`full`: it is a full run): a full run from a game
        /// save copies as a practice spot (no category, `copyof` set); a
        /// new-game full run keeps its category, since only the category
        /// starts a new game (a website spot's too, so its copy is never a dead
        /// spot); any other copy keeps its source's mark.
        public static void MarkCopy(Segment copy, Segment src, bool full)
        {
            if (src.IsNewGameStart && !string.IsNullOrEmpty(src.RunCategory)) copy.RunCategory = src.RunCategory;
            else if (full) copy.CopyOfRun = src.RunCategory;
            else copy.CopyOfRun = src.CopyOfRun;
        }

        private static string Short(string h) { return string.IsNullOrEmpty(h) ? "none" : h.Substring(0, Math.Min(12, h.Length)); }
    }
}
