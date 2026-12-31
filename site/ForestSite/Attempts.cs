using System.Globalization;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using ForestOverlay.Data;
using Microsoft.Data.Sqlite;

namespace ForestSite;

// ------------------------------------------------------------------
// Run mode attempts (docs/run-mode.md, phase 2: codes and receipts).
//
// The plugin asks for a nonce when an attempt starts, sends the chain's
// head about once a minute (a checkpoint, timed by this server's clock)
// and the whole log when the attempt ends - finished or reset. The log is
// replayed (src/Data/AttemptChain, linked in) and judged against what the
// server saw during the run (Judge). Logs are never replaced: a second
// upload of the same attempt must be the same text.
//
//   <data>/attempts/<id>.log.gz
//
// A runner's starts and logs are capped per day (MaxAttemptsPerDay,
// MaxLogBytesPerDay): past them a 413, which the plugin sets aside and
// never retries (Data/SiteProtocol.Classify).
// ------------------------------------------------------------------
public sealed class Attempts
{
    /// The nonce must be folded this soon after the attempt starts, or the
    /// start is only checked by the video.
    public const long NonceWithinMs = 30_000;
    /// A stretch longer than this with no checkpoint is checked by the video only.
    public const long MaxGapMs = 150_000;
    /// How late a checkpoint (or the log) may reach the server: the request's
    /// own trip, a slow answer to the nonce request.
    public const long LateMs = 45_000;
    /// How early: the PC's clock against the server's, the nonce's trip.
    public const long EarlyMs = 5_000;
    /// The two clocks may drift this much (a fraction of the time between).
    public const double Drift = 0.01;
    public const long MinCheckpointGapMs = 20_000;
    public const int MaxCheckpoints = 600;
    public const long DayMs = 86_400_000;

    /// Per runner, over the last 24 hours (security audit, 2026-10-04: the
    /// address limit alone let one address write tens of GB of logs a day).
    /// Run mode sends a receipt for every attempt, resets included
    /// (docs/run-mode.md): a runner resetting every 10 s for 8 hours makes
    /// ~2,900 attempts, a reset's log is a few KB and an hour's run ~4 MB -
    /// heavy real use stays far under both. Settable for the tests.
    public int MaxAttemptsPerDay { get; set; } = 5_000;
    public long MaxLogBytesPerDay { get; set; } = 2L * 1024 * 1024 * 1024;

    private readonly Store _store;
    private readonly string _dir;
    private readonly Func<long> _now;
    private readonly Categories _categories;

    public Attempts(Store store, string dataDir, Func<long> nowMs = null, Categories categories = null)
    {
        _store = store;
        _categories = categories;
        _dir = Path.Combine(dataDir, "attempts");
        _now = nowMs ?? (() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        using var c = store.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS attempts (
  id TEXT PRIMARY KEY, runner_id TEXT NOT NULL, category TEXT NOT NULL, spot_id TEXT NOT NULL,
  nonce TEXT, issued_ms INTEGER, log_ms INTEGER, end_reason TEXT, end_ms INTEGER, final_timer_ms INTEGER,
  steps INTEGER, verdict TEXT, why TEXT, log_bytes INTEGER);
CREATE INDEX IF NOT EXISTS attempts_runner ON attempts (runner_id);
CREATE INDEX IF NOT EXISTS attempts_category ON attempts (category, end_reason);
CREATE TABLE IF NOT EXISTS checkpoints (
  attempt_id TEXT NOT NULL, step INTEGER NOT NULL, head TEXT NOT NULL, received_ms INTEGER NOT NULL,
  PRIMARY KEY (attempt_id, step));
CREATE TABLE IF NOT EXISTS attempt_items (
  attempt_id TEXT NOT NULL, kind TEXT NOT NULL, text TEXT NOT NULL, PRIMARY KEY (attempt_id, kind, text));
CREATE TABLE IF NOT EXISTS allowed_code (
  kind TEXT NOT NULL, text TEXT NOT NULL, by TEXT NOT NULL, at INTEGER NOT NULL, PRIMARY KEY (kind, text));";
        cmd.ExecuteNonQuery();
        // The daily byte cap's count (older databases: the column; their
        // logs count as attempts only).
        if (!Store.HasColumn(c, "attempts", "log_bytes"))
        {
            using var alter = c.CreateCommand();
            alter.CommandText = "ALTER TABLE attempts ADD COLUMN log_bytes INTEGER;";
            alter.ExecuteNonQuery();
        }
        // A moderator's hand approval of an amber attempt (T-0456).
        if (!Store.HasColumn(c, "attempts", "approved_by"))
        {
            using var alter = c.CreateCommand();
            alter.CommandText = "ALTER TABLE attempts ADD COLUMN approved_by TEXT; ALTER TABLE attempts ADD COLUMN approved_ms INTEGER;";
            alter.ExecuteNonQuery();
        }
        // Held back by the runner (T-0292): off every list until released.
        if (!Store.HasColumn(c, "attempts", "held"))
        {
            using var alter = c.CreateCommand();
            alter.CommandText = "ALTER TABLE attempts ADD COLUMN held INTEGER NOT NULL DEFAULT 0; ALTER TABLE attempts ADD COLUMN released_ms INTEGER;";
            alter.ExecuteNonQuery();
        }
    }

    public sealed record Answer(int Status, object Body);

    private static Answer Fail(int status, string error) => new(status, new { error });

    // --- the plugin -------------------------------------------------------

    /// An attempt starts: a nonce for it. A retry (the answer was lost)
    /// gets the same nonce; someone else's id is refused.
    public Answer Start(string runner, string id, string category, string spot, bool hold = false)
    {
        if (!AttemptChain.IsAttemptId(id)) return Fail(400, "attempt must be a- and 16 lowercase hex digits");
        var row = Row(id);
        if (row != null)
        {
            if (row.Runner != runner) return Fail(409, "this attempt id is someone else's");
            if (row.Nonce == null || row.LogMs != null) return Fail(409, "this attempt has ended");
            return new(200, new { nonce = row.Nonce, again = true });
        }
        long started = (long)_store.Scalar("SELECT COUNT(*) FROM attempts WHERE runner_id = $r AND issued_ms >= $since",
                                           ("$r", runner), ("$since", _now() - DayMs));
        if (started >= MaxAttemptsPerDay) return Fail(413, DailyLimit());
        string nonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
        _store.Update(@"INSERT INTO attempts (id, runner_id, category, spot_id, nonce, issued_ms, held)
                        VALUES ($id, $r, $c, $s, $n, $t, $h)",
            ("$id", id), ("$r", runner), ("$c", Short(category, 60)), ("$s", Short(spot, 40)), ("$n", nonce), ("$t", _now()), ("$h", hold ? 1 : 0));
        return new(200, new { nonce });
    }

    /// The head after `step`, sent during the attempt.
    public Answer Checkpoint(string runner, string id, int step, string head)
    {
        var row = Row(id);
        if (row == null || row.Runner != runner) return Fail(404, "no such attempt of yours");
        if (row.LogMs != null) return Fail(409, "this attempt has ended");
        if (step < 1 || head == null || head.Length != 64 || !head.All(Uri.IsHexDigit)) return Fail(400, "expected { step, head }");
        long now = _now();
        long count = (long)_store.Scalar("SELECT COUNT(*) FROM checkpoints WHERE attempt_id = $id", ("$id", id));
        if (count >= MaxCheckpoints) return Fail(413, "too many checkpoints");
        object last = _store.Scalar("SELECT MAX(received_ms) FROM checkpoints WHERE attempt_id = $id", ("$id", id));
        if (last is long l && now - l < MinCheckpointGapMs) return Fail(429, "checkpoints come once a minute");
        int added = _store.Update(@"INSERT INTO checkpoints (attempt_id, step, head, received_ms) VALUES ($id, $s, $h, $t)
                                    ON CONFLICT DO NOTHING",
            ("$id", id), ("$s", step), ("$h", head.ToLowerInvariant()), ("$t", now));
        return added == 1 ? new(200, new { ok = true }) : Fail(409, "a checkpoint for this step is in already");
    }

    /// The attempt's log, at its end. An offline attempt (no Start) is
    /// taken too - judged amber.
    public Answer Log(string runner, string id, string text, bool hold = false)
    {
        if (!AttemptChain.IsAttemptId(id)) return Fail(400, "not an attempt id");
        // One log of an attempt at a time: two first uploads at once both
        // found none in and both were written - the last file and the first
        // verdict (security audit, 2026-10-11).
        lock (_logGates[Convert.ToInt32(id.Substring(14), 16) % _logGates.Length])
            return LogOnce(runner, id, text, hold);
    }

    private readonly object[] _logGates = Enumerable.Range(0, 64).Select(_ => new object()).ToArray();

    private Answer LogOnce(string runner, string id, string text, bool hold)
    {
        var row = Row(id);
        if (row != null && row.Runner != runner) return Fail(409, "this attempt id is someone else's");
        if (row?.LogMs != null)
        {
            if (AttemptChain.StripPerf(LogText(id)) != AttemptChain.StripPerf(text)) return Fail(409, "this attempt's log is in already; logs are never replaced");
            // The verdict as the first answer gave it (the report and the category count),
            // not the stored receipt alone: a lost answer must not turn a red run green.
            var kept = JudgedLog(id, row);
            return new(200, new { verdict = kept.Verdict, why = kept.Why, existing = true });
        }
        long bytes = System.Text.Encoding.UTF8.GetByteCount(text ?? "");
        var (logs, sent) = LogsToday(runner);
        if (logs >= MaxAttemptsPerDay || sent + bytes > MaxLogBytesPerDay) return Fail(413, DailyLimit());

        var r = AttemptChain.Read(text);
        if (r.Error != null) return Fail(400, "the log does not read: " + r.Error);
        if (r.AttemptId != id) return Fail(400, "the log is another attempt's");
        if (r.RunnerId != runner) return Fail(400, "the log names another runner");

        long now = _now();
        var cps = Checkpoints(id);
        var (verdict, why) = Judge(r, row?.Nonce, row?.IssuedMs ?? 0, cps, now);

        Store.WriteGz(Path.Combine(_dir, id + ".log.gz"), text);
        if (row == null)
            _store.Update(@"INSERT INTO attempts (id, runner_id, category, spot_id, held) VALUES ($id, $r, $c, $s, $h)",
                ("$id", id), ("$r", runner), ("$c", Short(r.Category, 60)), ("$s", Short(r.SpotId, 40)), ("$h", hold ? 1 : 0));
        else if (hold && !row.Held && row.ReleasedMs == null)
            _store.Update("UPDATE attempts SET held = 1 WHERE id = $id", ("$id", id));   // held when the log says so, though the start did not
        _store.Update(@"UPDATE attempts SET log_ms = $t, end_reason = $e, end_ms = $em, final_timer_ms = $ft, steps = $n,
                        verdict = $v, why = $w, log_bytes = $b WHERE id = $id",
            ("$id", id), ("$t", now), ("$e", r.Ended ? Short(r.EndReason, 80) : "no end"), ("$em", r.Ended ? r.EndMs : r.LastMs),
            ("$ft", r.FinalTimerMs), ("$n", r.Steps.Count), ("$v", verdict), ("$w", string.Join("\n", why)), ("$b", bytes));
        // The performance section (T-0953), outside the chain: kept for the admin page; a bad one is skipped.
        if (r.Perf.Length > 0) _store.Perf.Ingest("attempt", id, runner, r.Plugin, r.Perf);
        var report = RunReport.Parse(r.Report);
        foreach (var (kind, item) in Items(report))
            _store.Update("INSERT INTO attempt_items (attempt_id, kind, text) VALUES ($id, $k, $t) ON CONFLICT DO NOTHING",
                ("$id", id), ("$k", kind), ("$t", Short(item, 200)));
        var (category, mark, _) = CategoryOf(Row(id), report);
        var (overall, all) = Overall(verdict, why, r.Report, Allowed(), category, Texts(Implausibles(r)), OffRule(r, category), mark);
        return new(200, new { verdict = overall, why = all });
    }

    /// The runner's logs taken in the last 24 hours: how many, how many bytes.
    private (long count, long bytes) LogsToday(string runner)
    {
        using var c = _store.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*), COALESCE(SUM(log_bytes), 0) FROM attempts WHERE runner_id = $r AND log_ms >= $since";
        cmd.Parameters.AddWithValue("$r", runner);
        cmd.Parameters.AddWithValue("$since", _now() - DayMs);
        using var r = cmd.ExecuteReader();
        r.Read();
        return (r.GetInt64(0), r.GetInt64(1));
    }

    /// The refusal past the daily caps (413: the plugin keeps the file in
    /// uploads/attempts/refused with this reason and does not retry it).
    private string DailyLimit() =>
        "this runner reached the site's daily limit for run mode attempts (" + MaxAttemptsPerDay.ToString("N0", CultureInfo.InvariantCulture) +
        " attempts or " + (MaxLogBytesPerDay / (1024.0 * 1024 * 1024)).ToString("0.#", CultureInfo.InvariantCulture) +
        " GB of logs in 24 hours) - not stored";

    /// The category an attempt is judged by, its start's (Categories.Started,
    /// T-2833), and what the moderators should see about the report's.
    private (RunCategory category, string mark, bool settled) CategoryOf(AttemptRow row, RunReport r) =>
        _categories == null ? (null, null, true) : _categories.Started(row.Category, row.IssuedMs ?? row.LogMs ?? _now(), row.IssuedMs != null, r);

    /// The verdict over the three parts: the receipt (Judge), what the game
    /// cannot do (Implausibles: amber, after the receipt's lines) and what
    /// ran (JudgeReport + the category), the report's problems last. A
    /// category without the anti-splice codes (author, 2026-10-02: optional
    /// per category) does not judge the recording's timing - only a log
    /// that contradicts the site, or run mode's flags - but the log's
    /// plausibility always counts (T-0476: nothing a client or a category
    /// switches off); one that does not accept amber turns amber red.
    /// `offRule` (StartEnd, T-0536): a finished run whose clock did not
    /// start or end where its category says is red, codes or not.
    public static (string verdict, List<string> why) Overall(string receipt, IEnumerable<string> receiptWhy, string reportText,
                                                            ISet<(string, string)> allowed, RunCategory category,
                                                            IList<string> implausible = null, IList<string> offRule = null, string mark = null)
    {
        var (level, findings) = JudgeReport(reportText, allowed, null, category, mark);
        var why = new List<string>();
        if (category != null && !category.AntiSplice)
        {
            if (receipt == "red") why.AddRange(receiptWhy);
            else receipt = "green";
            why.Add(category.Name + " does not use the anti-splice codes: the recording's timing is not checked.");
        }
        else why.AddRange(receiptWhy);
        if (implausible != null && implausible.Count > 0)
        {
            receipt = Worst(receipt, "amber");
            why.AddRange(implausible);
        }
        if (offRule != null && offRule.Count > 0)
        {
            receipt = "red";
            why.AddRange(offRule);
        }
        why.AddRange(findings.Where(f => f.Level == "bad" || f.Level == "pending" || f.Level == "warn").Select(f => f.Text));
        string verdict = Worst(receipt, level);
        if (verdict == "amber" && category != null && !category.AmberAccepted)
        {
            verdict = "red";
            why.Add(category.Name + " does not accept attempts checked by the video's codes only.");
        }
        return (verdict, why);
    }

