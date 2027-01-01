using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The results screen after a run (maks's idea, docs/backlog.md *Run
    // mode and anti-splicing*: "a results screen after the run").
    //
    // Built once, when a timed run finishes, from the stats as they were
    // BEFORE the run (a gold is judged against the golds before it, as the
    // splits table does) and the run's own split times: the final time
    // against the previous PB, against the chosen comparison, each split
    // with its delta and what it saved or lost, the golds, and the best
    // possible time with this run's golds in it. Run mode adds its code,
    // report and receipt lines (RunModeOutcome).
    //
    // Pure: linked into the tests. Times go through SplitTable's text.
    // ------------------------------------------------------------------
    public struct ResultRow
    {
        public string Name;
        public string Time;          // split time
        public string Delta;         // vs the comparison
        public string Segment;       // this row alone
        public string SavedLost;     // "0.40" / "1.20" (the colour says saved or lost) / "even" / ""
        public string BestSegment;   // the best time for this row alone, this run's counted (T-0742)
        public SplitColour Colour;   // the delta's colour (Gold for a gold)
        public bool Gold;
        public bool Saved;           // SavedLost is a saving
        public bool Lost;
    }

    public sealed class RunResult
    {
        public float Final = float.NaN;
        public float PreviousPb = float.NaN;
        public float CompareFinal = float.NaN;
        public float SumOfBestBefore = float.NaN;
        public float SumOfBestAfter = float.NaN;
        public bool NewPb;
        public bool FirstFinish;
        public bool Tied;
        public int Golds;

        public string Headline = "";      // "1:23.45"
        public string Verdict = "";       // "New personal best by 1.23 s! (was 1:24.68)"
        public string CompareLine = "";   // "vs Best segments: +2.34" ("" when it is the PB)
        public string GoldLine = "";      // "Golds: Cave, End" ("" with one row)
        public string BestPossible = "";  // "1:20.00" (sum of best, this run's golds in)
        public string LoadLine = "";      // "Load-removed time: 1:20.45 (1 load, 4.25 s)." (LoadLine)
        public ResultRow[] Rows = new ResultRow[0];
    }

    /// Run mode's side of a finished attempt (Modules/RunModeModule fills it).
    public sealed class RunModeOutcome
    {
        public int Attempt;
        public string Label = "";        // the category (or the game)
        public string AttemptId = "";
        public string Code = "";         // the last code of the chain
        public bool Online;              // the site's start code arrived
        public bool SendOn;              // [Site] SendRunAttempts
        public bool AntiSplice = true;   // the category shows codes on screen
        public string Report = "";       // RunReport.Summary()
        /// The category's speedrun.com source ("" = none) and its difficulty as words ("" = any): the send (T-1010).
        public string Source = "";
        public string CategoryId = "";   // the website's id of the category ("" none)
        public string Difficulty = "";
        /// Why it is not valid, a few words each, and when (T-0740;
        /// Data/NotValidWords): the panel lists them; empty = valid.
        public readonly List<string> Reasons = new List<string>();
        public readonly List<string> ReasonsWhen = new List<string>();
    }

    /// What became of an attempt's log on its way to the site.
    public enum AttemptUpload { Unknown, Waiting, Retrying, Sent, Refused, TokenBad }

    public static class RunResults
    {
        private const float Epsilon = 0.0005f;

        /// `before`: the stats from before this run; `compare`: the chosen
        /// comparison's split times (null / wrong length = none);
        /// `compareIsPb`: the comparison is the PB (its line would repeat
        /// the verdict); `times`: this run's split times, the end last.
        public static RunResult Build(SplitStats before, float[] compare, bool compareIsPb, string compareName,
                                      float[] times, IList<string> names, int timeDecimals, int deltaDecimals)
        {
            RunResult res = new RunResult();
            int n = before != null ? before.Rows : 0;
            if (n == 0 || times == null || times.Length != n) return res;
            if (compare == null || compare.Length != n) compare = SplitStats.Filled(n);

            float final = times[n - 1];
            res.Final = final;
            res.PreviousPb = before.Pb;
            res.CompareFinal = compare[n - 1];
            res.SumOfBestBefore = before.SumOfBest;
            res.SumOfBestAfter = SumOfBestAfter(before.BestSegments, times);
            res.Headline = SplitTable.Time(final, TimerLayout.HeadlineDecimals(timeDecimals));

            res.FirstFinish = float.IsNaN(before.Pb);
            int cmp = res.FirstFinish ? -1 : Math.Sign(Ms(final) - Ms(before.Pb));
            res.NewPb = res.FirstFinish || cmp < 0;
            res.Tied = !res.FirstFinish && cmp == 0;
            res.Verdict = PbVerdict(final, before.Pb, deltaDecimals);
            res.CompareLine = compareIsPb ? "" : CompareText(compareName, final, compare[n - 1], deltaDecimals);
            res.BestPossible = SplitTable.Time(res.SumOfBestAfter, timeDecimals);

            SplitRow[] rows = new SplitRow[n];
            SplitTable.Fill(before, compare, times, false, final, rows);
            res.Rows = new ResultRow[n];
            List<string> golds = new List<string>();
            for (int i = 0; i < n; i++)
            {
                SplitRow d = rows[i];
                ResultRow r = new ResultRow();
                r.Name = names != null && i < names.Count && names[i] != null ? names[i] : (i == n - 1 ? "End" : "Checkpoint " + (i + 1));
                r.Time = SplitTable.Time(d.Time, timeDecimals);
                r.Delta = SplitTable.Delta(d.Delta, deltaDecimals);
                r.Segment = SplitTable.Time(d.Segment, timeDecimals);
                r.SavedLost = SavedLost(d.SegmentDelta, deltaDecimals);
                float bestSeg = before.BestSegments != null && i < before.BestSegments.Length ? before.BestSegments[i] : float.NaN;
                r.BestSegment = SplitTable.Time(float.IsNaN(bestSeg) ? d.Segment : float.IsNaN(d.Segment) ? bestSeg : Math.Min(bestSeg, d.Segment), timeDecimals);
                r.Saved = !float.IsNaN(d.SegmentDelta) && d.SegmentDelta < -Epsilon;
                r.Lost = !float.IsNaN(d.SegmentDelta) && d.SegmentDelta > Epsilon;
                r.Colour = d.Colour;
                r.Gold = d.Colour == SplitColour.Gold;
                if (r.Gold) golds.Add(r.Name);
                res.Rows[i] = r;
            }
            res.Golds = golds.Count;
            // One row: its gold is the PB, which the verdict already says.
            if (n > 1) res.GoldLine = golds.Count == 0 ? "No golds this run." : (golds.Count == 1 ? "Gold: " : golds.Count + " golds: ") + string.Join(", ", golds.ToArray()) + ".";
            return res;
        }

        /// A run resumed from a checkpoint (practice, T-0036): only the rows
        /// it ran live (after `resumedFrom`, 0-based) - the earlier ones are
        /// the checkpoint state's times - golds among them only, and no PB
        /// verdict: it is never a run.
        public static RunResult BuildPractice(SplitStats before, float[] compare, bool compareIsPb, string compareName,
                                              float[] times, IList<string> names, int resumedFrom, int timeDecimals, int deltaDecimals)
        {
            RunResult res = Build(before, compare, compareIsPb, compareName, times, names, timeDecimals, deltaDecimals);
            int n = res.Rows.Length;
            if (n == 0) return res;
            int first = Math.Max(0, Math.Min(resumedFrom + 1, n - 1));
            res.NewPb = false;
            res.Tied = false;
            res.FirstFinish = false;
            res.Verdict = "From checkpoint " + (resumedFrom + 1) + " - practice, not a PB.";

            ResultRow[] live = new ResultRow[n - first];
            Array.Copy(res.Rows, first, live, 0, live.Length);
            res.Rows = live;
            List<string> golds = new List<string>();
            for (int i = 0; i < live.Length; i++)
                if (live[i].Gold) golds.Add(live[i].Name);
            res.Golds = golds.Count;
            res.GoldLine = golds.Count == 0 ? "No golds this run." : (golds.Count == 1 ? "Gold: " : golds.Count + " golds: ") + string.Join(", ", golds.ToArray()) + ".";

            // Best possible: the rows before the checkpoint were not run now,
            // so only their golds count (this run's time where there is none).
            float[] best = before.BestSegments;
            float sum = 0f;
            for (int i = 0; i < n && !float.IsNaN(sum); i++)
            {
                float seg = SplitStats.SegmentAt(times, i);
                float gold = best != null && i < best.Length ? best[i] : float.NaN;
                float b = float.IsNaN(gold) ? seg : i < first || float.IsNaN(seg) ? gold : Math.Min(gold, seg);
                sum = float.IsNaN(b) ? float.NaN : sum + b;
            }
            res.SumOfBestAfter = sum;
            res.BestPossible = SplitTable.Time(sum, timeDecimals);
            return res;
        }

        /// "New personal best by 1.23 s! (was 1:24.68)", "First finished run -
        /// your personal best.", "Tied your personal best (1:24.68).",
        /// "1.23 s behind your personal best (1:24.68)." - judged to the
        /// millisecond, as the attempts are saved.
        public static string PbVerdict(float final, float previousPb, int decimals)
        {
            if (float.IsNaN(final)) return "";
            if (float.IsNaN(previousPb)) return "First finished run - a new personal best.";
            float d = SplitTable.Diff(final, previousPb);
            string was = SplitTable.Time(previousPb, Math.Max(decimals, 2));
            if (d < 0f) return "New personal best by " + By(-d, decimals) + "! (was " + was + ")";
            if (d == 0f) return "Tied the personal best (" + was + ").";
            return By(d, decimals) + " behind the personal best (" + was + ").";
        }

        /// A finish of `final` is a new PB against `previousPb` (NaN: none yet), to the millisecond as PbVerdict says it.
        public static bool BeatsPb(float final, float previousPb)
        {
            return float.IsNaN(previousPb) || Ms(final) < Ms(previousPb);
        }

        /// "vs Best segments: +2.34", "vs Last run: -0.50"; says so when the
        /// comparison has no time.
        public static string CompareText(string name, float final, float compareFinal, int decimals)
        {
            string who = string.IsNullOrEmpty(name) ? "the comparison" : name;
            if (float.IsNaN(final)) return "";
            if (float.IsNaN(compareFinal)) return "vs " + who + ": no time to compare yet.";
            return "vs " + who + ": " + SplitTable.Delta(SplitTable.Diff(final, compareFinal), decimals);
        }

        /// The run's load-removed time (Data/LoadTimes): "Load-removed time:
        /// 1:20.45 (1 load, 4.25 s)." - shown when the run had loads, or
        /// `always` ([Splits] ResultsLoadTimeAlways); "" otherwise.
        public static string LoadLine(float final, int loads, float loadTime, int timeDecimals, bool always)
        {
            if (float.IsNaN(final)) return "";
            if (loads <= 0 && !always) return "";
            float lrt = LoadClock.Without(final, loads > 0 ? loadTime : 0f);
            return "Load-removed time: " + SplitTable.Time(lrt, TimerLayout.HeadlineDecimals(timeDecimals)) + " (" + LoadClock.Describe(loads, loadTime) + ").";
        }

        /// A row's time against the comparison's: the amount alone ("0.40"), its
        /// colour says saved or lost and the column's heading names it (docs/ux.md:
        /// each fact once, T-0994); "even"; "" when either is unknown.
        public static string SavedLost(float segmentDelta, int decimals)
        {
            if (float.IsNaN(segmentDelta) || float.IsInfinity(segmentDelta)) return "";
            if (Math.Abs(segmentDelta) < Epsilon) return "even";
            return SplitTable.Time(Math.Abs(segmentDelta), decimals);
        }

        /// The sum of best segments with this run's in: each row's gold or
        /// this run's time there, whichever is lower. NaN when a row is
        /// unknown in both.
        public static float SumOfBestAfter(float[] bestBefore, float[] times)
        {
            if (bestBefore == null || times == null || bestBefore.Length != times.Length) return float.NaN;
            float sum = 0f;
            for (int i = 0; i < times.Length; i++)
            {
                float seg = SplitStats.SegmentAt(times, i);
                float gold = bestBefore[i];
                float best = float.IsNaN(gold) ? seg : float.IsNaN(seg) ? gold : Math.Min(gold, seg);
                if (float.IsNaN(best)) return float.NaN;
                sum += best;
            }
            return sum;
        }

        // "1.23 s" under a minute, "1:02.30" above.
        private static string By(float seconds, int decimals)
        {
            string t = SplitTable.Time(seconds, decimals);
            return seconds < 59.5f ? t + " s" : t;
        }

        private static float Ms(float t) { return (float)Math.Round(t * 1000.0) / 1000f; }

        // --- run mode -----------------------------------------------------------

        /// The site's verdict in plain words.
        public static string VerdictWords(string verdict)
        {
            switch (verdict)
            {
                case "green": return "green: checked online";
                case "amber": return "amber: parts checked by the video's codes only";
                case "red": return "red: see its page";
                case "refused": return "refused by the site (uploads/attempts/refused)";
                default: return verdict ?? "";
            }
        }

        /// Where the attempt's log is: `detail` is the verdict (Sent) or
        /// the reason (Retrying, Refused).
        public static string UploadWords(AttemptUpload state, string detail)
        {
            switch (state)
            {
                case AttemptUpload.Waiting: return "waiting to be sent";
                case AttemptUpload.Retrying: return "waiting - " + (string.IsNullOrEmpty(detail) ? "the site is not reachable" : detail);
                case AttemptUpload.Sent: return "sent - " + VerdictWords(detail);
                case AttemptUpload.Refused: return "refused by the site" + (string.IsNullOrEmpty(detail) ? "" : ": " + detail);
                case AttemptUpload.TokenBad: return "waiting - the site does not know this install's token (clear Token in the config)";
                default: return "";
            }
        }

        /// The results' run mode lines: the attempt and its last code, the
        /// report, the receipt. `upload` is UploadWords' text ("" = not
        /// heard of yet); the link is the caller's (it knows the site).
        public static List<string> RunModeLines(RunModeOutcome o, string upload, string link)
        {
            return RunModeLines(o, upload, link, false);
        }

        /// The finish screen's words for an upload that went wrong.
        public const string FinishRefused = "Not uploaded: the site refused this run.";
        public const string FinishTokenBad = "Not uploaded: the site does not know this install. Clear [Site] Token in the overlay's config.";

        /// `finishScreen` (T-0742, the mock's RUN OVER): only what went wrong
        /// with the receipt (refused, the token unknown) - the code box
        /// showed the codes, the attempts line counts the runs, the website
        /// key opens the page, and a run still being sent needs nothing.

        public static List<string> RunModeLines(RunModeOutcome o, string upload, string link, bool finishScreen)
        {
            List<string> lines = new List<string>();
            if (o == null) return lines;
            bool code = o.Code.Length > 0 && o.Code != AttemptChain.NoCode;
            if (finishScreen)
            {
                // Plain words, no mechanism (ux runs 25-28, finding 3); the
                // site's reason is in the log.
                if (!o.SendOn || string.IsNullOrEmpty(upload)) return lines;
                if (upload.StartsWith(UploadWords(AttemptUpload.Refused, null), StringComparison.Ordinal))
                    lines.Add(FinishRefused);
                else if (upload == UploadWords(AttemptUpload.TokenBad, null))
                    lines.Add(FinishTokenBad);
                return lines;
            }
            lines.Add("Run mode attempt " + o.Attempt + (o.Label.Length > 0 ? " (" + o.Label + ")" : "") +
                          (code ? " - last code " + o.Code : "") +
                          (o.Online ? ", online (the site has its start code)." : ", offline - checked by the video's codes only."));
            // A run not valid lists its reasons above (T-0740: said once); the report file has the full text.
            if (o.Report.Length > 0 && o.Reasons.Count == 0) lines.Add("Report: " + o.Report + ".");
            if (!o.SendOn)
                lines.Add("Receipt: not sent - sending attempts is off (the log is in run-reports).");
            else
            {
                lines.Add("Receipt: " + (string.IsNullOrEmpty(upload) ? UploadWords(AttemptUpload.Waiting, null) : upload) + ".");
                if (!string.IsNullOrEmpty(link)) lines.Add("Attempt page: " + link);
            }
            return lines;
        }
    }
}
