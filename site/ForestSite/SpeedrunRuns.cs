using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using ForestOverlay.Data;

namespace ForestSite;

// ------------------------------------------------------------------
// speedrun.com's verified runs (T-0639, slice 1: the backend).
//
// The site polls speedrun.com's public API on a schedule (never per
// request) for each published category that follows a speedrun.com one
// (RunCategory.Source: "<category id>" or "<category id>/<value id>"), keeps
// the verified runs in their own table, and a pure merge ranks them in with
// the board's tool runs. speedrun.com rows carry the final time only: no
// replay, no green / amber state, no split deltas.
//
// The API shape here (GET /api/v1/leaderboards/{game}/category/{category}
// ?embed=players[&var-<variable>=<value>]) is from speedrun.com's API docs,
// not from a recorded response: data.runs[].{place, run}, run.{id, weblink,
// date, status, players[], times.primary_t} (seconds), and data.players.data
// [] with {rel: "user", id, names.international} or {rel: "guest", name}.
// ------------------------------------------------------------------
public sealed class SpeedrunRuns
{
    private readonly Store _store;
    private readonly Func<long> _now;
    private readonly Func<string, string> _link;

    /// `link`: a speedrun.com player id -> the tool runner id linked to that
    /// account (Store.RunnerOfSrc, T-0653), or null.
    public SpeedrunRuns(Store store, Func<string, string> link = null, Func<long> nowMs = null)
    {
        _store = store;
        _link = link ?? (_ => null);
        _now = nowMs ?? (() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        using var c = store.Open();
        using var cmd = c.CreateCommand();
        // players: a JSON array of { id, name } (id "" = a guest).
        cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS speedrun_runs (
  src_run_id TEXT PRIMARY KEY, category_id TEXT NOT NULL, players TEXT NOT NULL,
  time_ms INTEGER NOT NULL, date TEXT NOT NULL, weblink TEXT NOT NULL, synced INTEGER NOT NULL);
CREATE INDEX IF NOT EXISTS speedrun_runs_category ON speedrun_runs (category_id);
CREATE TABLE IF NOT EXISTS speedrun_boards (src TEXT PRIMARY KEY, weblink TEXT NOT NULL);";
        cmd.ExecuteNonQuery();
    }

    public sealed record Player(string Id, string Name);   // Id "" = a guest

    public sealed record SrcRun(string Id, string CategoryId, List<Player> Players, long TimeMs, string Date, string Weblink);

    /// Where a local category's runs are read: the speedrun.com category,
    /// and the variable value when the category is one value of a subcategory.
    public sealed record Target(string Src, string Category, string Variable, string Value);

    // --- parsing (pure) ----------------------------------------------------------

    /// `/games/<id>/categories?embed=variables` -> the target of each
    /// Source key Categories.Seeds makes.
    public static List<Target> Targets(JsonNode json)
    {
        var list = new List<Target>();
        if (json?["data"] is not JsonArray cats) return list;
        foreach (var cat in cats)
        {
            if ((string)cat?["type"] != "per-game") continue;
            string id = (string)cat["id"] ?? "";
            string varId = null; JsonObject values = null;
            if (cat["variables"]?["data"] is JsonArray vars)
                foreach (var v in vars)
                    if (v?["is-subcategory"]?.GetValue<bool>() == true) { varId = (string)v["id"]; values = v["values"]?["values"] as JsonObject; break; }
            if (values == null || values.Count == 0) { list.Add(new Target(id, id, null, null)); continue; }
            foreach (var (valueId, _) in values) list.Add(new Target(id + "/" + valueId, id, varId, valueId));
        }
        return list;
    }

    /// A leaderboard answer -> its verified runs, as `categoryId` (the
    /// local category) has them. Runs without a time or an id are skipped.
    public static List<SrcRun> Parse(JsonNode json, string categoryId)
    {
        var list = new List<SrcRun>();
        var data = json?["data"];
        if (data?["runs"] is not JsonArray runs) return list;
        // Embedded players, by id (a user) - the run's own entry has only the id.
        var users = new Dictionary<string, string>();
        var embedded = data["players"]?["data"] as JsonArray ?? data["players"] as JsonArray;
        if (embedded != null)
            foreach (var p in embedded)
            {
                string pid = (string)p?["id"];
                if (pid != null) users[pid] = ((string)p["names"]?["international"] ?? (string)p["name"] ?? pid).Trim();
            }
        foreach (var entry in runs)
        {
            var run = entry?["run"];
            string id = (string)run?["id"];
            if (string.IsNullOrEmpty(id)) continue;
            string status = (string)run["status"]?["status"];
            if (status != null && status != "verified") continue;
            double? secs = run["times"]?["primary_t"]?.GetValue<double>();
            if (secs == null || secs <= 0) continue;
            var players = new List<Player>();
            if (run["players"] is JsonArray ps)
                foreach (var p in ps)
                {
                    if ((string)p?["rel"] == "guest")
                    {
                        string gn = ((string)p["name"] ?? "").Trim();
                        if (gn.Length > 0) players.Add(new Player("", gn));
                    }
                    else if ((string)p?["id"] is { Length: > 0 } uid)
                        players.Add(new Player(uid, users.TryGetValue(uid, out string n) ? n : uid));
                }
            if (players.Count == 0) continue;
            list.Add(new SrcRun(id, categoryId, players, (long)Math.Round(secs.Value * 1000), ((string)run["date"] ?? "").Trim(),
                                ((string)run["weblink"] ?? "").Trim()));
        }
        return list;
    }

    // --- storage ------------------------------------------------------------------

    /// Replaces a category's stored runs with `runs` (one transaction).
    public void Store(string categoryId, IEnumerable<SrcRun> runs)
    {
        using var c = _store.Open();
        using var tx = c.BeginTransaction();
        using (var del = c.CreateCommand())
        {
            del.Transaction = tx;
            del.CommandText = "DELETE FROM speedrun_runs WHERE category_id = $c";
            del.Parameters.AddWithValue("$c", categoryId);
            del.ExecuteNonQuery();
        }
        foreach (var r in runs)
        {
            using var ins = c.CreateCommand();
            ins.Transaction = tx;
            ins.CommandText = @"INSERT OR REPLACE INTO speedrun_runs (src_run_id, category_id, players, time_ms, date, weblink, synced)
                                VALUES ($i, $c, $p, $t, $d, $w, $s)";
            ins.Parameters.AddWithValue("$i", r.Id);
            ins.Parameters.AddWithValue("$c", categoryId);
            ins.Parameters.AddWithValue("$p", JsonSerializer.Serialize(r.Players.Select(p => new { id = p.Id, name = p.Name })));
            ins.Parameters.AddWithValue("$t", r.TimeMs);
            ins.Parameters.AddWithValue("$d", r.Date);
            ins.Parameters.AddWithValue("$w", r.Weblink);
            ins.Parameters.AddWithValue("$s", _now());
            ins.ExecuteNonQuery();
        }
        tx.Commit();
    }

    public List<SrcRun> Runs(string categoryId)
    {
        var list = new List<SrcRun>();
        using var c = _store.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT src_run_id, players, time_ms, date, weblink FROM speedrun_runs WHERE category_id = $c ORDER BY time_ms, src_run_id";
        cmd.Parameters.AddWithValue("$c", categoryId ?? "");
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var players = new List<Player>();
            foreach (var p in JsonNode.Parse(r.GetString(1)) as JsonArray ?? new JsonArray())
                players.Add(new Player((string)p["id"] ?? "", (string)p["name"] ?? ""));
            list.Add(new SrcRun(r.GetString(0), categoryId, players, r.GetInt64(2), r.GetString(3), r.GetString(4)));
        }
        return list;
    }