    public static string Worst(string a, string b) =>
        a == "red" || b == "red" ? "red" : a == "amber" || b == "amber" ? "amber" : a ?? b;

    // --- reads ------------------------------------------------------------

    /// The public view of an attempt (reports are public - docs/run-mode.md).
    /// `viewer`: the runner reading it (null: signed out), for their own best among the
    /// comparisons; `speedrun`: speedrun.com's runs, so the place is the board page's.
    public object View(string id, string viewer = null, SpeedrunRuns speedrun = null)
    {
        var row = Row(id);
        if (row == null) return null;
        string name = _store.Scalar("SELECT name FROM runners WHERE id = $id", ("$id", row.Runner)) as string ?? "";
        var cps = Checkpoints(id);
        Judged j = row.LogMs != null ? JudgedLog(id, row) : null;
        var cat = PublishedCategory(row.Category);
        return new
        {
            id, runner = row.Runner, runnerName = name, category = row.Category, categoryId = cat?.Id ?? "", categoryName = cat?.Name ?? "", spot = row.Spot,
            plugin = j?.Plugin, started = j?.Started, startedAt = j?.StartedAt, mode = j?.Mode, start = j?.Start,
            online = row.Nonce != null, issued = Iso(row.IssuedMs), received = Iso(row.LogMs), checkpoints = cps.Count,
            ended = row.LogMs != null, endReason = row.EndReason, durationMs = row.EndMs, finalTimerMs = row.FinalTimerMs,
            steps = row.Steps, flags = j?.Flags ?? 0, verdict = j?.Verdict ?? "running", why = j?.Why ?? Lines(row.Why),
            recording = j?.Recording, findings = j?.Findings,
            // The category's own rules the attempt broke (spot, start state, start / end; T-0872): red, under the verdict.
            offRule = j?.OffRule ?? new string[0], checks = j?.Checks, rules = j != null ? j.Category : Categories.View(cat), rulesEnd = j != null ? j.End : EndOf(cat), moves = j?.Moves, rundown = j?.Rundown,
            events = j?.Events, eventGroups = j?.EventGroups, report = j?.Report, loads = j?.Loads, path = j?.Path,
            modApi = j?.ModApi ?? false, mods = j?.Mods ?? "",
            approved = row.ApprovedBy != null,
            // Held back by the runner (T-0292): the page says so, and since when it is shown.
            held = row.Held, heldUntil = Iso(row.ReleasedMs),
            // Six characters; four in a log from before T-0479 (the page's code box). Null with no log
            // yet: the server is not told the plugin's version until then (I-0060).
            codeLength = j == null ? (int?)null : CodeLengthOf(j),
            // The run's own splits and what they are read against (T-1303; PlaceOf).
            splits = j?.Splits.Select(s => new { name = SplitName(s.Key), timerMs = s.Ms }).ToList(),
            board = j == null ? null : PlaceOf(id, row, j, viewer, speedrun),
            officialRefusal = row.LogMs != null ? OfficialRefusal(row.Nonce, row.EndMs, row.FinalTimerMs) : null,
        };
    }

    /// The saved run a finished attempt became, for Runs.MarksOf: whose, the segments it can be
    /// saved under (its spot, a category's new game), its timer and, by the runner's own clock, the
    /// first and the last moment that timer can have started. Null: not finished, or its log does not say when.
    public sealed record SavedRun(string Runner, string[] Segments, long TimerMs, DateTime FirstUtc, DateTime LastUtc);

    public SavedRun RunOf(string id)
    {
        AttemptRow row = Row(id);
        if (row?.LogMs == null || row.EndReason != "finished" || !(row.FinalTimerMs > 0) || row.EndMs == null) return null;
        if (!DateTime.TryParse(JudgedLog(id, row)?.Started, CultureInfo.InvariantCulture,
                               DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime started)) return null;
        string category = ForestOverlay.Data.OwnRunData.SegmentId(PublishedCategory(row.Category)?.Id ?? row.Category);
        return new SavedRun(row.Runner, new[] { row.Spot ?? "", category }, row.FinalTimerMs.Value,
                            started, started.AddMilliseconds(Math.Max(0, row.EndMs.Value - row.FinalTimerMs.Value)));
    }

    // --- a run's page: its splits, its place, its comparisons (T-1303) --------------

    /// A category's end event in words.
    private static string EndOf(RunCategory cat) => cat == null ? null : Categories.EndWords(cat.EndEvent);

    /// The published category an attempt names, by id or (an older log) by name; null = none.
    private RunCategory PublishedCategory(string category) =>
        _categories?.Published().FirstOrDefault(c => c.Id == category || string.Equals(c.Name, category, StringComparison.OrdinalIgnoreCase));

    /// A split of a run: the timer there and the run mark of that moment
    /// ("cave-exit-cave01|1", RunMarks; "" when no mark fits). A log's `split`
    /// line has no name, and each runner sets their own split points.
    public sealed record SplitRow(long Ms, string Key);

    /// How far a mark's timer may be from the split's: both are read in the
    /// frame of the event, so a frame or two.
    public const long SplitMarkMs = 50;

    /// The most splits read from a log, and the longest mark name: far over any
    /// route's and any game name, so only a made-up log meets them. Its splits
    /// are kept with every verdict and each names its mark (T-1303).
    public const int MaxSplitRows = 200, MaxMarkName = 80;

    /// The log's splits before its end, in order, each with the nearest mark.
    /// Looked up, not scanned: a made-up log can hold a hundred thousand of both.
    public static SplitRow[] SplitRows(AttemptChain.Replay r)
    {
        // One mark per timer reading, the log's first, by time.
        var marks = r.Marks.Where(m => m.Name.Length <= MaxMarkName && RunMarks.IsMark(m.Name)).GroupBy(m => m.TimerMs).Select(g => g.First()).OrderBy(m => m.TimerMs).ToArray();
        long[] times = marks.Select(m => m.TimerMs).ToArray();
        var keys = new string[marks.Length];   // one text per mark, however many splits it names
        return r.SplitLines.Where(s => s.TimerMs > 0 && (r.FinalTimerMs < 0 || s.TimerMs < r.FinalTimerMs)).Take(MaxSplitRows).Select(s =>
        {
            int at = Array.BinarySearch(times, s.TimerMs);
            if (at < 0)
            {
                at = ~at;   // the first later one; the one before it when that is as near
                if (at == times.Length || (at > 0 && s.TimerMs - times[at - 1] <= times[at] - s.TimerMs)) at--;
            }
            bool fits = at >= 0 && Math.Abs(times[at] - s.TimerMs) <= SplitMarkMs;
            return new SplitRow(s.TimerMs, fits ? keys[at] ??= marks[at].Name + "|" + marks[at].N : "");
        }).ToArray();
    }

    /// A mark in a runner's words: "Cave 6 exit", "Found Timmy", "Built log
    /// cabin"; the second time "Cave 6 exit (2)". "" for a split with no mark.
    public static string SplitName(string key)
    {
        int bar = (key ?? "").IndexOf('|');
        if (bar < 0) return "";
        string name = key.Substring(0, bar), n = key.Substring(bar + 1);
        string text = null;
        foreach (var (general, word) in new[] { (EventNames.CaveEnter, " entry"), (EventNames.CaveExit, " exit") })
            if (name.StartsWith(general + "-", StringComparison.Ordinal))
            {
                int at = Array.IndexOf(EventNames.Caves, name.Substring(general.Length + 1));
                if (at >= 0) text = EventNames.CaveLabels[at].Split(" - ")[0].Split(" (")[0] + word;
            }
        if (text == null && name.StartsWith("keycard-door-", StringComparison.Ordinal)) text = "Keycard door";
        if (text == null && name.StartsWith("end-button", StringComparison.Ordinal)) text = "End button";
        if (text == null && name.StartsWith("item-", StringComparison.Ordinal)) { name = name.Substring(5); if (name.Length > 0) text = ItemWords.SaySlug(name); }
        if (text == null && name.StartsWith("crafted-", StringComparison.Ordinal)) text = ReplayActions.Words(RunAudit.Crafted, ItemWords.SaySlug(name.Substring(8)));
        if (text == null && name.StartsWith("built-", StringComparison.Ordinal)) text = ReplayActions.Words(RunAudit.Built, name.Substring(6).Replace('-', '_'));
        if (name.Length == 0) return "";
        if (text == null && RunAudit.Label(name) is var label && label != name) text = label;
        text ??= char.ToUpperInvariant(name[0]) + name.Substring(1).Replace('-', ' ');
        return n == "1" ? text : text + " (" + n + ")";
    }

    /// Another run's times at this run's splits, the end last; -1 unknown. By
    /// the mark where both name one; a split without a name by its number,
    /// when both runs have as many (as RunsBoard.Cumulative reads a board).
    public static long[] TimesAt(SplitRow[] rows, SplitRow[] other, long otherTimer)
    {
        var t = new long[rows.Length + 1];
        var named = new Dictionary<string, int>();
        for (int i = 0; i < other.Length; i++) named.TryAdd(other[i].Key, i);
        for (int i = 0; i < rows.Length; i++)
        {
            int at = rows[i].Key.Length > 0 && named.TryGetValue(rows[i].Key, out int found) ? found : -1;
            if (at < 0 && other.Length == rows.Length && (rows[i].Key.Length == 0 || other[i].Key.Length == 0)) at = i;
            t[i] = at >= 0 ? other[at].Ms : -1;
        }
        t[rows.Length] = otherTimer;
        return t;
    }

    /// Each segment of cumulative times; -1 where either end is unknown.
    /// A time no later than one before it (a split out of order) has no segment.
    public static long[] SegmentsOf(long[] t)
    {
        long last = 0;
        return t.Select((x, i) =>
        {
            if (x < 0 || (x <= last && i > 0)) return -1;
            long seg = i > 0 && t[i - 1] < 0 ? -1 : x - last;
            last = x;
            return seg;
        }).ToArray();
    }

    /// Where a finished run stands on its category's board, and the runs its
    /// splits are read against: the record (the next runner's when it is the
    /// record itself), the viewer's own best, the best segments. Null when the
    /// category is not published (drafts are never named) or the run did not finish.
    /// place 0: not on the board; `best` then is the runner's run that is.
    private object PlaceOf(string id, AttemptRow row, Judged j, string viewer, SpeedrunRuns speedrun)
    {
        if (row.EndReason != "finished" || row.FinalTimerMs is not > 0 || PublishedCategory(row.Category) is not { } cat) return null;
        string[] offered = CategoryBoardOf(cat.Id, null, null, null, 0).Offered;
        string difficulty = OnBoard(BriefOf(id, row).Difficulty);
        if (Array.IndexOf(offered, difficulty) < 0) difficulty = "";
        var b = CategoryBoardOf(cat.Id, difficulty, null, viewer, OfficialRead);

        var persons = _store.Persons();
        string person = Store.PersonOf(persons, row.Runner);
        bool Theirs(string runnerId, string[] team) => team != null ? team.Contains(person) : runnerId == person;
        var judged = BoardRuns(cat, OfficialStamp(_categories.Published()));
        string team = null;
        if (CoopRun.Is(cat))
        {
            // A team's run stands on the board as its slowest player's attempt.
            judged = Teams(judged, persons);
            var teamRun = judged.FirstOrDefault(r => r.Accepted && r.Ids.Contains(id));
            id = teamRun?.Id ?? id;
            team = teamRun?.Runner;
        }
        var runs = judged.Where(r => r.Accepted && (difficulty.Length == 0 || OnBoard(r.Difficulty) == difficulty))
            .ToDictionary(r => r.Id);
        bool accepted = runs.ContainsKey(id);
        int place = 0;
        object best = null;
        if (accepted)
        {
            if (speedrun != null && Merges(b))
            {
                // The run itself, else its team's better one, else the runner's: someone in two teams has two rows.
                var rows = MergedRows(b, speedrun);
                var at = rows.FirstOrDefault(r => r.AttemptId == id) ?? rows.FirstOrDefault(r => team != null && r.Team != null && SpeedrunRuns.TeamKey(r.Team) == team)
                         ?? rows.FirstOrDefault(r => Theirs(r.RunnerId, r.Team));
                if (at != null && at.AttemptId == id) place = at.Rank;
                else if (at != null) best = new { id = at.Source == "tool" ? at.AttemptId : "", srcUrl = at.Source == "tool" ? "" : at.SrcUrl, timerMs = at.TimerMs };
            }
            else if (b.Board.Runs.FirstOrDefault(r => r.AttemptId == id) is { } here) place = here.Rank;
            else if ((b.Board.Runs.FirstOrDefault(r => team != null && SpeedrunRuns.TeamKey(r.Team) == team) ?? b.Board.Runs.FirstOrDefault(r => Theirs(r.RunnerId, r.Team))) is { } theirs) best = new { id = theirs.AttemptId, srcUrl = "", timerMs = theirs.TimerMs };
        }

        var compare = new List<object>();
        void Against(CategoryRun r)
        {
            if (r != null && runs.TryGetValue(r.AttemptId, out var x))
                compare.Add(new { id = x.Id, name = x.Name.Length > 0 ? x.Name : x.Runner, timesMs = TimesAt(j.Splits, x.Splits, x.Timer) });
        }
        var record = b.Board.Runs.FirstOrDefault(r => r.AttemptId != id);
        Against(record);
        if (b.Board.You is { } you && you.AttemptId != id && you.AttemptId != record?.AttemptId) Against(you);

        // The best segments of the board's other runs; gold = this run has the best one.
        var own = SegmentsOf(j.Splits.Select(s => s.Ms).Append(row.FinalTimerMs.Value).ToArray());
        var others = Enumerable.Repeat(-1L, own.Length).ToArray();
        foreach (var x in runs.Values.Where(x => x.Id != id))
        {
            var seg = SegmentsOf(TimesAt(j.Splits, x.Splits, x.Timer));
            for (int i = 0; i < seg.Length; i++)
                if (seg[i] >= 0 && (others[i] < 0 || seg[i] < others[i])) others[i] = seg[i];
        }
        var gold = own.Select((s, i) => accepted && s >= 0 && others[i] >= 0 && s <= others[i]).ToArray();
        if (others.Any(s => s >= 0))
        {
            // Added up; from a segment no counted run has a time for, unknown.
            var sum = new long[own.Length];
            long t = 0;
            for (int i = 0; i < own.Length; i++)
            {
                long seg = others[i] < 0 || gold[i] ? (accepted ? own[i] : -1) : others[i];
                sum[i] = t = t < 0 || seg < 0 ? -1 : t + seg;
            }
            compare.Add(new { id = "", name = "", timesMs = sum });
        }
        return new { id = cat.Id, difficulty, listed = accepted, place, best, compare, gold };
    }

    /// The most ids one exists question may name (the plugin asks about 5).
    public const int MaxExistIds = 20;

