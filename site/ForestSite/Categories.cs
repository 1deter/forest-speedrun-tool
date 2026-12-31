using System.Globalization;
using System.Text.Json.Nodes;
using ForestOverlay.Data;

namespace ForestSite;

// ------------------------------------------------------------------
// Run categories (docs/run-mode.md phase 4; src/Data/RunCategory, linked).
//
// The moderators (any admin - author, 2026-10-02: one role at this
// community's size) edit them on /admin; the plugin reads the published
// ones as text. Every save is a new version, and every version is kept:
// an attempt's report names the version it ran under, and its page judges
// against that one.
//
// speedrun.com (author, 2026-10-02: "as long as it follows the
// speedrun.com categories"): once a day the site reads the game's
// categories and rules. A new one (category x subcategory value) becomes
// a draft. A category nobody has edited follows speedrun.com by itself; one
// the moderators edited is never overwritten - it is marked "speedrun.com
// changed this" with both versions, and a moderator accepts or dismisses.
// ------------------------------------------------------------------
public sealed class Categories
{
    public const string SpeedrunGame = "w6j5341j";   // The Forest on speedrun.com
    public const string SyncUser = "speedrun.com";

    private readonly Store _store;
    private readonly Func<long> _now;

    public Categories(Store store, Func<long> nowMs = null)
    {
        _store = store;
        _now = nowMs ?? (() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        using var c = store.Open();
        using var cmd = c.CreateCommand();
        // src_name / src_rules: speedrun.com's text as last applied or
        // dismissed; pending_*: a newer speedrun.com text waiting for a moderator.
        cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS categories (
  id TEXT PRIMARY KEY, version INTEGER NOT NULL, text TEXT NOT NULL, by TEXT NOT NULL, at INTEGER NOT NULL,
  src TEXT NOT NULL DEFAULT '', src_name TEXT NOT NULL DEFAULT '', src_rules TEXT NOT NULL DEFAULT '',
  pending_name TEXT, pending_rules TEXT);
CREATE TABLE IF NOT EXISTS category_versions (
  id TEXT NOT NULL, version INTEGER NOT NULL, text TEXT NOT NULL, by TEXT NOT NULL, at INTEGER NOT NULL,
  PRIMARY KEY (id, version));
CREATE TABLE IF NOT EXISTS category_sync (k TEXT PRIMARY KEY, v TEXT NOT NULL);";
        cmd.ExecuteNonQuery();
    }

    // --- reads ----------------------------------------------------------------

    private sealed record Row(string Id, int Version, string Text, string By, long At, string Src, string SrcName, string SrcRules,
                              string PendingName, string PendingRules);

    private List<Row> Rows(string where = "", params (string, object)[] args)
    {
        using var c = _store.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT id, version, text, by, at, src, src_name, src_rules, pending_name, pending_rules FROM categories " + where + " ORDER BY id";
        foreach (var (k, v) in args) cmd.Parameters.AddWithValue(k, v);
        var list = new List<Row>();
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new Row(r.GetString(0), (int)r.GetInt64(1), r.GetString(2), r.GetString(3), r.GetInt64(4), r.GetString(5),
                             r.GetString(6), r.GetString(7), r.IsDBNull(8) ? null : r.GetString(8), r.IsDBNull(9) ? null : r.GetString(9)));
        return list;
    }

    private static RunCategory Read(string text) => RunCategory.Parse(text).FirstOrDefault();

    public List<RunCategory> All() => Rows().Select(r => Read(r.Text)).Where(c => c != null).ToList();