    /// The page of a category's board on speedrun.com: the address the last
    /// poll was given for it, before that its category's page (every
    /// subcategory's). "" when it follows none.
    public string BoardUrl(RunCategory cat) => cat.Source.Length == 0 ? ""
        : _store.Scalar("SELECT weblink FROM speedrun_boards WHERE src = $s", ("$s", cat.Source)) as string
          ?? "https://www.speedrun.com/the_forest?x=" + Uri.EscapeDataString(cat.Source.Split('/')[0]);

    // --- the poll -----------------------------------------------------------------

    /// Reads every published category that follows speedrun.com and stores
    /// its runs. A category whose read fails keeps what it had; the first
    /// error is rethrown after the others are done. Returns what it did.
    public async Task<List<string>> Poll(HttpClient http, Categories categories, TimeSpan? pause = null)
    {
        var done = new List<string>();
        var wanted = categories.Published().Where(c => c.Source.Length > 0).ToList();
        if (wanted.Count == 0) return done;
        var targets = Targets(await Get(http, "https://www.speedrun.com/api/v1/games/" + Categories.SpeedrunGame + "/categories?embed=variables"))
            .ToDictionary(t => t.Src, t => t);
        // An empty list is a broken read, not every category gone: keep the stored runs.
        if (targets.Count == 0) throw new InvalidDataException("speedrun.com listed no categories");
        Exception first = null;
        foreach (var cat in wanted)
        {
            if (!targets.TryGetValue(cat.Source, out var t))
            {
                // Gone from speedrun.com's list: its stored runs go too, so the board stops ranking them.
                if (Runs(cat.Id).Count > 0) { Store(cat.Id, new List<SrcRun>()); done.Add(cat.Id + ": not on speedrun.com any more, its runs cleared"); }
                continue;
            }
            try
            {
                if (pause is { } p && done.Count > 0) await Task.Delay(p);
                string url = "https://www.speedrun.com/api/v1/leaderboards/" + Categories.SpeedrunGame + "/category/" + Uri.EscapeDataString(t.Category) +
                             "?embed=players&top=" + TopRanks + (t.Variable != null ? "&var-" + Uri.EscapeDataString(t.Variable) + "=" + Uri.EscapeDataString(t.Value) : "");
                var board = await Get(http, url);
                var runs = Parse(board, cat.Id);
                Store(cat.Id, runs);
                if ((string)board?["data"]?["weblink"] is { Length: > 0 } weblink)
                    _store.Update("INSERT INTO speedrun_boards (src, weblink) VALUES ($s, $w) ON CONFLICT (src) DO UPDATE SET weblink = $w",
                        ("$s", cat.Source), ("$w", weblink));
                done.Add(cat.Id + ": " + runs.Count + " run(s)");
            }
            catch (Exception ex) { first ??= ex; }
        }
        if (first != null) throw new InvalidOperationException("speedrun.com runs: " + first.Message + " (" + done.Count + " read)", first);
        return done;
    }