    /// Which of these attempts the site has, and nothing else about them
    /// (T-0266): the plugin's Runs tab asks this once per opening instead
    /// of fetching each listed attempt's whole view. An id that is not an
    /// attempt id is never here - gone, as its GET /api/attempts/<id> is a
    /// 404. Each id once, in the order asked.
    public (List<string> there, List<string> gone) Exist(IEnumerable<string> ids)
    {
        var asked = ids.Where(i => !string.IsNullOrEmpty(i)).Distinct(StringComparer.Ordinal).ToList();
        var found = new HashSet<string>(StringComparer.Ordinal);
        var valid = asked.Where(AttemptChain.IsAttemptId).ToList();
        if (valid.Count > 0)
        {
            using var c = _store.Open();
            using var cmd = c.CreateCommand();
            var names = new List<string>();
            for (int i = 0; i < valid.Count; i++)
            {
                names.Add("$a" + i);
                cmd.Parameters.AddWithValue("$a" + i, valid[i]);
            }
            cmd.CommandText = "SELECT id FROM attempts WHERE id IN (" + string.Join(", ", names) + ")";
            using var r = cmd.ExecuteReader();
            while (r.Read()) found.Add(r.GetString(0));
        }
        return (asked.Where(found.Contains).ToList(), asked.Where(i => !found.Contains(i)).ToList());
    }

    // --- official runs (T-0223) --------------------------------------------------------

    /// How many runners a category lists (fastest first); the count says how many there are.
    public const int OfficialShown = 100;
    /// How many of a runner's latest runs the "recent runs" view holds.
    public const int OfficialRecent = 5;
    /// The most finished runs one category reads per answer (fastest first).
    private const int OfficialRead = 2000;

    private string _officialStamp;
    private List<object> _officialList;
    private long _officialAt;

    /// How much longer than the log's own real span a final timer may be: the
    /// timer and the attempt's clock are two clocks read a frame apart.
    public const long TimerOverSpanMs = 1_000;

    /// Why an ended attempt can never be on an official board, whatever its
    /// verdict (T-0456; null: nothing). The site did not give it a start
    /// code - nothing the server saw places it in time - or its final timer
    /// is longer than the attempt it ran in, which no game can do.
    public static string OfficialRefusal(string nonce, long? endMs, long? finalTimerMs)
    {
        if (nonce == null) return "The site gave this attempt no start code, so it cannot be on an official board.";
        if (finalTimerMs is long t && endMs is long e && t > e + TimerOverSpanMs + (long)(e * Drift))
            return "The final timer (" + Clock(t) + ") is longer than the attempt it ran in (" + Clock(e) + ").";
        return null;
    }

    /// A moderator approves an amber attempt by hand for the official boards
    /// (or takes it back: `by` null). Red stays red, and an attempt the
    /// boards refuse (OfficialRefusal) cannot be approved.
    public (bool ok, int status, string error) Approve(string id, string by)
    {
        var row = Row(id);
        if (row == null) return (false, 404, "no such attempt");
        if (by != null)
        {
            if (row.LogMs == null || row.EndReason != "finished") return (false, 409, "only a finished attempt is approved");
            string refusal = OfficialRefusal(row.Nonce, row.EndMs, row.FinalTimerMs);
            if (refusal != null) return (false, 409, refusal);
            string verdict = VerdictOf(id, row);
            if (verdict != "amber") return (false, 409, "only an amber attempt is approved by hand (this one is " + verdict + ")");
        }
        _store.Update("UPDATE attempts SET approved_by = $b, approved_ms = $t WHERE id = $id",
            ("$id", id), ("$b", (object)by ?? DBNull.Value), ("$t", by == null ? DBNull.Value : _now()));
        return (true, 200, null);
    }

    /// The newest finished attempts the admin page reads (T-0484); approved ones are read however old.
    public int ApprovalRead { get; set; } = 200;

