using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;

namespace ForestSite;

// ------------------------------------------------------------------
// Everything the site keeps: a SQLite file for the index (runners, the
// routes seen, runs, spot submissions) and the uploaded texts, gzipped or
// packed, beside it. The .run text is kept verbatim - the site's parsed
// view is rebuilt from it, so a format change never needs a migration.
//
//   <data>/forest.db
//   <data>/runs/<segment id>/<run id>.run.gz    (uploaded as text)
//   <data>/runs/<segment id>/<run id>.run.fpk   (uploaded in parts, kept as it came: src/Data/RunParts, T-1235)
//   <data>/submissions/<id>.foseg.gz
//   <data>/startstates/<sha of segment id + route>.fosave.gz
// ------------------------------------------------------------------
public sealed class Store
{
    private readonly string _dir;
    private readonly string _connection;

    /// The performance summaries (T-0953), their rows deleted with their run.
    public PerfData Perf { get; }

    public Store(string dataDir)
    {
        _dir = dataDir;
        Directory.CreateDirectory(_dir);
        _connection = new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(_dir, "forest.db"),
            Cache = SqliteCacheMode.Shared,
        }.ToString();

        using var c = Open();
        Exec(c, "PRAGMA journal_mode=WAL;");
        Exec(c, @"
CREATE TABLE IF NOT EXISTS runners (
  id TEXT PRIMARY KEY, name TEXT NOT NULL, token_hash TEXT,
  created TEXT NOT NULL, banned INTEGER NOT NULL DEFAULT 0);
CREATE TABLE IF NOT EXISTS routes (
  segment_id TEXT NOT NULL, route TEXT NOT NULL, name TEXT NOT NULL,
  category TEXT NOT NULL, block TEXT NOT NULL, community INTEGER NOT NULL,
  first_seen TEXT NOT NULL, PRIMARY KEY (segment_id, route));
CREATE TABLE IF NOT EXISTS runs (
  id INTEGER PRIMARY KEY AUTOINCREMENT, segment_id TEXT NOT NULL, route TEXT NOT NULL,
  runner_id TEXT NOT NULL, runner_name TEXT NOT NULL, duration REAL NOT NULL,
  splits TEXT NOT NULL, recorded TEXT NOT NULL, uploaded TEXT NOT NULL,
  flagged INTEGER NOT NULL DEFAULT 0, hidden INTEGER NOT NULL DEFAULT 0);
CREATE INDEX IF NOT EXISTS runs_route ON runs (segment_id, route);
CREATE UNIQUE INDEX IF NOT EXISTS runs_once ON runs (runner_id, segment_id, recorded, duration);
CREATE TABLE IF NOT EXISTS submissions (
  id INTEGER PRIMARY KEY AUTOINCREMENT, runner_id TEXT NOT NULL, segment_id TEXT NOT NULL,
  name TEXT NOT NULL, uploaded TEXT NOT NULL, status TEXT NOT NULL DEFAULT 'open');");

        // A runner's spot belongs to the runner who first uploaded a run on
        // it (2026-09-27): their later uploads carry its renames, and the
        // site shows who made it. Older databases get the column and the
        // first uploader of each route.
        // T-1321: when the owner last sent the spot itself (its edits, with no run); '' = never.
        if (!HasColumn(c, "routes", "sent"))
            Exec(c, "ALTER TABLE routes ADD COLUMN sent TEXT NOT NULL DEFAULT '';");
        if (!HasColumn(c, "routes", "owner"))
        {
            Exec(c, "ALTER TABLE routes ADD COLUMN owner TEXT NOT NULL DEFAULT '';");
            Exec(c, @"UPDATE routes SET owner = COALESCE((SELECT x.runner_id FROM runs x
                      WHERE x.segment_id = routes.segment_id AND x.route = routes.route ORDER BY x.id LIMIT 1), '')
                      WHERE community = 0;");
        }
        // Admins besides the owner (FOREST_ADMIN_TOKEN): a named token each,
        // made and revoked by the owner on /admin (author, 2026-09-27: not
        // one shared key). Every change an admin makes is logged.
        Exec(c, @"
CREATE TABLE IF NOT EXISTS admins (
  id INTEGER PRIMARY KEY AUTOINCREMENT, name TEXT NOT NULL, token_hash TEXT NOT NULL UNIQUE,
  created TEXT NOT NULL, revoked INTEGER NOT NULL DEFAULT 0);
CREATE TABLE IF NOT EXISTS admin_log (
  id INTEGER PRIMARY KEY AUTOINCREMENT, admin TEXT NOT NULL, action TEXT NOT NULL,
  status INTEGER NOT NULL, at TEXT NOT NULL);");
        // Runs from a session with ModAPI mods loaded carry the mark (T-0295).
        if (!HasColumn(c, "runs", "modapi"))
            Exec(c, "ALTER TABLE runs ADD COLUMN modapi INTEGER NOT NULL DEFAULT 0;");
        // And the names of any other mods seen (T-0308); '' = none.
        if (!HasColumn(c, "runs", "mods"))
            Exec(c, "ALTER TABLE runs ADD COLUMN mods TEXT NOT NULL DEFAULT '';");
        if (!HasColumn(c, "submissions", "start_state"))
            Exec(c, "ALTER TABLE submissions ADD COLUMN start_state INTEGER NOT NULL DEFAULT 0;");
        // Runner sign-in on the site (T-0652; author, 2026-12-12): the game
        // asks for a one-time code with its token and opens the browser on
        // it; the code becomes a browser session (a cookie) for 30 days.
        Exec(c, @"
CREATE TABLE IF NOT EXISTS sign_in_codes (
  code_hash TEXT PRIMARY KEY, runner_id TEXT NOT NULL, expires TEXT NOT NULL);
CREATE TABLE IF NOT EXISTS runner_sessions (
  token_hash TEXT PRIMARY KEY, runner_id TEXT NOT NULL, created TEXT NOT NULL, expires TEXT NOT NULL);");
        // Sign in with speedrun.com (T-0653; author, 2026-12-12): a runner id
        // linked to a speedrun.com account (linked once from a game-signed-in
        // browser); a session made from a speedrun.com key carries the
        // account and sees every runner id linked to it.
        Exec(c, @"
CREATE TABLE IF NOT EXISTS src_links (
  runner_id TEXT PRIMARY KEY, src_id TEXT NOT NULL, src_name TEXT NOT NULL, linked TEXT NOT NULL);
CREATE INDEX IF NOT EXISTS src_links_src ON src_links (src_id);");
        if (!HasColumn(c, "runner_sessions", "src_id"))
            Exec(c, "ALTER TABLE runner_sessions ADD COLUMN src_id TEXT NOT NULL DEFAULT '';");
        // Hold back (T-0292; author, 2026-10-11 / 2026-12-12): a run the runner
        // holds back is stored and judged on arrival as any, but is in no list,
        // board, rank or post until they release it (released_ms = when).
        if (!HasColumn(c, "runs", "held"))
            Exec(c, "ALTER TABLE runs ADD COLUMN held INTEGER NOT NULL DEFAULT 0; ALTER TABLE runs ADD COLUMN released_ms INTEGER;");
        c.Close();
        Perf = new PerfData(this);   // the performance tables (T-0953)
    }

    internal static bool HasColumn(SqliteConnection c, string table, string column)
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = "PRAGMA table_info(" + table + ")";
        using var r = cmd.ExecuteReader();
        while (r.Read())
            if (r.GetString(1) == column) return true;
        return false;
    }

    public SqliteConnection Open()
    {
        var c = new SqliteConnection(_connection);
        c.Open();
        return c;
    }

    // --- runners --------------------------------------------------------

    /// A new token for a runner id nobody holds yet; null when it is taken.
    public string Register(string runnerId, string name)
    {
        string token = "ft_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        using var c = Open();
        using var cmd = c.CreateCommand();
        // A runner whose token the author reset (token_hash NULL) can
        // register again; a held one cannot.
        cmd.CommandText = @"
INSERT INTO runners (id, name, token_hash, created) VALUES ($id, $name, $hash, $now)
ON CONFLICT(id) DO UPDATE SET token_hash = $hash, name = $name WHERE runners.token_hash IS NULL";
        cmd.Parameters.AddWithValue("$id", runnerId);
        cmd.Parameters.AddWithValue("$name", name);
        cmd.Parameters.AddWithValue("$hash", Hash(token));
        cmd.Parameters.AddWithValue("$now", Now());
        return cmd.ExecuteNonQuery() == 1 ? token : null;
    }

    /// The runner id a token belongs to; null for an unknown token or a
    /// banned runner.
    public string RunnerOf(string token)
    {
        if (string.IsNullOrEmpty(token)) return null;
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT id FROM runners WHERE token_hash = $h AND banned = 0";
        cmd.Parameters.AddWithValue("$h", Hash(token));
        return cmd.ExecuteScalar() as string;
    }

    // --- runner sign-in on the site (T-0652) -------------------------------

    public static readonly TimeSpan SignInCodeLife = TimeSpan.FromMinutes(2);
    public static readonly TimeSpan SessionLife = TimeSpan.FromDays(30);

    /// A one-time sign-in code for a runner (the game opens /signin#code).
    public string SignInCode(string runnerId)
    {
        string code = "fs_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
        Update("DELETE FROM sign_in_codes WHERE expires < $now", ("$now", Now()));
        Update("INSERT INTO sign_in_codes (code_hash, runner_id, expires) VALUES ($h, $r, $e)",
               ("$h", Hash(code)), ("$r", runnerId), ("$e", Later(SignInCodeLife)));
        return code;
    }

    /// Whose sign-in code this is, without spending it (the page asks "Sign in
    /// as X?" first); null for what UseSignInCode refuses.
    public string SignInCodeRunner(string code) =>
        string.IsNullOrEmpty(code) || code.Length > 64 ? null
            : Scalar("SELECT c.runner_id FROM sign_in_codes c JOIN runners r ON r.id = c.runner_id " +
                     "WHERE c.code_hash = $h AND c.expires >= $now AND r.banned = 0",
                     ("$h", Hash(code)), ("$now", Now())) as string;

    /// Spends a sign-in code: a new session token and its runner, or null
    /// for an unknown, used or expired code, or a banned runner.
    public (string token, string runner)? UseSignInCode(string code)
    {
        if (string.IsNullOrEmpty(code) || code.Length > 64) return null;
        string runner;
        using (var c = Open())
        using (var cmd = c.CreateCommand())
        {
            // One statement: two tabs opening the same link get one session.
            cmd.CommandText = "DELETE FROM sign_in_codes WHERE code_hash = $h RETURNING runner_id, expires";
            cmd.Parameters.AddWithValue("$h", Hash(code));
            using var r = cmd.ExecuteReader();
            if (!r.Read() || string.CompareOrdinal(r.GetString(1), Now()) < 0) return null;
            runner = r.GetString(0);
        }
        if (!Exists("SELECT 1 FROM runners WHERE id = $id AND banned = 0", ("$id", runner))) return null;
        var src = SrcOf(runner);
        return (NewSession(runner, src?.id ?? ""), runner);
    }

    /// A browser session for a runner (the game's link) or a speedrun.com
    /// account (runner "", src set); its token.
    public string NewSession(string runner, string srcId)
    {
        string token = "fr_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        Update("DELETE FROM runner_sessions WHERE expires < $now", ("$now", Now()));
        Update("INSERT INTO runner_sessions (token_hash, runner_id, created, expires, src_id) VALUES ($h, $r, $now, $e, $s)",
               ("$h", Hash(token)), ("$r", runner ?? ""), ("$now", Now()), ("$e", Later(SessionLife)), ("$s", srcId ?? ""));
        return token;
    }

    /// A live session's runner ("" for a speedrun.com sign-in) and
    /// speedrun.com account ("" when not linked); null for unknown, expired
    /// or signed out.
    public (string runner, string src)? Session(string token)
    {
        if (string.IsNullOrEmpty(token) || token.Length > 64) return null;
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT runner_id, src_id FROM runner_sessions WHERE token_hash = $h AND expires >= $now";
        cmd.Parameters.AddWithValue("$h", Hash(token));
        cmd.Parameters.AddWithValue("$now", Now());
        using var r = cmd.ExecuteReader();
        return r.Read() ? (r.GetString(0), r.GetString(1)) : null;
    }

    /// The runner ids a browser session sees as its own: its runner and
    /// every runner linked to its speedrun.com account, banned ones left out.
    public List<string> SessionRunners(string token)
    {
        var list = new List<string>();
        if (Session(token) is not { } s) return list;
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"SELECT id FROM runners WHERE banned = 0 AND (id = $r
            OR ($s <> '' AND id IN (SELECT runner_id FROM src_links WHERE src_id = $s))) ORDER BY id";
        cmd.Parameters.AddWithValue("$r", s.runner);
        cmd.Parameters.AddWithValue("$s", s.src);
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(r.GetString(0));
        return list;
    }

