using System;
using System.Collections.Generic;
using System.Globalization;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The Practice tab's pure parts (T-0762 stage 1; mock
    // docs/mocks/T-0712-practice.html rev 9): the "Find or create" match,
    // the day bands over a spot's attempts, a spot's best time and the
    // width of the three columns. Pure: linked into the tests.
    // ------------------------------------------------------------------
    public static class SpotFind
    {
        /// The typed letters appear in the spot's name, or its group's, in order (FuzzyFind).
        public static bool Matches(string query, string name, string group)
        {
            if (string.IsNullOrEmpty(query)) return true;
            return FuzzyFind.Score(query, name) >= 0 || FuzzyFind.Score(query, group) >= 0;
        }

        /// ENTER may make a spot: a typed name that no spot already has (case ignored).
        public static bool CanCreate(string query, IList<string> names)
        {
            string q = query == null ? "" : query.Trim();
            if (q.Length == 0) return false;
            for (int i = 0; i < names.Count; i++)
                if (string.Equals(names[i], q, StringComparison.OrdinalIgnoreCase)) return false;
            return true;
        }

        /// The bottom line shows ENTER NEW SPOT HERE: the find line is typing, or lost this very press
        /// to the footer's click (the tab draws before the footer), and ENTER would make a spot.
        public static bool FooterMakesSpot(bool finding, bool pressLatched, bool enterCreates)
        {
            return (finding || pressLatched) && enterCreates;
        }

        /// The latch after one event: it lasts from the press that ended the find through the
        /// release that clicks the footer (a Used MouseDown on the button must not clear it).
        public static bool LatchAfter(bool latched, bool mouseUp)
        {
            return latched && !mouseUp;
        }

        /// ENTER in the find line makes a spot here: a typed name no spot has and nothing listed
        /// matches (`matches` = the spots the letters leave), so ENTER never makes a duplicate or
        /// one when the list already shows what was meant.
        public static bool EnterCreates(string query, int matches, IList<string> names)
        {
            return matches == 0 && CanCreate(query, names);
        }
    }

    public static class OwnRuns
    {
        /// An attempt the Practice tab shows for a spot (TIMES, best time, what CLEAR TIMES removes): the
        /// runner's own, on the spot's current route (a file with no route line counts as current).
        public static bool Shown(Attempt a, string route, Predicate<string> isOwn)
        {
            if (a == null) return false;
            if (a.Route.Length > 0 && a.Route != route) return false;
            return isOwn != null && isOwn(a.RunnerId);
        }

        /// The spot's unfinished runs (unfinished.txt: aborted, restarted, left - always the runner's
        /// own) as attempts for TIMES' ALL list, which folds a run of them into one grey line (mock
        /// T-0712-practice "fast"; PC tester 2026-12-22: an aborted run showed "No attempts"). Not
        /// finished, no recording; on the spot's current route as Shown has it.
        public static void AddUnfinished(IList<UnfinishedAttempt> unfinished, string route, List<Attempt> into)
        {
            if (unfinished == null || into == null) return;
            for (int i = 0; i < unfinished.Count; i++)
            {
                UnfinishedAttempt u = unfinished[i];
                if (u == null) continue;
                if ((u.Route ?? "").Length > 0 && u.Route != (route ?? "")) continue;
                Attempt a = new Attempt();
                a.Completed = false;
                a.RecordedUtc = u.StartedUtc;
                a.Duration = u.Duration;
                a.Route = u.Route ?? "";
                a.Splits = u.Splits != null ? (float[])u.Splits.Clone() : new float[0];
                into.Add(a);
            }
        }
    }

    public static class AttemptDays
    {
        private static readonly string[] Months =
            { "JAN", "FEB", "MAR", "APR", "MAY", "JUN", "JUL", "AUG", "SEP", "OCT", "NOV", "DEC" };

        /// The local day an attempt was recorded; MinValue when its file has no time.
        public static DateTime LocalDay(DateTime recordedUtc)
        {
            if (recordedUtc.Year < 2000) return DateTime.MinValue;
            DateTime u = recordedUtc.Kind == DateTimeKind.Utc ? recordedUtc : DateTime.SpecifyKind(recordedUtc, DateTimeKind.Utc);
            return u.ToLocalTime().Date;
        }

        /// The band over a day's attempts: TODAY, YESTERDAY, "3 OCT", "3 OCT 2025"; "EARLIER" for no time.
        public static string Band(DateTime localDay, DateTime nowLocal)
        {
            if (localDay == DateTime.MinValue) return "EARLIER";
            DateTime today = nowLocal.Date;
            if (localDay == today) return "TODAY";
            if (localDay == today.AddDays(-1)) return "YESTERDAY";
            string s = localDay.Day.ToString(CultureInfo.InvariantCulture) + " " + Months[localDay.Month - 1];
            if (localDay.Year != today.Year) s += " " + localDay.Year.ToString(CultureInfo.InvariantCulture);
            return s;
        }

        /// The attempts newest first (a stable order for equal times): indices into `attempts`.
        public static void NewestFirst(IList<Attempt> attempts, List<int> into)
        {
            into.Clear();
            for (int i = 0; i < attempts.Count; i++) into.Add(i);
            // insertion sort: a spot's attempts are tens, and no closure / comparer allocation
            for (int i = 1; i < into.Count; i++)
            {
                int v = into[i];
                DateTime t = attempts[v].RecordedUtc;
                int j = i - 1;
                while (j >= 0 && attempts[into[j]].RecordedUtc < t) { into[j + 1] = into[j]; j--; }
                into[j + 1] = v;
            }
        }
    }

    public static class SpotBest
    {
        /// The quickest finished attempt's time; NaN with none.
        public static float Best(IList<Attempt> attempts)
        {
            float best = float.NaN;
            for (int i = 0; i < attempts.Count; i++)
            {
                Attempt a = attempts[i];
                if (!a.Completed || a.Duration <= 0f) continue;
                if (float.IsNaN(best) || a.Duration < best) best = a.Duration;
            }
            return best;
        }

        /// The quickest finished attempt recorded before attempt `index` (its RecordedUtc is
        /// earlier); NaN with none. What a time's DELTA is read against.
        public static float BestBefore(IList<Attempt> attempts, int index)
        {
            DateTime at = attempts[index].RecordedUtc;
            float best = float.NaN;
            for (int i = 0; i < attempts.Count; i++)
            {
                Attempt a = attempts[i];
                if (i == index || !a.Completed || a.Duration <= 0f || a.RecordedUtc >= at) continue;
                if (float.IsNaN(best) || a.Duration < best) best = a.Duration;
            }
            return best;
        }

        /// The spot's gold segments, row by row (checkpoints, then the end; NaN where none),
        /// from its checkpoint restarts and unfinished runs alone: what TIMES shows for a spot
        /// with golds and no attempts (T-0844).
        public static float[] Golds(int checkpoints, IList<PracticeSegment> segments, IList<UnfinishedAttempt> unfinished, string route)
        {
            SplitStats st = SplitStats.Build(new Attempt[0], checkpoints);
            if (segments != null && segments.Count > 0) PracticeGolds.Apply(st, segments, route);
            PracticeGolds.ApplyUnfinished(st, unfinished, route);
            return st.BestSegments;
        }

        /// The best attempt's segment at row `r` is also the best segment ever (a gold): the BEST cell is yellow.
        public static bool IsGold(float[] pbSplits, float[] bestSegments, int r)
        {
            if (pbSplits == null || bestSegments == null || r < 0 || r >= pbSplits.Length || r >= bestSegments.Length) return false;
            float seg = r == 0 ? pbSplits[0] : pbSplits[r] - pbSplits[r - 1];
            if (float.IsNaN(seg) || float.IsNaN(bestSegments[r])) return false;
            return Math.Abs(seg - bestSegments[r]) < 0.0005f;
        }

        /// An attempt's time at split row `row` of `rows` (the last row is the end): NaN when it
        /// has none there (recorded before split times were saved, or not reached).
        public static float SplitAt(Attempt a, int row, int rows)
        {
            if (a == null || !a.Completed) return float.NaN;
            if (row == rows - 1) return a.Duration;
            return a.Splits != null && row >= 0 && row < a.Splits.Length ? a.Splits[row] : float.NaN;
        }
    }

    public static class PracticeLayout
    {
        // The Practice tab's pane in units (the T-0712 practice mock's 1080 px): the pane 512 px in, at most 1124 wide,
        // its two frames 84 apart; over the picked spot the name row (42 px), the rule 64 px down, the page words
        // (TIMES | EDIT) 81 px down and 34 high with 26 between them, the tables from 133 px.
        public static readonly float PaneX = MenuFrame.Units(512f), PaneMaxW = MenuFrame.Units(1124f), FrameGap = MenuFrame.Units(84f),
            NameRowH = MenuFrame.Units(42f), RuleDown = MenuFrame.Units(64f), PageDown = MenuFrame.Units(81f), PageH = MenuFrame.Units(34f),
            TablesDown = MenuFrame.Units(133f), PageGap = MenuFrame.Units(26f);
        /// The page words' type (TIMES, EDIT, ALL, KEPT).
        public const int PageSize = 16;

        /// The picked spot's pane (the T-0712 practice mock, T-0898): it starts at `paneX`, is at most
        /// `maxW` wide (the mock's 1124 px, clear of the attempts' bar), and holds two equal frames with
        /// `gap` between them (the rule sits in the middle of that gap).
        public static void Frames(float width, float paneX, float maxW, float gap, out float paneW, out float frameW, out float editX)
        {
            paneW = Math.Min(Math.Max(0f, width - paneX), maxW);
            frameW = Math.Max(0f, (paneW - gap) / 2f);
            editX = paneX + frameW + gap;
        }
    }

    /// The Practice page's time words: minutes always (the T-0712 mock), the places are the timer's Decimals
    /// setting (author, 2026-12-23, T-0922), 0 to 3 of them.
    public static class SpotClock
    {
        /// "0:19.94", "1:12.80", "14:32.10", "1:02:03.40" at 2 decimals; "-" when unknown.
        public static string Time(float t, int decimals)
        {
            if (float.IsNaN(t) || float.IsInfinity(t)) return "-";
            decimals = Places(decimals);
            bool neg = t < 0f;
            long scale = Scale(decimals), u = Units(t, decimals);
            long whole = u / scale, frac = u % scale;
            long h = whole / 3600, m = whole / 60 % 60, s = whole % 60;
            string text = h > 0 ? h.ToString(CultureInfo.InvariantCulture) + ":" + m.ToString("00") + ":" + s.ToString("00")
                                : m.ToString(CultureInfo.InvariantCulture) + ":" + s.ToString("00");
            if (decimals > 0) text += "." + frac.ToString(CultureInfo.InvariantCulture).PadLeft(decimals, '0');
            return neg && u != 0 ? "-" + text : text;
        }

        /// "+0.70", "-1.40", "+1:02.30" at 2 decimals; "" when unknown. Under a minute no minutes, as the
        /// mock's. One that rounds to nothing has no sign: "0.00".
        public static string Delta(float d, int decimals)
        {
            if (float.IsNaN(d) || float.IsInfinity(d)) return "";
            int sign = Sign(d, decimals);
            return (sign < 0 ? "-" : sign > 0 ? "+" : "") + SplitTable.Time(Math.Abs(d), decimals);
        }

        /// -1 ahead, 1 behind, 0 level: read off the shown text's rounding, so a colour never stands on a zero.
        public static int Sign(float d, int decimals)
        {
            if (float.IsNaN(d) || float.IsInfinity(d) || Units(d, Places(decimals)) == 0) return 0;
            return d < 0f ? -1 : 1;
        }

        private static int Places(int decimals) { return Math.Max(0, Math.Min(3, decimals)); }

        private static long Scale(int places) { return places == 0 ? 1 : places == 1 ? 10 : places == 2 ? 100 : 1000; }

        // the size of `t` in the last place shown
        private static long Units(float t, int places) { return (long)Math.Round(Math.Abs(t) * (double)Scale(places)); }
    }

    /// Where a table's columns sit (the mock's spacing rule: a full gap after each column, the last one
    /// ending a small inset before the table's right edge; texts left aligned).
    public static class ColumnLayout
    {
        /// Fills `xs[0..n)`: column 0 starts at `x` (it takes whatever room is left), the others follow from
        /// the right: the last column's content ends `endInset` before `x + width`, each earlier column's
        /// content ends `gaps[i]` before the next one starts. Never left of `x`.
        public static void Place(float[] widths, float[] gaps, int n, float x, float width, float endInset, float[] xs)
        {
            if (n <= 0) return;
            xs[0] = x;
            if (n == 1) return;
            float edge = x + width - endInset;
            for (int i = n - 1; i >= 1; i--)
            {
                xs[i] = edge - widths[i];
                edge = xs[i] - gaps[i - 1];
            }
            for (int i = 1; i < n; i++) if (xs[i] < x) xs[i] = x;
        }

        /// As Place, and column 0 (the names) keeps at least `minFirst` while the gaps can give it room:
        /// they narrow together, never under `minGap` (Practice > TIMES at 1024x768 had no room left for a
        /// split's name, its heading over BEST; tester 2026-12-25). `gaps` is changed to what was used.
        /// Returns column 0's room: the first gap before column 1.
        public static float PlaceFit(float[] widths, float[] gaps, int n, float x, float width, float endInset, float[] xs, float minFirst, float minGap)
        {
            Place(widths, gaps, n, x, width, endInset, xs);
            if (n <= 1) return width;
            float room = xs[1] - gaps[0] - x;
            if (room >= minFirst) return room;
            float rest = endInset, had = 0f;
            for (int i = 1; i < n; i++) rest += widths[i];
            for (int i = 0; i < n - 1; i++) had += gaps[i];
            // the gaps' share of what is left once the names have minFirst, as even as the gaps were
            float spare = width - rest - minFirst;
            float k = had > 0f ? Math.Max(0f, spare) / had : 0f;
            for (int i = 0; i < n - 1; i++) gaps[i] = Math.Max(minGap, Math.Min(gaps[i], gaps[i] * k));
            Place(widths, gaps, n, x, width, endInset, xs);
            return Math.Max(0f, xs[1] - gaps[0] - x);
        }
    }

    /// Whole lines of differing heights in a window that scrolls by whole lines.
    public static class LineFit
    {
        /// Lines from `first` that fit in `avail` (at least one while there is a line).
        public static int Visible(float[] heights, int count, int first, float avail)
        {
            if (count <= 0) return 0;
            if (first < 0) first = 0;
            if (first >= count) first = count - 1;
            float used = 0f;
            int n = 0;
            for (int i = first; i < count; i++)
            {
                if (n > 0 && used + heights[i] > avail + 0.01f) break;
                used += heights[i];
                n++;
            }
            return n;
        }

        /// The last first-line that still shows the end of the list in full (0 when all fit).
        public static int MaxFirst(float[] heights, int count, float avail)
        {
            if (count <= 0) return 0;
            float used = 0f;
            int first = count;
            while (first > 0 && used + heights[first - 1] <= avail + 0.01f) { first--; used += heights[first]; }
            return Math.Min(first, count - 1);
        }
    }

    /// Which attempts the KEPT view shows (the mock's `kept` screen): the pinned first, then the best,
    /// then the last five recordings. Group 0 = not shown.
    public static class KeptPick
    {
        public const int None = 0, Pinned = 1, Best = 2, LastFive = 3, LastCount = 5;

        /// `order` = indices newest first; `kept[i]` an attempt with a recording, `pinned[i]` pinned,
        /// `duration[i]` its time (NaN when unfinished). Fills `group[i]` for every index.
        public static void Pick(IList<int> order, IList<bool> kept, IList<bool> pinned, IList<float> duration, int[] group)
        {
            for (int i = 0; i < group.Length; i++) group[i] = None;
            int best = -1;
            for (int k = 0; k < order.Count; k++)
            {
                int i = order[k];
                if (!kept[i]) continue;
                if (pinned[i]) { group[i] = Pinned; continue; }
                float d = duration[i];
                if (float.IsNaN(d) || d <= 0f) continue;
                if (best < 0 || d < duration[best]) best = i;
            }
            if (best >= 0) group[best] = Best;
            int last = 0;
            for (int k = 0; k < order.Count && last < LastCount; k++)
            {
                int i = order[k];
                if (!kept[i] || group[i] != None) continue;
                group[i] = LastFive;
                last++;
            }
        }
    }

    /// The kept rule on disk (T-0915; decisions.md *The practice tool, decided so far*: recordings kept for the
    /// best, the last five and pinned attempts). An attempt outside KeptPick's groups keeps its times and loses
    /// its recording: the file is rewritten with its header and one position sample (the last; a run file needs
    /// one to parse), so it no longer counts as kept (two samples or more) anywhere. The run the comparison races
    /// now (any Compare to: AVERAGE's nearest attempt is often none of the groups) keeps its recording too, so its
    /// ghost and replay stay (coordinator's call 2026-12-18, in docs/ui-review-list.md for the author).
    public static class RecordingDrop
    {
        /// The header lines a dropped recording keeps: the times, loads, runner, flags, plane and run marks.
        private static readonly string[] HeaderKeys = { "anchor", "recorded", "duration", "route", "splits", "loads", "runner", "flags", "plane", "marks" };

        /// Indices into `attempts` whose recording goes: a recording kept (two samples or more) and in none of
        /// KeptPick's groups and not `compared` (the comparison's index, -1 none). `pinned[i]` = pinned; `order` is
        /// scratch. `into` is cleared first.
        public static void Drops(IList<Attempt> attempts, IList<bool> pinned, int compared, List<int> order, List<int> into)
        {
            into.Clear();
            int n = attempts.Count;
            if (n == 0) return;
            AttemptDays.NewestFirst(attempts, order);
            bool[] kept = new bool[n];
            bool[] pins = new bool[n];
            float[] dur = new float[n];
            int[] group = new int[n];
            for (int i = 0; i < n; i++)
            {
                Attempt a = attempts[i];
                // A run that was not saved takes no place: the best and the last five are counted over the files.
                kept[i] = a.Samples.Count >= 2 && !a.NotSaved;
                pins[i] = kept[i] && i < pinned.Count && pinned[i];
                dur[i] = a.Completed ? a.Duration : float.NaN;
            }
            KeptPick.Pick(order, kept, pins, dur, group);
            for (int i = 0; i < n; i++) if (kept[i] && group[i] == KeptPick.None && i != compared) into.Add(i);
        }

        /// An attempt's file without its recording, from the attempt in memory. Null when it has no position sample.
        public static string Strip(Attempt a)
        {
            if (a.Samples.Count == 0) return null;
            string[] head = AttemptFormat.Header(a).Split('\n');   // ends in a line end: its last one is empty
            RunText last = new RunText(64);
            AttemptLines.Sample(last, a.Samples[a.Samples.Count - 1]);
            head[head.Length - 1] = last.ToString();
            return Strip(head);
        }

        /// A run file's text without its recording: the header lines HeaderKeys names and the last position
        /// sample, nothing else. Null when the text has no position sample (not an attempt).
        public static string Strip(string[] lines)
        {
            System.Text.StringBuilder b = new System.Text.StringBuilder();
            string lastSample = null;
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                int bar = line.IndexOf('|');
                string key = bar < 0 ? line : line.Substring(0, bar);
                if (key == "s") { lastSample = line; continue; }
                for (int k = 0; k < HeaderKeys.Length; k++)
                    if (key == HeaderKeys[k]) { b.Append(line).Append('\n'); break; }
            }
            if (lastSample == null) return null;
            b.Append(lastSample).Append('\n');
            return b.ToString();
        }
    }

    /// The pinned attempts of a spot: one file name a line (runs/<id>/pinned.txt).
    public static class PinFile
    {
        public static void Parse(string text, HashSet<string> into)
        {
            into.Clear();
            if (string.IsNullOrEmpty(text)) return;
            string[] lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string l = lines[i].Trim();
                if (l.Length > 0) into.Add(l);
            }
        }

        public static string Write(HashSet<string> pins)
        {
            System.Text.StringBuilder b = new System.Text.StringBuilder();
            foreach (string p in pins) b.Append(p).Append('\n');
            return b.ToString();
        }
    }

    /// What Views leaves out because the T-0712 mock has no row for it (author, 2026-12-17: "1:1 with the mock"; the
    /// code and the settings stay, T-0886). One place to switch it back; the held review is T-0916.
    public static class ViewsMock
    {
        /// REPLAY's WATCH band and the paragraphs under it: the camera's description, the arms note, the clock's time
        /// slider and its action row, the Replay bar values chooser (Dev), the key help (the keys are on the replay bar and Settings > KEYS). The one
        /// Comparison run WATCH row stays: the replay's only start for the comparison run.
        public static readonly bool ShowWatchDetails = false;
        /// RUN LINES' checkpoint label: the mock has TIME, DELTA and SPEED ticks on one line. Off: SEGMENT, the other
        /// stats (health, stamina ... armor), the Items fold and the layout rows (one line per group, joins) - the
        /// values stay saved but no longer draw (T-0901; the held review is T-0916; the drawn label is MarkSpec.Limited).
        public static readonly bool ShowLabelExtras = false;
        /// WORLD's Zones row (ALL / NEXT ONLY / OFF, moved from Practice by T-0782): the mock has no row for it. Off: the row
        /// is not drawn, the setting stays (T-0930; the held review is T-0916).
        public static readonly bool ShowZonesRow = false;
    }

    /// What the Practice pane leaves out because the T-0712 mock has no row for it (author, 2026-12-17:
    /// "match the mock for now"; the code and the settings stay, T-0896). One place to switch them back.
    public static class PracticeMock
    {
        /// EDIT's MORE fold (spawn coordinates, cave, quick / full load, keep loaded, the website link).
        public static readonly bool ShowMore = false;
        /// The notes under the Start and On the site rows (what the start holds, the site's count).
        public static readonly bool ShowRowNotes = false;
        /// The pane's foot line shows the run's answer ("finished 00:10.918 NEW BEST") and the "-> spot" breadcrumb.
        public static readonly bool ShowRunAnswer = false;

        /// The ONLINE picked pane (T-0935): the mock's is the name with BY, the rule and two plain tables. Off: the DOWNLOADED
        /// tag line, the SPLITS / TOP TIMES bands over the tables, and the DUPLICATE / REMOVE actions of a downloaded copy
        /// (REMOVE stays reachable from nowhere else: the held review is T-0914; the code and the copies stay).
        public static readonly bool ShowOnlineExtras = false;

        /// The LOCAL / ONLINE words: the mock's .sub 22 px is the kit's size 16, the same as Views' page row (T-0929).
        public const int PageWordSize = 16;

        /// How long a status stays on the pane's foot (T-0933: a finished "Deleted." stayed for good).
        public const float StatusSeconds = 8f;

        /// A status of this age (seconds since it was set) is still shown.
        public static bool StatusLive(float age) { return age < StatusSeconds; }

        /// The status that does not fade (T-0933): the autosave failure while spots are still unsaved.
        /// A finished action's status fades (the typing prompt went in T-1068: the open Group list is the prompt).
        public const string AutosaveFailedPrefix = "Autosave failed";
        public static bool StatusLasts(string status, int unsaved)
        {
            return unsaved > 0 && status != null && status.StartsWith(AutosaveFailedPrefix);
        }

        /// A status line the pane's foot shows: the "-> name" breadcrumb is the mock's no.
        public static bool ShowsStatus(string status)
        {
            if (string.IsNullOrEmpty(status)) return false;
            return ShowRunAnswer || !status.StartsWith("-> ", StringComparison.Ordinal);
        }
    }
}