    /// The admin page's approvals (T-0484): of the newest finished
    /// attempts, the amber ones a moderator can approve, and every approved
    /// one (to take back, even if its verdict moved since). Newest first. An
    /// attempt OfficialRefusal names is left out: it can never be approved,
    /// and its page says why.
    public List<object> ForApproval()
    {
        var ids = new List<string>();
        using (var c = _store.Open())
        using (var cmd = c.CreateCommand())
        {
            // Every approved attempt, however old, so it can always be taken back.
            cmd.CommandText = @"SELECT id, log_ms FROM (SELECT id, log_ms FROM attempts WHERE end_reason = 'finished' AND log_ms IS NOT NULL
                                                ORDER BY log_ms DESC, id LIMIT $n)
                                UNION SELECT id, log_ms FROM attempts WHERE approved_by IS NOT NULL
                                ORDER BY log_ms DESC, id";
            cmd.Parameters.AddWithValue("$n", ApprovalRead);
            using var r = cmd.ExecuteReader();
            while (r.Read()) ids.Add(r.GetString(0));
        }
        var list = new List<object>();
        foreach (string id in ids)
        {
            var row = Row(id);
            if (row == null) continue;
            bool approved = row.ApprovedBy != null;
            if (!approved && OfficialRefusal(row.Nonce, row.EndMs, row.FinalTimerMs) != null) continue;
            string verdict = VerdictOf(id, row);
            if (!approved && verdict != "amber") continue;
            string name = _store.Scalar("SELECT name FROM runners WHERE id = $id", ("$id", row.Runner)) as string ?? "";
            long? at = _store.Scalar("SELECT approved_ms FROM attempts WHERE id = $id", ("$id", id)) as long?;
            list.Add(new
            {
                id, runner = row.Runner, runnerName = name, category = row.Category,
                categoryName = _categories?.Current(row.Category)?.Name ?? row.Category, spot = row.Spot, finalTimerMs = row.FinalTimerMs, received = Iso(row.LogMs), verdict,
                approved, approvedBy = row.ApprovedBy, approvedAt = approved ? Iso(at) : null, held = row.Held,
            });
        }
        return list;
    }

    /// The official runs, per published category (author, 2026-10-08: only
    /// once a category is published, in their own section apart from the
    /// runners' spots; 2026-10-10: each runner's best only, plus their latest
    /// runs and the average). Green attempts only; an amber one once a
    /// moderator approves it by hand (Approve); never one OfficialRefusal
    /// names (author, 2026-11-17: decisions.md *Refactor and race build*).
    /// The moderators' allow-list still clears a report's findings. A runner is listed once, with their
    /// fastest accepted run; `recent` = their newest accepted runs
    /// (OfficialRecent) and `avgMs` their average. An attempt names its
    /// category by id, or by a run spot's `run = ` (an id or a name, as
    /// IsPublished reads it). Drafts are not named, so nothing about them
    /// leaves the site. Judging a log replays it, so the answer is kept
    /// until a log arrives, the allow-list or an approval changes or two
    /// minutes pass.
    public List<object> Official()
    {
        if (_categories == null) return new List<object>();
        var published = _categories.Published().ToList();
        if (published.Count == 0) return new List<object>();
        string stamp = OfficialStamp(published);
        lock (_judged)
            if (_officialList != null && _officialStamp == stamp && _now() - _officialAt < 120_000) return _officialList;

        var list = new List<object>();
        var persons = _store.Persons();   // one runner across installs (T-1059)
        using var c = _store.Open();
        foreach (var cat in published)
        {
            if (CoopRun.Is(cat))
            {
                // A team once, with its best (T-2807): the board's rows.
                var teams = CategoryBoardOf(cat.Id, null, null, null, OfficialShown).Board;
                list.Add(new { id = cat.Id, name = cat.Name, count = teams.Runners, runs = teams.Runs.Select(r => (object)new
                {
                    id = r.AttemptId, runner = r.RunnerId, runnerName = r.Name, timerMs = r.TimerMs, at = Iso(r.SetMs), avgMs = r.TimerMs,
                    recent = new[] { new { id = r.AttemptId, timerMs = r.TimerMs, at = Iso(r.SetMs) } },
                }).ToList() });
                continue;
            }
            using var cmd = c.CreateCommand();
            cmd.CommandText = @"SELECT a.id, a.runner_id, COALESCE(r.name, ''), a.final_timer_ms, COALESCE(a.issued_ms, a.log_ms)
                                FROM attempts a LEFT JOIN runners r ON r.id = a.runner_id
                                WHERE (a.category = $id OR a.category = $name COLLATE NOCASE)
                                  AND a.end_reason = 'finished' AND a.log_ms IS NOT NULL AND a.final_timer_ms > 0 AND a.held = 0
                                ORDER BY a.final_timer_ms, a.id LIMIT $n";
            cmd.Parameters.AddWithValue("$id", cat.Id);
            cmd.Parameters.AddWithValue("$name", cat.Name);
            cmd.Parameters.AddWithValue("$n", OfficialRead);
            var rows = new List<(string Id, string Runner, string Name, long Timer, long At)>();
            using (var r = cmd.ExecuteReader())
                while (r.Read()) rows.Add((r.GetString(0), r.GetString(1), r.GetString(2), r.GetInt64(3), r.GetInt64(4)));

            var accepted = new Dictionary<string, bool>();
            bool Accepted(string id)
            {
                if (accepted.TryGetValue(id, out bool ok)) return ok;
                var row = Row(id);
                ok = row?.LogMs != null && OfficialRefusal(row.Nonce, row.EndMs, row.FinalTimerMs) == null &&
                     BriefOf(id, row).JudgedAs == cat.Id &&   // as ReadBoard
                     VerdictOf(id, row) switch { "green" => true, "amber" => row.ApprovedBy != null, _ => false };
                accepted[id] = ok;
                return ok;
            }

            var boards = new List<(long Timer, object Entry)>();
            foreach (var g in rows.GroupBy(x => Store.PersonOf(persons, x.Runner)))
            {
                var best = g.Where(x => Accepted(x.Id)).Select(x => ((string Id, string Runner, string Name, long Timer, long At)?)x).FirstOrDefault();
                if (best == null) continue;
                var recent = g.OrderByDescending(x => x.At).ThenBy(x => x.Id).Where(x => Accepted(x.Id)).Take(OfficialRecent).ToList();
                var b = best.Value;
                boards.Add((b.Timer, new
                {
                    id = b.Id, runner = b.Runner, runnerName = g.OrderByDescending(x => x.At).First().Name, timerMs = b.Timer, at = Iso(b.At),
                    avgMs = (long)Math.Round(recent.Average(x => (double)x.Timer)),
                    recent = recent.Select(x => new { id = x.Id, timerMs = x.Timer, at = Iso(x.At) }).ToList(),
                }));
            }
            var ordered = boards.OrderBy(x => x.Timer).Select(x => x.Entry).ToList();
            list.Add(new { id = cat.Id, name = cat.Name, count = ordered.Count, runs = ordered.Take(OfficialShown).ToList() });
        }
        lock (_judged) { _officialStamp = stamp; _officialList = list; _officialAt = _now(); }
        return list;
    }

    /// What the official lists depend on: the finished attempts, their runners' links, their
    /// approvals, the allow-list and the published categories. Unchanged:
    /// a list made under it still holds.
    private string OfficialStamp(List<RunCategory> published)
    {
        using var c0 = _store.Open();
        using var s = c0.CreateCommand();
        s.CommandText = @"SELECT COUNT(*), COALESCE(MAX(log_ms), 0), COUNT(approved_ms), COALESCE(MAX(approved_ms), 0), COALESCE(MAX(released_ms), 0)
                          FROM attempts WHERE end_reason = 'finished' AND held = 0";
        using var r = s.ExecuteReader();
        r.Read();
        string persons = string.Join(",", _store.Persons().Select(p => p.Key + ">" + p.Value));
        return Volatile.Read(ref _allowedVersion) + "|" + _store.Merges + "|" + persons + "|" + r.GetInt64(0) + "|" + r.GetInt64(1) + "|" + r.GetInt64(2) + "|" + r.GetInt64(3) + "|" + r.GetInt64(4) + "|" +
               string.Join(",", published.Select(p => p.Id + "=" + p.Name + "=" + p.Version));
    }

    // --- a category's board (T-0545; src/Data/CategoryBoard) ---------------------------

    /// One finished attempt of a category, judged.
    private sealed record BoardRun(string Id, string Runner, string Name, long Timer, long At, string Verdict, bool Accepted,
                                   string Difficulty, long[] SplitsMs, SplitRow[] Splits, string Word = "", int Players = 0, string[] Team = null, string[] Ids = null);

    /// A co-op category's attempts as team runs (T-2807; `Word` joins them, the
    /// report's team line). One run once as many different runners as were in
    /// the game have an accepted attempt: the slowest player's, with the team's
    /// names, runner ids (Team) and attempts (Ids), and the team as its Runner. Every other
    /// attempt stays its own row, not accepted, for its own runner's list. The
    /// word is shown to nobody (WithoutTeamWord); beside that the players are the
    /// first to have started under it, whatever their verdict, none later than
    /// the first one's run lasted.
    private static List<BoardRun> Teams(List<BoardRun> all, Dictionary<string, string> persons)
    {
        var list = new List<BoardRun>();
        foreach (var g in all.GroupBy(r => r.Word))
        {
            var players = g.Key.Length == 0 ? new List<BoardRun>()
                : g.OrderBy(r => r.At).ThenBy(r => r.Id, StringComparer.Ordinal)
                    .GroupBy(r => Store.PersonOf(persons, r.Runner))   // in order: each player's first, the first starter first
                    .Select(p => p.First() with { Runner = p.Key }).ToList();
            if (players.Count > 0)
            {
                long over = players[0].At + players[0].Timer;
                players.RemoveAll(p => p.At > over);
            }
            IEnumerable<BoardRun> rest = g;
            int count = 2;
            while (count <= players.Count && players.Take(count).Max(p => p.Players) > count) count++;
            if (count <= players.Count && players.Take(count).All(p => p.Accepted))
            {
                players = players.Take(count).ToList();
                var slowest = players.OrderByDescending(p => p.Timer).ThenBy(p => p.Id, StringComparer.Ordinal).First();
                string[] team = players.OrderBy(p => p == slowest ? 0 : 1).ThenBy(p => p.Runner, StringComparer.Ordinal).Select(p => p.Runner).ToArray();
                list.Add(slowest with
                {
                    Runner = SpeedrunRuns.TeamKey(team), Team = team, Ids = players.Select(p => p.Id).ToArray(), At = players.Max(p => p.At),
                    Name = string.Join(" + ", players.Select(p => p.Name.Length > 0 ? p.Name : p.Runner).OrderBy(n => n, StringComparer.OrdinalIgnoreCase)),
                    Verdict = players.Any(p => p.Verdict == "approved") ? "approved" : slowest.Verdict,
                });
                rest = g.Where(r => !team.Contains(Store.PersonOf(persons, r.Runner)));
            }
            foreach (var r in rest)
            {
                string who = Store.PersonOf(persons, r.Runner);
                list.Add(r with { Runner = who, Team = new[] { who }, Ids = new[] { r.Id }, Accepted = false, Verdict = r.Verdict == "red" ? "red" : "amber" });
            }
        }
        return list.OrderBy(r => r.Timer).ThenBy(r => r.Id, StringComparer.Ordinal).ToList();
    }

    private readonly Dictionary<string, (string Stamp, long At, List<BoardRun> Runs)> _boardRuns = new();

    /// A published category's finished attempts (the OfficialRead fastest),
    /// each judged once and kept as Official keeps its list.
    private List<BoardRun> BoardRuns(RunCategory cat, string stamp)
    {
        if (KeptBoard(cat, stamp) is { } kept) return kept;
        // One at a time: after a start every finished log is replayed once, and
        // visitors asking together each replayed them all.
        lock (_boardGate) return KeptBoard(cat, stamp) ?? ReadBoard(cat, stamp);
    }

    private readonly object _boardGate = new();

    private List<BoardRun> KeptBoard(RunCategory cat, string stamp)
    {
        lock (_judged)
            return _boardRuns.TryGetValue(cat.Id, out var hit) && hit.Stamp == stamp && _now() - hit.At < 120_000 ? hit.Runs : null;
    }

    private List<BoardRun> ReadBoard(RunCategory cat, string stamp)
    {
        var rows = new List<(string Id, string Runner, string Name, long Timer, long At)>();
        using (var c = _store.Open())
        {
            using var cmd = c.CreateCommand();
            cmd.CommandText = @"SELECT a.id, a.runner_id, COALESCE(r.name, ''), a.final_timer_ms, COALESCE(a.issued_ms, a.log_ms)
                                FROM attempts a LEFT JOIN runners r ON r.id = a.runner_id
                                WHERE (a.category = $id OR a.category = $name COLLATE NOCASE)
                                  AND a.end_reason = 'finished' AND a.log_ms IS NOT NULL AND a.final_timer_ms > 0 AND a.held = 0
                                ORDER BY a.final_timer_ms, a.id LIMIT $n";
            cmd.Parameters.AddWithValue("$id", cat.Id);
            cmd.Parameters.AddWithValue("$name", cat.Name);
            cmd.Parameters.AddWithValue("$n", OfficialRead);
            using var r = cmd.ExecuteReader();
            while (r.Read()) rows.Add((r.GetString(0), r.GetString(1), r.GetString(2), r.GetInt64(3), r.GetInt64(4)));
        }
        var list = new List<BoardRun>(rows.Count);
        foreach (var x in rows)
        {
            var row = Row(x.Id);
            if (row?.LogMs == null) continue;
            var b = BriefOf(x.Id, row);
            if (b.JudgedAs != cat.Id) continue;   // named by a name another category has, or had at the start (T-2833)
            bool ok = OfficialRefusal(row.Nonce, row.EndMs, row.FinalTimerMs) == null &&
                      b.Verdict switch { "green" => true, "amber" => row.ApprovedBy != null, _ => false };
            string verdict = ok ? (b.Verdict == "amber" ? "approved" : "green") : b.Verdict == "green" ? "amber" : b.Verdict;
            list.Add(new BoardRun(x.Id, x.Runner, x.Name, x.Timer, x.At, verdict, ok, b.Difficulty, b.SplitsMs, b.Splits, b.Team, b.TeamPlayers));
        }
        lock (_judged) _boardRuns[cat.Id] = (stamp, _now(), list);
        return list;
    }

    /// A published category's board as text (src/Data/CategoryBoard); null
    /// when the category is not published (drafts are never named) or the
    /// difficulty is not one of the category's. Green runs only, an amber
    /// one once a moderator approves it - Official's rule; the mine view
    /// also lists the asking runner's other finished runs with their
    /// verdict.
    ///
    /// `speedrun` (T-0639, opt-in: the run file asks with speedrun=1): the top
    /// view of a whole-category board also carries speedrun.com's rows
    /// (CategoryBoard's src / tool / link lines); an older run file never asks
    /// and reads the board as it was.
    public string CategoryBoardText(string categoryId, string difficulty, string view, string runner, SpeedrunRuns speedrun = null)
    {
        // only a top view can merge: the others read the 50 they send
        bool mayMerge = speedrun != null && CategoryBoard.ViewOf(view) == CategoryBoard.Top;
        var b = CategoryBoardOf(categoryId, difficulty, view, runner, mayMerge ? OfficialRead : CategoryBoard.Max);
        if (b == null) return null;
        if (speedrun == null || !Merges(b)) return CategoryBoard.Write(b.ForAsker(Cut(b.Board)));
        var d = b.Board;
        var rows = MergedRows(b, speedrun);
        var m = new CategoryBoardData
        {
            CategoryId = d.CategoryId, Difficulty = d.Difficulty, View = d.View, Runners = rows.Count, SuggestedSpawn = d.SuggestedSpawn, You = d.You,
        };
        foreach (var r in rows.Take(CategoryBoard.Max)) m.Runs.Add(BoardRow(r));
        // Your line: your tool best, ranked only where it is your row's time.
        if (m.You != null)
        {
            var mine = rows.FirstOrDefault(r => r.RunnerId == m.You.RunnerId);
            m.You.Rank = mine != null && mine.Source == "tool" && mine.AttemptId == m.You.AttemptId ? mine.Rank : 0;
        }
        return CategoryBoard.Write(b.ForAsker(m));
    }

    /// The first Max rows (a board read for the merge reads more).
    private static CategoryBoardData Cut(CategoryBoardData d)
    {
        if (d.Runs.Count > CategoryBoard.Max) d.Runs.RemoveRange(CategoryBoard.Max, d.Runs.Count - CategoryBoard.Max);
        return d;
    }

    private static CategoryRun BoardRow(SpeedrunRuns.MergedRow r)
    {
        var c = new CategoryRun
        {
            Rank = r.Rank, AttemptId = r.AttemptId, RunnerId = r.RunnerId, Name = r.Name, TimerMs = r.TimerMs, SetMs = r.SetMs,
            RankWhenSet = r.RankWhenSet, Verdict = r.Verdict, SplitsMs = r.SplitsMs, SrcRunId = r.SrcRunId, SrcUrl = r.SrcUrl,
        };
        if (r.Source != "tool")
        {
            c.Src = true;
            c.SrcDay = r.Date;
            c.Tool = r.Tool == null ? null : BoardRow(r.Tool);
            if (c.Tool != null) c.Tool.Rank = 0;
        }
        return c;
    }

    private static IEnumerable<SpeedrunRuns.ToolRun> ToolRuns(CategoryBoardData d) =>
        d.Runs.Select(r => new SpeedrunRuns.ToolRun(r.AttemptId, r.RunnerId, r.Name, r.TimerMs, r.SetMs, r.Verdict, r.RankWhenSet, r.SplitsMs, r.Team));

    private static List<SpeedrunRuns.MergedRow> MergedRows(BoardOf b, SpeedrunRuns speedrun) =>
        speedrun.MergedBoard(b.Category.Id, ToolRuns(b.Board), CoopRun.Is(b.Category), b.Person);

    // speedrun.com's runs are the whole category's (they carry no difficulty): they rank in
    // only on a top board that holds the whole category - no difficulty picked, or a category
    // with one difficulty - never on one difficulty's board of several (T-0639 review).
    // A category no longer following speedrun.com (its source removed on /admin) ranks none in.
    private static bool Merges(BoardOf b) =>
        b.Board.View == CategoryBoard.Top && (string.IsNullOrEmpty(b.Board.Difficulty) || b.Offered.Length <= 1) && b.Category.Source.Length > 0;

    /// The same board for the site's /category page: every runner (up to
    /// OfficialRead runs read), the category's name and difficulties.
    ///
    /// `speedrun` (T-0639, opt-in): the best view also lists speedrun.com's
    /// verified runs, ranked in with the tool runs (one row per runner); null
    /// = the board as it was. `difficulty` may be DefaultBoard; the
    /// difficulties are the ones SiteBoard offers. `category` = its rules.
    public object CategoryBoardView(string categoryId, string difficulty, string view, string runner, SpeedrunRuns speedrun = null)
    {
        // The newest first of a board speedrun.com's runs rank in on is that same board, by its days.
        bool recent = speedrun != null && CategoryBoard.ViewOf(view) == CategoryBoard.Recent;
        if (recent && SiteBoard(categoryId, difficulty, CategoryBoard.Top, runner, OfficialRead) is { } top && Merges(top))
            return MergedView(top, speedrun, CategoryBoard.Recent);
        var b = SiteBoard(categoryId, difficulty, view, runner, OfficialRead);
        if (b == null) return null;
        if (speedrun != null && Merges(b)) return MergedView(b, speedrun, b.Board.View);
        object Run(CategoryRun r) => r == null ? null : new
        {
            rank = r.Rank, id = r.AttemptId, runner = b.Shown(r.RunnerId), name = r.Name, timerMs = r.TimerMs, at = Iso(r.SetMs),
            rankWhenSet = r.RankWhenSet, verdict = r.Verdict,
        };
        var d = b.Board;
        return new
        {
            id = d.CategoryId, name = b.Category.Name, difficulty = d.Difficulty, difficulties = b.Offered, view = d.View,
            runners = d.Runners, spawn = d.SuggestedSpawn, spawnName = d.SuggestedSpawn.Length > 0 ? PlaneSites.NameOf(d.SuggestedSpawn) : "",
            category = Categories.View(b.Category), endName = Categories.EndWords(b.Category.EndEvent), srcUrl = speedrun?.BoardUrl(b.Category) ?? "",
            you = Run(d.You), runs = d.Runs.Select(Run).ToList(),
        };
    }

    /// Asked for as a difficulty: the board a category opens on.
    public const string DefaultBoard = "default";

    /// A board as the site shows it. A category that follows a speedrun.com
    /// one has one board for every difficulty it allows, as in game
    /// (RunsBoard.BoardDifficulty, T-0738): no difficulty is offered and one
    /// asked for is dropped. Any other with several has a board for each, and
    /// opens on the one most runners are on (none ahead: the category's own
    /// default, else Normal).
    private BoardOf SiteBoard(string categoryId, string difficulty, string view, string runner, int max)
    {
        bool open = difficulty is DefaultBoard or RunPreset.CreativeName;   // Creative has no board of its own
        var b = CategoryBoardOf(categoryId, open ? null : difficulty, view, runner, max);
        if (b == null || b.Offered.Length == 0) return b;
        if (b.Category.Source.Length > 0)
            return (b.Board.Difficulty.Length == 0 ? b : CategoryBoardOf(categoryId, null, view, runner, max)) with { Offered = Array.Empty<string>() };
        if (!open) return b;
        string first = b.Category.DefaultNewGameDifficulty;
        if (Array.IndexOf(b.Offered, first) < 0) first = "Normal";
        return b.Offered.Select(d => CategoryBoardOf(categoryId, d, view, runner, max))
            .OrderByDescending(x => x.Board.Runners).ThenBy(x => x.Board.Difficulty == first ? 0 : 1).First();
    }

    /// The RUNS page (T-1300): each published category's line, read off the
    /// board it opens on (SiteBoard, speedrun.com's runs ranked in) - the
    /// record and who holds it, how many runners, the day of the latest run,
    /// and the signed-in runner's best with its place (`runner` null: none).
    public List<object> CategoryList(string runner, SpeedrunRuns speedrun)
    {
        var list = new List<object>();
        foreach (var cat in _categories?.Published() ?? new List<RunCategory>())
        {
            var b = SiteBoard(cat.Id, DefaultBoard, null, runner, OfficialRead);
            if (b == null) continue;   // unpublished meanwhile
            var rows = speedrun != null && Merges(b)
                ? MergedRows(b, speedrun).Select(r => (r.Rank, r.Name, r.RunnerId, r.TimerMs)).ToList()
                : b.Board.Runs.Select(r => (r.Rank, r.Name, r.RunnerId, r.TimerMs)).ToList();
            string latest = b.LatestMs > 0 ? Iso(b.LatestMs) : "";
            if (speedrun != null && Merges(b))
                foreach (var r in speedrun.Runs(cat.Id))
                    if (string.CompareOrdinal(r.Date, latest) > 0) latest = r.Date;   // both start with yyyy-MM-dd
            object pb = null;
            if (b.Person != null)
                foreach (var r in rows)
                    if (r.RunnerId == b.Person) { pb = new { ms = r.TimerMs, rank = r.Rank }; break; }
            list.Add(new
            {
                id = cat.Id, name = cat.Name, runners = rows.Count, latest,
                record = rows.Count == 0 ? null : (object)new { ms = rows[0].TimerMs, by = rows[0].Name.Length > 0 ? rows[0].Name : rows[0].RunnerId },
                pb,
            });
        }
        return list;
    }

    private object MergedView(BoardOf b, SpeedrunRuns speedrun, string view)
    {
        var d = b.Board;
        var rows = MergedRows(b, speedrun);
        if (view == CategoryBoard.Recent)
            rows = rows.OrderByDescending(r => r.Source == "tool" ? Iso(r.SetMs) : r.Date, StringComparer.Ordinal).ToList();   // both start with yyyy-MM-dd
        object Row(SpeedrunRuns.MergedRow r) => r == null ? null : r.Source == "tool"
            ? new
            {
                rank = r.Rank, source = r.Source, id = r.AttemptId, runner = b.Shown(r.RunnerId), name = r.Name, timerMs = r.TimerMs, at = Iso(r.SetMs),
                rankWhenSet = r.RankWhenSet, verdict = r.Verdict, srcRun = r.SrcRunId, srcUrl = r.SrcUrl, tool = (object)null,
            }
            // speedrun.com's: the final time only - no replay, verdict or splits; `tool`: the runner's slower tool run.
            : new
            {
                rank = r.Rank, source = r.Source, id = "", runner = b.Shown(r.RunnerId), name = r.Name, timerMs = r.TimerMs, at = r.Date,
                rankWhenSet = 0, verdict = "", srcRun = r.SrcRunId, srcUrl = r.SrcUrl,
                tool = r.Tool == null ? null : (object)new { id = r.Tool.AttemptId, timerMs = r.Tool.TimerMs, at = Iso(r.Tool.SetMs) },
            };
        return new
        {
            id = d.CategoryId, name = b.Category.Name, difficulty = d.Difficulty, difficulties = b.Offered, view,
            runners = rows.Count, spawn = d.SuggestedSpawn, spawnName = d.SuggestedSpawn.Length > 0 ? PlaneSites.NameOf(d.SuggestedSpawn) : "",
            category = Categories.View(b.Category), endName = Categories.EndWords(b.Category.EndEvent), srcUrl = speedrun.BoardUrl(b.Category),
            you = Row(b.Person == null ? null : rows.FirstOrDefault(r => r.RunnerId == b.Person)), runs = rows.Select(Row).ToList(),
        };
    }

    /// A runner's best on every published category's board with its place there,
    /// for the account page: one line per board they are on, so one per
    /// difficulty where a category has several.
    public IEnumerable<BestRun> BestOf(string runner, SpeedrunRuns speedrun = null)
    {
        foreach (var cat in _categories?.Published() ?? new List<RunCategory>())
        {
            string[] offered = SiteBoard(cat.Id, null, null, runner, 0)?.Offered ?? Array.Empty<string>();
            foreach (string difficulty in offered.Length > 0 ? offered : new[] { "" })
            {
                var b = SiteBoard(cat.Id, difficulty, null, runner, OfficialRead);
                if (b?.Person == null) continue;
                string board = "/category/" + Uri.EscapeDataString(cat.Id) + (difficulty.Length > 0 ? "?difficulty=" + difficulty : "");
                if (speedrun != null && Merges(b))
                {
                    var r = MergedRows(b, speedrun).FirstOrDefault(x => x.RunnerId == b.Person);
                    // A speedrun.com time has no page here: its board.
                    if (r != null) yield return new BestRun("run", r.Source == "tool" ? "/attempt/" + r.AttemptId : board, cat.Name, difficulty, r.TimerMs, r.Rank, false);
                }
                else if (b.Board.You is { } you)
                    yield return new BestRun("run", "/attempt/" + you.AttemptId, cat.Name, difficulty, you.TimerMs, you.Rank, false);
            }
        }
    }

    /// The board a played difficulty ranks on: Hard Survival's is Hard's.
    private static string OnBoard(string played) => played == "HardSurvival" ? "Hard" : played;

    private sealed record BoardOf(RunCategory Category, string[] Offered, CategoryBoardData Board, string Person, string Asker, long LatestMs)
    {
        /// The id a row is answered under: the asker's own, on their row.
        public string Shown(string runnerId) => Asker != null && runnerId == Person ? Asker : runnerId;
        /// A text board with the asker's rows under the asker's id (the last step: the merge works on Person).
        public CategoryBoardData ForAsker(CategoryBoardData d)
        {
            if (d.You != null) d.You.RunnerId = Shown(d.You.RunnerId);
            foreach (var r in d.Runs)
            {
                r.RunnerId = Shown(r.RunnerId);
                if (r.Tool != null) r.Tool.RunnerId = Shown(r.Tool.RunnerId);
            }
            return d;
        }
    }

    private BoardOf CategoryBoardOf(string categoryId, string difficulty, string view, string runner, int max)
    {
        var published = _categories?.Published() ?? new List<RunCategory>();
        var cat = published.FirstOrDefault(c => c.Id == categoryId);
        if (cat == null) return null;
        // Hard Survival runs count on the Hard board: it is not offered, and an
        // old link naming it reads as Hard (author, 2026-12-11).
        // Creative is no board of its own either (its runs read Peaceful): not
        // offered as a chip, and a link naming it reads as the whole board,
        // as the plugin's RunsBoard.BoardDifficulty does (T-0695).
        string[] offered = RunsBoard.Difficulties(cat).Where(d => d != RunPreset.CreativeName).ToArray();
        string diff = "";
        if (!string.IsNullOrEmpty(difficulty) && difficulty != RunPreset.CreativeName)
        {
            diff = PlaneSites.Difficulty(difficulty);
            if (diff == "HardSurvival") diff = "Hard";
            if (diff == null || Array.IndexOf(offered, diff) < 0) return null;
            if (offered.Length == 1) diff = "";   // one difficulty: the board is the category's
        }
        view = CategoryBoard.ViewOf(view);
        if (!RunnerIds.Valid(runner)) runner = null;

        // One runner across installs (T-1059): every run under the id that
        // stands for them, the asker's rows under the id they asked with.
        var persons = _store.Persons();
        string asker = runner;
        runner = Store.PersonOf(persons, runner);
        // Co-op (T-2807): a team is the runner of its runs; its rows carry the asker's id for a team they are in.
        bool coop = CoopRun.Is(cat);
        bool Mine(BoardRun r) => runner != null && (r.Team != null ? r.Team.Contains(runner) : r.Runner == runner);
        var read = BoardRuns(cat, OfficialStamp(published));
        var all = (coop ? Teams(read, persons) : read).Where(r => diff.Length == 0 || OnBoard(r.Difficulty) == diff)
            .Select(r => r.Team == null && Store.PersonOf(persons, r.Runner) is var p && p != r.Runner ? r with { Runner = p } : r).ToList();
        var accepted = all.Where(r => r.Accepted).ToList();
        // Each runner's best (rows come fastest first, the id breaking ties).
        var bests = accepted.GroupBy(r => r.Runner).Select(g => g.First()).OrderBy(r => r.Timer).ThenBy(r => r.Id, StringComparer.Ordinal).ToList();
        var rank = new Dictionary<string, int>();
        for (int i = 0; i < bests.Count; i++)
            rank[bests[i].Id] = i > 0 && bests[i].Timer == bests[i - 1].Timer ? rank[bests[i - 1].Id] : i + 1;

        // Its place among the other runners' bests the moment it was set.
        int WhenSet(BoardRun run)
        {
            if (!run.Accepted) return 0;
            var before = new Dictionary<string, long>();
            foreach (var o in accepted)
                if (o.Runner != run.Runner && o.At < run.At && (!before.TryGetValue(o.Runner, out long t) || o.Timer < t)) before[o.Runner] = o.Timer;
            return 1 + before.Values.Count(t => t < run.Timer);
        }
        CategoryRun Line(BoardRun r) => new CategoryRun
        {
            Rank = rank.TryGetValue(r.Id, out int k) ? k : 0, AttemptId = r.Id, Name = r.Name, TimerMs = r.Timer,
            RunnerId = r.Team == null ? r.Runner : Mine(r) ? runner : r.Team[0], Team = r.Team,
            SetMs = r.At, RankWhenSet = WhenSet(r), Verdict = r.Verdict, SplitsMs = r.SplitsMs,
        };

        IEnumerable<BoardRun> rows = view switch
        {
            CategoryBoard.Recent => bests.OrderByDescending(r => r.At).ThenBy(r => r.Id, StringComparer.Ordinal),
            CategoryBoard.Mine => all.Where(Mine).OrderByDescending(r => r.At).ThenBy(r => r.Id, StringComparer.Ordinal),
            _ => bests,
        };
        var board = new CategoryBoardData
        {
            CategoryId = cat.Id, Difficulty = diff, View = view, Runners = bests.Count, SuggestedSpawn = cat.Spawn,
        };
        var mine = bests.FirstOrDefault(Mine);
        if (mine != null) board.You = Line(mine);
        foreach (var r in rows.Take(max)) board.Runs.Add(Line(r));
        long latest = accepted.Count == 0 ? 0 : accepted.Max(r => r.At);   // of every run, not only the bests
        return new BoardOf(cat, offered.Length > 1 ? offered : Array.Empty<string>(), board, runner, asker, latest);
    }

    // --- the judged log, cached (security audit, 2026-10-04) --------------------------

    /// What a view works out from a stored log: the replay of up to 4 MB, the
    /// report's findings, the verdict. Logs are never replaced, so it holds
    /// until the allow-list changes, a category is saved while its start's was
    /// not found (`CategorySettled`), or the attempt is deleted (Delete) - each
    /// page view no longer replays the whole log.
    private sealed record Judged(long LogMs, int AllowedVersion, bool CategorySettled, int CategorySaves, string JudgedAs, long Weight,
                                 string Plugin, string Started, string StartedAt, string Mode, int Flags, object Category, object Moves,
                                 List<string> Rundown, object Events, object EventGroups, string Verdict, string[] Why, object Findings,
                                 object Recording, string Report, object Loads, List<double[]> Path, bool ModApi, string Mods,
                                 ILookup<string, (int N, long RealMs, long TimerMs)> Codes, object Checks, object Start, string[] OffRule, SplitRow[] Splits, string End);

    /// The logs' size the cache may hold (characters of log text); past it,
    /// it starts again. Settable for the tests.
    public long MaxCachedLog { get; set; } = 64L * 1024 * 1024;

    private readonly Dictionary<string, Judged> _judged = new();
    /// The verdict alone, per attempt: small (Brief; at most MaxSplitRows splits), so it outlives the
    /// views' cache - the official list asks every finished attempt's
    /// verdict, and with the views' cache full each new log made it replay
    /// all of them again (security audit, 2026-10-11: a runner's 500 red
    /// 4 MB logs were 2 GB of replay per /api/official). Valid as a view is.
    private readonly Dictionary<string, Brief> _verdicts = new();

    /// What the official lists need of a judged attempt, small:
    /// its verdict, the difficulty it was played at (PlaneSites' spelling;
    /// "" when the report has none) and the timer at each `split` line
    /// (the category board, T-0545).
    private sealed record Brief(long LogMs, int AllowedVersion, bool CategorySettled, int CategorySaves, string JudgedAs, string Verdict,
                                string Difficulty, long[] SplitsMs, SplitRow[] Splits, string Team = "", int TeamPlayers = 0);
    private long _judgedWeight;
    private int _allowedVersion;

    /// How many times a view replayed and judged a log (tests).
    public int LogsJudged;

    /// Whether a judgement made under these still holds: the same log, the
    /// same allow-list, and its start's category was found then or no
    /// category was saved since. Under the lock.
    private bool Holds(AttemptRow row, long logMs, int allowedVersion, bool categorySettled, int categorySaves) =>
        logMs == row.LogMs && allowedVersion == _allowedVersion && (categorySettled || categorySaves == _categories.Saves);

    /// An ended attempt's verdict, from either cache before a replay.
    private string VerdictOf(string id, AttemptRow row) => BriefOf(id, row).Verdict;

    /// An ended attempt's brief, from the cache before a replay.
    private Brief BriefOf(string id, AttemptRow row)
    {
        lock (_judged)
        {
            if (_verdicts.TryGetValue(id, out var v) && Holds(row, v.LogMs, v.AllowedVersion, v.CategorySettled, v.CategorySaves))
                return v;
        }
        var j = JudgedLog(id, row);
        lock (_judged)
            if (_verdicts.TryGetValue(id, out var v)) return v;
        return new Brief(j.LogMs, j.AllowedVersion, j.CategorySettled, j.CategorySaves, j.JudgedAs, j.Verdict, "", Array.Empty<long>(), j.Splits);
    }

    /// The difficulty a report says the game was played at, as PlaneSites
    /// spells it: a new-game start's own (it tells Hard Survival apart),
    /// else the game's setup; "" when neither reads.
    public static string PlayedDifficulty(RunReport r) =>
        PlaneSites.Difficulty(r.NewGameDifficulty) ?? PlaneSites.Difficulty(r.Difficulty) ?? "";

    /// The receipt's lines in today's words (T-1303: a log judged before says real
    /// times), worked out again from what the site kept. The stored verdict stands:
    /// where a judgement now would give another one, its own lines stay with it.
    private string[] Receipt(string id, AttemptRow row, AttemptChain.Replay replay)
    {
        if (replay.Error == null && row.LogMs is long at)
        {
            var (verdict, why) = Judge(replay, row.Nonce, row.IssuedMs ?? 0, Checkpoints(id), at);
            if (verdict == row.Verdict) return why.ToArray();
        }
        return Lines(row.Why);
    }

    private Judged JudgedLog(string id, AttemptRow row)
    {
        lock (_judged)
        {
            if (_judged.TryGetValue(id, out var hit) && Holds(row, hit.LogMs, hit.AllowedVersion, hit.CategorySettled, hit.CategorySaves))
                return hit;
        }
        int allowedVersion = Volatile.Read(ref _allowedVersion), saves = _categories?.Saves ?? 0;
        string text = LogText(id) ?? "";
        Interlocked.Increment(ref LogsJudged);
        var replay = AttemptChain.Read(text);
        string report = replay.Report;
        var parsed = RunReport.Parse(report);
        var allowed = Allowed();
        var (cat, mark, settled) = CategoryOf(row, parsed);
        string[] why = Receipt(id, row, replay);
        var moves = MoveNotes(replay.Moves, cat).Select(m => new
        {
            kind = m.Kind, label = m.Label, realMs = m.RealMs, timerMs = TimerAt(replay, m.RealMs), detail = m.Detail,
            pos = m.HasPos ? new[] { m.X, m.Y, m.Z } : null, maybeBanned = m.MaybeBanned,
        }).ToList();
        // The audit log (run mode attempts since the audit log; none in
        // older logs): the rundown first, the timeline behind it - both with
        // the moves the game saw too (T-0244).
        var notes = EventNotes(replay.Events, replay.Moves);
        var events = notes.Select(e => new
        {
            kind = e.Kind, label = e.Label, group = e.Group, realMs = e.RealMs, timerMs = e.TimerMs, detail = e.Detail,
            pos = e.HasPos ? new[] { e.X, e.Y, e.Z } : null,
        }).ToList();
        var eventGroups = EventGroups(notes).Select(g => new { id = g.Id, label = g.Label, count = g.Count }).ToList();
        var implausible = Implausibles(replay);
        var offRule = OffRule(replay, cat);
        var (verdict, all) = Overall(row.Verdict, why, report, allowed, cat, Texts(implausible), offRule, mark);
        var (_, list) = JudgeReport(report, allowed, null, cat, mark);
        var j = new Judged(row.LogMs.Value, allowedVersion, settled, saves, cat?.Id ?? "", text.Length,
            replay.Plugin, replay.Started, parsed.StartedAt, parsed.Started, replay.Flags.Count, Categories.View(cat), moves,
            RunAudit.Rundown(replay.Events, replay.Moves.Select(m => m.Kind).ToList()), events, eventGroups, verdict, all.ToArray(),
            list.Select(f => new { level = f.Level, text = f.Text, details = f.Details }).ToList(),
            new { verdict = row.Verdict, why, judged = cat == null || cat.AntiSplice }, ShownReport(report), LoadsView(replay), PathOf(text),
            ModApiSession(replay, parsed), ModsSession(replay, parsed),
            replay.Steps.ToLookup(st => st.Code ?? "", st => (st.N, st.RealMs, st.TimerMs)),
            implausible.Select(x => new { realMs = x.RealMs, text = x.Text }).ToList(),
            Categories.StartView(parsed), offRule.ToArray(), SplitRows(replay),
            EndOf(cat));
        lock (_judged)
        {
            _verdicts[id] = new Brief(j.LogMs, j.AllowedVersion, j.CategorySettled, j.CategorySaves, j.JudgedAs, j.Verdict,
                                      PlayedDifficulty(parsed), replay.SplitLines.Select(s => s.TimerMs).ToArray(), j.Splits, parsed.Team, parsed.TeamPlayers);
            if (_judged.Remove(id, out var old)) _judgedWeight -= old.Weight;
            if (j.Weight <= MaxCachedLog)
            {
                if (_judgedWeight + j.Weight > MaxCachedLog) { _judged.Clear(); _judgedWeight = 0; }
                _judged[id] = j;
                _judgedWeight += j.Weight;
            }
        }
        return j;
    }

    /// The run's timer at a moment of the log's real time, from the step before
    /// it (one a second); -1 while the timer did not run. Never past the final time.
    public static long TimerAt(AttemptChain.Replay r, long realMs)
    {
        int lo = 0, hi = r.Steps.Count;   // the first step after realMs
        while (lo < hi) { int mid = (lo + hi) / 2; if (r.Steps[mid].RealMs <= realMs) lo = mid + 1; else hi = mid; }
        if (lo == 0 || r.Steps[lo - 1].TimerMs < 0) return -1;
        long t = r.Steps[lo - 1].TimerMs + realMs - r.Steps[lo - 1].RealMs;
        if (lo < r.Steps.Count && r.Steps[lo].TimerMs >= 0) t = Math.Min(t, r.Steps[lo].TimerMs);
        return r.FinalTimerMs >= 0 ? Math.Min(t, r.FinalTimerMs) : t;
    }

    /// A moment of the log's real time in the words of a finding: the run's
    /// timer then, what the video shows (T-1303); while it did not run, its last
    /// reading before (0:00 before the first). A log whose timer never ran: real time.
    public static string At(AttemptChain.Replay r, long realMs) => Moments(r)(realMs);

    /// At() for many moments of one log: the readings are gathered once, each
    /// moment is looked up (a made-up log can ask for a hundred thousand).
    private static Func<long, string> Moments(AttemptChain.Replay r)
    {
        var read = r.Steps.Where(s => s.TimerMs >= 0).ToArray();
        return realMs =>
        {
            if (read.Length == 0) return Clock(realMs);
            long t = TimerAt(r, realMs);
            if (t < 0)
            {
                int lo = 0, hi = read.Length;   // the first reading after realMs
                while (lo < hi) { int mid = (lo + hi) / 2; if (read[mid].RealMs <= realMs) lo = mid + 1; else hi = mid; }
                t = lo > 0 ? read[lo - 1].TimerMs : 0;
            }
            return Clock(t);
        };
    }

    /// The attempt's 1 Hz positions for the page's map replay: [seconds, x, y, z, speed,
    /// timer seconds] (the timer -1 while it does not run; metres; speed from the step before) from the log's
    /// `step|n|realMs|timer|x|y|z` lines, a newer log's with `|gameMs` at the end (centimetres; "-" = a load, no player: skipped). Read from the text
    /// because AttemptChain.Replay keeps no positions.
    public static List<double[]> PathOf(string text)
    {
        var path = new List<double[]>();
        if (string.IsNullOrEmpty(text)) return path;
        foreach (string line in text.Split('\n'))
        {
            if (!line.StartsWith("step|", StringComparison.Ordinal)) continue;
            var p = line.TrimEnd('\r').Split('|');
            if (p.Length < 7 || !long.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out long ms) ||
                !long.TryParse(p[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out long x) ||
                !long.TryParse(p[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out long y) ||
                !long.TryParse(p[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out long z)) continue;
            double t = ms / 1000.0, speed = 0;
            if (path.Count > 0)
            {
                var q = path[^1];
                double dt = t - q[0], dx = x / 100.0 - q[1], dz = z / 100.0 - q[3];
                if (dt > 0) speed = Math.Sqrt(dx * dx + dz * dz) / dt;
            }
            double timer = long.TryParse(p[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out long tm) && tm >= 0 ? tm / 1000.0 : -1;
            path.Add(new[] { t, x / 100.0, y / 100.0, z / 100.0, Math.Round(speed, 1), timer });
        }
        return path;
    }

    private void Forget(string id)
    {
        lock (_judged)
        {
            _verdicts.Remove(id);
            if (_judged.Remove(id, out var old)) _judgedWeight -= old.Weight;
        }
    }

    // --- moves the game saw (pure, tested) -----------------------------------------

    /// One `move` line for the attempt page (Data/MoveDetector).
    public sealed record MoveNote(string Kind, string Label, long RealMs, string Detail, bool HasPos, double X, double Y, double Z,
                                  string MaybeBanned);

    /// The moves the game saw, in plain words, each with the category's
    /// rule it may break - a lead for the verifier to check on the video. The
    /// moderators' tick decides (RunCategory.Moves: banned = its rule, allowed
    /// = none); with none, the banned move whose words name it, if any. The
    /// labels: RunAudit.MoveLabel (shared with the plugin's Runs tab). Never part of the verdict
    /// (docs/run-mode.md: a move is never an automatic reject).
    public static List<MoveNote> MoveNotes(IEnumerable<AttemptChain.MoveInfo> moves, RunCategory category)
    {
        var list = new List<MoveNote>();
        if (moves == null) return list;
        foreach (var m in moves)
        {
            string label = RunAudit.MoveLabel(m.Kind);
            string banned = category?.MovePolicy(m.Kind) switch
            {
                RunCategory.MoveBanned => RunCategory.FindMove(m.Kind).Rule,
                "" => category.BannedTextFor(m.Kind),
                _ => null,
            };
            list.Add(new MoveNote(m.Kind, label, m.RealMs, m.Detail, m.HasPos, m.X, m.Y, m.Z, banned));
        }
        return list;
    }

    // --- the audit log (pure, tested) -----------------------------------------------

    /// One `event` line for the attempt page's timeline (src/Data/RunAudit).
    public sealed record EventNote(string Kind, string Label, string Group, long RealMs, long TimerMs, string Detail,
                                   bool HasPos, double X, double Y, double Z);

    /// A filter on the timeline: a group of kinds and how many lines it has.
    public sealed record EventGroup(string Id, string Label, int Count);

    /// The game's loads in the log (`load` lines, plugin load-removed time):
    /// how many, their real time, their time on the timer and the timer
    /// without them. Null for a log from before them (it has no line to
    /// tell "no loads" from "not tracked").
    public static object LoadsView(AttemptChain.Replay r)
    {
        if (r == null || r.Loads.Count == 0) return null;
        long real = 0;
        foreach (var l in r.Loads) real += l.LengthMs;
        return new
        {
            count = r.Loads.Count, realMs = real, timedMs = r.LoadTimedMs, lrtMs = r.LrtMs,
            list = r.Loads.Select(l => new { realMs = l.RealMs, timerMs = TimerAt(r, l.RealMs), lengthMs = l.LengthMs, timedMs = l.TimedMs }).ToList(),
        };
    }

    /// The events in plain words with their group, in log order, without
    /// the kinds the report leaves out (RunAudit.InReport: tree cuts). With
    /// `moves`, the moves the game saw go in by their time (group "moves",
    /// no timer), so the timeline's All lists everything (T-0244); an
    /// attempt with moves and no events (a log from before the audit log)
    /// keeps them in their own section only. Never part of the verdict:
    /// like a move, an event is what the game saw.
    public static List<EventNote> EventNotes(IEnumerable<AttemptChain.EventInfo> events, IEnumerable<AttemptChain.MoveInfo> moves = null)
    {
        var list = new List<EventNote>();
        if (events == null) return list;
        foreach (var e in events)
            if (RunAudit.InReport(e.Kind))
                list.Add(new EventNote(e.Kind, RunAudit.Label(e.Kind), RunAudit.Group(e.Kind), e.RealMs, e.TimerMs, RunAudit.Say(e.Kind, e.Detail),
                                       e.HasPos, e.X, e.Y, e.Z));
        if (moves == null || list.Count == 0) return list;
        var all = list.Select((n, i) => (n, i)).ToList();
        int at = list.Count;
        foreach (var m in moves)
            all.Add((new EventNote(m.Kind, RunAudit.MoveLabel(m.Kind), RunAudit.MovesGroup, m.RealMs, -1, m.Detail,
                                   m.HasPos, m.X, m.Y, m.Z), at++));
        return all.OrderBy(x => x.n.RealMs).ThenBy(x => x.i).Select(x => x.n).ToList();
    }

    /// The groups present, in RunAudit's order (the page's filter chips).
    public static List<EventGroup> EventGroups(IEnumerable<EventNote> notes)
    {
        var counts = notes.GroupBy(n => n.Group).ToDictionary(g => g.Key, g => g.Count());
        return RunAudit.Groups.Where(counts.ContainsKey).Select(g => new EventGroup(g, RunAudit.GroupLabel(g), counts[g])).ToList();
    }

    // --- what ran: the report's findings (pure, tested) ----------------------------

    /// ok, bad (red), pending / warn (amber), allowed, note; Details = lines
    /// behind a fold (internal names - author: plain words first).
    public sealed record Finding(string Level, string Text, List<string> Details = null);

    /// The mods and code a report names, as (kind, text) - what the
    /// admins can allow. "could not list" lines are never allowable.
    public static IEnumerable<(string kind, string text)> Items(RunReport r)
    {
        foreach (string s in r.OtherPlugins) if (!Unread(s)) yield return ("mod", s);
        foreach (string s in r.OtherPatchers) if (!Unread(s)) yield return ("patcher", s);
        foreach (string s in r.OtherCode) yield return ("code", s);
        var owners = new HashSet<string>();
        foreach (string s in r.ForeignPatches)
            if (!Unread(s) && PatchOwner(s) is { } o && owners.Add(o)) yield return ("patches", o);
    }

    private static bool Unread(string s) => s.StartsWith("could not list", StringComparison.Ordinal);

    /// "PlayerStats.Update (by some.mod)" -> "some.mod".
    public static string PatchOwner(string entry)
    {
        int at = entry.LastIndexOf(" (by ", StringComparison.Ordinal);
        return at < 0 || !entry.EndsWith(")") ? null : entry.Substring(at + 5, entry.Length - at - 6);
    }

    /// The report's findings in plain words, judged: anything a report
    /// says is wrong is red, unless the admins allowed that exact mod /
    /// version; a report still checking (or none) is amber. Run mode's flags
    /// are judged by the receipt (they are in the chain), not again here.
    public static (string verdict, List<Finding> findings) JudgeReport(string text, ISet<(string, string)> allowed, GameCode code = null,
                                                                       RunCategory category = null, string mark = null)
    {
        var f = new List<Finding>();
        if (string.IsNullOrWhiteSpace(text))
        {
            f.Add(new("pending", "The game sent no report of what ran during the attempt."));
            return ("amber", f);
        }
        var r = RunReport.Parse(text);
        bool Ok(string kind, string item) => allowed.Contains((kind, item));

        if (r.GameHash.Length == 0) f.Add(new("pending", "The game's files were still being checked when the attempt ended."));
        else if (r.GameHash.StartsWith("error")) f.Add(new("bad", "The game's code could not be checked (" + r.GameHash + ")."));
        else if (RunReport.IsKnownGame(r.GameHash)) f.Add(new("ok", "The game's code is the unmodified Steam game."));
        else f.Add(ChangedGame(r, code ?? GameCode.Steam));
        if (r.GameFileHash.Length > 0)
            f.Add(new("note", "The game's file on disk is not the code that was loaded (" + r.GameFileHash[..Math.Min(12, r.GameFileHash.Length)] + ")."));
        if (r.GameFrom.Length > 0)
            f.Add(new("note", "The game's code was checked from its file, not from memory (" + r.GameFrom + ")."));

        if (r.OtherPlugins.Count + r.OtherPatchers.Count + r.OtherCode.Count == 0) f.Add(new("ok", "No other mods were loaded."));
        foreach (string s in r.OtherPlugins)
            f.Add(Ok("mod", s) ? new("allowed", "Another mod was loaded, allowed by the moderators: " + s + ".")
                               : new("bad", "Another mod was loaded: " + s + "."));
        foreach (string s in r.OtherPatchers)
            f.Add(Ok("patcher", s) ? new("allowed", "Another BepInEx patcher was installed, allowed by the moderators: " + s + ".")
                                   : new("bad", "Another BepInEx patcher was installed: " + s + "."));
        foreach (string s in r.OtherCode)
            f.Add(Ok("code", s) ? new("allowed", "Code from outside the game was loaded, allowed by the moderators: " + s + ".")
                                : new("bad", "Code from outside the game was loaded: " + s + "."));

        if (r.ForeignPatches.Count == 0) f.Add(new("ok", "Nothing else changed the game's code while it ran."));
        var byOwner = new Dictionary<string, List<string>>();
        foreach (string s in r.ForeignPatches)
        {
            string owner = PatchOwner(s);
            if (owner == null || Unread(s)) { f.Add(new("bad", "Another mod changed the game's code: " + s + ".")); continue; }
            if (!byOwner.TryGetValue(owner, out var list)) byOwner[owner] = list = new List<string>();
            list.Add(s.Substring(0, s.Length - owner.Length - 6));
        }
        foreach (var (owner, methods) in byOwner)
        {
            string what = methods.Count + (methods.Count == 1 ? " method" : " methods") + ": " +
                          string.Join(", ", methods.Take(8)) + (methods.Count > 8 ? " and " + (methods.Count - 8) + " more" : "");
            f.Add(Ok("patches", owner) ? new("allowed", "Changes to the game's code by " + owner + ", allowed by the moderators (" + what + ").")
                                       : new("bad", "Another mod (" + owner + ") changed the game's code while it ran (" + what + ")."));
        }

        if (r.Cheats.Count == 0) f.Add(new("ok", r.Creative
            ? "The game's own cheats were off, apart from the ones Creative mode turns on itself."
            : "The game's own cheats were off."));
        foreach (string s in r.Cheats) f.Add(new("bad", "A game cheat was on: " + s + "."));
        if (r.Creative && r.CreativeEnemies == "yes") f.Add(new("note", "Enemies were on in Creative (the game's own option)."));   // T-0708

        if (mark != null) f.Add(new("warn", mark));   // the report's category is not the start's (Categories.Started)
        f.AddRange(Categories.Judge(r, category));

        if (r.PracticeBefore.Length > 0)
            f.Add(new("note", "Practice was used before this attempt (" + r.PracticeBefore + "); the attempt itself started clean."));

        string verdict = f.Any(x => x.Level == "bad") ? "red" : f.Any(x => x.Level == "pending" || x.Level == "warn") ? "amber" : "green";
        return (verdict, f);
    }

    /// A game file that is not the Steam build's: what changed, by area
    /// (the report's per-type hashes against GameCode's table).
    private static Finding ChangedGame(RunReport r, GameCode code)
    {
        const string NotSteam = "The game's code is not the Steam game's - it was changed or is another version";
        if (r.TypeHashes.Count == 0) return new("bad", NotSteam + ".");
        if (code.Count == 0) return new("bad", NotSteam + " (the site has no table of the Steam game's code to say where).");
        var d = code.Compare(r.TypeHashes);
        if (d.Changed.Count + d.Added.Count + d.Missing.Count == 0)
            return new("warn", "The game's file is not the Steam game's, but its code is the same, part by part (" + code.Count +
                               " parts compared) - only other parts of the file differ.");

        var details = new List<string>();
        void List(string what, List<string> types)
        {
            foreach (var (area, list) in code.ByArea(types))
                details.Add(what + " in " + area + ": " + string.Join(", ", list.Take(40)) + (list.Count > 40 ? " and " + (list.Count - 40) + " more" : "") + ".");
        }
        List("Changed", d.Changed);
        List("Added", d.Added);
        List("Missing", d.Missing);
        var touched = d.Changed.Concat(d.Added).Concat(d.Missing).ToList();
        var areas = code.ByArea(touched);
        string where = string.Join(", ", areas.Take(6).Select(a => a.area + " (" + a.types.Count + ")")) +
                       (areas.Count > 6 ? " and " + (areas.Count - 6) + " more areas" : "");
        return new("bad", "The game's code was changed: " + where + ". " + touched.Count + " of " + code.Count +
                          " parts differ from the Steam game.", details);
    }

    /// Played with ModAPI loaded (T-0295): run mode's flag, in the chain or
    /// the report's flag lines. The attempt page marks it.
    public static bool ModApiSession(AttemptChain.Replay replay, RunReport report) =>
        RunReport.HasModApi(replay.Flags) || report.ModApi;

    /// The other mods seen (T-0308): the names from run mode's flag, "" none.
    public static string ModsSession(AttemptChain.Replay replay, RunReport report)
    {
        string names = RunReport.ModsOf(replay.Flags);
        return names.Length > 0 ? names : report.Mods;
    }

    /// A log or report as anyone may read it: a co-op team's word (Teams) left
    /// out, so that nobody can put their own attempt under it.
    public static string WithoutTeamWord(string text) =>
        Regex.Replace(text, @"^team = \S+", "team = (private)", RegexOptions.Multiline);

    /// The report as shown: the per-type hashes left out (thousands of lines;
    /// the findings say what they showed).
    public static string ShownReport(string report) =>
        report == null ? null : string.Join("\n", WithoutTeamWord(report).Split('\n').Where(l => !l.StartsWith("typehash = ", StringComparison.Ordinal)));

    // --- the allow-list (admins) ---------------------------------------------------

    private static readonly string[] Kinds = { "mod", "patcher", "code", "patches" };

    public ISet<(string, string)> Allowed()
    {
        using var c = _store.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT kind, text FROM allowed_code";
        var set = new HashSet<(string, string)>();
        using var r = cmd.ExecuteReader();
        while (r.Read()) set.Add((r.GetString(0), r.GetString(1)));
        return set;
    }

    /// Every mod / patcher / code / patch owner reports have named, with
    /// how many attempts and whether it is allowed - and allowed ones no
    /// report names any more.
    public List<object> AllowList()
    {
        using var c = _store.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"
SELECT kind, text, SUM(n), MAX(by), MAX(at), MAX(allowed) FROM (
  SELECT i.kind, i.text, 1 AS n, NULL AS by, NULL AS at, 0 AS allowed FROM attempt_items i
  UNION ALL SELECT kind, text, 0, by, at, 1 FROM allowed_code)
GROUP BY kind, text ORDER BY MAX(allowed) DESC, SUM(n) DESC, kind, text";
        var list = new List<object>();
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new
            {
                kind = r.GetString(0), text = r.GetString(1), attempts = r.GetInt64(2), allowed = r.GetInt64(5) == 1,
                by = r.IsDBNull(3) ? null : r.GetString(3), at = r.IsDBNull(4) ? null : Iso(r.GetInt64(4)),
            });
        return list;
    }

    public bool Allow(string kind, string text, string by)
    {
        if (!Kinds.Contains(kind) || string.IsNullOrWhiteSpace(text) || text.Length > 200) return false;
        _store.Update("INSERT INTO allowed_code (kind, text, by, at) VALUES ($k, $t, $b, $a) ON CONFLICT DO NOTHING",
            ("$k", kind), ("$t", text), ("$b", by ?? "?"), ("$a", _now()));
        Interlocked.Increment(ref _allowedVersion);   // every cached judgement is stale
        return true;
    }

    public bool Disallow(string kind, string text)
    {
        bool had = _store.Update("DELETE FROM allowed_code WHERE kind = $k AND text = $t", ("$k", kind ?? ""), ("$t", text ?? "")) == 1;
        Interlocked.Increment(ref _allowedVersion);
        return had;
    }

    private static int CodeLengthOf(Judged j)
    {
        foreach (var g in j.Codes)
            if (g.Key.Length > 0) return g.Key.Length;
        return AttemptChain.CodeLength;
    }

    /// Where a code shows in an attempt's log: the "check a code" box
    /// (phase 3's page). Empty when the log is not in yet.
    public object FindCode(string id, string typed)
    {
        string code = AttemptChain.NormaliseCode(typed);
        if (code == null) return null;
        var row = Row(id);
        if (row?.LogMs == null) return new { code, matches = Array.Empty<object>() };
        // From the judged log, kept (security audit, 2026-10-11: each look-up
        // replayed the whole log, up to 4 MB, at the read limit's 600 a minute).
        var hits = JudgedLog(id, row).Codes[code]
                          .Select(s => (object)new { step = s.N, realMs = s.RealMs, timerMs = s.TimerMs }).Take(50).ToList();
        return new { code, matches = hits };
    }

    /// The owner's delete: the attempt, its checkpoints and its log.
    public bool Delete(string id)
    {
        if (!AttemptChain.IsAttemptId(id)) return false;
        _store.Update("DELETE FROM checkpoints WHERE attempt_id = $id", ("$id", id));
        _store.Update("DELETE FROM attempt_items WHERE attempt_id = $id", ("$id", id));
        _store.Perf.Delete("attempt", id);
        bool had = _store.Update("DELETE FROM attempts WHERE id = $id", ("$id", id)) == 1;
        try { File.Delete(Path.Combine(_dir, id + ".log.gz")); } catch (IOException) { }
        Forget(id);
        return had;
    }

    /// Who may see an attempt's page, log and codes (T-0650; author
    /// 2026-12-12): anyone once it is finished; a reset, a death, a closed
    /// game or one still running only its runner (`runner`, from their
    /// token) and the admins. True for an unknown id (it answers 404 anyway).
    public bool MaySee(string id, string runner, bool admin)
    {
        if (!AttemptChain.IsAttemptId(id)) return true;
        var row = Row(id);
        if (row == null || admin) return true;
        if (row.LogMs != null && row.EndReason == "finished") return true;
        return runner != null && row.Runner == runner;
    }

    /// How many of a runner's attempts are held back (GET /api/held).
    public int HeldCount(string runner) =>
        (int)Convert.ToInt64(_store.Scalar("SELECT COUNT(*) FROM attempts WHERE runner_id = $r AND held = 1", ("$r", runner)));

    /// Shows every attempt the runner holds back (POST /api/held/release):
    /// on the official lists from the next read (the stamp moves), each
    /// page saying since when. How many.
    public int Release(string runner) =>
        _store.Update("UPDATE attempts SET held = 0, released_ms = $t WHERE runner_id = $r AND held = 1", ("$t", _now()), ("$r", runner));

    /// A runner's delete of their own attempt (T-0478); false for someone
    /// else's or an unknown id, alike.
    public bool DeleteOwn(string runner, string id)
    {
        if (!AttemptChain.IsAttemptId(id)) return false;
        var row = Row(id);
        return row != null && row.Runner == runner && Delete(id);
    }

    /// Every attempt of a runner (T-0478, "delete my data"); how many.
    public int DeleteRunner(string runner)
    {
        var ids = new List<string>();
        using (var c = _store.Open())
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = "SELECT id FROM attempts WHERE runner_id = $r";
            cmd.Parameters.AddWithValue("$r", runner);
            using var r = cmd.ExecuteReader();
            while (r.Read()) ids.Add(r.GetString(0));
        }
        int n = 0;
        foreach (string id in ids) if (Delete(id)) n++;
        return n;
    }

    /// The run marks of a finished attempt as marks.txt text (T-0644,
    /// src/Data/RunMarks), from the stored log. Null (a 404) for an attempt
    /// that is not there, is not finished, or is not accepted as the boards
    /// accept one: green, or amber once a moderator approved it. A log from
    /// before run marks gives the header alone.
    public string MarksText(string id)
    {
        if (!AttemptChain.IsAttemptId(id)) return null;
        var row = Row(id);
        if (row?.LogMs == null || row.EndReason != "finished" || OfficialRefusal(row.Nonce, row.EndMs, row.FinalTimerMs) != null) return null;
        bool ok = VerdictOf(id, row) switch { "green" => true, "amber" => row.ApprovedBy != null, _ => false };
        if (!ok) return null;
        string text = LogText(id);
        if (text == null) return null;
        var replay = AttemptChain.Read(text);
        return replay.Error != null ? null : RunMarks.Format(replay.Marks);
    }

    public string LogText(string id)
    {
        string path = Path.Combine(_dir, id + ".log.gz");
        return File.Exists(path) ? Store.ReadGz(path) : null;
    }

    // --- the judgement (pure, tested) ----------------------------------------

    public sealed record Cp(int Step, string Head, long ReceivedMs);

    /// green: started online, the log matches every checkpoint, and the
    /// checkpoints cover the attempt in real time. amber: parts are covered
    /// by the video's codes only (offline, a late nonce, a gap, no end).
    /// red: the log contradicts what the server saw, or run mode flagged it.
    public static (string verdict, List<string> why) Judge(AttemptChain.Replay r, string nonce, long issuedMs,
                                                          IList<Cp> checkpoints, long logReceivedMs)
    {
        var red = new List<string>();
        var amber = new List<string>();
        var moment = Moments(r);
        foreach (string f in r.Flags) red.Add("Run mode flagged the attempt: " + f + ".");

        bool anchored = false;
        if (nonce == null)
        {
            if (r.Nonce != null) red.Add("The log holds a start code the site never gave.");
            else amber.Add("Started offline: the site did not see this attempt while it ran - it is checked by the video's codes only.");
        }
        else if (r.Nonce == null)
            amber.Add("The site's start code never reached the game - the attempt is checked by the video's codes only.");
        else if (r.Nonce != nonce)
            red.Add("The log's start code is not the one the site gave this attempt.");
        else
        {
            anchored = true;
            if (r.NonceMs > NonceWithinMs)
                amber.Add("The site's start code arrived at " + moment(r.NonceMs) + " - the part before it is checked by the video's codes only.");
        }

        // The times the server can vouch for, in the log's real time.
        var covered = new List<long>();
        if (anchored) covered.Add(r.NonceMs <= NonceWithinMs ? 0 : r.NonceMs);
        foreach (var cp in checkpoints.OrderBy(c => c.Step))
        {
            var s = r.Step(cp.Step);
            if (s == null) { red.Add("The site received a checkpoint for step " + cp.Step + ", which the log does not have."); continue; }
            if (!string.Equals(s.Head, cp.Head, StringComparison.OrdinalIgnoreCase))
            {
                red.Add("The log does not match what the game sent the site at " + moment(s.RealMs) + ".");
                continue;
            }
            if (!anchored) continue;
            long since = s.RealMs - r.NonceMs;
            long expected = issuedMs + since;
            long slack = (long)(Math.Abs(since) * Drift);
            if (cp.ReceivedMs < expected - EarlyMs - slack)
                red.Add("The log's clock runs ahead of real time at " + moment(s.RealMs) + " (the site received it " +
                        Secs(expected - cp.ReceivedMs) + " s too early).");
            else if (cp.ReceivedMs > expected + LateMs + slack)
                amber.Add("The checkpoint at " + moment(s.RealMs) + " reached the site " + Secs(cp.ReceivedMs - expected) + " s late.");
            else covered.Add(s.RealMs);
        }

        // The log itself can come any time later (queued offline), but
        // never before its last record could have happened.
        long end = r.Ended ? r.EndMs : r.LastMs;
        if (anchored && logReceivedMs < issuedMs + (end - r.NonceMs) - EarlyMs - (long)(Math.Abs(end - r.NonceMs) * Drift))
            red.Add("The log reached the site before the attempt it describes could have ended (" +
                    Secs(issuedMs + (end - r.NonceMs) - logReceivedMs) + " s early).");
        if (!r.Ended) amber.Add("The attempt has no end in its log (the game closed during it?).");

        if (anchored)
        {
            covered.Sort();
            var gaps = new List<string>();
            long prev = covered.Count > 0 ? covered[0] : 0;
            foreach (long t in covered)
            {
                if (t - prev > MaxGapMs) gaps.Add(moment(prev) + "-" + moment(t));
                prev = t;
            }
            if (end - prev > MaxGapMs) gaps.Add(moment(prev) + "-" + moment(end));
            if (gaps.Count > 0)
                amber.Add("No checkpoint reached the site during " + string.Join(", ", gaps.Take(5)) + (gaps.Count > 5 ? " and " + (gaps.Count - 5) + " more" : "") +
                          " - checked by the video's codes only.");
        }

        if (red.Count > 0) { red.AddRange(amber); return ("red", red); }
        if (amber.Count > 0) return ("amber", amber);
        int matched = checkpoints.Count;
        return ("green", new List<string>
        {
            matched == 0 ? "Started online, and short enough that the site's start code covers it: it ended before a checkpoint was due."
                         : matched + (matched == 1 ? " checkpoint, matching" : " checkpoints, each matching") + " the log, covering the whole run.",
        });
    }

    // --- the log against itself (T-0476; pure, tested) ----------------------------
    //
    // The server's own checks of the log, beside the receipt's timing (REVIEW.md
    // *What verification can honestly claim*, leg 2): a fork of the plugin can
    // drop a client check, not these, and no category turns them off. Each is
    // amber - the log contradicts itself - with the run's timer at that moment (At),
    // so a moderator finds it on the video. No speed check from positions
    // (author, 2026-12-01: ziplines, out-of-bounds falls and far bomb boosts
    // make a limit unreliable, and the risk that matters, a game a few percent
    // fast, moves no faster than the game allows; teleport-style speed shows
    // on the required video anyway).

    /// The most lines one check lists; the rest are counted in one more.
    public const int ShownPerCheck = 5;

    public sealed record Implausible(long RealMs, string Text);

    public static List<string> Texts(IEnumerable<Implausible> list) => list.Select(x => x.Text).ToList();

    /// Where the log contradicts itself: splits out of route order, a final
    /// timer longer than the log's real time since the timer read.
    public static List<Implausible> Implausibles(AttemptChain.Replay r)
    {
        var all = new List<Implausible>();
        if (r == null || r.Error != null) return all;
        all.AddRange(Capped(r, SplitOrder(r), n => n + " more split" + (n == 1 ? "" : "s") + " out of route order."));
        var t = TimerOverSpan(r);
        if (t != null) all.Add(t);
        var g = GameClockAhead(r);
        if (g != null) all.Add(g);
        var m = GameClockMissing(r);
        if (m != null) all.Add(m);
        return all;
    }

    private static IEnumerable<Implausible> Capped(AttemptChain.Replay r, List<Implausible> list, Func<int, string> more)
    {
        if (list.Count <= ShownPerCheck) return list;
        var shown = list.Take(ShownPerCheck).ToList();
        var rest = list[ShownPerCheck];
        shown.Add(new Implausible(rest.RealMs, "From " + At(r, rest.RealMs) + " on, " + more(list.Count - ShownPerCheck)));
        return shown;
    }

    /// Splits in route order: checkpoint rows one after another from the
    /// first (a checkpoint skipped by hand is still a split of its row), each
    /// split's timer at or after the one before, none after the final timer.
    public static List<Implausible> SplitOrder(AttemptChain.Replay r)
    {
        var list = new List<Implausible>();
        var at = Moments(r);
        int next = 0;
        long lastTimer = -1;
        foreach (var s in r.SplitLines)
        {
            if (s.Row != next)
                list.Add(new Implausible(s.RealMs, "At " + at(s.RealMs) + " checkpoint " + (s.Row + 1) + " was split while checkpoint " +
                                                   (next + 1) + " was next - out of route order."));
            else if (s.TimerMs >= 0 && lastTimer >= 0 && s.TimerMs < lastTimer)
                list.Add(new Implausible(s.RealMs, "At " + at(s.RealMs) + " checkpoint " + (s.Row + 1) + "'s split time (" + Clock(s.TimerMs) +
                                                   ") is earlier than the split before it (" + Clock(lastTimer) + ")."));
            else if (s.TimerMs >= 0 && r.Ended && r.FinalTimerMs >= 0 && s.TimerMs > r.FinalTimerMs)
                list.Add(new Implausible(s.RealMs, "At " + at(s.RealMs) + " checkpoint " + (s.Row + 1) + "'s split time (" + Clock(s.TimerMs) +
                                                   ") is after the final timer (" + Clock(r.FinalTimerMs) + ")."));
            next = s.Row + 1;
            if (s.TimerMs >= 0) lastTimer = Math.Max(lastTimer, s.TimerMs);
        }
        return list;
    }

    /// The final timer against the log's real time: from any reading of the
    /// timer (the attempt's start at 0, each step's and split's timer) to the
    /// end, the timer cannot count more than the real time between, give or
    /// take OfficialRefusal's allowance (the timer and the log's clock are
    /// two clocks read a frame apart). Null when it agrees.
    public static Implausible TimerOverSpan(AttemptChain.Replay r)
    {
        if (!r.Ended || r.FinalTimerMs < 0) return null;
        long end = r.EndMs, final = r.FinalTimerMs;
        var readings = new List<(long Real, long Timer)> { (0, 0) };
        readings.AddRange(r.Steps.Where(s => s.TimerMs >= 0).Select(s => (s.RealMs, s.TimerMs)));
        readings.AddRange(r.SplitLines.Where(s => s.TimerMs >= 0).Select(s => (s.RealMs, s.TimerMs)));
        long worst = 0;
        (long Real, long Timer) at = (0, 0);
        foreach (var x in readings)
        {
            long span = end - x.Real;
            long over = (final - x.Timer) - span - TimerOverSpanMs - (long)(Math.Max(0, span) * Drift);
            if (over > worst) { worst = over; at = x; }
        }
        if (worst <= 0) return null;
        long more = final - at.Timer - (end - at.Real);
        string since = at.Real == 0 && at.Timer == 0 ? "the attempt started"
                     : "the timer read " + Clock(at.Timer);
        return new Implausible(end, "The final timer, " + Clock(final) + ", counted " + Secs(more) +
                                    " s more than the real time that passed since " + since + ".");
    }

    /// The game's clock (the step's last column, T-0530) against the log's
    /// real time: from any step to the last, the game cannot have run more
    /// than the real time between, give or take the same allowance as the
    /// timer (the plugin already takes its own loads and fast-forward off).
    /// A log without the column, or with fewer than two steps of it: null.
    public static Implausible GameClockAhead(AttemptChain.Replay r)
    {
        var steps = r.Steps.Where(s => s.GameMs >= 0).ToList();
        if (steps.Count < 2) return null;
        var last = steps[^1];
        long worst = 0;
        AttemptChain.StepInfo at = null;
        foreach (var s in steps)
        {
            long span = last.RealMs - s.RealMs;
            long over = (last.GameMs - s.GameMs) - span - TimerOverSpanMs - (long)(span * Drift);
            if (over > worst) { worst = over; at = s; }
        }
        if (at == null) return null;
        long more = last.GameMs - at.GameMs - (last.RealMs - at.RealMs);
        return new Implausible(last.RealMs, "The game's own clock ran " + Secs(more) + " s ahead of the real time between " +
                                            At(r, at.RealMs) + " and " + At(r, last.RealMs) + " (" +
                                            Secs(last.GameMs - at.GameMs) + " s of game in " + Secs(last.RealMs - at.RealMs) +
                                            " s) - a sped-up game.");
    }

    /// The first plugin version whose steps carry the game clock.
    public static readonly Version GameClockSince = new Version(0, 24, 431);

    /// A log from a plugin that writes the game clock (GameClockSince on)
    /// whose steps lack it: a modified plugin dropping the column would
    /// otherwise judge as an old log. Older or unreadable versions: null.
    public static Implausible GameClockMissing(AttemptChain.Replay r)
    {
        if (r.Steps.Count == 0 || !Version.TryParse(r.Plugin, out var v) || v < GameClockSince) return null;
        var first = r.Steps.FirstOrDefault(s => s.GameMs < 0);
        if (first == null) return null;
        return new Implausible(first.RealMs, "The game clock is missing from the log (plugin " + r.Plugin +
                                             " writes it), so a sped-up game could not be checked.");
    }

    // --- the category's start and end (T-0536; pure, tested) -----------------------
    //
    // An official run's clock starts and ends by its category's two fields
    // (src/Data/RunCategory: `clock`, `end`), never by hand. The plugin does
    // that; this is the server's own look at the log, so a changed plugin
    // that starts the clock late or ends it early does not reach a board:
    // red, whatever the receipt says. Only a finished attempt of a category
    // that starts as a new game (the runs the plugin times by these fields),
    // from a plugin that knows them - an older one ended its runs by hand
    // and is not judged by a rule it never had.

    /// The first plugin version that starts and ends a new-game run by the
    /// category's `clock` and `end`.
    public static readonly Version StartEndSince = new Version(0, 24, 459);

    /// How far the end, or a late clock start, may be from where the
    /// category puts it (real ms in the log).
    public const long StartEndWithinMs = 100;

    /// How much before its start rule the clock's zero may sit. Not the
    /// 0.1 s of a late start: a clock started by an input counts the frame
    /// the input came in (its dt is the frame before), so its zero is one
    /// frame early by design, and a long frame is not a wrong start. An
    /// early start only makes the run longer; past this it is still red -
    /// the clock was not started by the category's rule at all.
    public const long StartEarlyMs = TimerOverSpanMs;

    /// Everything that makes an attempt red against its category's rules,
    /// codes or not: where the clock started and ended (StartEnd), the 100%
    /// check (Hundred), and the start it ran from (SpotRule, T-0453).
    public static List<string> OffRule(AttemptChain.Replay r, RunCategory category)
    {
        var bad = StartEnd(r, category);
        bad.AddRange(Hundred(r, category));
        bad.AddRange(SpotRule(r, category));
        return bad;
    }

    /// A finished run of a category that `requires = 100-percent` carries the
    /// plugin's `hundred` line from its end (Data/HundredPercent): one with
    /// something missing is red "not 100%" with the list; one without the
    /// line is red too (a 100% finish nobody checked). Not judged: an
    /// unfinished run, or a plugin older than the start / end rules.
    public static List<string> Hundred(AttemptChain.Replay r, RunCategory category)
    {
        var bad = new List<string>();
        if (r == null || r.Error != null || category == null || !category.NeedsHundredPercent) return bad;
        if (!r.Ended || r.EndReason != "finished") return bad;
        if (!Version.TryParse(r.Plugin, out var v) || v < StartEndSince) return bad;
        var line = r.Events.LastOrDefault(e => e.Kind == HundredPercent.EventKind && e.RealMs <= r.EndMs);
        if (line == null)
        {
            bad.Add("Not 100%: the log has no check of the 100% list at the end.");
            return bad;
        }
        if (!HundredPercent.Parse(line.Detail, out int missing, out string rest))
            bad.Add("Not 100%: the log's 100% check cannot be read.");
        else if (missing > 0)
            bad.Add("Not 100%: " + missing + " missing" + (rest.Length > 0 ? " - " + rest : "") + ".");
        return bad;
    }

    /// Why a finished run did not start or end where its category says
    /// (red); empty when it did, or when the attempt is not one this judges.
    ///  - The end: an `event` line of the category's end event at most
    ///    StartEndWithinMs before the `end` line; co-op: also the final
    ///    timer not before the last `all-ready` line's.
    ///  - The start: the timer's zero - the real ms minus the timer ms of
    ///    the log's first reading of a running timer (a step or an event
    ///    line) - against the first `first-input` event line, or against
    ///    the first step (the attempt's start, at control) for
    ///    `clock = control`.
    public static List<string> StartEnd(AttemptChain.Replay r, RunCategory category)
    {
        var bad = new List<string>();
        if (r == null || r.Error != null || category == null || !category.StartsAsNewGame) return bad;
        if (!r.Ended || r.EndReason != "finished") return bad;
        if (!Version.TryParse(r.Plugin, out var v) || v < StartEndSince) return bad;

        // The end.
        string end = category.EndEvent, endLabel = RunAudit.Label(end);
        var last = r.Events.LastOrDefault(e => e.Kind == end && e.RealMs <= r.EndMs);
        if (last == null)
            bad.Add("The run did not end at the category's end: its log has no '" + endLabel + "' before the end.");
        else if (r.EndMs - last.RealMs > StartEndWithinMs)
            bad.Add("The run did not end at the category's end: the last '" + endLabel + "' in its log is " +
                    Tenths(r.EndMs - last.RealMs) + " s before the end.");
        else if (CoopRun.Is(category))
        {
            // Co-op (T-2806): the time is the clock's at the last n/n, a second
            // before the cutscene; a run that has it later only lost time.
            var ready = r.Events.LastOrDefault(e => e.Kind == CoopRun.Ready && e.RealMs <= last.RealMs);
            if (ready == null)
                bad.Add("The run did not end at the category's end: its log never shows every player at the end panel.");
            else if (r.FinalTimerMs < ready.TimerMs - StartEndWithinMs)
                bad.Add("The run did not end at the category's end: its time is " + Tenths(ready.TimerMs - r.FinalTimerMs) +
                        " s before every player was at the end panel.");
        }

        // The start.
        bool control = category.StartsAtControl;
        string rule = control ? "when control arrives" : "on the runner's first input";
        long anchor;
        if (control) anchor = r.Steps.Count > 0 ? r.Steps[0].RealMs : 0;
        else
        {
            var input = r.Events.FirstOrDefault(e => e.Kind == "first-input");
            if (input == null)
            {
                bad.Add("The clock did not start at the category's start (" + rule + "): its log has no first input.");
                return bad;
            }
            anchor = input.RealMs;
        }
        var step = r.Steps.FirstOrDefault(s => s.TimerMs >= 0);
        var line = r.Events.FirstOrDefault(e => e.TimerMs >= 0);
        long zero;
        if (step == null && line == null)
        {
            bad.Add("The clock did not start at the category's start (" + rule + "): its log never reads a running timer.");
            return bad;
        }
        if (line != null && (step == null || line.RealMs <= step.RealMs)) zero = line.RealMs - line.TimerMs;
        else zero = step.RealMs - step.TimerMs;
        long off = zero - anchor;
        if (off > StartEndWithinMs)
            bad.Add("The clock did not start at the category's start (" + rule + "): it started " + Tenths(off) + " s later.");
        else if (off < -StartEarlyMs)
            bad.Add("The clock did not start at the category's start (" + rule + "): it started " + Tenths(-off) + " s earlier.");
        return bad;
    }

    /// Why an attempt of a category that names a spot (`spot = <id>`, its
    /// official run spot) does not count for it (red, T-0453; author
    /// 2026-10-21, T-0414 D2: rejected, so the runner sees why); empty when
    /// it started from that spot with the category's start state, or when
    /// the category names no spot or starts as a new game. The only trusted
    /// start is the category's own `starthash` (SHA-256 of the official run
    /// spot's save, set by an admin): the site's routes hold runners'
    /// captures and copies, which prove nothing (decisions.md *A run-spot
    /// category's start*). A spot category with no `starthash` has no
    /// official start yet, so nothing counts for it.
    public static List<string> SpotRule(AttemptChain.Replay r, RunCategory category)
    {
        var bad = new List<string>();
        if (r == null || r.Error != null || category == null || category.Spot.Length == 0 || category.StartsAsNewGame) return bad;
        if (r.SpotId != category.Spot)
        {
            bad.Add("The attempt did not start from " + category.Name + "'s spot (it started from " +
                    (r.SpotId.Length > 0 ? "spot " + r.SpotId : "no spot") + "), so it does not count for " + category.Name + ".");
            return bad;
        }
        if (category.StartHash.Length == 0)
            bad.Add(category.Name + " has no official start yet, so no attempt counts for it.");
        else if (r.SpotState.Length == 0)
            bad.Add("The log does not say which start state the spot loaded, so it cannot count for " + category.Name + ".");
        else if (!string.Equals(r.SpotState, category.StartHash, StringComparison.OrdinalIgnoreCase))
            bad.Add("The spot loaded a start state that is not " + category.Name + "'s, so the attempt does not count for it.");
        return bad;
    }

    private static string Tenths(long ms) => (ms / 1000.0).ToString("0.0", CultureInfo.InvariantCulture);

    public static string Clock(long ms)
    {
        long s = ms / 1000;
        return s >= 3600 ? (s / 3600) + ":" + (s / 60 % 60).ToString("00") + ":" + (s % 60).ToString("00")
                         : (s / 60) + ":" + (s % 60).ToString("00");
    }

    private static string Secs(long ms) => (ms / 1000.0).ToString("0", CultureInfo.InvariantCulture);

    // --- rows -----------------------------------------------------------------

    private sealed record AttemptRow(string Runner, string Category, string Spot, string Nonce, long? IssuedMs, long? LogMs,
                                     string EndReason, long? EndMs, long? FinalTimerMs, long? Steps, string Verdict, string Why,
                                     string ApprovedBy, bool Held, long? ReleasedMs);

    private AttemptRow Row(string id)
    {
        using var c = _store.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"SELECT runner_id, category, spot_id, nonce, issued_ms, log_ms, end_reason, end_ms, final_timer_ms,
                                   steps, verdict, why, approved_by, held, released_ms FROM attempts WHERE id = $id";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        string S(int i) => r.IsDBNull(i) ? null : r.GetString(i);
        long? L(int i) => r.IsDBNull(i) ? null : r.GetInt64(i);
        return new AttemptRow(r.GetString(0), r.GetString(1), r.GetString(2), S(3), L(4), L(5), S(6), L(7), L(8), L(9), S(10), S(11), S(12), r.GetInt64(13) == 1, L(14));
    }

    private List<Cp> Checkpoints(string id)
    {
        using var c = _store.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT step, head, received_ms FROM checkpoints WHERE attempt_id = $id ORDER BY step";
        cmd.Parameters.AddWithValue("$id", id);
        var list = new List<Cp>();
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(new Cp((int)r.GetInt64(0), r.GetString(1), r.GetInt64(2)));
        return list;
    }

    private static string[] Lines(string why) => string.IsNullOrEmpty(why) ? Array.Empty<string>() : why.Split('\n');

    private static string Iso(long? ms) =>
        ms == null ? null : DateTimeOffset.FromUnixTimeMilliseconds(ms.Value).UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);

    private static string Short(string s, int max)
    {
        s = AttemptChain.Clean(s ?? "");
        return s.Length > max ? s.Substring(0, max) : s;
    }
}
