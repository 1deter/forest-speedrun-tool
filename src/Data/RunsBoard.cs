using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The run file's Runs tab, its pure part (T-0545 slice 2, the mock
    // docs/mocks/T-0545.html at revision 6): the time and delta text, the
    // breakdown of a run against the runner's own splits, which row is
    // pinned, which difficulties the strip offers and which board it reads.
    //
    // Times are at 3 decimals like speedrun.com's boards; deltas at the
    // runner's delta decimals (RunTimerModule.DeltaPlaces: `[Splits] TimeDecimals` while
    // Edit HUD has one Decimals, T-0849; 0-3). A delta
    // that rounds to nothing is "±0" at those decimals, grey.
    // ------------------------------------------------------------------
    public static class RunsBoard
    {
        /// "25:13.441", "1:02:03.004" - a board time at 3 decimals.
        public static string Time(long ms)
        {
            if (ms < 0) ms = 0;
            long h = ms / 3600000, m = ms / 60000 % 60, s = ms / 1000 % 60, f = ms % 1000;
            StringBuilder sb = new StringBuilder(12);
            if (h > 0) sb.Append(h.ToString(CultureInfo.InvariantCulture)).Append(':').Append(m.ToString("00", CultureInfo.InvariantCulture));
            else sb.Append(m.ToString(CultureInfo.InvariantCulture));
            sb.Append(':').Append(s.ToString("00", CultureInfo.InvariantCulture)).Append('.').Append(f.ToString("000", CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        public static string Time(double seconds)
        {
            return Time((long)Math.Round(seconds * 1000.0));
        }

        /// -1 ahead (green), 0 even at these decimals (grey), 1 behind (red).
        public static int Sign(double seconds, int decimals)
        {
            if (double.IsNaN(seconds)) return 0;
            if (Math.Abs(seconds) < 0.5 * Math.Pow(10, -Clamp(decimals))) return 0;
            return seconds < 0 ? -1 : 1;
        }

        /// "-1.23", "+1:02.35", "±0.00" at the runner's delta decimals; "" when unknown.
        public static string Delta(double seconds, int decimals)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds)) return "";
            int d = Clamp(decimals);
            int sign = Sign(seconds, d);
            string fmt = d == 0 ? "0" : "0." + new string('0', d);
            if (sign == 0) return "±" + 0.0.ToString(fmt, CultureInfo.InvariantCulture);
            double a = Math.Abs(seconds);
            double scale = Math.Pow(10, d);
            a = Math.Round(a * scale) / scale;
            string body;
            if (a >= 60.0)
            {
                long whole = (long)Math.Floor(a / 60.0);
                double rest = a - whole * 60.0;
                body = whole.ToString(CultureInfo.InvariantCulture) + ":" + (rest < 10 ? "0" : "") + rest.ToString(fmt, CultureInfo.InvariantCulture);
            }
            else body = a.ToString(fmt, CultureInfo.InvariantCulture);
            return (sign < 0 ? "-" : "+") + body;
        }

        private static int Clamp(int decimals) { return decimals < 0 ? 0 : decimals > 3 ? 3 : decimals; }

        /// A run's cumulative split times in seconds, `rows` long, the last
        /// row its final time (NaN = unknown). The board's splits are the
        /// log's `split` lines in order; until T-0536 gives every run the
        /// runner's own split points, a run whose count differs from `rows`
        /// keeps only the rows both share and its final time.
        public static double[] Cumulative(long[] splitsMs, long totalMs, int rows)
        {
            if (rows < 1) rows = 1;
            double[] c = new double[rows];
            for (int i = 0; i < rows; i++) c[i] = double.NaN;
            int n = splitsMs != null ? splitsMs.Length : 0;
            bool same = n == rows || (n == rows - 1);
            for (int i = 0; i < rows - 1 && i < n; i++)
                if (same && splitsMs[i] >= 0) c[i] = splitsMs[i] / 1000.0;
            c[rows - 1] = totalMs > 0 ? totalMs / 1000.0 : double.NaN;
            return c;
        }

        /// The picked run's rows: as many as the runner's own runs have, else (none with splits) the
        /// run's own splits and TOTAL. A split at the final time is the end, no row of its own.
        public static int PickedRows(int ownRows, long[] splitsMs, long totalMs)
        {
            if (ownRows > 1) return ownRows;
            int n = splitsMs != null ? splitsMs.Length : 0;
            if (n > 0 && splitsMs[n - 1] >= totalMs) n--;
            return n + 1;
        }

        /// The runner's own cumulative times in a table of `rows` rows (NaN = unknown). Saved with another
        /// split count, only the final time fits, in the last row: it stood in the first split's and
        /// TOTAL read "-" (T-2551).
        public static double[] InRows(float[] own, int rows)
        {
            double[] c = new double[rows];
            bool same = own != null && own.Length == rows;
            for (int i = 0; i < rows; i++)
            {
                float v = same ? own[i] : i == rows - 1 && own != null && own.Length > 0 ? own[own.Length - 1] : float.NaN;
                c[i] = v > 0f ? v : double.NaN;
            }
            return c;
        }

        /// The same from a local attempt's split seconds (Attempt.Splits).
        public static double[] Cumulative(float[] splits, float total, int rows)
        {
            if (rows < 1) rows = 1;
            double[] c = new double[rows];
            for (int i = 0; i < rows; i++) c[i] = double.NaN;
            int n = splits != null ? splits.Length : 0;
            for (int i = 0; i < rows - 1 && i < n; i++)
                if (!float.IsNaN(splits[i]) && splits[i] > 0f) c[i] = splits[i];
            c[rows - 1] = total > 0f ? total : double.NaN;
            return c;
        }

        /// Each row's segment (seconds) from cumulative times; NaN when
        /// either end is unknown.
        public static double[] Segments(double[] cumulative)
        {
            double[] s = new double[cumulative.Length];
            for (int i = 0; i < s.Length; i++)
            {
                double before = i == 0 ? 0.0 : cumulative[i - 1];
                s[i] = cumulative[i] - before;   // NaN propagates
            }
            return s;
        }

        /// The bar's half-width share (0-1) for a segment delta: full at `full` seconds.
        public static float Bar(double delta, double full)
        {
            if (double.IsNaN(delta) || full <= 0) return 0f;
            double f = Math.Abs(delta) / full;
            return (float)(f > 1.0 ? 1.0 : f);
        }

        /// The bars' scale: the largest segment delta shown, at least 1 s.
        public static double BarScale(double[] deltas)
        {
            double m = 1.0;
            if (deltas == null) return m;
            for (int i = 0; i < deltas.Length; i++)
                if (!double.IsNaN(deltas[i]) && Math.Abs(deltas[i]) > m) m = Math.Abs(deltas[i]);
            return m;
        }

        /// Your row is pinned when it is on the list but scrolled out of
        /// view (rows `first`..`last` visible), or when it is not on the
        /// list at all (below the 50 the game loads).
        public static bool Pinned(int yourIndex, bool youHaveARun, int first, int last)
        {
            if (!youHaveARun) return false;
            if (yourIndex < 0) return true;
            return yourIndex < first || yourIndex > last;
        }

        /// The difficulties the strip offers for a category: the game's,
        /// as the category allows them. Hard Survival is not offered: a
        /// Hard category takes Hard Survival runs (RunCategory.GameMismatch)
        /// and speedrun.com has no Hard Survival board (author, 2026-12-11;
        /// whether it gets a board of its own is still open).
        public static string[] Difficulties(RunCategory cat)
        {
            string[] all = cat != null ? cat.NewGameDifficulties() : PlaneSites.Difficulties;
            List<string> list = new List<string>();
            for (int i = 0; i < all.Length; i++) if (all[i] != "HardSurvival") list.Add(all[i]);
            return list.ToArray();
        }

        /// The difficulty the strip shows for a stored pick: a stored Hard
        /// Survival reads as Hard (the strip offers no Hard Survival).
        public static string StripDifficulty(RunCategory cat, string stored)
        {
            if (stored == "HardSurvival" && Array.IndexOf(Difficulties(cat), "Hard") >= 0) return "Hard";
            return stored;
        }

        /// The board to read for the strip's pick: the picked difficulty
        /// when the category offers more than one, else the category's
        /// whole board ("": every difficulty it has). Boards follow
        /// speedrun.com's split (author, 2026-12-13, T-0738): where it splits
        /// a category by difficulty the site seeds one category per
        /// difficulty board, so a speedrun.com-linked category that still
        /// offers several difficulties is one speedrun.com does not split
        /// (Any% Bombs, Bathrobe%): one board, its speedrun.com rows ranked in.
        public static string BoardDifficulty(RunCategory cat, string picked)
        {
            // Creative is no board of its own: its runs read Peaceful (T-0695)
            if (picked == RunPreset.CreativeName) return "";
            if (cat != null && cat.Source.Length > 0) return "";
            return Difficulties(cat).Length > 1 ? (picked ?? "") : "";
        }

        /// The difficulty as a runner reads it ("Hard Survival").
        public static string DifficultyName(string d)
        {
            return d == "HardSurvival" ? "Hard Survival" : (d ?? "");
        }

        /// The filters row's link: the board's count is the link itself
        /// (revision 5: "All 214 runs on the website").
        public static string LinkText(string view, int runners)
        {
            if (view == CategoryBoard.Mine) return "All these runs on the website";
            return runners == 1 ? "The run on the website" : "All " + runners.ToString(CultureInfo.InvariantCulture) + " runs on the website";
        }

        /// The board run's attempt page on the website.
        public static string AttemptUrl(string baseUrl, string attemptId)
        {
            return SiteProtocol.AttemptUrl(baseUrl, attemptId);
        }

        /// "#23 now, #17 when set" / "#17 when set" for the picked run's meta line.
        public static string RankWhenSet(int rankNow, int rankWhenSet)
        {
            string now = rankNow > 0 ? "#" + rankNow.ToString(CultureInfo.InvariantCulture) + " now" : "";
            string set = rankWhenSet > 0 ? "#" + rankWhenSet.ToString(CultureInfo.InvariantCulture) + " when set" : "";
            if (now.Length > 0 && set.Length > 0) return now + ", " + set;
            return now + set;
        }

        // --- the runner's own run on a board (T-0545 slice 2 fixes) ---

        /// The runner's own run on a board: the site's `you` line, else - when
        /// the runner id was not sent (Upload off) - the fastest listed run
        /// that carries the runner's own id. Null: none on this board.
        public static CategoryRun FindYou(CategoryBoardData d, string ownRunnerId)
        {
            if (d == null) return null;
            if (d.You != null) return d.You;
            if (string.IsNullOrEmpty(ownRunnerId)) return null;
            CategoryRun best = null;
            for (int i = 0; i < d.Runs.Count; i++)
            {
                CategoryRun r = d.Runs[i];
                if (r.RunnerId != ownRunnerId || r.TimerMs <= 0) continue;
                if (best == null || r.TimerMs < best.TimerMs) best = r;
            }
            return best;
        }

        /// A listed run is the runner's own: their best on the board, or any
        /// run carrying their runner id.
        public static bool IsOwnRun(CategoryRun you, CategoryRun r, string ownRunnerId)
        {
            if (r == null) return false;
            if (you != null && r.AttemptId == you.AttemptId) return true;
            return !string.IsNullOrEmpty(ownRunnerId) && r.RunnerId == ownRunnerId;
        }

        /// Your best on a board, seconds: their run on the board, else the
        /// local best - but the local attempts do not record a difficulty,
        /// so it is used only on a board of every difficulty (`boardDifficulty`
        /// ""); a board of one difficulty never borrows another one's best. NaN: none.
        public static double YourSeconds(CategoryRun you, string boardDifficulty, double localBest)
        {
            if (you != null && you.TimerMs > 0) return you.TimerMs / 1000.0;
            if (string.IsNullOrEmpty(boardDifficulty) && !double.IsNaN(localBest)) return localBest;
            return double.NaN;
        }

        // --- Compare to ---

        /// The comparison as a runner reads it under the box: "best",
        /// "last", ... or the board runner's name (no my: T-0773).
        public static string CompareName(Reference kind, string boardName)
        {
            switch (kind)
            {
                case Reference.Last: return "last";
                case Reference.Average: return "average";
                case Reference.BestSegments: return "best segments";
                case Reference.Board: return string.IsNullOrEmpty(boardName) ? "a board run" : boardName;
                default: return "best";
            }
        }

        /// The short form for a column head ("VS BEST", "VS SEGS").
        public static string CompareHead(Reference kind, string boardName)
        {
            string n = kind == Reference.BestSegments ? "segs" : kind == Reference.Average ? "avg" : CompareName(kind, boardName);
            return "VS " + n.ToUpperInvariant();
        }

        /// Your own pick to go back to when a board run stops being the
        /// comparison: the current one if it is one of yours, else the one remembered.
        public static Reference RememberOwn(Reference current, Reference remembered)
        {
            return (int)current <= (int)Reference.BestSegments ? current : remembered;
        }

        /// The saved Compare to pick as a kind of your own ("Best", "Last",
        /// "Average", "BestSegments", any case); false for anything else (a
        /// board run is never saved).
        public static bool ParseOwnKind(string text, out Reference kind)
        {
            kind = Reference.Best;
            if (string.IsNullOrEmpty(text)) return false;
            string t = text.Trim();
            if (string.Equals(t, "Best", StringComparison.OrdinalIgnoreCase)) kind = Reference.Best;
            else if (string.Equals(t, "Last", StringComparison.OrdinalIgnoreCase)) kind = Reference.Last;
            else if (string.Equals(t, "Average", StringComparison.OrdinalIgnoreCase)) kind = Reference.Average;
            else if (string.Equals(t, "BestSegments", StringComparison.OrdinalIgnoreCase)) kind = Reference.BestSegments;
            else return false;
            return true;
        }

        /// "1 category" / "2 categories".
        public static string CategoryCount(int n)
        {
            return n.ToString(CultureInfo.InvariantCulture) + (n == 1 ? " category" : " categories");
        }

        /// The verdict as a runner reads it ("" for green: the board only lists verified runs).
        public static string VerdictWord(string verdict)
        {
            switch (verdict)
            {
                case "amber": return "waiting for a moderator";
                case "approved": return "approved by a moderator";
                case "red": return "not accepted";
                default: return "";
            }
        }

        /// The line for a check that failed while an earlier answer is still shown; `sayEmpty`: that
        /// answer had no runs and nothing else on the page says so.
        public static string CheckFailed(string error, bool sayEmpty)
        {
            return (sayEmpty ? "NO RUNS YET. " : "") + "CHECK FAILED: " + error + ".";
        }

        /// The board rows a category page shows in a column `colH` tall (the list itself
        /// draws one more): the room left after the band, the headings, the link row, the
        /// status line (a second line for the Upload hint) and its CHECK NOW row, so BACK
        /// never cuts CHECK NOW (audit r3 I-0260, T-0867). At least 4.
        public static int MenuRows(float colH, float rowH, float checkRowH, bool uploadHint)
        {
            float room = colH - 32f - 30f - 30f - 1f - 34f - 26f - checkRowH - (uploadHint ? 16f : 0f);
            int rows = (int)Math.Floor(room / rowH);
            return rows < 4 ? 4 : rows;
        }
    }
}