    /// The runner /api/me names: the session's own (a game sign-in), else
    /// the first linked one; null for none.
    public string SessionRunner(string token)
    {
        var l = SessionRunners(token);
        if (l.Count == 0) return null;
        string own = Session(token)?.runner;
        return !string.IsNullOrEmpty(own) && l.Contains(own) ? own : l[0];
    }

    /// Links a runner id to a speedrun.com account (replacing an older link)
    /// and marks the session with it.
    public void LinkSrc(string sessionToken, string runner, string srcId, string srcName)
    {
        Update(@"INSERT INTO src_links (runner_id, src_id, src_name, linked) VALUES ($r, $s, $n, $now)
                 ON CONFLICT(runner_id) DO UPDATE SET src_id = $s, src_name = $n, linked = $now",
               ("$r", runner), ("$s", srcId), ("$n", srcName), ("$now", Now()));
        // Every game session of this runner follows the link (a relink to another account too).
        Update("UPDATE runner_sessions SET src_id = $s WHERE token_hash = $h OR runner_id = $r",
               ("$s", srcId), ("$h", Hash(sessionToken)), ("$r", runner));
    }

    /// Drops a runner's speedrun.com link; its sessions keep only the runner.
    public bool UnlinkSrc(string runner)
    {
        bool had = Update("DELETE FROM src_links WHERE runner_id = $r", ("$r", runner)) == 1;
        Update("UPDATE runner_sessions SET src_id = '' WHERE runner_id = $r", ("$r", runner));
        return had;
    }