    /// The published categories, in name order. Drafts and hidden ones are
    /// the moderators' alone: nothing public names them.
    public List<RunCategory> Published() =>
        All().Where(c => c.Status == "published").OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase).ToList();

    /// What the plugin fetches: the published categories, in name order.
    /// The game's list. Each category's rule lines are the ones the site shows (RuleLines, T-2813):
    /// the game's category list prints a category's rule lines as they come.
    public string PublishedText() => RunCategory.Format(Published().Select(AsShown).ToList());

    /// The published list's ETag: a hash of its text (quoted, as HTTP has it).
    public static string ETag(string text) =>
        "\"" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text ?? ""))).Substring(0, 32).ToLowerInvariant() + "\"";

    /// True when the request's If-None-Match names `etag` (or is `*`).
    public static bool Unchanged(string ifNoneMatch, string etag)
    {
        if (string.IsNullOrWhiteSpace(ifNoneMatch)) return false;
        foreach (string part in ifNoneMatch.Split(','))
        {
            string p = part.Trim();
            if (p.StartsWith("W/")) p = p.Substring(2);
            if (p == "*" || p == etag) return true;
        }
        return false;
    }

    /// A category as it was at `version` (an attempt's report names it).
    public RunCategory Version(string id, int version)
    {
        object text = _store.Scalar("SELECT text FROM category_versions WHERE id = $id AND version = $v", ("$id", id ?? ""), ("$v", version));
        return text is string t ? Read(t) : null;
    }

    /// How often a category was saved or deleted since the site started: a
    /// judgement that found no category holds until this changes.
    public int Saves => Volatile.Read(ref _saves);
    private int _saves;

    /// How long before a start a version may have been replaced and still be
    /// the one a tool honestly ran under (its list is older than the save).
    public const long OldVersionMs = 24L * 3600 * 1000;

    /// The category an attempt is judged by (T-2833): the one its start named
    /// (`start`: an id, or a published one's name as a run spot gives it), never one only the
    /// report names - the report is outside the hash chain. The report says
    /// which version, when that one can be true: there at the start (`at`) and
    /// not replaced more than OldVersionMs before it; else the version of the
    /// start. `online`: `at` is the site's own start time; else the log's
    /// arrival, so an old version is only marked, it may have been right.
    /// `mark`: what the moderators should see (null: nothing). `settled`: a
    /// later save cannot change the answer. A start the site knows no
    /// category for is judged by the report's, as is one that named none.
    public (RunCategory category, string mark, bool settled) Started(string start, long at, bool online, RunReport r)
    {
        start = (start ?? "").Trim();
        RunCategory now = null;
        if (start.Length > 0) now = Current(start);
        var then = PublishedAt(at);
        bool settled = then.Any(c => c.Id == now?.Id);
        // Neither published at the start nor now: its rules are nobody's to read.
        bool Shown(RunCategory c) => c.Status == "published" || then.Any(p => p.Id == c.Id);
        if (now != null && !Shown(now)) now = null;
        if (start.Length > 0 && now == null)
        {
            // The published names of that moment, so that a rename changes no run's
            // judge; else today's (a category made or published since). Two can share
            // a name: the report's choice, and it stands on that one's board alone.
            var named = Named(then, start);
            settled = named.Count > 0;
            if (!settled) named = Named(Published(), start);
            if (named.Count == 0) named = Named(PublishedAt(null), start);   // sent long after an offline start: renamed meanwhile
            var pick = named.FirstOrDefault(c => c.Id == r.Category) ?? named.FirstOrDefault();
            now = pick == null ? null : Current(pick.Id);
            if (now != null && !Shown(now)) now = null;
        }
        bool same = r.Category.Length > 0 && (r.Category == now?.Id || r.Category == start || r.Category == RunCategory.Slug(start));
        if (now == null)
        {
            same = same || PublishedAt(null).Any(c => c.Id == r.Category && string.Equals(c.Name, start, StringComparison.OrdinalIgnoreCase));
            return (r.Category.Length == 0 ? null : Version(r.Category, r.CategoryVersion),
                    start.Length == 0 || r.Category.Length == 0 || same ? null
                        : "The report names another category ('" + r.Category + "') than the attempt was started as ('" + start + "').", false);
        }

        // The published versions alone: a draft's rules judge nobody.
        var versions = new List<(int V, long At, RunCategory C)>();
        using (var c = _store.Open())
        {
            using var cmd = c.CreateCommand();
            cmd.CommandText = "SELECT version, at, text FROM category_versions WHERE id = $id ORDER BY version";
            cmd.Parameters.AddWithValue("$id", now.Id);
            using var read = cmd.ExecuteReader();
            while (read.Read())
                if (Read(read.GetString(2)) is { Status: "published" } was) versions.Add((read.GetInt32(0), read.GetInt64(1), was));
        }
        int last = versions.FindLastIndex(v => v.At <= at);   // -1: published only after the start, so by its first rules
        var atStart = versions.Count == 0 ? now : versions[Math.Max(last, 0)].C;
        string by = atStart.Name + "'s rules at its start.";
        if (r.Category.Length == 0)
            return (atStart, "The report leaves out the category the attempt was started as: it is judged by " + by, settled);
        if (!same)
            return (atStart, "The report names another category ('" + r.Category + "') than the attempt was started as: it is judged by " + by, settled);
        if (r.CategoryVersion == 0) return (atStart, null, settled);   // a tool that had only the run spot's name

        int i = versions.FindIndex(v => v.V == r.CategoryVersion);
        if (i < 0 || i > last)
            return (atStart, "The report names a version of " + atStart.Name + " (" + r.CategoryVersion + ") that was not there at the start: it is judged by " + by, settled);
        if (i == last || versions[i + 1].At >= at - OldVersionMs) return (versions[i].C, null, settled);
        string old = "The report names version " + r.CategoryVersion + " of " + atStart.Name + ", replaced on " + Iso(versions[i + 1].At).Substring(0, 10) + ": ";
        return online ? (atStart, old + "it is judged by " + by, settled)
                      : (versions[i].C, old + "the attempt was started offline, so it is judged by that version.", settled);
    }

    private static List<RunCategory> Named(List<RunCategory> list, string name) =>
        list.Where(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase)).ToList();

    /// The categories as they were published at a moment (null: each version ever published).
    private List<RunCategory> PublishedAt(long? at)
    {
        var list = new List<RunCategory>();
        using var c = _store.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"SELECT v.text FROM category_versions v JOIN categories k ON k.id = v.id
                            WHERE $at IS NULL OR v.version = (SELECT MAX(version) FROM category_versions WHERE id = v.id AND at <= $at) ORDER BY v.id";
        cmd.Parameters.AddWithValue("$at", (object)at ?? DBNull.Value);
        using var read = cmd.ExecuteReader();
        while (read.Read())
            if (Read(read.GetString(0)) is { Status: "published" } was) list.Add(was);
        return list;
    }

    /// A version for anyone to read: only of a category published now - a
    /// draft or hidden one never leaves the site (security audit, 2026-10-11).
    public RunCategory PublishedVersion(string id, int version) =>
        Current(id)?.Status == "published" ? Version(id, version) : null;

    public RunCategory Current(string id) => Rows("WHERE id = $id", ("$id", id ?? "")).Select(r => Read(r.Text)).FirstOrDefault();

    /// Whether a run spot's `run = ` (a category id or name) names a
    /// published category.
    public bool IsPublished(string idOrName) =>
        !string.IsNullOrWhiteSpace(idOrName) && All().Any(c => c.Status == "published" &&
            (c.Id == idOrName || string.Equals(c.Name, idOrName, StringComparison.OrdinalIgnoreCase)));

    /// The admin page's list: each category's text, who saved it last and
    /// what speedrun.com changed since.
    public List<object> AdminList() => Rows().Select(r =>
    {
        var c = Read(r.Text);
        return (object)new
        {
            id = r.Id, version = r.Version, name = c?.Name ?? r.Id, status = c?.Status ?? "draft", category = View(c), by = r.By, at = Iso(r.At),
            src = r.Src, srcName = r.SrcName, srcRules = r.SrcRules,
            changed = r.PendingName != null ? new { name = r.PendingName, rules = r.PendingRules } : null,
        };
    }).ToList();

    /// The ends /admin's category form offers, in a moderator's words (T-2811,
    /// author 2026-12-30: event names are internal, nobody outside knows them):
    /// the event and what happens in the game. A category saved with another
    /// event keeps it and shows it through EndWords.
    public static readonly (string Event, string Words)[] Ends =
    {
        (EndgameEvents.EndButton, "End button pressed (either ending)"),
        (EndgameEvents.EndButtonCrash, "End button pressed (plane crash)"),
        (EndgameEvents.EndButtonShutdown, "End button pressed (shutdown)"),
        ("clothing-30", "Bathrobe put on"),
        (EndgameEvents.SharkRagdoll, "Shark killed"),
    };

    /// An end event in words, for the rules a runner reads: one of Ends, else
    /// the event as a split is named ("Cave 2 entry").
    public static string EndWords(string evt)
    {
        foreach (var (e, words) in Ends) if (string.Equals(e, evt, StringComparison.OrdinalIgnoreCase)) return words;
        return string.IsNullOrEmpty(evt) ? null : Attempts.SplitName(evt + "|1");
    }

    // --- the rules as runners read them (T-2811, T-2813) -------------------------------
    // The C# twin of wwwroot/category.js (ruleWords, ruleKind, ruleCovered, gameWords,
    // rulesBand): the site's band is drawn there, the game's lines are made here. A
    // change to one is a change to both (CategoryTests.RuleLines_*).

    private static readonly System.Text.RegularExpressions.RegexOptions I = System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant;
    private static bool Is(string line, string pattern) => System.Text.RegularExpressions.Regex.IsMatch(line, pattern, I);

    /// A written rule without its dash and last full stop.
    public static string RuleWords(string line) =>
        System.Text.RegularExpressions.Regex.Replace(System.Text.RegularExpressions.Regex.Replace(line ?? "", @"^[\s*-]+", ""), @"[\s.]+$", "");

    /// What a written rule is about, when a setting can say it: start, end, difficulty, players; "" for the rest.
    public static string RuleKind(string line)
    {
        string l = RuleWords(line);
        const string d = "(peaceful|normal|hard(mode)?|creative)";
        if (Is(l, @"^time starts\b")) return "start";
        if (Is(l, @"^time ends\b") || Is(l, @"^crashing the plane$")) return "end";
        if (Is(l, @"^runner (can )?chooses? (any )?difficulty$")) return "difficulty";
        if (Is(l, "^" + d + @"((\s*,\s*|\s+or\s+|\s+and\s+)" + d + ")*$")) return "difficulty";
        if (Is(l, @"^no co-?op$")) return "players";
        return "";
    }

    /// True when a setting of the category says what the written rule says: the line is not shown.
    public static bool RuleCovered(string line, RunCategory c) => RuleKind(line) switch
    {
        "start" => c.StartsAsNewGame,   // by hand, no setting says when
        "end" => Is(RuleWords(line), @"^time ends\b") || c.EndEvent == EndgameEvents.EndButtonCrash,
        "players" => c.Multiplayer == "no",
        "difficulty" => true,
        _ => false,
    };

    /// What the category is played on, Creative among the difficulties (T-2810; category.js GAME_CHOICES).
    public static string GameWords(RunCategory c)
    {
        string d = c.Difficulty;
        if (c.Creative == "yes") return "Creative";
        bool creativeToo = c.Creative != "no" && (d == "any" || d == "peaceful");
        return d switch
        {
            "any" => creativeToo ? "Any" : "Peaceful, Normal or Hard",
            "peaceful" => creativeToo ? "Peaceful or Creative" : "Peaceful",
            _ => c.DifficultyText,
        };
    }

    /// The category's rules as lines, in the band's order: the settings in words, then the
    /// written lines no setting covers. The moves answered as banned are not here: the game
    /// and the band add them (RunCategory.MoveRules).
    public static List<string> RuleLines(RunCategory c)
    {
        var lines = c.Rules.Where(l => !RuleCovered(l, c)).Select(RuleWords).Where(l => l.Length > 0).ToList();
        var starts = lines.Where(l => Is(l, @"^time starts\b")).ToList();
        var not = lines.Where(l => Is(l, @"^no\s+")).ToList();
        var rest = lines.Where(l => !starts.Contains(l) && !not.Contains(l)).ToList();   // not Except: it drops a line written twice
        foreach (string b in c.Banned)
            if (!not.Any(n => n.IndexOf(b, StringComparison.OrdinalIgnoreCase) >= 0)) not.Add("No " + b);
        var r = new List<string>();
        if (c.StartsAsNewGame) r.Add("Time starts: " + (c.StartsAtControl ? "First control" : "First input") + " after the plane crash");
        else r.AddRange(starts);
        r.Add("Time ends: " + EndWords(c.EndEvent));
        r.Add("Difficulty: " + GameWords(c));
        if (c.Multiplayer != "any") r.Add("Players: " + (c.Multiplayer == "yes" ? "Multiplayer" : "Single player"));
        if (c.NeedsHundredPercent) r.Add("Required: The 100% items held and the To Do List done");
        r.AddRange(not);
        r.AddRange(rest);
        return r;
    }

    /// A copy of the category whose rule lines are RuleLines: what the game is sent.
    public static RunCategory AsShown(RunCategory c)
    {
        var copy = RunCategory.Parse(RunCategory.Format(new[] { c }))[0];
        copy.Rules.Clear();
        copy.Rules.AddRange(RuleLines(c));
        return copy;
    }

    /// The public view of one category's version (the attempt page).
    public static object View(RunCategory c) => c == null ? null : new
    {
        id = c.Id, name = c.Name, version = c.Version, status = c.Status, difficulty = c.Difficulty, creative = c.Creative,
        difficultyText = c.DifficultyText, multiplayer = c.Multiplayer, start = c.Start, clock = c.Clock, end = c.EndEvent, endWords = EndWords(c.EndEvent), requires = c.Requires, defaultDifficulty = c.DefaultDifficulty, spot = c.Spot, startHash = c.StartHash, spawn = c.Spawn,
        antisplice = c.AntiSplice, amber = c.AmberAccepted,
        banned = c.Banned, rules = c.Rules, src = c.Source, logcap = c.LogCap,
        // moves: the answers ("" = undecided), the written banned move that may mean it, the rule that bans it and whether the category's name contradicts that rule; moveRules: the banned ones in words.
        moves = RunCategory.Moves.Select(m => new { key = m.Key, policy = c.MovePolicy(m.Key), written = c.BannedTextFor(m.Key), rule = c.RuleBanning(m.Key), clash = Clash(c, m.Key) != null }).ToList(),
        moveRules = AsShown(c).MoveRules(),   // as the game counts them: a banned line says its move too
        caps = c.ItemCaps.Select(k => new { name = k.Key, cap = k.Value }).ToList(),
        features = RunCategory.Features.Select(f => new { key = f.Key, label = f.Label, policy = c.Policy(f.Key) }).ToList(),
    };

    // --- writes -----------------------------------------------------------------

    /// A moderator's save: one [category] block. The version is the site's
    /// (the next one); the id must be the URL's. Returns the saved category.
    /// `from`: the version the sender's copy was read at (0: a new category),
    /// refused when the category has moved on - another moderator's save or a
    /// speedrun.com check would be written over; null: not checked.
    public (RunCategory saved, string error) Save(string id, string text, string by, int? from = null)
    {
        if (!RunCategory.ValidId(id)) return (null, "an id is lowercase letters, digits and dashes");
        var list = RunCategory.Parse(text ?? "");
        if (list.Count != 1) return (null, "expected one [category] block with a valid id");
        var c = list[0];
        if (c.Id != id) return (null, "the block's id is not this category's");
        if (c.Name.Trim().Length == 0 || c.Name.Length > 80) return (null, "a name, 1-80 characters");
        if (c.Rules.Count > 200 || c.Banned.Count > 100) return (null, "too many rules");
        // The run's start rule and end (T-0536): a clock that is neither, or
        // an end that is not a game event (a zone, an item count, a manual
        // end), is refused here - the reader would fall back to the default.
        if (c.Refused.Count > 0) return (null, string.Join("; ", c.Refused));
        lock (_saving)
        {
            if (from is int v && (Rows("WHERE id = $id", ("$id", c.Id)).FirstOrDefault()?.Version ?? 0) != v)
                return (null, v == 0 ? "a category with that id exists - reload the page"
                                     : "this category was changed since you opened it - reload the page, then change it again");
            return (Put(c, by, null, null), null);
        }
    }

    private readonly object _saving = new();

    /// Writes a new version of `c` (src fields kept unless given).
    private RunCategory Put(RunCategory c, string by, string srcName, string srcRules, bool clearPending = false)
    {
        var row = Rows("WHERE id = $id", ("$id", c.Id)).FirstOrDefault();
        c.Version = (row?.Version ?? 0) + 1;
        string text = c.Format();
        long now = _now();
        if (row == null)
            _store.Update(@"INSERT INTO categories (id, version, text, by, at, src, src_name, src_rules)
                            VALUES ($id, $v, $t, $b, $a, $s, $sn, $sr)",
                ("$id", c.Id), ("$v", c.Version), ("$t", text), ("$b", by), ("$a", now), ("$s", c.Source), ("$sn", srcName ?? ""), ("$sr", srcRules ?? ""));
        else
            _store.Update(@"UPDATE categories SET version = $v, text = $t, by = $b, at = $a, src = $s,
                              src_name = COALESCE($sn, src_name), src_rules = COALESCE($sr, src_rules),
                              pending_name = CASE WHEN $clear = 1 THEN NULL ELSE pending_name END,
                              pending_rules = CASE WHEN $clear = 1 THEN NULL ELSE pending_rules END
                            WHERE id = $id",
                ("$id", c.Id), ("$v", c.Version), ("$t", text), ("$b", by), ("$a", now), ("$s", c.Source),
                ("$sn", (object)srcName ?? DBNull.Value), ("$sr", (object)srcRules ?? DBNull.Value), ("$clear", clearPending ? 1 : 0));
        _store.Update("INSERT INTO category_versions (id, version, text, by, at) VALUES ($id, $v, $t, $b, $a)",
            ("$id", c.Id), ("$v", c.Version), ("$t", text), ("$b", by), ("$a", now));
        Interlocked.Increment(ref _saves);
        return c;
    }

    /// speedrun.com's change taken: its name and rules into the category
    /// (the moderators' other settings kept).
    public RunCategory AcceptSource(string id, string by) { lock (_saving) return Accept(id, by); }

    private RunCategory Accept(string id, string by)
    {
        var row = Rows("WHERE id = $id", ("$id", id ?? "")).FirstOrDefault();
        if (row?.PendingName == null) return null;
        var c = Read(row.Text);
        // Remembered as taken: otherwise the next check finds it gone "anew" and flags it again.
        if (row.PendingName == Removed) { c.Status = "hidden"; return Put(c, by, Removed, "", true); }
        // A banned move read off a rule goes and comes with that rule; the moderators' own stay.
        var was = BannedOf(c.Rules);
        var settled = RunCategory.Moves.Where(m => BannedByRule(c, m.Key)).Select(m => m.Key).ToList();
        c.Name = row.PendingName;
        c.Rules.Clear();
        c.Rules.AddRange(SplitRules(row.PendingRules));
        var now = BannedOf(c.Rules);
        c.Banned.RemoveAll(b => was.Contains(b) && !now.Contains(b));
        c.Banned.AddRange(now.Where(b => !was.Contains(b) && !c.Banned.Contains(b)).ToList());
        foreach (var m in RunCategory.Moves)
        {
            bool before = settled.Contains(m.Key), after = BannedByRule(c, m.Key);
            if (before && !after && c.MovePolicy(m.Key) == RunCategory.MoveBanned) c.SetMove(m.Key, "");
            else if (after && !before && c.MovePolicy(m.Key).Length == 0) c.SetMove(m.Key, RunCategory.MoveBanned);
        }
        return Put(c, by, row.PendingName, row.PendingRules, true);
    }

    /// How many attempts name the category (by id or by name, as Official
    /// reads them) - started, abandoned and finished alike.
    public long Runs(string id, string name)
    {
        // The attempts table is Attempts' (a store without it has none).
        if (!_store.Exists("SELECT 1 FROM sqlite_master WHERE type = 'table' AND name = 'attempts'")) return 0;
        return _store.Scalar("SELECT COUNT(*) FROM attempts WHERE category = $id OR category = $name COLLATE NOCASE",
            ("$id", id ?? ""), ("$name", name ?? "")) is long n ? n : 0;
    }

    /// A moderator's delete (T-0250): the category and all its versions go.
    /// Refused while any attempt names it - its page judges against the
    /// version it ran under (what to do with those runs is the author's call,
    /// tasks/notes/T-0250.md). A speedrun.com category is remembered as
    /// deleted, so the daily check does not bring it back as a new draft.
    /// Returns null, or why not (`notFound` for a 404).
    public (string error, bool notFound) Delete(string id)
    {
        var row = Rows("WHERE id = $id", ("$id", id ?? "")).FirstOrDefault();
        if (row == null) return ("no such category", true);
        string name = Read(row.Text)?.Name ?? row.Id;
        long runs = Runs(row.Id, name);
        if (runs > 0) return (name + " has " + runs + (runs == 1 ? " run" : " runs") + " - a category with runs is not deleted", false);
        _store.Update("DELETE FROM category_versions WHERE id = $id", ("$id", row.Id));
        _store.Update("DELETE FROM categories WHERE id = $id", ("$id", row.Id));
        Interlocked.Increment(ref _saves);
        if (row.Src.Length > 0)
            _store.Update("INSERT INTO category_sync (k, v) VALUES ($k, $v) ON CONFLICT (k) DO UPDATE SET v = $v",
                ("$k", DeletedKey + row.Src), ("$v", row.Id));
        return (null, false);
    }

    private const string DeletedKey = "deleted:";

    /// speedrun.com's change set aside: the category stays as it is.
    public bool DismissSource(string id) =>
        _store.Update(@"UPDATE categories SET src_name = COALESCE(pending_name, src_name), src_rules = COALESCE(pending_rules, src_rules),
                          pending_name = NULL, pending_rules = NULL WHERE id = $id AND pending_name IS NOT NULL", ("$id", id ?? "")) == 1;

    private void DropPending(string id) =>
        _store.Update("UPDATE categories SET pending_name = NULL, pending_rules = NULL WHERE id = $id", ("$id", id));

    // --- speedrun.com ------------------------------------------------------------

    public const string Removed = "(removed from speedrun.com)";

    /// One category as speedrun.com has it (pure: from the API's JSON).
    public sealed record Seed(string Src, string Name, string Rules, string Difficulty, string Creative, string Multiplayer);

    /// `/games/<id>/categories?embed=variables` -> one seed per full-game
    /// category and subcategory value (Any% - Normal, Any% - Hardmode, ...).
    public static List<Seed> Seeds(JsonNode json)
    {
        var list = new List<Seed>();
        if (json?["data"] is not JsonArray cats) return list;
        foreach (var cat in cats)
        {
            if ((string)cat?["type"] != "per-game") continue;
            string id = (string)cat["id"] ?? "", name = ((string)cat["name"] ?? "").Trim();
            string rules = ((string)cat["rules"] ?? "").Replace("\r\n", "\n").Trim();
            bool coop = name.Contains("co-op", StringComparison.OrdinalIgnoreCase) || name.Contains("coop", StringComparison.OrdinalIgnoreCase);
            string mp = coop ? "yes" : SeveralPlayers(cat["players"]) ? "any" : "no";
            JsonObject values = null;
            if (cat["variables"]?["data"] is JsonArray vars)
                foreach (var v in vars)
                    if (v?["is-subcategory"]?.GetValue<bool>() == true) { values = v["values"]?["values"] as JsonObject; break; }
            if (values == null || values.Count == 0)
            {
                var (d0, c0) = GameOf(name, SplitRules(rules));
                list.Add(new Seed(id, name, rules, d0, c0, mp));
                continue;
            }
            foreach (var (valueId, value) in values)
            {
                string label = ((string)value?["label"] ?? valueId).Trim();
                var (d, c) = GameOf(label);
                // The value's own rules, unless they only name the difficulty the category has already ("Peaceful difficulty").
                string own = ((string)value?["rules"] ?? "").Replace("\r\n", "\n").Trim();
                bool saysMore = own.Length > 0 && !own.Trim('.').Equals(label + " difficulty", StringComparison.OrdinalIgnoreCase);
                // A subcategory that is not a game setting (Any% Bombs) leaves the game open.
                list.Add(new Seed(id + "/" + valueId, name + " - " + label, saysMore ? (rules + "\n" + own).Trim() : rules, d, c, mp));
            }
        }
        return list;
    }

    /// speedrun.com's `players` ({ type: exactly / up-to, value }): more than one may play
    /// (Bathrobe% and Shark% take up to 4, and neither is a co-op category).
    private static bool SeveralPlayers(JsonNode players) =>
        players?["value"] is JsonValue v && v.TryGetValue(out int n) && n > 1;

    /// The difficulty and Creative a label names: Peaceful / Normal /
    /// Hardmode / Creative; else a rule line that is nothing but "Normal or
    /// Hardmode" (100%), else any.
    public static (string difficulty, string creative) GameOf(string label, List<string> rules = null)
    {
        string l = label.ToLowerInvariant();
        if (l.Contains("creative")) return ("any", "yes");
        if (l.Contains("peaceful")) return ("peaceful", "no");
        if (l.Contains("hard")) return ("hard", "no");
        if (l.Contains("normal")) return ("normal", "no");
        if (rules != null && rules.Any(r => Bare(r).TrimEnd('.').Equals("Normal or Hardmode", StringComparison.OrdinalIgnoreCase))) return (RunCategory.NormalOrHard, "no");
        return ("any", "any");
    }

    /// Rule lines as the category keeps them: speedrun.com's lines, blank
    /// lines between them dropped.
    public static List<string> SplitRules(string rules) =>
        (rules ?? "").Replace("\r\n", "\n").Split('\n').Select(l => l.TrimEnd()).Where(l => l.Trim().Length > 0).ToList();

    /// A rule line without its list mark: "-No OOB" -> "No OOB".
    private static string Bare(string rule) => rule.Trim().TrimStart('-', '*', ' ').Trim();

    /// The banned moves a rule names: "-No OOB", "No clipping through
    /// walls (...)", "-No explosives glitch", "Player must stay inbounds - No
    /// out-of-bounds." - lines saying "No" that are not
    /// about co-op, software or the developer mode (checked by the report).
    public static List<string> BannedOf(IEnumerable<string> rules)
    {
        var list = new List<string>();
        foreach (string raw in rules)
        {
            string l = Bare(raw);
            int also = l.IndexOf(" - No ", StringComparison.OrdinalIgnoreCase);
            if (also > 0) l = l.Substring(also + 3).TrimEnd('.');
            if (!l.StartsWith("No ", StringComparison.OrdinalIgnoreCase)) continue;
            string what = l.Substring(3).Trim();
            string low = what.ToLowerInvariant();
            if (low.StartsWith("co") || low.Contains("software") || low.Contains("developer") || low.Contains("cheat")) continue;
            if (what.Length > 0) list.Add(char.ToUpperInvariant(what[0]) + what.Substring(1));
        }
        return list;
    }

    /// The moves the rules settle (author, 2026-12-30): one a rule bans by its
    /// name is banned. Every other move stays undecided, for the moderators.
    private static void SettleMoves(RunCategory c)
    {
        foreach (var m in RunCategory.Moves)
            c.SetMove(m.Key, BannedByRule(c, m.Key) ? RunCategory.MoveBanned : "");
    }

    private static bool BannedByRule(RunCategory c, string move) => c.RuleBanning(move) != null && Clash(c, move) == null;

    /// The rule that bans a move the category's own name is about, or null:
    /// speedrun.com has "No explosives glitch" on Any% Bombs too. Not
    /// answered by the site: only a moderator knows which of the two is meant.
    public static string Clash(RunCategory c, string move)
    {
        string own = c.Name.Substring(c.Name.LastIndexOf(" - ", StringComparison.Ordinal) + 1);
        return move == "bomb-boost" && own.Contains("bombs", StringComparison.OrdinalIgnoreCase) ? c.RuleBanning(move) : null;
    }

    /// The clock and end the rules of Bathrobe%, Shark% and 100% name
    /// (T-0645; tasks/notes/T-0536.md s7.2, author 2026-12-13), by the
    /// category's name: Bathrobe% runs from control to the bathrobe being
    /// worn (clothing-30), Shark% from control to the shark's ragdoll, 100%
    /// from the first input to the plane panel with the community ruling's
    /// list held (`requires`). Other categories keep the defaults (first
    /// input, end-button). Creative stays open in Bathrobe% and Shark% (the
    /// runner picks the difficulty), which default to it (`difficulty
    /// default = creative`, T-0695; author 2026-12-13): the others stay allowed.
    /// Every category starts as the game's own new game (decisions.md
    /// *Answers 2026-12-09*; co-op through the game's lobby, T-2806); VR% cannot be started by the tool
    /// yet, so it keeps "by hand" and reads as not runnable in the game.
    public static void ApplyOfficial(RunCategory c)
    {
        string n = (c.Name ?? "").Trim();
        string head = n.Split(new[] { " - " }, StringSplitOptions.None)[0].Trim();
        if (c.Spot.Length == 0 && !head.StartsWith("VR", StringComparison.OrdinalIgnoreCase))
            c.Start = RunCategory.StartNewGame;
        if (string.Equals(head, "Bathrobe%", StringComparison.OrdinalIgnoreCase))
        { c.Clock = RunCategory.ClockControl; c.EndEvent = "clothing-30"; }
        else if (string.Equals(head, "Shark%", StringComparison.OrdinalIgnoreCase))
        { c.Clock = RunCategory.ClockControl; c.EndEvent = EndgameEvents.SharkRagdoll; }
        else if (string.Equals(head, "100%", StringComparison.OrdinalIgnoreCase))
        { c.EndEvent = EndgameEvents.EndButtonCrash; c.Requires = RunCategory.RequiresHundred; }
        if (string.Equals(head, "Bathrobe%", StringComparison.OrdinalIgnoreCase) || string.Equals(head, "Shark%", StringComparison.OrdinalIgnoreCase))
            c.DefaultDifficulty = "creative";
    }

    /// A new draft from speedrun.com.
    public static RunCategory Draft(Seed s)
    {
        var c = new RunCategory
        {
            Id = RunCategory.Slug(s.Name), Status = "draft", Source = s.Src,
        };
        SetUp(c, s);
        return c;
    }

    /// Everything `s` says about a category, into it: its name, rules, game, players, start and end, and the
    /// moves its rules settle.
    private static void SetUp(RunCategory c, Seed s)
    {
        c.Name = s.Name;
        c.Rules.Clear();
        c.Rules.AddRange(SplitRules(s.Rules));
        c.Banned.Clear();
        c.Banned.AddRange(BannedOf(c.Rules));
        c.Difficulty = s.Difficulty;
        c.Creative = s.Creative;
        c.Multiplayer = s.Multiplayer;
        ApplyOfficial(c);
        SettleMoves(c);
    }

    /// A setting SetUp gives, compared and copied on its own.
    private sealed record Part(Func<RunCategory, string> Get, Action<RunCategory, RunCategory> Copy);

    private static readonly Part[] Parts = new Part[]
    {
        new(c => string.Join("\n", c.Banned), (from, to) => { to.Banned.Clear(); to.Banned.AddRange(from.Banned); }),
        new(c => c.Difficulty, (from, to) => to.Difficulty = from.Difficulty),
        new(c => c.Creative, (from, to) => to.Creative = from.Creative),
        new(c => c.Multiplayer, (from, to) => to.Multiplayer = from.Multiplayer),
        new(c => c.Start, (from, to) => to.Start = from.Start),
        new(c => c.Clock, (from, to) => to.Clock = from.Clock),
        new(c => c.EndEvent, (from, to) => to.EndEvent = from.EndEvent),
        new(c => c.Requires, (from, to) => to.Requires = from.Requires),
        new(c => c.DefaultDifficulty, (from, to) => to.DefaultDifficulty = from.DefaultDifficulty),
    }.Concat(RunCategory.Moves.Select(m => new Part(c => c.MovePolicy(m.Key), (from, to) => to.SetMove(m.Key, from.MovePolicy(m.Key))))).ToArray();

    /// The settings a person has changed in any version of a category: what
    /// a version not saved by the sync has different from the one before it
    /// (one with none before it: every setting). Null: no person saved it.
    private List<Part> ChangedByAPerson(string id)
    {
        List<Part> changed = null;
        RunCategory last = null;
        using var c = _store.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT text, by FROM category_versions WHERE id = $id ORDER BY version";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var now = Read(r.GetString(0));
            if (now == null) continue;
            if (r.GetString(1) != SyncUser)
            {
                changed ??= new List<Part>();
                changed.AddRange(Parts.Where(p => !changed.Contains(p) && (last == null || p.Get(last) != p.Get(now))));
            }
            last = now;
        }
        return changed;
    }

    /// SetUp for a draft a person has saved: its name and rules stay theirs
    /// (speedrun.com's wait for Accept), the rest is what those rules say,
    /// but for the settings they changed.
    private static void SetUpEdited(RunCategory c, Seed s, List<Part> changed)
    {
        var mine = Read(c.Format());
        string rules = string.Join("\n", mine.Rules);
        // The game is its label's, a whole category's may be in its rules (100%); under another
        // name than speedrun.com's (Keep ours, or a person's) it stays as it is.
        var (d, creative) = mine.Name != s.Name ? (mine.Difficulty, mine.Creative)
            : s.Src.Contains('/') ? (s.Difficulty, s.Creative) : GameOf(s.Name, mine.Rules);
        SetUp(c, s with { Name = mine.Name, Rules = rules, Difficulty = d, Creative = creative });
        foreach (var p in changed) p.Copy(mine, c);
    }

    /// Applies speedrun.com's list: new categories as drafts, changes to
    /// untouched ones applied, changes to edited ones waiting for a moderator,
    /// a draft's settings nobody changed set up from the rules (T-2809),
    /// removed ones marked. Returns what it did, for the admin log.
    public List<string> Apply(IList<Seed> seeds) { lock (_saving) return ApplyNow(seeds); }

    private List<string> ApplyNow(IList<Seed> seeds)
    {
        var done = new List<string>();
        var rows = Rows();
        var bySrc = rows.Where(r => r.Src.Length > 0).GroupBy(r => r.Src).ToDictionary(g => g.Key, g => g.First());
        var ids = new HashSet<string>(rows.Select(r => r.Id));
        foreach (var s in seeds)
        {
            if (!bySrc.TryGetValue(s.Src, out var row))
            {
                // A moderator deleted it (Delete): it stays deleted.
                if (_store.Exists("SELECT 1 FROM category_sync WHERE k = $k", ("$k", DeletedKey + s.Src))) continue;
                var c = Draft(s);
                if (!RunCategory.ValidId(c.Id)) continue;
                string baseId = c.Id;
                for (int n = 2; ids.Contains(c.Id); n++) c.Id = baseId + "-" + n;
                ids.Add(c.Id);
                Put(c, SyncUser, s.Name, s.Rules);
                done.Add("new draft: " + c.Name);
                continue;
            }
            if (row.SrcName == s.Name && row.SrcRules == s.Rules)
            {
                // speedrun.com is back at the text last taken: whatever was waiting is no longer its.
                if (row.PendingName != null)
                {
                    DropPending(row.Id);
                    row = row with { PendingName = null, PendingRules = null };
                    done.Add("speedrun.com took its change back: " + row.Id);
                }
                // Same text from speedrun.com, but a draft picks up what an earlier
                // version of the site did not set up yet (T-0645, T-0695, T-2620,
                // T-2805), except the settings a person changed (T-2809).
                if (row.PendingName == null && Read(row.Text) is { Status: "draft" } o)
                {
                    string before = o.Format();
                    var changed = ChangedByAPerson(row.Id);
                    if (changed == null) SetUp(o, s); else SetUpEdited(o, s, changed);
                    if (o.Format() != before)
                    {
                        Put(o, SyncUser, s.Name, s.Rules);
                        done.Add("set up from speedrun.com: " + o.Name);
                    }
                }
                continue;
            }
            if (row.PendingName == s.Name && row.PendingRules == s.Rules) continue;
            bool untouched = !_store.Exists("SELECT 1 FROM category_versions WHERE id = $id AND by != $u", ("$id", row.Id), ("$u", SyncUser));
            if (untouched)
            {
                var c = Read(row.Text);
                SetUp(c, s);
                Put(c, SyncUser, s.Name, s.Rules, true);
                done.Add("followed speedrun.com: " + s.Name);
            }
            else
            {
                _store.Update("UPDATE categories SET pending_name = $n, pending_rules = $r WHERE id = $id",
                    ("$id", row.Id), ("$n", s.Name), ("$r", s.Rules));
                done.Add("speedrun.com changed: " + row.Id);
            }
        }
        var live = new HashSet<string>(seeds.Select(s => s.Src));
        foreach (var row in rows)
            if (row.Src.Length > 0 && !live.Contains(row.Src) && row.PendingName != Removed && row.SrcName != Removed)
            {
                _store.Update("UPDATE categories SET pending_name = $n, pending_rules = '' WHERE id = $id", ("$id", row.Id), ("$n", Removed));
                done.Add("removed from speedrun.com: " + row.Id);
            }
        _store.Update("INSERT INTO category_sync (k, v) VALUES ('last', $v) ON CONFLICT (k) DO UPDATE SET v = $v",
            ("$v", Iso(_now()) + (done.Count == 0 ? " (no changes)" : " (" + done.Count + " change(s))")));
        return done;
    }

    public string LastSync() => _store.Scalar("SELECT v FROM category_sync WHERE k = 'last'") as string ?? "";

    /// Reads speedrun.com and applies it. Throws on a network error.
    public async Task<List<string>> Sync(HttpClient http)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get,
            "https://www.speedrun.com/api/v1/games/" + SpeedrunGame + "/categories?embed=variables");
        req.Headers.UserAgent.ParseAdd("ForestSite/1.0 (+https://forest.deter.cloud)");
        using var res = await http.SendAsync(req);
        res.EnsureSuccessStatusCode();
        var seeds = Seeds(JsonNode.Parse(await res.Content.ReadAsStringAsync()));
        if (seeds.Count == 0) throw new InvalidDataException("speedrun.com listed no categories");
        return Apply(seeds);
    }

    /// The categories that are not speedrun.com's, made once (author,
    /// 2026-10-02: a manhunt preset, "just do your best" - the admins look
    /// it over before it is used). sxczurass's manhunt (QA 2026-10-02): two
    /// runners finish the game while four hunt them, with logs in the
    /// inventory and the inventory mods, locked so nobody changes them.
    public void SeedPresets()
    {
        if (_store.Exists("SELECT 1 FROM category_sync WHERE k = 'presets'")) return;
        if (Current("manhunt") == null)
        {
            var c = new RunCategory { Id = "manhunt", Name = "Manhunt", Status = "draft", Multiplayer = "yes", AntiSplice = false };
            c.SetPolicy("logs", RunCategory.Forced);
            c.SetPolicy("itemcaps", RunCategory.Forced);
            c.SetPolicy("fastbuild", RunCategory.Forced);
            c.Rules.Add("Two runners finish the game while the other players hunt them.");
            c.Rules.Add("Logs in the inventory, item caps and fast building are on for everyone and cannot be changed during the game.");
            c.Rules.Add("Draft - the admins set the details before it is used.");
            Put(c, "preset", null, null);
        }
        _store.Update("INSERT INTO category_sync (k, v) VALUES ('presets', '1') ON CONFLICT DO NOTHING");
    }

    // --- an attempt against its category (pure, tested) ---------------------------

    /// What the category says about a report: the game it was played in, and
    /// the features used that it allowed. `category` null with a named id =
    /// the site does not have that category (version).
    public static List<Attempts.Finding> Judge(RunReport r, RunCategory category)
    {
        var f = new List<Attempts.Finding>();
        // A new-game start is checked whatever the category says: its hash
        // must be the one its difficulty and spawn make (T-0539).
        if (r.IsNewGame)
        {
            // An earlier tool version's start (T-1061: before the plane axe was given at control) is still that new game.
            if (r.NewGameHashOk()) f.Add(new("ok", "The attempt started as the game's own new game (" + r.NewGameDifficulty + ", " + SpawnName(r.NewGameSpawn) + ")." +
                                             (r.NewGameMechanismUsed() == 6 ? " Earlier tool version: the start did not give the plane axe." : "")));
            else f.Add(new("bad", "The start does not match its difficulty and spawn (" + r.NewGameDifficulty + ", " + SpawnName(r.NewGameSpawn) +
                                  "): it is not the new game the report says it was."));
        }
        // None chosen (by hand, or a plugin older than categories): nothing to say.
        if (r.Category.Length == 0 && category == null) return f;
        if (category == null)
        {
            f.Add(new("warn", "The attempt names the category '" + r.Category + "' (version " + r.CategoryVersion + "), which the site does not have."));
            return f;
        }
        // A category that starts as a new game, an attempt that did not say so:
        // amber, not red - an older plugin or a start by hand leaves no line
        // either, so it is unproven, not wrong (a wrong start is the red above).
        if (category.StartsAsNewGame && !r.IsNewGame)
            f.Add(new("warn", category.Name + " starts as the game's own new game, but the report does not say this attempt did."));
        if (CoopRun.Is(category) && r.IsNewGame) f.Add(TeamFinding(r, category));
        if (r.Difficulty.Length > 0)
        {
            var bad = category.GameMismatch(r.Difficulty, r.Creative, r.Multiplayer);
            if (bad.Count == 0) f.Add(new("ok", "The game was set up as " + category.Name + " asks."));
            foreach (string b in bad) f.Add(new("bad", Capital(b) + "."));
        }
        foreach (string used in r.Used)
        {
            var feature = RunCategory.FindFeature(used);
            string label = feature?.Label ?? used;
            f.Add(category.IsLocked(used) ? new Attempts.Finding("bad", label + " was used, which " + category.Name + " does not allow.")
                  : category.IsForced(used) ? new Attempts.Finding("allowed", label + " was on, as " + category.Name + " asks of everyone.")
                                            : new Attempts.Finding("allowed", label + " was used, allowed by " + category.Name + "."));
        }
        return f;
    }

    /// A co-op run's team (T-2807): the report's own line, against the
    /// category's written limit of players.
    private static Attempts.Finding TeamFinding(RunReport r, RunCategory category)
    {
        if (r.Team.Length == 0) return new("bad", category.Name + " is played in co-op, but the attempt was not started as a co-op run.");
        if (r.TeamPlayers < 2) return new("bad", category.Name + " is played in co-op, but no other player was in the game.");
        int limit = PlayerLimit(category.Rules);
        if (limit > 0 && r.TeamPlayers > limit)
            return new("bad", r.TeamPlayers + " players were in the game, " + category.Name + " allows " + limit + ".");
        return new("ok", "A co-op run with " + r.TeamPlayers + " players. It is on the board once every player's own attempt is accepted, timed by the longest.");
    }

    /// The players a category's rules allow ("Limit 5 players"); 0 = no such rule.
    public static int PlayerLimit(IEnumerable<string> rules)
    {
        foreach (string rule in rules)
        {
            var m = System.Text.RegularExpressions.Regex.Match(rule, @"\blimit\s+(\d{1,2})\s+players\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (m.Success) return int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
        }
        return 0;
    }

    /// How the site names a plane spawn: the runners' name ("Yacht"); an
    /// unknown marker as it is.
    public static string SpawnName(string marker) => PlaneSites.NameOf(marker);

    /// The attempt page's start line: the difficulty and spawn of a new-game
    /// start; null for any other.
    public static object StartView(RunReport r) =>
        r.IsNewGame ? new { kind = "newgame", difficulty = r.NewGameDifficulty, spawn = SpawnName(r.NewGameSpawn), ok = r.NewGameHashOk() } : null;

    private static string Capital(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

    private static string Iso(long ms) =>
        DateTimeOffset.FromUnixTimeMilliseconds(ms).UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
}