    /// How many places a leaderboard read asks for (the API's default is 3).
    public const int TopRanks = 1000;

    private static async Task<JsonNode> Get(HttpClient http, string url)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.UserAgent.ParseAdd("ForestSite/1.0 (+https://forest.deter.cloud)");
        using var res = await http.SendAsync(req);
        res.EnsureSuccessStatusCode();
        return JsonNode.Parse(await res.Content.ReadAsStringAsync());
    }

    // --- the merge (pure) ---------------------------------------------------------

    /// One row of a merged board: each runner's fastest verified time
    /// (decisions.md *speedrun.com rows on a board*, T-0639 rev 3).
    /// Source "tool": a tool run, with its AttemptId; SrcRunId / SrcUrl set
    /// only when that same run is verified on speedrun.com (SameRun). Source
    /// "speedrun.com": the final time only; Tool is the runner's (slower)
    /// tool run when their account is linked to one - never mixed into the
    /// row, shown apart (BEST WITH THE TOOL).
    public sealed class MergedRow
    {
        public int Rank;
        public string Source = "tool";
        public string AttemptId = "";
        public string RunnerId = "";     // the tool runner, "" for an unlinked speedrun.com one
        public string SrcPlayerId = "";
        public string Name = "";
        public long TimerMs;
        public long SetMs;               // unix ms (tool runs); 0 for speedrun.com
        public string Date = "";         // speedrun.com's date
        public string SrcRunId = "";
        public string SrcUrl = "";
        public string Verdict = "";
        public int RankWhenSet;
        public long[] SplitsMs = new long[0];
        public string[] Team;            // a co-op team's runner ids (T-2807), null = one runner
        public MergedRow Tool;           // a speedrun.com row's tool run (Source "tool", Rank 0), or null
    }

    /// A tool run of a board (its best per runner).
    public sealed record ToolRun(string AttemptId, string RunnerId, string Name, long TimerMs, long SetMs, string Verdict, int RankWhenSet, long[] SplitsMs, string[] Team = null);

    /// Whether a speedrun.com time and a tool time of one linked runner are
    /// the same run. speedrun.com has no tool run id (submission from the
    /// tool is not built), so the match is the linked account plus the time:
    /// equal to the precision the runner typed it in on speedrun.com (whole
    /// seconds, tenths, hundredths or ms, read from the stored value), within
    /// one such unit either way (they may have cut or rounded the tool's time).
    public static bool SameRun(long srcMs, long toolMs)
    {
        long unit = srcMs % 1000 == 0 ? 1000 : srcMs % 100 == 0 ? 100 : srcMs % 10 == 0 ? 10 : 1;
        return Math.Abs(srcMs - toolMs) < unit;
    }

    /// Ranks speedrun.com's runs in with the tool runs: one row per runner,
    /// their fastest verified time. A speedrun.com player linked to a tool
    /// runner (`link`: player id -> runner id, or null) is that runner:
    /// - their best speedrun.com run is their tool run (SameRun): the tool row,
    ///   with the speedrun.com link;
    /// - the speedrun.com time is faster: a speedrun.com row, ranked by it,
    ///   the tool run attached as Tool;
    /// - the tool run is faster: the tool row, no link (the speedrun.com run
    ///   is another, slower run).
    /// The row's name is speedrun.com's for a linked runner. Two accounts
    /// linked to one runner: the faster account decides. An unlinked
    /// speedrun.com player is a row of their own (a guest by name); a run
    /// with several players is a row for each. Ties share a rank (tool before
    /// speedrun.com, then by id).
    public static List<MergedRow> Merge(IEnumerable<ToolRun> tool, IEnumerable<SrcRun> src, Func<string, string> link)
    {
        var rows = new Dictionary<string, MergedRow>();
        foreach (var t in tool)
            rows["t:" + t.RunnerId] = new MergedRow
            {
                Source = "tool", AttemptId = t.AttemptId, RunnerId = t.RunnerId, Name = t.Name, TimerMs = t.TimerMs, SetMs = t.SetMs,
                Verdict = t.Verdict, RankWhenSet = t.RankWhenSet, SplitsMs = t.SplitsMs,
            };
        // Each speedrun.com player's best run (by time, then run id).
        var best = new Dictionary<string, (SrcRun run, Player player)>();
        foreach (var r in src.OrderBy(r => r.TimeMs).ThenBy(r => r.Id, StringComparer.Ordinal))
            foreach (var p in r.Players)
            {
                string key = p.Id.Length > 0 ? "u:" + p.Id : "g:" + p.Name.ToLowerInvariant();
                if (!best.ContainsKey(key)) best[key] = (r, p);
            }
        var decided = new HashSet<string>();   // linked runners an account already decided (the faster one)
        foreach (var (key, (r, p)) in best.OrderBy(kv => kv.Value.run.TimeMs).ThenBy(kv => kv.Key, StringComparer.Ordinal))
        {
            string runner = p.Id.Length > 0 ? link?.Invoke(p.Id) : null;
            if (string.IsNullOrEmpty(runner))
            {
                rows["s:" + key] = SrcRow(r, p, "");
                continue;
            }
            if (!decided.Add(runner)) continue;
            if (!rows.TryGetValue("t:" + runner, out var own)) { rows["t:" + runner] = SrcRow(r, p, runner); continue; }
            own.Name = p.Name;
            own.SrcPlayerId = p.Id;
            if (SameRun(r.TimeMs, own.TimerMs)) { own.SrcRunId = r.Id; own.SrcUrl = r.Weblink; }
            else if (r.TimeMs < own.TimerMs)
            {
                var row = SrcRow(r, p, runner);
                row.Tool = own;
                rows["t:" + runner] = row;
            }
            // else: the tool run is faster, a plain tool row
        }
        return Ranked(rows.Values);
    }

    private static List<MergedRow> Ranked(IEnumerable<MergedRow> rows)
    {
        var list = rows
            .OrderBy(r => r.TimerMs).ThenBy(r => r.Source == "tool" ? 0 : 1)
            .ThenBy(r => r.Source == "tool" ? r.AttemptId : r.SrcRunId, StringComparer.Ordinal).ToList();
        for (int i = 0; i < list.Count; i++)
            list[i].Rank = i > 0 && list[i].TimerMs == list[i - 1].TimerMs ? list[i - 1].Rank : i + 1;
        return list;
    }

    private static MergedRow SrcRow(SrcRun r, Player p, string runner) => new()
    {
        Source = "speedrun.com", RunnerId = runner, SrcPlayerId = p.Id, Name = p.Name, TimerMs = r.TimeMs, Date = r.Date,
        SrcRunId = r.Id, SrcUrl = r.Weblink,
    };

    /// The same for a co-op category (T-2807): a row per team, named "A + B" -
    /// a team is its players, whatever their order. speedrun.com's run is a tool
    /// team's when every player of it is linked and they are that team; the
    /// faster time decides as in Merge. `person`: the runner reading it; a row
    /// of a team they are in carries their id.
    public static List<MergedRow> MergeTeams(IEnumerable<ToolRun> tool, IEnumerable<SrcRun> src, Func<string, string> link, string person)
    {
        var rows = new Dictionary<string, MergedRow>();
        foreach (var t in tool)
            rows["t:" + TeamKey(t.Team)] = new MergedRow
            {
                Source = "tool", AttemptId = t.AttemptId, RunnerId = t.RunnerId, Team = t.Team, Name = t.Name, TimerMs = t.TimerMs, SetMs = t.SetMs,
                Verdict = t.Verdict, RankWhenSet = t.RankWhenSet, SplitsMs = t.SplitsMs,
            };
        var decided = new HashSet<string>();   // each team's fastest run on speedrun.com
        foreach (var r in src.OrderBy(r => r.TimeMs).ThenBy(r => r.Id, StringComparer.Ordinal))
        {
            string[] linked = r.Players.Select(p => p.Id.Length > 0 ? link?.Invoke(p.Id) ?? "" : "").ToArray();
            string key = linked.All(l => l.Length > 0) ? "t:" + TeamKey(linked)
                : "s:" + TeamKey(r.Players.Select(p => p.Id.Length > 0 ? "u:" + p.Id : "g:" + p.Name.ToLowerInvariant()));
            if (!decided.Add(key)) continue;
            rows.TryGetValue(key, out var own);
            if (own != null && SameRun(r.TimeMs, own.TimerMs)) { own.SrcRunId = r.Id; own.SrcUrl = r.Weblink; continue; }
            if (own != null && r.TimeMs >= own.TimerMs) continue;
            var row = SrcRow(r, r.Players[0], person != null && linked.Contains(person) ? person : "");
            row.Name = string.Join(" + ", r.Players.Select(p => p.Name).OrderBy(n => n, StringComparer.OrdinalIgnoreCase));
            row.Team = linked.Where(l => l.Length > 0).ToArray();
            row.Tool = own;
            rows[key] = row;
        }
        return Ranked(rows.Values);
    }

    /// The same for the same players in any order.
    public static string TeamKey(IEnumerable<string> ids) => string.Join("+", ids.Distinct().OrderBy(x => x, StringComparer.Ordinal));

    /// The runs for a category's board, merged with `tool`. `teams`: a co-op category's.
    public List<MergedRow> MergedBoard(string categoryId, IEnumerable<ToolRun> tool, bool teams = false, string person = null) =>
        teams ? MergeTeams(tool, Runs(categoryId), _link, person) : Merge(tool, Runs(categoryId), _link);

}