    /// Drops every link to a speedrun.com account (its owner, signed in with
    /// the key); returns how many. Sessions opened by it then name no runner.
    public int UnlinkAccount(string srcId)
    {
        if (string.IsNullOrEmpty(srcId)) return 0;
        int had = Update("DELETE FROM src_links WHERE src_id = $s", ("$s", srcId));
        Update("UPDATE runner_sessions SET src_id = '' WHERE src_id = $s", ("$s", srcId));
        return had;
    }

    /// The speedrun.com account a runner id is linked to; null when none.
    public (string id, string name)? SrcOf(string runner)
    {
        if (string.IsNullOrEmpty(runner)) return null;
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT src_id, src_name FROM src_links WHERE runner_id = $r";
        cmd.Parameters.AddWithValue("$r", runner);
        using var r = cmd.ExecuteReader();
        return r.Read() ? (r.GetString(0), r.GetString(1)) : null;
    }

    /// The speedrun.com account's name as last linked ("" for none).
    public string SrcName(string srcId) =>
        string.IsNullOrEmpty(srcId) ? "" : Scalar("SELECT src_name FROM src_links WHERE src_id = $s ORDER BY linked DESC LIMIT 1", ("$s", srcId)) as string ?? "";

    /// The runner id a speedrun.com account is linked to, for the board's
    /// merge (T-0639): the latest link of a runner not banned; null for none.
    public string RunnerOfSrc(string srcId) =>
        string.IsNullOrEmpty(srcId) ? null : Scalar(@"SELECT l.runner_id FROM src_links l JOIN runners r ON r.id = l.runner_id
            WHERE l.src_id = $s AND r.banned = 0 ORDER BY l.linked DESC, l.runner_id LIMIT 1", ("$s", srcId)) as string;

    /// One runner across installs (T-1059; decisions.md *Identity*: "one row
    /// across installs"): every runner id whose speedrun.com account is linked
    /// to more than one id -> the id that stands for them all, RunnerOfSrc's
    /// (the latest link). Ids not in it stand for themselves (PersonOf).
    /// Banned runners stay apart.
    public Dictionary<string, string> Persons()
    {
        var map = new Dictionary<string, string>();
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"SELECT l.src_id, l.runner_id FROM src_links l JOIN runners r ON r.id = l.runner_id
            WHERE r.banned = 0 ORDER BY l.src_id, l.linked DESC, l.runner_id";
        using var rd = cmd.ExecuteReader();
        string src = null, first = null;
        while (rd.Read())
        {
            string id = rd.GetString(1);
            if (rd.GetString(0) != src) { src = rd.GetString(0); first = id; continue; }
            map[first] = first;
            map[id] = first;
        }
        return map;
    }

    public static string PersonOf(Dictionary<string, string> persons, string runner) =>
        runner != null && persons.TryGetValue(runner, out string p) ? p : runner;

    /// Whether any runner id is linked to the account.
    public bool SrcLinked(string srcId) => Exists("SELECT 1 FROM src_links WHERE src_id = $s", ("$s", srcId));

    public void EndSession(string token)
    {
        if (!string.IsNullOrEmpty(token)) Update("DELETE FROM runner_sessions WHERE token_hash = $h", ("$h", Hash(token)));
    }

    private static string Later(TimeSpan t) => (DateTime.UtcNow + t).ToString("o", CultureInfo.InvariantCulture);

    /// A runner's registered name ("" for an unknown id).
    public string RunnerName(string runnerId) =>
        Scalar("SELECT name FROM runners WHERE id = $id", ("$id", runnerId)) as string ?? "";

    /// Moves a runner to a new id (T-0478): the plugin's one request after
    /// the runner id stopped being a hash of the Steam id (REVIEW.md item
    /// 10 - that hash maps back to the Steam profile in minutes). Every row
    /// that names the old id - the registration with its token, runs, the
    /// spots they own, submissions, attempts - takes the new one, and each
    /// stored .run text's `runner|` line is rewritten. Attempt logs are not:
    /// the runner line is inside their hash chain, so the logs of attempts
    /// sent before the move keep the old id (the runner can delete them).
    /// 200 = moved (or already that id), 409 = the new id is someone's.
    public (int status, string message) Rekey(string oldId, string newId)
    {
        if (oldId == newId) return (200, "already this id");
        var runIds = new List<(long id, string segment)>();
        using (var c = Open())
        using (var tx = c.BeginTransaction())
        {
            using (var taken = c.CreateCommand())
            {
                taken.Transaction = tx;
                taken.CommandText = @"SELECT (SELECT COUNT(*) FROM runners WHERE id = $n) + (SELECT COUNT(*) FROM runs WHERE runner_id = $n)
                                           + (SELECT COUNT(*) FROM attempts WHERE runner_id = $n)";
                taken.Parameters.AddWithValue("$n", newId);
                if (Convert.ToInt64(taken.ExecuteScalar()) > 0) return (409, "that runner id is taken");
            }
            using (var cmd = c.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = @"
INSERT INTO runners (id, name, token_hash, created, banned) SELECT $n, name, token_hash, created, banned FROM runners WHERE id = $o;
DELETE FROM runners WHERE id = $o;
UPDATE runs SET runner_id = $n WHERE runner_id = $o;
UPDATE routes SET owner = $n WHERE owner = $o;
UPDATE submissions SET runner_id = $n WHERE runner_id = $o;
UPDATE attempts SET runner_id = $n WHERE runner_id = $o;
UPDATE sign_in_codes SET runner_id = $n WHERE runner_id = $o;
UPDATE runner_sessions SET runner_id = $n WHERE runner_id = $o;
UPDATE src_links SET runner_id = $n WHERE runner_id = $o;
UPDATE perf_summaries SET runner_id = $n WHERE runner_id = $o;";
                cmd.Parameters.AddWithValue("$o", oldId);
                cmd.Parameters.AddWithValue("$n", newId);
                cmd.ExecuteNonQuery();
            }
            using (var read = c.CreateCommand())
            {
                read.Transaction = tx;
                read.CommandText = "SELECT id, segment_id FROM runs WHERE runner_id = $n";
                read.Parameters.AddWithValue("$n", newId);
                using var r = read.ExecuteReader();
                while (r.Read()) runIds.Add((r.GetInt64(0), r.GetString(1)));
            }
            tx.Commit();
        }
        // The files after the commit: a crash between leaves a file with the
        // old id under the new row, which a second request does not fix -
        // rare, and only the text's runner line, never what the site shows.
        foreach (var (id, segment) in runIds)
        {
            RestampRun(segment, id, oldId, newId);
        }
        return (200, "moved with " + runIds.Count + (runIds.Count == 1 ? " run" : " runs"));
    }

    private int _merges;
    /// Joins made since the start: a cached board that names a runner is old after one.
    public int Merges => Volatile.Read(ref _merges);

    /// Joins runner `from` into runner `to` (T-1059, an admin's): the way
    /// back for a runner who lost their token (a reinstall) and registered
    /// again. Every row that names `from` takes `to`, as Rekey does; `to`
    /// keeps its name and token, `from`'s registration goes, so its token
    /// stops working. A run both hold (the same attempt sent twice) is kept
    /// once. Attempt logs keep the id inside their hash chain (Rekey).
    /// 200 = joined, 404 = not both runners, 409 = one is banned.
    public (int status, string message) Merge(string from, string to)
    {
        if (from == to) return (400, "the same runner");
        var runs = new List<(long id, string segment)>();
        var twice = new List<long>();
        using (var c = Open())
        using (var tx = c.BeginTransaction())
        {
            SqliteCommand Cmd(string sql)
            {
                var cmd = c.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = sql;
                cmd.Parameters.AddWithValue("$o", from);
                cmd.Parameters.AddWithValue("$n", to);
                return cmd;
            }
            using (var both = Cmd("SELECT COUNT(*), COALESCE(SUM(banned), 0) FROM runners WHERE id IN ($o, $n)"))
            using (var r = both.ExecuteReader())
            {
                r.Read();
                if (r.GetInt64(0) != 2) return (404, "no such runner");
                if (r.GetInt64(1) > 0) return (409, "a banned runner is not joined");
            }
            using (var dup = Cmd(@"SELECT o.id FROM runs o JOIN runs n ON n.runner_id = $n AND n.segment_id = o.segment_id
                                       AND n.recorded = o.recorded AND n.duration = o.duration WHERE o.runner_id = $o"))
            using (var r = dup.ExecuteReader())
                while (r.Read()) twice.Add(r.GetInt64(0));
            using (var own = Cmd("SELECT id, segment_id FROM runs WHERE runner_id = $o"))
            using (var r = own.ExecuteReader())
                while (r.Read())
                    if (!twice.Contains(r.GetInt64(0))) runs.Add((r.GetInt64(0), r.GetString(1)));
            // The copies stay behind under `from` (the unique index) and are deleted below.
            using (var move = Cmd(@"
UPDATE OR IGNORE runs SET runner_id = $n WHERE runner_id = $o;
UPDATE routes SET owner = $n WHERE owner = $o;
UPDATE submissions SET runner_id = $n WHERE runner_id = $o;
UPDATE attempts SET runner_id = $n WHERE runner_id = $o;
UPDATE perf_summaries SET runner_id = $n WHERE runner_id = $o;
UPDATE OR IGNORE src_links SET runner_id = $n WHERE runner_id = $o;
DELETE FROM src_links WHERE runner_id = $o;
DELETE FROM sign_in_codes WHERE runner_id = $o;
DELETE FROM runner_sessions WHERE runner_id = $o;
DELETE FROM runners WHERE id = $o;"))
                move.ExecuteNonQuery();
            tx.Commit();
        }
        Interlocked.Increment(ref _merges);
        foreach (long id in twice) DeleteRun(id);
        // After the commit, as Rekey: only the text's runner line.
        foreach (var (id, segment) in runs)
        {
            RestampRun(segment, id, from, to);
        }
        return (200, "joined with " + runs.Count + (runs.Count == 1 ? " run" : " runs"));
    }

    /// A runner's own run (T-0478): deleted like an admin's delete, but only
    /// theirs - someone else's id answers false, as an unknown one does.
    public bool DeleteOwnRun(string runnerId, long id) =>
        Convert.ToInt64(Scalar("SELECT COUNT(*) FROM runs WHERE id = $id AND runner_id = $r", ("$id", id), ("$r", runnerId))) == 1
        && DeleteRun(id);

    /// Every run of a runner (T-0478, "delete my data"), and each spot they
    /// own that no one else has a run on - it would be left empty. A spot
    /// with other runners' runs stays, theirs. How many runs went.
    public int DeleteRunnerRuns(string runnerId)
    {
        var ids = new List<long>();
        using (var c = Open())
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = "SELECT id FROM runs WHERE runner_id = $r";
            cmd.Parameters.AddWithValue("$r", runnerId);
            using var r = cmd.ExecuteReader();
            while (r.Read()) ids.Add(r.GetInt64(0));
        }
        foreach (long id in ids) DeleteRun(id);
        var spots = new List<string>();
        using (var c = Open())
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = @"SELECT DISTINCT segment_id FROM routes o WHERE owner = $r AND community = 0
                                AND NOT EXISTS (SELECT 1 FROM runs x WHERE x.segment_id = o.segment_id)";
            cmd.Parameters.AddWithValue("$r", runnerId);
            using var r = cmd.ExecuteReader();
            while (r.Read()) spots.Add(r.GetString(0));
        }
        foreach (string s in spots) DeleteSpot(s);
        return ids.Count;
    }

    public bool ResetToken(string runnerId) =>
        Update("UPDATE runners SET token_hash = NULL WHERE id = $id", ("$id", runnerId)) == 1;

    public bool Ban(string runnerId, bool banned) =>
        Update("UPDATE runners SET banned = $b WHERE id = $id", ("$id", runnerId), ("$b", banned ? 1 : 0)) == 1;

    /// Every runner, newest first, for the admin page.
    public List<object> Runners()
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"SELECT r.id, r.name, r.created, r.banned, r.token_hash IS NOT NULL,
                                   (SELECT COUNT(*) FROM runs x WHERE x.runner_id = r.id),
                                   (SELECT MAX(x.uploaded) FROM runs x WHERE x.runner_id = r.id)
                            FROM runners r ORDER BY r.created DESC LIMIT 500";
        var list = new List<object>();
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new
            {
                id = r.GetString(0), name = r.GetString(1), created = r.GetString(2), banned = r.GetInt64(3) == 1,
                hasToken = r.GetInt64(4) == 1, runs = r.GetInt64(5), lastUpload = r.IsDBNull(6) ? null : r.GetString(6),
            });
        return list;
    }

    // --- routes ---------------------------------------------------------

    /// Records a route (a segment at one fingerprint) the first time it is
    /// seen. A community pack always wins the name and marks it community.
    /// A runner's upload makes them the owner of a new route; the owner's
    /// later uploads update its description (block) and the spot's name and
    /// category on all their routes (maks, 2026-09-27: a rename in game did
    /// not reach the site). Anyone else's copy changes nothing: with `copy`
    /// (Runs.Upload: the spot is someone else's) a new route is recorded
    /// under the spot's owner and labels, and an existing one is left alone.
    public void SeeRoute(string segmentId, string route, string name, string category, string block, bool community, string owner = "", bool copy = false)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = copy && !community
            ? @"INSERT INTO routes (segment_id, route, name, category, block, community, first_seen, owner)
                VALUES ($s, $r, $n, $c, $b, 0, $now, $o) ON CONFLICT DO NOTHING"
            : community
            ? @"INSERT INTO routes (segment_id, route, name, category, block, community, first_seen, owner)
                VALUES ($s, $r, $n, $c, $b, 1, $now, '')
                ON CONFLICT DO UPDATE SET name = $n, category = $c, block = $b, community = 1"
            : @"INSERT INTO routes (segment_id, route, name, category, block, community, first_seen, owner)
                VALUES ($s, $r, $n, $c, $b, 0, $now, $o)
                ON CONFLICT DO UPDATE SET block = $b WHERE community = 0 AND owner = $o;
                UPDATE routes SET name = $n, category = $c WHERE segment_id = $s AND community = 0 AND owner = $o;";
        cmd.Parameters.AddWithValue("$s", segmentId);
        cmd.Parameters.AddWithValue("$r", route);
        cmd.Parameters.AddWithValue("$n", name);
        cmd.Parameters.AddWithValue("$c", category);
        cmd.Parameters.AddWithValue("$b", block);
        cmd.Parameters.AddWithValue("$o", owner ?? "");
        cmd.Parameters.AddWithValue("$now", Now());
        cmd.ExecuteNonQuery();
    }

