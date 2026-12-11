using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // A run category's board, as the website hands it to the run file's
    // Runs tab (T-0545, docs/run-file-boards.md). Text, not JSON - the
    // plugin has no JSON parser and the site links this file, so both ends
    // share one writer and one reader (as SiteBoard does for spots).
    //
    //   GET /api/categories/{id}/board.txt?difficulty=<d>&view=<v>&runner=<r>
    //       view: top (default; each runner's best, fastest first), recent
    //       (each runner's best, newest first), mine (the asking runner's
    //       finished runs, newest first, any verdict). difficulty: one of
    //       the category's (PlaneSites.Difficulties); none = all of them.
    //       runner: the asking runner's id, for their own line (left out
    //       while their uploads are off). ETag / 304.
    //
    //   forest-category-board 1
    //   board|<category id>|<difficulty or ->|<view>|<runners>|<suggested spawn marker or ->
    //   you|<run fields>            the asking runner's best (none: no line)
    //   run|<run fields>            up to Max lines, in the view's order
    //
    //   run fields: <rank or ->|<attempt id>|<runner id>|<final timer ms>|
    //               <set: unix ms>|<rank when set or ->|<verdict>|<split ms;...>|<name>
    //
    // `runners` counts the runners on the board (each runner's best once).
    // Rank is the run's place on the board now ("-": not a runner's best,
    // or not on the board). Rank when set: its place among the runners'
    // bests the moment it was set (the site's own time for it). Verdict:
    // green, amber, approved (an amber run a moderator approved) or red;
    // only the mine view has other than green / approved. Splits are the
    // timer at each `split` line of the attempt's log, cumulative ms, "-"
    // unknown; their names are the runner's own split points (T-0536). The
    // name is last, so a '|' in it survives.
    // ------------------------------------------------------------------
    public sealed class CategoryRun
    {
        public int Rank;                // 0 = none
        public string AttemptId = "";
        public string RunnerId = "";
        public string Name = "";
        public long TimerMs;
        public long SetMs;              // unix ms
        public int RankWhenSet;         // 0 = unknown
        public string Verdict = "";
        public long[] SplitsMs = new long[0];   // -1 = unknown

        /// The day it was set, UTC ("2026-12-09").
        public string SetDay
        {
            get
            {
                return new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMilliseconds(SetMs)
                    .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            }
        }
    }

    public sealed class CategoryBoardData
    {
        public string CategoryId = "";
        public string Difficulty = "";      // "" = every difficulty the category has
        public string View = CategoryBoard.Top;
        public int Runners;
        public string SuggestedSpawn = "";  // a PlaneSites marker, "" = none
        public CategoryRun You;             // null = the asking runner has no run on the board (or was not named)
        public readonly List<CategoryRun> Runs = new List<CategoryRun>();
    }

    public static class CategoryBoard
    {
        public const string Header = "forest-category-board 1";
        public const string Top = "top", Recent = "recent", Mine = "mine";
        /// The rows one answer holds (the run file loads these and scrolls;
        /// the site's board page shows the rest).
        public const int Max = 50;

        /// The view as the endpoint names it; anything else is Top.
        public static string ViewOf(string s)
        {
            return s == Recent || s == Mine ? s : Top;
        }

        public static string Url(string baseUrl, string categoryId, string difficulty, string view, string runnerId)
        {
            StringBuilder sb = new StringBuilder(SiteProtocol.TrimUrl(baseUrl));
            sb.Append("/api/categories/").Append(Uri.EscapeDataString(categoryId ?? "")).Append("/board.txt?view=").Append(ViewOf(view));
            if (!string.IsNullOrEmpty(difficulty)) sb.Append("&difficulty=").Append(Uri.EscapeDataString(difficulty));
            if (!string.IsNullOrEmpty(runnerId)) sb.Append("&runner=").Append(Uri.EscapeDataString(runnerId));
            return sb.ToString();
        }

        /// The category's board page on the website (the Runs tab's link).
        public static string PageUrl(string baseUrl, string categoryId, string difficulty)
        {
            string url = SiteProtocol.TrimUrl(baseUrl) + "/category/" + Uri.EscapeDataString(categoryId ?? "");
            return string.IsNullOrEmpty(difficulty) ? url : url + "?difficulty=" + Uri.EscapeDataString(difficulty);
        }

        public static string Write(CategoryBoardData b)
        {
            StringBuilder sb = new StringBuilder(Header).Append('\n');
            sb.Append("board|").Append(Clean(b.CategoryId))
              .Append('|').Append(Dash(b.Difficulty))
              .Append('|').Append(ViewOf(b.View))
              .Append('|').Append(b.Runners.ToString(CultureInfo.InvariantCulture))
              .Append('|').Append(Dash(b.SuggestedSpawn)).Append('\n');
            if (b.You != null) AppendRun(sb, "you|", b.You);
            for (int i = 0; i < b.Runs.Count; i++) AppendRun(sb, "run|", b.Runs[i]);
            return sb.ToString();
        }

        private static void AppendRun(StringBuilder sb, string key, CategoryRun r)
        {
            sb.Append(key).Append(r.Rank > 0 ? r.Rank.ToString(CultureInfo.InvariantCulture) : "-")
              .Append('|').Append(Clean(r.AttemptId))
              .Append('|').Append(Clean(r.RunnerId))
              .Append('|').Append(r.TimerMs.ToString(CultureInfo.InvariantCulture))
              .Append('|').Append(r.SetMs.ToString(CultureInfo.InvariantCulture))
              .Append('|').Append(r.RankWhenSet > 0 ? r.RankWhenSet.ToString(CultureInfo.InvariantCulture) : "-")
              .Append('|').Append(Dash(r.Verdict)).Append('|');
            for (int s = 0; s < r.SplitsMs.Length; s++)
            {
                if (s > 0) sb.Append(';');
                sb.Append(r.SplitsMs[s] >= 0 ? r.SplitsMs[s].ToString(CultureInfo.InvariantCulture) : "-");
            }
            sb.Append('|').Append(OneLine(r.Name)).Append('\n');
        }

        /// The board; null when the text is not one (an error page, another
        /// format version). A bad run line is skipped, not fatal.
        public static CategoryBoardData Parse(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            string first = lines[0];
            if (first.Length > 0 && first[0] == '﻿') first = first.Substring(1);
            if (first.Trim() != Header) return null;

            CategoryBoardData b = new CategoryBoardData();
            bool head = false;
            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i];
                if (line.StartsWith("board|"))
                {
                    string[] p = line.Split('|');
                    if (p.Length < 6) return null;
                    b.CategoryId = p[1];
                    b.Difficulty = Undash(p[2]);
                    b.View = ViewOf(p[3]);
                    int n;
                    b.Runners = int.TryParse(p[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out n) && n > 0 ? n : 0;
                    b.SuggestedSpawn = PlaneSites.Find(Undash(p[5])) != null ? p[5] : "";
                    head = true;
                }
                else if (line.StartsWith("you|"))
                {
                    CategoryRun r = ParseRun(line.Substring(4));
                    if (r != null) b.You = r;
                }
                else if (line.StartsWith("run|"))
                {
                    CategoryRun r = ParseRun(line.Substring(4));
                    if (r != null) b.Runs.Add(r);
                }
            }
            return head ? b : null;
        }

        private static CategoryRun ParseRun(string rest)
        {
            // Eight fields, then the name (which may hold '|').
            string[] p = rest.Split(new[] { '|' }, 9);
            if (p.Length < 9) return null;
            CategoryRun r = new CategoryRun();
            int n;
            long l;
            r.Rank = int.TryParse(p[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out n) && n > 0 ? n : 0;
            r.AttemptId = p[1];
            r.RunnerId = p[2];
            if (!long.TryParse(p[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out l) || l <= 0) return null;
            r.TimerMs = l;
            r.SetMs = long.TryParse(p[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out l) && l > 0 ? l : 0;
            r.RankWhenSet = int.TryParse(p[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out n) && n > 0 ? n : 0;
            r.Verdict = Undash(p[6]);
            if (p[7].Length > 0)
            {
                string[] s = p[7].Split(';');
                r.SplitsMs = new long[s.Length];
                for (int i = 0; i < s.Length; i++)
                    r.SplitsMs[i] = long.TryParse(s[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out l) && l >= 0 ? l : -1;
            }
            r.Name = p[8];
            return r;
        }

        private static string Dash(string s)
        {
            s = Clean(s);
            return s.Length == 0 ? "-" : s;
        }

        private static string Undash(string s)
        {
            return s == "-" ? "" : (s ?? "");
        }

        /// One field: no line breaks, no '|'.
        private static string Clean(string s)
        {
            return OneLine(s).Replace('|', '/');
        }

        /// The name, last on its line: no line breaks (a '|' survives).
        private static string OneLine(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            StringBuilder sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++) sb.Append(s[i] == '\n' || s[i] == '\r' ? ' ' : s[i]);
            return sb.ToString();
        }
    }
}