    /// The site has the route, of a spot whose owner sent it (T-1321: its edits come by themselves).
    public bool HasSentRoute(string segmentId, string route) =>
        Exists("SELECT 1 FROM routes r WHERE r.segment_id = $s AND r.route = $r AND EXISTS " +
               "(SELECT 1 FROM routes x WHERE x.segment_id = $s AND x.sent <> '')", ("$s", segmentId), ("$r", route));

    /// The owner sent the spot as it is now (T-1321): `route` is its current one from here on
    /// (Runs.Newer). `always` false: a run of theirs on a new route, which moves it only on a spot sent before.
    public void SentRoute(string segmentId, string route, bool always)
    {
        Update("UPDATE routes SET sent = $now WHERE segment_id = $s AND route = $r AND community = 0" +
               (always ? "" : " AND EXISTS (SELECT 1 FROM routes x WHERE x.segment_id = $s AND x.sent <> '')"),
               ("$now", Now()), ("$s", segmentId), ("$r", route));
    }

    /// Who a spot belongs to: its community route if it has one, else its
    /// first-seen route (owner, labels, block). Null for a new spot.
    public (string owner, bool community, string name, string category, string block)? SpotHolder(string segmentId)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"SELECT owner, community, name, category, block FROM routes WHERE segment_id = $s
                            ORDER BY community DESC, first_seen, route LIMIT 1";
        cmd.Parameters.AddWithValue("$s", segmentId);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return (r.GetString(0), r.GetInt64(1) == 1, r.GetString(2), r.GetString(3), r.GetString(4));
    }

    /// Community marks that no longer have a pack; returns how many it cleared.
    public int ClearCommunityExcept(ICollection<string> keep)
    {
        using var c = Open();
        using var read = c.CreateCommand();
        read.CommandText = "SELECT segment_id, route FROM routes WHERE community = 1";
        var drop = new List<(string, string)>();
        using (var r = read.ExecuteReader())
            while (r.Read())
                if (!keep.Contains(r.GetString(0) + "|" + r.GetString(1))) drop.Add((r.GetString(0), r.GetString(1)));
        foreach (var (s, route) in drop)
            Update("UPDATE routes SET community = 0 WHERE segment_id = $s AND route = $r", ("$s", s), ("$r", route));
        return drop.Count;
    }

    // --- runs -----------------------------------------------------------

    /// Stores one run; the id of the stored run (the existing one for a
    /// re-upload of the same attempt), and whether it was new.
    public (long id, bool added) AddRun(string segmentId, string route, string runnerId, string runnerName,
                                        float duration, float[] splits, DateTime recorded, string text, bool flagged, bool modApi = false, string mods = "",
                                        bool held = false, byte[] packed = null)
    {
        using var c = Open();
        using var tx = c.BeginTransaction();
        using var cmd = c.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = @"
INSERT INTO runs (segment_id, route, runner_id, runner_name, duration, splits, recorded, uploaded, flagged, modapi, mods, held)
VALUES ($s, $r, $rid, $rn, $d, $sp, $rec, $now, $f, $m, $mods, $h)
ON CONFLICT DO NOTHING RETURNING id";
        cmd.Parameters.AddWithValue("$s", segmentId);
        cmd.Parameters.AddWithValue("$r", route);
        cmd.Parameters.AddWithValue("$rid", runnerId);
        cmd.Parameters.AddWithValue("$rn", runnerName);
        cmd.Parameters.AddWithValue("$d", duration);
        cmd.Parameters.AddWithValue("$sp", Json.Floats(splits));
        cmd.Parameters.AddWithValue("$rec", recorded.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture));
        cmd.Parameters.AddWithValue("$now", Now());
        cmd.Parameters.AddWithValue("$f", flagged ? 1 : 0);
        cmd.Parameters.AddWithValue("$m", modApi ? 1 : 0);
        cmd.Parameters.AddWithValue("$mods", mods ?? "");
        cmd.Parameters.AddWithValue("$h", held ? 1 : 0);
        object id = cmd.ExecuteScalar();

        if (id == null)
        {
            using var find = c.CreateCommand();
            find.Transaction = tx;
            find.CommandText = "SELECT id FROM runs WHERE runner_id = $rid AND segment_id = $s AND recorded = $rec AND duration = $d";
            foreach (SqliteParameter p in cmd.Parameters)
                if (p.ParameterName is "$rid" or "$s" or "$rec" or "$d") find.Parameters.AddWithValue(p.ParameterName, p.Value);
            long existing = (long)find.ExecuteScalar();
            tx.Commit();
            return (existing, false);
        }

        long newId = (long)id;
        if (packed == null) WriteGz(RunPath(segmentId, newId), text);
        else
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PackedPath(segmentId, newId)));
            File.WriteAllBytes(PackedPath(segmentId, newId), packed);
        }
        tx.Commit();

        // The newest name is the one shown.
        Update("UPDATE runners SET name = $n WHERE id = $id", ("$id", runnerId), ("$n", runnerName));
        return (newId, true);
    }

    /// The run's file: its text, or that packed as it was uploaded (RunPack.Is); null for none.
    public byte[] RunBytes(string segmentId, long id)
    {
        string path = PackedPath(segmentId, id);
        if (File.Exists(path)) return File.ReadAllBytes(path);
        path = RunPath(segmentId, id);
        return File.Exists(path) ? Encoding.UTF8.GetBytes(ReadGz(path)) : null;
    }

    /// The runner's new id in the run's file.
    private void RestampRun(string segmentId, long id, string from, string to)
    {
        string path = RunPath(segmentId, id);
        if (File.Exists(path))
        {
            string text = ReadGz(path);
            string moved = ForestOverlay.Data.AttemptOwners.Restamp(text, from, to);
            if (!ReferenceEquals(moved, text)) WriteGz(path, moved);
            return;
        }
        path = PackedPath(segmentId, id);
        var run = File.Exists(path) ? ForestOverlay.Data.RunParts.Read(File.ReadAllBytes(path)) : null;
        if (run == null) return;
        string head = ForestOverlay.Data.AttemptOwners.Restamp(run.Head, from, to);
        if (ReferenceEquals(head, run.Head)) return;
        run.Head = head;
        File.WriteAllBytes(path, run.Packed());
    }

    private void DeleteRunFile(string segmentId, long id)
    {
        foreach (string path in new[] { RunPath(segmentId, id), PackedPath(segmentId, id) })
            if (File.Exists(path)) File.Delete(path);
    }

    public bool HideRun(long id, bool hidden) =>
        Update("UPDATE runs SET hidden = $h WHERE id = $id", ("$id", id), ("$h", hidden ? 1 : 0)) == 1;

    public bool DeleteRun(long id)
    {
        string seg = Scalar("SELECT segment_id FROM runs WHERE id = $id", ("$id", id)) as string;
        if (seg == null) return false;
        Update("DELETE FROM runs WHERE id = $id", ("$id", id));
        Perf.Delete("run", id.ToString(CultureInfo.InvariantCulture));
        DeleteRunFile(seg, id);
        return true;
    }

    /// Removes a runner's spot from the site: every route and every run
    /// (a runner's accidental upload). A community spot is refused - it
    /// is not deleted. The spot reappears if
    /// its owner uploads a run on it again.
    public (int runs, string error) DeleteSpot(string segmentId)
    {
        if (Convert.ToInt64(Scalar("SELECT COUNT(*) FROM routes WHERE segment_id = $s AND community = 1", ("$s", segmentId))) > 0)
            return (0, "a community spot - it cannot be deleted here");
        // The run ids first: their files go one by one. The folder is shared
        // by every id with the same SafeName (".s-x" and "s-x"), so deleting
        // it whole let a runner wipe another spot's run files by deleting
        // their own look-alike spot (security audit, 2026-10-04).
        var ids = new List<long>();
        using (var c = Open())
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = "SELECT id FROM runs WHERE segment_id = $s";
            cmd.Parameters.AddWithValue("$s", segmentId);
            using var r = cmd.ExecuteReader();
            while (r.Read()) ids.Add(r.GetInt64(0));
        }
        var routeIds = new List<string>();
        using (var c = Open())
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = "SELECT route FROM routes WHERE segment_id = $s";
            cmd.Parameters.AddWithValue("$s", segmentId);
            using var r = cmd.ExecuteReader();
            while (r.Read()) routeIds.Add(r.GetString(0));
        }
        int routes = Update("DELETE FROM routes WHERE segment_id = $s", ("$s", segmentId));
        int runs = Update("DELETE FROM runs WHERE segment_id = $s", ("$s", segmentId));
        if (routes == 0 && runs == 0) return (0, "no such spot");
        Perf.DeleteRuns(ids);
        foreach (long id in ids) DeleteRunFile(segmentId, id);
        string dir = Path.Combine(_dir, "runs", SafeName(segmentId));
        try { if (Directory.Exists(dir) && !Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir); }
        catch (IOException) { }
        foreach (string route in routeIds)
        {
            string path = StartStatePath(segmentId, route);
            if (File.Exists(path)) File.Delete(path);
        }
        return (runs, null);
    }

    // --- start states ---------------------------------------------------------

    // A route's start state (.fosave text), kept so a runner spot downloaded
    // from the site restores like a community one (author, 2026-10-08,
    // T-0194). One per route: the route's fingerprint folds in the state's
    // hash, so a route has exactly one state. Named by a hash of the
    // segment id and route - SafeName folds look-alike ids together.
    private string StartStatePath(string segmentId, string route) =>
        Path.Combine(_dir, "startstates", Hash(segmentId + "|" + route).Substring(0, 32) + ".fosave.gz");

    public bool HasStartState(string segmentId, string route) => File.Exists(StartStatePath(segmentId, route));

    public string StartStateText(string segmentId, string route)
    {
        string path = StartStatePath(segmentId, route);
        return File.Exists(path) ? ReadGz(path) : null;
    }

    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, (long Ticks, long Length, string Hash)> _stateHashes = new();

    /// A route's kept start state as a hash, "" for none. Read again only when
    /// the file changes: the spot list asks for every spot's (I-0330).
    public string StartStateHash(string segmentId, string route)
    {
        var file = new FileInfo(StartStatePath(segmentId, route));
        if (!file.Exists) return "";
        long ticks = file.LastWriteTimeUtc.Ticks, length = file.Length;
        if (_stateHashes.TryGetValue(file.FullName, out var kept) && kept.Ticks == ticks && kept.Length == length) return kept.Hash;
        string hash = Hash(ReadGz(file.FullName));
        _stateHashes[file.FullName] = (ticks, length, hash);
        return hash;
    }

    public void SaveStartState(string segmentId, string route, string text) =>
        WriteGz(StartStatePath(segmentId, route), text);

    // --- admins -------------------------------------------------------------

    /// A new admin: the token is returned once, only its hash is kept.
    public (long id, string token) AddAdmin(string name)
    {
        string token = "fa_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        long id = (long)Scalar("INSERT INTO admins (name, token_hash, created) VALUES ($n, $h, $now) RETURNING id",
                               ("$n", name), ("$h", Hash(token)), ("$now", Now()));
        return (id, token);
    }

    /// The admin a token belongs to; null for unknown or revoked.
    public string AdminOf(string token) =>
        string.IsNullOrEmpty(token) ? null : Scalar("SELECT name FROM admins WHERE token_hash = $h AND revoked = 0", ("$h", Hash(token))) as string;

    public bool RevokeAdmin(long id) => Update("UPDATE admins SET revoked = 1 WHERE id = $id AND revoked = 0", ("$id", id)) == 1;

    public List<object> Admins()
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT id, name, created, revoked FROM admins ORDER BY id";
        var list = new List<object>();
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(new { id = r.GetInt64(0), name = r.GetString(1), created = r.GetString(2), revoked = r.GetInt64(3) == 1 });
        return list;
    }

    public void LogAdmin(string admin, string action, int status) =>
        Update("INSERT INTO admin_log (admin, action, status, at) VALUES ($a, $x, $s, $now)",
               ("$a", admin), ("$x", action), ("$s", status), ("$now", Now()));

    public List<object> AdminLog()
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT admin, action, status, at FROM admin_log ORDER BY id DESC LIMIT 200";
        var list = new List<object>();
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(new { admin = r.GetString(0), action = r.GetString(1), status = r.GetInt64(2), at = r.GetString(3) });
        return list;
    }

    // --- spot submissions -------------------------------------------------

    /// A spot for the author. The same runner's second submit of a spot
    /// still waiting replaces it (a fix before the author has looked).
    public (long id, bool replaced) AddSubmission(string runnerId, string segmentId, string name, string text, bool startState)
    {
        object open = Scalar("SELECT id FROM submissions WHERE runner_id = $r AND segment_id = $s AND status = 'open' ORDER BY id DESC LIMIT 1",
                             ("$r", runnerId), ("$s", segmentId));
        long id;
        if (open is long existing)
        {
            id = existing;
            Update("UPDATE submissions SET name = $n, uploaded = $now, start_state = $st WHERE id = $id",
                   ("$id", id), ("$n", name), ("$now", Now()), ("$st", startState ? 1 : 0));
        }
        else
            id = (long)Scalar(@"INSERT INTO submissions (runner_id, segment_id, name, uploaded, start_state)
                                VALUES ($r, $s, $n, $now, $st) RETURNING id",
                              ("$r", runnerId), ("$s", segmentId), ("$n", name), ("$now", Now()), ("$st", startState ? 1 : 0));
        WriteGz(Path.Combine(_dir, "submissions", id + ".foseg.gz"), text);
        return (id, open is long);
    }

    /// A runner's submissions still waiting, other than one for `exceptSegment`
    /// (a re-submit replaces that one).
    public int OpenSubmissions(string runnerId, string exceptSegment) =>
        Convert.ToInt32(Scalar("SELECT COUNT(*) FROM submissions WHERE runner_id = $r AND status = 'open' AND segment_id <> $s",
                               ("$r", runnerId), ("$s", exceptSegment)));

    /// Submissions, newest first, with the runner's name and whether the
    /// spot is already a community spot (an update, not a new one).
    public List<object> Submissions()
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"SELECT s.id, s.runner_id, COALESCE(r.name, ''), s.segment_id, s.name, s.uploaded, s.status, s.start_state,
                                   EXISTS (SELECT 1 FROM routes x WHERE x.segment_id = s.segment_id AND x.community = 1)
                            FROM submissions s LEFT JOIN runners r ON r.id = s.runner_id
                            ORDER BY s.id DESC LIMIT 200";
        var list = new List<object>();
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new
            {
                id = r.GetInt64(0), runner = r.GetString(1), runnerName = r.GetString(2), segment = r.GetString(3),
                name = r.GetString(4), uploaded = r.GetString(5), status = r.GetString(6),
                startState = r.GetInt64(7) == 1, community = r.GetInt64(8) == 1,
            });
        return list;
    }

    public string SubmissionText(long id)
    {
        string path = Path.Combine(_dir, "submissions", id + ".foseg.gz");
        return File.Exists(path) ? ReadGz(path) : null;
    }

    public bool SetSubmissionStatus(long id, string status) =>
        Update("UPDATE submissions SET status = $st WHERE id = $id", ("$id", id), ("$st", status)) == 1;

    // --- helpers ----------------------------------------------------------

    private string RunPath(string segmentId, long id) =>
        Path.Combine(_dir, "runs", SafeName(segmentId), id + ".run.gz");

    private string PackedPath(string segmentId, long id) =>
        Path.Combine(_dir, "runs", SafeName(segmentId), id + ".run.fpk");

    /// A segment id as a folder name (ids are `s-` + hex, older ones have
    /// dots and slashes).
    public static string SafeName(string id)
    {
        var sb = new StringBuilder(id.Length);
        foreach (char ch in id) sb.Append(char.IsLetterOrDigit(ch) || ch == '-' || ch == '.' ? ch : '_');
        string s = sb.ToString().Trim('.');
        return s.Length == 0 ? "_" : s;
    }

    internal static void WriteGz(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        using var f = File.Create(path);
        using var gz = new GZipStream(f, CompressionLevel.Optimal);
        byte[] bytes = Encoding.UTF8.GetBytes(text);
        gz.Write(bytes, 0, bytes.Length);
    }

    internal static string ReadGz(string path)
    {
        using var f = File.OpenRead(path);
        using var gz = new GZipStream(f, CompressionMode.Decompress);
        using var r = new StreamReader(gz, Encoding.UTF8);
        return r.ReadToEnd();
    }

    internal static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();

    private static string Now() => DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);

    private static void Exec(SqliteConnection c, string sql)
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    public int Update(string sql, params (string, object)[] args)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (k, v) in args) cmd.Parameters.AddWithValue(k, v);
        return cmd.ExecuteNonQuery();
    }

    public bool Exists(string sql, params (string, object)[] args) => Scalar(sql, args) != null;

    public object Scalar(string sql, params (string, object)[] args)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (k, v) in args) cmd.Parameters.AddWithValue(k, v);
        return cmd.ExecuteScalar();
    }
}
