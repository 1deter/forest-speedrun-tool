using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using ForestOverlay.Data;
using Microsoft.Data.Sqlite;
using UnityEngine;

namespace ForestSite;

// ------------------------------------------------------------------
// What the API does, apart from HTTP: upload rules, community packs, and
// the JSON the pages read. Parsing and splits maths are the plugin's own
// files (SegmentBundle, AttemptFormat, SplitStats), linked in.
// ------------------------------------------------------------------
public sealed class Runs
{
    /// A time this much faster than the route's best so far is flagged for
    /// the author (docs/website.md: no anti-cheat, a flag is enough).
    public const float FlagRatio = 0.8f;

    /// Spot submissions one runner can have waiting at once.
    public const int MaxOpenSubmissions = 20;
    /// The longest segment id an upload may bring (security audit,
    /// 2026-10-04). The plugin's ids are `s-` + 12 hex (up to 34 chars) and
    /// old ones `spot.<category>.<name>` slugs (~30); 80 leaves room for a
    /// long legacy name, keeps a run folder's name (SafeName, up to 3 bytes a
    /// letter) under the file system's 255 bytes and matches the spot page's
    /// own limit. Ids already stored are still read and deletable.
    public const int MaxSegmentId = 80;

    private readonly Store _store;
    private readonly Func<string, bool> _publishedCategory;

    /// publishedCategory: whether a run category (id or name) is published -
    /// a spot naming one is a run spot, its PBs are announced (PbNews).
    public Runs(Store store, Func<string, bool> publishedCategory = null)
    {
        _store = store;
        _publishedCategory = publishedCategory;
    }

    // --- uploads ----------------------------------------------------------

    public sealed class UploadResult
    {
        public string Error;
        public readonly List<long> Added = new();
        public readonly List<long> Existing = new();
        public readonly List<string> Skipped = new();
        /// A new PB in this upload (any spot; PbFound.Official says whether
        /// it is a community / run spot's); null when none.
        public PbFound Pb;
        /// The route's start state: "stored" (this upload's was kept),
        /// "wanted" (the route has a startstate line and the site has no
        /// data - the plugin sends it), null (none needed or already kept).
        public string StartState;

        /// The spot itself was taken: a bundle from its owner with no attempts (T-1321).
        public bool SpotSent;
    }

    /// Official: a community route or a run spot (PbNews.Announces), posted
    /// whenever the webhook is on; otherwise a runner's own spot, posted only
    /// when the owner switched those on (PbPosts, T-0232).
    public sealed record PbFound(string Runner, string Spot, string Segment, string Route, long RunId, float Time, float PreviousBest,
                                 bool Official = true, string Category = "", int Rank = 0, int Runners = 0,
                                 float OtherBest = float.NaN, bool RunSpot = false, DateTime? RunDate = null);

    /// A .foseg with the segment and one or more [attempt] sections, from
    /// the runner `runnerId` (their token). A [startstate] is kept for the
    /// route when the route has none yet and its data hash is the
    /// segment's `startstate` line (T-0194). With no [attempt] at all it is
    /// the owner's edit of a spot that is here already (T-1321, SendSpot).
    public UploadResult Upload(string runnerId, string text)
    {
        var res = new UploadResult();
        SegmentBundle b = SegmentBundle.Parse(text, out string error, null);
        if (b == null) { res.Error = error; return res; }
        return Upload(runnerId, b, b.Attempts.Select(t => (AttemptFormat.Parse(t.Split('\n')), t, (byte[])null)));
    }

    /// The same of one run in parts (src/Data/RunParts, T-1235): the bundle's lines and the run's header
    /// are read as text, the recording straight into numbers. Two hours of it as text would take all the
    /// memory there is. It is kept packed, as it came. FormatException for one that is damaged.
    public UploadResult Upload(string runnerId, RunParts up)
    {
        var res = new UploadResult();
        SegmentBundle b = SegmentBundle.Parse(up.Head, out string error, null);
        if (b == null) { res.Error = error; return res; }
        if (b.Attempts.Count != 1) { res.Error = "a run in parts is one [attempt]"; return res; }
        byte[] run = new RunParts { Head = b.Attempts[0], Recording = up.Recording, Tail = up.Tail }.Packed();
        return Upload(runnerId, b, new[] { (Read(run), "", run) });
    }

    /// A packed run or its text in numbers.
    private static Attempt Read(byte[] run)
    {
        var r = new AttemptReader(run, RunPack.MaxRun) { MaxMemory = MaxRunMemory };
        r.Go(0);
        if (r.Error != null) throw new FormatException(r.Error);
        return r.Result;
    }

    private const long MaxRunMemory = 512L * 1024 * 1024;   // of the container's 1 GB (deploy/compose.yaml)

    /// Held by whoever reads a run longer than this: a few at once would fill the memory.
    public const int BigRunText = 4 * 1024 * 1024;
    public readonly SemaphoreSlim Big = new(1);

    private UploadResult Upload(string runnerId, SegmentBundle b, IEnumerable<(Attempt a, string text, byte[] packed)> attempts)
    {
        var res = new UploadResult();
        Segment seg = b.Segment;
        if (string.IsNullOrEmpty(seg.Id) || seg.Id.Length > MaxSegmentId)
        {
            res.Error = "the segment id must be 1-" + MaxSegmentId + " characters";
            return res;
        }
        if (!seg.IsTimed) { res.Error = "not a timed segment (no start or end)"; return res; }
        if (!Placed(seg)) { res.Error = NotPlaced; return res; }
        if (b.Attempts.Count == 0) { SendSpot(b, runnerId, res); return res; }

        string route = seg.RouteFingerprint();
        // Every attempt is checked before anything is written: an upload
        // with none that passes leaves no route behind (an empty spot).
        var good = new List<(Attempt a, string text, byte[] packed)>();
        int n = 0;
        foreach (var one in attempts)
        {
            n++;
            string why = Check(one.a, seg, route, runnerId);
            if (why != null) res.Skipped.Add("attempt " + n + ": " + why);
            else good.Add(one);
        }
        if (good.Count == 0) return res;

        // A spot already on the site under someone else (another runner's,
        // or a community one): this runner's route is a copy (an import with
        // a moved zone). It keeps its zones but takes the spot's name,
        // category, description and owner - otherwise the newest copy's
        // labels would become the spot's (the spot page shows the route run
        // most recently), and anyone could rename anyone's spot.
        string owner = runnerId;
        bool copy = false;
        var holder = _store.SpotHolder(seg.Id);
        if (Owns(holder, runnerId)) owner = holder.Value.owner;   // sent from another install of theirs
        else if (holder != null && (holder.Value.community || holder.Value.owner.Length > 0))
        {
            owner = holder.Value.community ? "" : holder.Value.owner;
            copy = true;
            seg.Name = holder.Value.name;
            seg.Category = holder.Value.category;
            seg.Notes = ParseBlock(holder.Value.block).Notes;
        }
        // Once a spot's edits are sent by themselves (T-1321), a run of its owner on a route the site
        // has brings no edit: from their other PC's older copy it would undo the newer ones.
        if (copy || !_store.HasSentRoute(seg.Id, route))
        {
            _store.SeeRoute(seg.Id, route, Clip(seg.Name, SiteSpots.MaxName), Clip(seg.Category, SiteSpots.MaxCategory), BlockOf(seg), false, owner, copy);
            if (!copy) _store.SentRoute(seg.Id, route, false);
        }
        KeepStartState(b, seg, route, owner, copy, res);
        string registered = _store.Scalar("SELECT name FROM runners WHERE id = $id", ("$id", runnerId)) as string ?? "";
        float previousBest = RunnerBest(seg.Id, route, runnerId);
        var fresh = new List<(float duration, bool flagged, long id, string name)>();
        // A held-back run (T-0292) is stored and checked like any, and shown
        // and posted nowhere until Release.
        bool held = b.Hold;

        foreach (var (a, runText, packed) in good)
        {
            string name = Clip(AttemptFormat.Clean(a.RunnerName), 40);
            if (name.Length == 0) name = registered;
            float best = Best(seg.Id, route, out int count);
            bool flagged = count >= 3 && a.Duration < best * FlagRatio;

            var (id, added) = _store.AddRun(seg.Id, route, runnerId, name, a.Duration, a.Splits,
                                            a.RecordedUtc, runText, flagged, a.ModApi, Clip(a.Mods ?? "", 200), held, packed);
            (added ? res.Added : res.Existing).Add(id);
            // The run's performance summary (T-0953), when it carries one: kept
            // beside the run; a bad one is skipped, never a failed upload.
            if (added && a.Perf != null)
                _store.Perf.Ingest("run", id.ToString(CultureInfo.InvariantCulture), runnerId, b.PluginVersion, a.Perf);
            if (added) fresh.Add((a.Duration, flagged, id, name));
        }

        // A new PB: Program posts it to Discord (PbPosts) - a community spot's
        // or a run spot's always, a runner's own spot's when the owner
        // switched those on. Re-uploads of runs already here never count.
        bool community = Convert.ToInt64(_store.Scalar("SELECT community FROM routes WHERE segment_id = $s AND route = $r",
                                                       ("$s", seg.Id), ("$r", route)) ?? 0L) == 1;
        float? pb = held ? null : PbNews.NewPb(previousBest, fresh.Select(f => (f.duration, f.flagged)));
        if (pb != null)
        {
            var run = fresh.First(f => f.duration == pb.Value);
            var (rank, runners, otherBest) = Standing(seg.Id, route, runnerId, pb.Value);
            res.Pb = new PbFound(run.name, seg.Name, seg.Id, route, run.id, pb.Value, previousBest,
                                 PbNews.Announces(community, seg.RunCategory, _publishedCategory), seg.Category, rank, runners, otherBest,
                                 PbNews.Announces(false, seg.RunCategory, _publishedCategory));
        }
        return res;
    }

    /// The spot is this runner's: they first uploaded on it, on any of their linked installs (T-1059).
    private bool Owns((string owner, bool community, string name, string category, string block)? holder, string runnerId)
    {
        if (holder == null || holder.Value.community || holder.Value.owner.Length == 0) return false;
        if (holder.Value.owner == runnerId) return true;
        var persons = _store.Persons();
        return Store.PersonOf(persons, holder.Value.owner) == Store.PersonOf(persons, runnerId);
    }

    /// The owner's edits of their spot, sent by the game with no run
    /// (T-1321; author, 2026-12-22): a renamed spot takes its labels, a moved
    /// zone or a new start its new route, which is the current one at once.
    /// The runs stay with the route they were run on ("only the same route
    /// compares"). It never puts a spot here: that takes a run.
    private void SendSpot(SegmentBundle b, string runnerId, UploadResult res)
    {
        Segment seg = b.Segment;
        var holder = _store.SpotHolder(seg.Id);
        if (holder == null) { res.Skipped.Add("the spot is not on the site"); return; }
        if (!Owns(holder, runnerId)) { res.Skipped.Add("not your spot"); return; }
        string route = seg.RouteFingerprint(), owner = holder.Value.owner;
        _store.SeeRoute(seg.Id, route, Clip(seg.Name, SiteSpots.MaxName), Clip(seg.Category, SiteSpots.MaxCategory), BlockOf(seg), false, owner);
        _store.SentRoute(seg.Id, route, true);
        KeepStartState(b, seg, route, owner, false, res);
        res.SpotSent = true;
    }

    /// Only the route's owner gives it a state (author, 2026-10-08: the
    /// 32-bit hash alone could be forged by anyone; a copy of someone
    /// else's spot and a community route stay teleport-only). The first
    /// matching state is the one kept: the route's fingerprint folds in
    /// the state's hash, so a new state is a new route.
    private void KeepStartState(SegmentBundle b, Segment seg, string route, string owner, bool copy, UploadResult res)
    {
        if (copy) return;
        if (seg.StartState.Length == 0 || _store.HasStartState(seg.Id, route)) return;
        if (_store.Scalar("SELECT owner FROM routes WHERE segment_id = $s AND route = $r AND community = 0",
                          ("$s", seg.Id), ("$r", route)) as string != owner) return;
        if (b.StartState != null)
        {
            SavestateFile f = SavestateFile.Parse(b.StartState, out string error);
            if (f == null) res.Skipped.Add("start state: " + error);
            else if (!f.StateMatches(seg.StartState)) res.Skipped.Add("start state: not the one the route was timed from");
            else
            {
                _store.SaveStartState(seg.Id, route, b.StartState);
                res.StartState = "stored";
                return;
            }
        }
        res.StartState = "wanted";
    }

    /// Where a time stands on the route for the PB post: its rank among the
    /// runners' bests (reviewed and hidden runs left out), how many runners
    /// have a time, and the best of the others (NaN when there are none).
    private (int rank, int runners, float otherBest) Standing(string segmentId, string route, string runnerId, float time)
    {
        using var c = _store.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"SELECT runner_id, MIN(duration) FROM runs
                            WHERE segment_id = $s AND route = $r AND hidden = 0 AND held = 0 AND flagged = 0 GROUP BY runner_id";
        cmd.Parameters.AddWithValue("$s", segmentId);
        cmd.Parameters.AddWithValue("$r", route);
        // One runner across installs counts once (T-1059).
        var persons = _store.Persons();
        string me = Store.PersonOf(persons, runnerId);
        var bests = new Dictionary<string, float>();
        using (var r = cmd.ExecuteReader())
            while (r.Read())
            {
                string who = Store.PersonOf(persons, r.GetString(0));
                float d = (float)r.GetDouble(1);
                if (who != me && (!bests.TryGetValue(who, out float had) || d < had)) bests[who] = d;
            }
        int ahead = 0, runners = 1;
        float other = float.NaN;
        foreach (float d in bests.Values)
        {
            runners++;
            if (d < time) ahead++;
            if (float.IsNaN(other) || d < other) other = d;
        }
        return (ahead + 1, runners, other);
    }

    /// A runner's best on a route so far (runs under review included, hidden
    /// and held back ones not), on any of their linked installs (T-1059); NaN
    /// when they have none.
    private float RunnerBest(string segmentId, string route, string runnerId)
    {
        var persons = _store.Persons();
        string me = Store.PersonOf(persons, runnerId);
        float best = float.NaN;
        foreach (RunRow r in RunsOn(segmentId, route))   // fastest first
            if (Store.PersonOf(persons, r.Runner) == me) { best = r.Duration; break; }
        return best;
    }

    // --- hold back (T-0292) ---------------------------------------------------------

    /// How many of a runner's runs are held back (GET /api/held).
    public int HeldRuns(string runnerId) =>
        (int)Convert.ToInt64(_store.Scalar("SELECT COUNT(*) FROM runs WHERE runner_id = $r AND held = 1 AND hidden = 0", ("$r", runnerId)));

    /// Shows every run the runner holds back: they join the boards, counts
    /// and ranks with their own dates. The PBs among them, for the caller to
    /// post (author, 2026-12-12: each with its original run date): per route
    /// the released best when it beats the runner's best shown before, the
    /// rank and records worked out now, a community / run spot's first.
    public (int runs, List<PbFound> pbs) Release(string runnerId)
    {
        var held = new List<(long id, string segment, string route, string name, float duration, bool flagged, string recorded)>();
        using (var c = _store.Open())
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = "SELECT id, segment_id, route, runner_name, duration, flagged, recorded FROM runs WHERE runner_id = $r AND held = 1 AND hidden = 0 ORDER BY id";
            cmd.Parameters.AddWithValue("$r", runnerId);
            using var r = cmd.ExecuteReader();
            while (r.Read()) held.Add((r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3), (float)r.GetDouble(4), r.GetInt64(5) == 1, r.GetString(6)));
        }
        // A held run an admin hid is released too, but stays hidden: not counted, never posted.
        if (held.Count == 0)
        {
            _store.Update("UPDATE runs SET held = 0, released_ms = $t WHERE runner_id = $r AND held = 1",
                          ("$t", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()), ("$r", runnerId));
            return (0, new List<PbFound>());
        }

        // Their best shown so far, before the release changes it.
        var before = new Dictionary<(string, string), float>();
        foreach (var h in held)
            if (!before.ContainsKey((h.segment, h.route))) before[(h.segment, h.route)] = RunnerBest(h.segment, h.route, runnerId);

        // Only the runs picked above (and hidden ones): a held run arriving
        // meanwhile waits for the next release rather than going unposted.
        long last = held[held.Count - 1].id;
        _store.Update("UPDATE runs SET held = 0, released_ms = $t WHERE runner_id = $r AND held = 1 AND (id <= $last OR hidden = 1)",
                      ("$t", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()), ("$r", runnerId), ("$last", last));
        int n = held.Count;

        var pbs = new List<PbFound>();
        foreach (var g in held.GroupBy(h => (h.segment, h.route)))
        {
            float previous = before[g.Key];
            float? pb = PbNews.NewPb(previous, g.Select(h => (h.duration, h.flagged)));
            if (pb == null) continue;
            var run = g.First(h => h.duration == pb.Value);
            RouteRow row = Routes(g.Key.segment).FirstOrDefault(x => x.Route == g.Key.route);
            if (row == null) continue;
            string runCategory = ParseBlock(row.Block).RunCategory;
            var (rank, runners, otherBest) = Standing(g.Key.segment, g.Key.route, runnerId, pb.Value);
            DateTime date = DateTime.TryParse(run.recorded, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime d) ? d.ToUniversalTime() : DateTime.UtcNow;
            pbs.Add(new PbFound(run.name, row.Name, g.Key.segment, g.Key.route, run.id, pb.Value, previous,
                                PbNews.Announces(row.Community, runCategory, _publishedCategory), row.Category, rank, runners, otherBest,
                                PbNews.Announces(false, runCategory, _publishedCategory), date));
        }
        // The posts the caps may drop are the runners' own spots', not the official ones.
        pbs = pbs.OrderByDescending(p => p.Official).ThenBy(p => p.RunDate).ToList();
        return (n, pbs);
    }

    // --- a runner deleting their own spot ------------------------------------------

    /// DELETE /api/spots/<id> with the runner's upload token: the spot goes
    /// (every route, every run) when it is theirs - they first uploaded on it
    /// - and nobody else has runs on it (those are other runners' times: an
    /// admin decides). A community spot is the author's. The answer's status
    /// and a sentence for the runner; runs = how many went.
    public (int status, string message, int runs) DeleteOwnSpot(string runnerId, string segmentId)
    {
        var holder = _store.SpotHolder(segmentId);
        if (holder == null) return (404, "no such spot on the site", 0);
        if (holder.Value.community) return (403, "a community spot - only the author removes those", 0);
        // Theirs from any of their linked installs (T-1059).
        var persons = _store.Persons();
        string me = Store.PersonOf(persons, runnerId);
        if (Column("SELECT DISTINCT owner FROM routes WHERE segment_id = $s", segmentId).Any(o => Store.PersonOf(persons, o) != me))
            return (403, "not your spot - only the runner who first uploaded a run on it can delete it", 0);
        int theirs = Column("SELECT runner_id FROM runs WHERE segment_id = $s", segmentId).Count(r => Store.PersonOf(persons, r) != me);
        if (theirs > 0)
            return (409, theirs + (theirs == 1 ? " run" : " runs") + " by other runners are on it - ask an admin to remove it", 0);
        var (n, error) = _store.DeleteSpot(segmentId);
        return error != null ? (404, error, 0) : (200, "deleted with " + n + (n == 1 ? " run" : " runs"), n);
    }

    /// The first column of every row, for one spot.
    private List<string> Column(string sql, string segmentId)
    {
        using var c = _store.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("$s", segmentId);
        var list = new List<string>();
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(r.IsDBNull(0) ? "" : r.GetString(0));
        return list;
    }

    /// Why an attempt is refused; null when it is fine.
    public static string Check(Attempt a, Segment seg, string route, string runnerId)
    {
        if (a == null) return "no position samples";
        if (a.Route != route) return "recorded on another version of the route (" + (a.Route.Length > 0 ? a.Route : "none") + ", the segment is " + route + ")";
        if (!(a.Duration > 0f) || a.Duration > 24 * 3600) return "no duration";
        if (a.RecordedUtc == default) return "no recorded time";
        if (a.RunnerId.Length > 0 && a.RunnerId != runnerId) return "another runner's attempt";
        if (a.Splits.Length != 0 && a.Splits.Length != seg.Checkpoints.Count) return "split count does not match the checkpoints";
        return null;
    }

    /// A spot for the author to approve (runners do not open pull requests).
    public (long id, bool replaced, string error) Submit(string runnerId, string text)
    {
        SegmentBundle b = SegmentBundle.Parse(text, out string error, null);
        if (b == null) return (0, false, error);
        string why = SiteProtocol.SubmitRefusal(b.Segment.Id, b.Attempts.Count > 0);
        if (why != null) return (0, false, why);
        if (!Placed(b.Segment)) return (0, false, NotPlaced);
        // Each waiting submission keeps its file: a cap per runner, so one
        // token cannot fill the disk. A re-submit of a waiting spot replaces.
        if (_store.OpenSubmissions(runnerId, b.Segment.Id) >= MaxOpenSubmissions)
            return (0, false, MaxOpenSubmissions + " of your spots are already waiting for the author - wait until they are looked at.");
        var (id, replaced) = _store.AddSubmission(runnerId, b.Segment.Id, Clip(b.Segment.Name, 80), text, b.StartState != null);
        return (id, replaced, null);
    }

    private float Best(string segmentId, string route, out int count)
    {
        using var c = _store.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT MIN(duration), COUNT(*) FROM runs WHERE segment_id = $s AND route = $r AND hidden = 0 AND held = 0";
        cmd.Parameters.AddWithValue("$s", segmentId);
        cmd.Parameters.AddWithValue("$r", route);
        using var r = cmd.ExecuteReader();
        r.Read();
        count = r.GetInt32(1);
        return r.IsDBNull(0) ? float.NaN : (float)r.GetDouble(0);
    }

    // --- community packs (sunset, T-0563) -----------------------------------

    /// The repo's community packs are gone: a route an earlier start marked
    /// from one is a plain spot again. Returns how many were cleared.
    public int ClearCommunityPacks()
    {
        return _store.ClearCommunityExcept(new HashSet<string>());
    }

    // --- reads --------------------------------------------------------------

    /// Every community spot, and every other spot with a run: its current
    /// route's numbers. A route the owner just sent has no runs yet (T-1321):
    /// the spot stays, for the runs on its earlier ones. `newGame`: with the
    /// ones only the tool uses (IsNewGame), for /admin.
    public JsonArray Spots(bool newGame = false)
    {
        var bySpot = new Dictionary<string, RouteRow>();
        var ran = new HashSet<string>();
        foreach (RouteRow r in Routes(null))
        {
            if (r.Runs > 0) ran.Add(r.Segment);
            if (!bySpot.TryGetValue(r.Segment, out RouteRow cur) || Newer(r, cur)) bySpot[r.Segment] = r;
        }

        var holders = BestHolders();
        var list = new JsonArray();
        foreach (RouteRow r in bySpot.Values.OrderByDescending(x => x.Community).ThenBy(x => x.Category).ThenBy(x => x.Name))
        {
            if (!newGame && IsNewGame(r.Segment)) continue;
            if (!r.Community && r.Runs == 0 && (r.Sent.Length == 0 || !ran.Contains(r.Segment))) continue;
            list.Add(new JsonObject
            {
                ["id"] = r.Segment, ["name"] = r.Name, ["category"] = r.Category, ["community"] = r.Community,
                ["by"] = r.Community ? "" : r.By, ["owner"] = r.Community ? "" : r.Owner, ["runs"] = r.Runs, ["runners"] = r.Runners, ["best"] = Num(r.Best),
                ["bestBy"] = holders.GetValueOrDefault((r.Segment, r.Route), ""), ["lastRun"] = r.LastRun,
                // A community spot can be a plain teleport (no start / end).
                ["timed"] = !r.Community || ParseBlock(r.Block).IsTimed,
            });
        }
        return list;
    }

    /// The spot the tool saves a new-game category's runs under: no place to
    /// practise, and its times know nothing of a run's verdict. The runs are
    /// on the category's board, so no list of spots shows it.
    private static bool IsNewGame(string segmentId) => segmentId.StartsWith(OwnRunData.SegmentId(""), StringComparison.Ordinal);

    /// Who holds the best run of every route, under the name the spot's
    /// board shows (Spot: the person's newest run's, over their installs).
    private Dictionary<(string, string), string> BestHolders()
    {
        var persons = _store.Persons();
        using var c = _store.Open();
        // Beside MAX(), SQLite's plain columns are that row's: the newest run's name.
        var names = new Dictionary<(string, string, string), (string name, string recorded)>();
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = "SELECT segment_id, route, runner_id, runner_name, MAX(recorded) FROM runs WHERE hidden = 0 AND held = 0 GROUP BY segment_id, route, runner_id";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                var key = (r.GetString(0), r.GetString(1), Store.PersonOf(persons, r.GetString(2)));
                if (!names.TryGetValue(key, out var n) || string.CompareOrdinal(r.GetString(4), n.recorded) > 0) names[key] = (r.GetString(3), r.GetString(4));
            }
        }
        var holders = new Dictionary<(string, string), string>();
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = @"SELECT segment_id, route, runner_id FROM
                (SELECT segment_id, route, runner_id, ROW_NUMBER() OVER (PARTITION BY segment_id, route ORDER BY duration, id) AS place FROM runs WHERE hidden = 0 AND held = 0)
                WHERE place = 1";
            using var r = cmd.ExecuteReader();
            while (r.Read())
                if (names.TryGetValue((r.GetString(0), r.GetString(1), Store.PersonOf(persons, r.GetString(2))), out var n)) holders[(r.GetString(0), r.GetString(1))] = n.name;
        }
        return holders;
    }

    /// One spot: every route (current first), each with its zones, split
    /// names, per-runner best and the golds.
    public JsonObject Spot(string segmentId)
    {
        List<RouteRow> routes = Routes(segmentId);
        if (routes.Count == 0) return null;
        routes.Sort((a, b) => Newer(a, b) ? -1 : Newer(b, a) ? 1 : 0);
        var persons = _store.Persons();

        var outRoutes = new JsonArray();
        for (int i = 0; i < routes.Count; i++)
        {
            RouteRow r = routes[i];
            Segment seg = ParseBlock(r.Block);
            int rows = seg.Checkpoints.Count + 1;

            List<RunRow> runs = RunsOn(segmentId, r.Route);
            var attempts = new List<Attempt>();
            foreach (RunRow run in runs) attempts.Add(run.AsAttempt());
            SplitStats stats = SplitStats.Build(attempts, seg.Checkpoints.Count);

            // Per runner (all their linked installs, T-1059): their best run, and how many they uploaded.
            var board = new JsonArray();
            foreach (var g in runs.GroupBy(x => Store.PersonOf(persons, x.Runner)).Select(g => (best: g.OrderBy(x => x.Duration).First(), n: g.Count(), name: g.OrderByDescending(x => x.Recorded).First().Name))
                                  .OrderBy(x => x.best.Duration))
                board.Add(RunJson(g.best, rows, g.name, g.n));

            var names = new JsonArray();
            for (int row = 0; row < rows; row++) names.Add(seg.SplitName(row));

            var checks = new JsonArray();
            foreach (Trigger t in seg.Checkpoints) checks.Add(TriggerJson(t));

            outRoutes.Add(new JsonObject
            {
                ["route"] = r.Route, ["current"] = i == 0, ["community"] = r.Community, ["firstSeen"] = r.FirstSeen,
                ["start"] = TriggerJson(seg.Start), ["checks"] = checks, ["end"] = TriggerJson(seg.End),
                ["spawn"] = seg.HasSpawn ? Vec(seg.SpawnPosition) : null,
                ["splitNames"] = names, ["runs"] = runs.Count,
                ["bestSegments"] = Floats(stats.BestSegments), ["sumOfBest"] = Num(stats.SumOfBest),
                ["board"] = board,
            });
        }

        RouteRow top = routes[0];
        return new JsonObject
        {
            ["id"] = segmentId, ["name"] = top.Name, ["category"] = top.Category, ["community"] = top.Community,
            ["by"] = top.Community ? "" : top.By, ["notes"] = ParseBlock(top.Block).Notes, ["routes"] = outRoutes,
        };
    }

    /// The runners' spots for the plugin's "Website spots" list (Data/SiteSpots):
    /// not the community ones (every runner has those), timed ones only.
    /// `asker` (T-1321): the asking game's runner id; a spot of theirs from
    /// another linked install carries it as its owner, as BoardText's rows do.
    public string SpotsText(string asker = null)
    {
        var list = new List<SiteSpot>();
        var persons = _store.Persons();
        string me = Store.PersonOf(persons, asker);
        foreach (JsonObject s in Spots())
        {
            if (s["community"].GetValue<bool>() || !s["timed"].GetValue<bool>()) continue;
            list.Add(new SiteSpot
            {
                Id = s["id"].GetValue<string>(), Name = s["name"].GetValue<string>(), By = s["by"]?.GetValue<string>() ?? "",
                Owner = s["owner"]?.GetValue<string>() is { } o ? (me != null && Store.PersonOf(persons, o) == me ? asker : o) : "",
                Runs = s["runs"].GetValue<int>(), Best = s["best"] is null ? float.NaN : (float)s["best"].GetValue<double>(),
                Version = SpotVersion(s["id"].GetValue<string>()),
            });
        }
        return SiteSpots.Write(list);
    }

    /// One spot's current route as a .foseg (the segment and its start
    /// state when the site has one), or null.
    /// `state` (a run-spot category's `starthash`, T-0638): the newest route
    /// that names that start state and has it kept here - a run file's
    /// official run makes a route of its own (the category's end) with no
    /// state, which must not hide the one that has it. No `state` (T-0734):
    /// the current route's own start state stands in for it, so a plain read
    /// still carries the save when the current route is such a run's. None
    /// such: the current route, as before.
    public string SpotFoseg(string segmentId, string state = null)
    {
        if (SpotPick(segmentId, state) is not var (seg, route)) return null;
        return new SegmentBundle
        {
            Segment = seg, StartState = _store.StartStateText(segmentId, route),
            Exported = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"), PluginVersion = "website",
        }.Write();
    }

    /// The list's `version` of a spot (I-0330): 16 hex digits over what
    /// SpotFoseg gives with no `state`, the `exported` time left out. Null
    /// for a spot with no route.
    private string SpotVersion(string segmentId)
    {
        if (SpotPick(segmentId, null) is not var (seg, route)) return null;
        string text = new SegmentBundle { Segment = seg, Exported = "", PluginVersion = "website" }.Write();
        return Store.Hash(text + "\n" + _store.StartStateHash(segmentId, route)).Substring(0, 16).ToLowerInvariant();
    }

    /// The route a .foseg is made from, as its segment; null for no spot.
    private (Segment, string)? SpotPick(string segmentId, string state)
    {
        List<RouteRow> routes = Routes(segmentId);
        if (routes.Count == 0) return null;
        routes.Sort((a, b) => Newer(a, b) ? -1 : Newer(b, a) ? 1 : 0);
        RouteRow pick = routes[0];
        if (string.IsNullOrEmpty(state) && !_store.HasStartState(segmentId, pick.Route))
            state = ParseBlock(pick.Block).StartState;
        if (!string.IsNullOrEmpty(state))
        {
            foreach (RouteRow r in routes)
            {
                if (!string.Equals(ParseBlock(r.Block).StartState, state, StringComparison.OrdinalIgnoreCase)) continue;
                if (!_store.HasStartState(segmentId, r.Route)) continue;
                pick = r;
                break;
            }
        }
        Segment seg = ParseBlock(pick.Block);
        seg.Name = pick.Name;
        seg.Category = pick.Category;
        return (seg, pick.Route);
    }

    /// Each runner's best on one route, fastest first, for the plugin's
    /// comparisons (Data/SiteBoard). Runs under review are left out.
    /// `asker` (T-1059): the asking game's runner id. A runner linked on two
    /// installs is one row, under the asker's id when it is theirs, so the
    /// game knows its own.
    public string BoardText(string segmentId, string route, string asker = null)
    {
        var persons = _store.Persons();
        string me = Store.PersonOf(persons, asker);
        Segment seg = ParseBlock(Routes(segmentId).FirstOrDefault(x => x.Route == route)?.Block ?? "");
        int rows = seg.Checkpoints.Count + 1;
        var entries = new List<BoardEntry>();
        foreach (var g in RunsOn(segmentId, route).Where(x => !x.Flagged).GroupBy(x => Store.PersonOf(persons, x.Runner)))
        {
            RunRow best = g.OrderBy(x => x.Duration).First();
            entries.Add(new BoardEntry
            {
                RunId = best.Id, RunnerId = g.Key == me ? asker : g.Key, Duration = best.Duration,
                Name = g.OrderByDescending(x => x.Recorded).First().Name,
                Splits = SplitStats.SplitsOf(best.AsAttempt(), rows),
            });
        }
        entries.Sort((a, b) => a.Duration.CompareTo(b.Duration));
        return SiteBoard.Write(entries);
    }

    /// A runner's best on every spot's current route (all their linked
    /// installs) with its place on the spot's board, for the account page. A
    /// new-game category's spot is left out: Attempts.BestOf has its board.
    /// `spot`: that one alone, whichever it is, for its own page.
    public IEnumerable<BestRun> BestOf(string runnerId, string spot = null)
    {
        var persons = _store.Persons();
        string who = Store.PersonOf(persons, runnerId);
        var theirs = new HashSet<(string, string)>();
        using (var c = _store.Open())
            foreach (string id in persons.Where(p => p.Value == who).Select(p => p.Key).Append(who).Distinct())
            {
                using var cmd = c.CreateCommand();
                cmd.CommandText = "SELECT DISTINCT segment_id, route FROM runs WHERE runner_id = $r AND hidden = 0 AND held = 0";
                cmd.Parameters.AddWithValue("$r", id);
                using var rd = cmd.ExecuteReader();
                while (rd.Read()) theirs.Add((rd.GetString(0), rd.GetString(1)));
            }
        if (theirs.Count == 0) yield break;

        var current = new Dictionary<string, RouteRow>();
        foreach (RouteRow r in Routes(null))
            if (!current.TryGetValue(r.Segment, out RouteRow cur) || Newer(r, cur)) current[r.Segment] = r;
        foreach (RouteRow r in current.Values.Where(x => theirs.Contains((x.Segment, x.Route)) && (spot == null ? !IsNewGame(x.Segment) : x.Segment == spot)).OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ThenBy(x => x.Segment, StringComparer.Ordinal))
        {
            // The board's own order (Spot): each person's best, fastest first.
            var board = RunsOn(r.Segment, r.Route).GroupBy(x => Store.PersonOf(persons, x.Runner))
                .Select(g => (Who: g.Key, Best: g.OrderBy(x => x.Duration).First())).OrderBy(x => x.Best.Duration).ToList();
            int i = board.FindIndex(x => x.Who == who);
            if (i < 0) continue;
            yield return new BestRun("spot", "/spot/" + Uri.EscapeDataString(r.Segment), r.Name, "", (long)Math.Round(board[i].Best.Duration * 1000.0), i + 1, board[i].Best.Flagged);
        }
    }

    /// One runner's runs on one route (all their linked installs), fastest first.
    public JsonArray RunnerRuns(string segmentId, string route, string runnerId)
    {
        var persons = _store.Persons();
        string who = Store.PersonOf(persons, runnerId);
        List<RunRow> runs = RunsOn(segmentId, route).Where(x => Store.PersonOf(persons, x.Runner) == who).OrderBy(x => x.Duration).ToList();
        Segment seg = ParseBlock(Routes(segmentId).FirstOrDefault(x => x.Route == route)?.Block ?? "");
        var list = new JsonArray();
        foreach (RunRow r in runs) list.Add(RunJson(r, seg.Checkpoints.Count + 1, r.Name, 0));
        return list;
    }

    /// One run with its path: [t, x, y, z, speed] per sample, and its
    /// state: the shown channels, or every channel with allChannels.
    public JsonObject Run(long id, bool allChannels = false)
    {
        RunRow r = RunById(id);
        if (r == null) return null;
        byte[] file = _store.RunBytes(r.SegmentId, id);
        bool big = file != null && (RunPack.Is(file) ? RunPack.TextLength(file) : file.Length) > BigRunText;
        if (big) Big.Wait();
        try { return RunJson(r, file, allChannels); }
        finally { if (big) Big.Release(); }
    }

    /// How far out of its attempt a saved run's clock may have started (s): both times are the runner's
    /// clock in whole seconds, and the timer may run a little apart from it.
    private const double SameStart = 10;

    /// What a run's page draws beside its route (T-2327): the markers and the buildings of the run its attempt was
    /// saved as. Nothing carries the attempt's id into the .run, so it is the runner's run with the same
    /// timer to the millisecond whose clock started during the attempt (`recorded` is a run's start); both lists are empty when there is none,
    /// or when it is hidden or held back.
    public JsonObject MarksOf(Attempts.SavedRun of)
    {
        var none = new JsonObject { ["events"] = new JsonArray(), ["buildings"] = new JsonArray() };
        RunRow r = RunOf(of);
        byte[] file = r == null ? null : _store.RunBytes(r.SegmentId, r.Id);
        if (file == null) return none;
        bool big = (RunPack.Is(file) ? RunPack.TextLength(file) : file.Length) > BigRunText;
        if (big) Big.Wait();
        try
        {
            Attempt a = Read(file);
            return new JsonObject { ["events"] = EventsJson(a.Events), ["buildings"] = BuildingsJson(a.Buildings) };
        }
        catch (FormatException) { return none; }
        finally { if (big) Big.Release(); }
    }

    private RunRow RunOf(Attempts.SavedRun of)
    {
        using var c = _store.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT " + RunColumns + @" FROM runs WHERE runner_id = $r AND segment_id IN ($a, $b) AND hidden = 0 AND held = 0
                           AND duration BETWEEN $d - 0.002 AND $d + 0.002";
        cmd.Parameters.AddWithValue("$r", of.Runner);
        cmd.Parameters.AddWithValue("$a", of.Segments[0]);
        cmd.Parameters.AddWithValue("$b", of.Segments[1]);
        cmd.Parameters.AddWithValue("$d", of.TimerMs / 1000.0);
        bool Within(RunRow r) => DateTime.TryParse(r.Recorded, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime at)
            && at >= of.FirstUtc.AddSeconds(-SameStart) && at <= of.LastUtc.AddSeconds(SameStart);
        return ReadRuns(cmd).FirstOrDefault(Within);
    }

    /// The most position samples a page gets (and the last one): 20 minutes of them. Of a longer run it gets every second,
    /// third, ..., and its state as thin; the file has them all.
    public const int MostSamples = 36000;

    private static JsonObject RunJson(RunRow r, byte[] file, bool allChannels)
    {
        Attempt a = null;
        if (file != null)
            try { a = Read(file); }
            catch (FormatException) { }   // no path, as for a run without its file
        int every = a == null ? 1 : (a.Samples.Count + MostSamples - 1) / MostSamples;
        var path = new JsonArray();
        if (a != null)
            for (int i = 0; i < a.Samples.Count; i = i + every < a.Samples.Count || i == a.Samples.Count - 1 ? i + every : a.Samples.Count - 1)
            {
                RunSample s = a.Samples[i];
                if (float.IsFinite(s.T) && Finite(s.P) && float.IsFinite(s.Speed)) path.Add(new JsonArray(R(s.T), R(s.P.x), R(s.P.y), R(s.P.z), R(s.Speed)));
            }
        JsonObject o = RunJson(r, r.Splits.Length + 1, r.Name, 0);
        o["segment"] = r.SegmentId;
        o["route"] = r.Route;
        o["path"] = path;
        o["state"] = StateJson(a, allChannels, every);
        // Item count changes (plugin v0.24.161+): [t, name, count], time order.
        var items = new JsonArray();
        if (a != null)
            foreach (ItemChange c in a.Items)
                items.Add(new JsonArray(R(c.T), c.Name, c.Count));
        o["items"] = items;
        o["events"] = a != null ? EventsJson(a.Events) : new JsonArray();
        o["buildings"] = a != null ? BuildingsJson(a.Buildings) : new JsonArray();
        // Load-removed time (plugin load tracking): the time without the
        // game's loads, and how many; null for runs from before it.
        o["lrt"] = a != null && a.HasLoads ? Num(LoadClock.LrtOf(a)) : null;
        o["loads"] = a != null && a.HasLoads ? JsonValue.Create(a.Loads) : null;
        // The save's plane (plugin v0.24.163+): [x, z, yaw], or null.
        o["plane"] = a != null && a.HasPlane ? new JsonArray(R(a.Plane.x), R(a.Plane.z), R(a.PlaneYaw)) : null;
        return o;
    }

    /// The player's state channels the page shows, in its order: the
    /// `.run` carries every PlayerStats number (~80, most of them internal);
    /// the full set stays in the file download.
    public static readonly string[] ShownChannels =
    {
        "Health", "Stamina", "Energy", "Fullness", "Thirst", "Armor", "ColdArmor",
        "BatteryCharge", "BodyTemp", "Stealth", "Cold", "IsLit",
        // v0.24.160's fixed item channels (runs from that version only; since
        // v0.24.161 items are the run's `items` track).
        "item:Soda", "item:Booze", "item:EnergyMix", "item:Meds", "item:Aloe",
        "item:Stick", "item:Rock", "item:Log", "item:Rope", "item:Cloth",
        "item:Molotov", "item:BombTimed", "item:Dynamite", "item:Flare", "item:Battery",
    };

    /// { channels: [names], samples: [[t, v...]] } - the 5 Hz `v|` lines:
    /// the shown channels the run has (the preset runners read), or all of
    /// them (the page's "Show all", ~80 - fetched only when asked for).
    /// Null when there are none.
    private static JsonObject StateJson(Attempt a, bool all, int every)
    {
        if (a == null || a.States.Count == 0) return null;
        var names = new JsonArray();
        var index = new List<int>();
        foreach (string name in all ? a.Channels : ShownChannels)
        {
            if (all && StatDial.IsOwn(name)) continue;
            int i = a.ChannelIndex(name);
            if (i < 0) continue;
            names.Add(name);
            index.Add(i);
        }
        if (index.Count == 0) return null;
        var samples = new JsonArray();
        for (int n = 0; n < a.States.Count; n += every)
        {
            StateSample s = a.States[n];
            var row = new JsonArray(R(s.T));
            foreach (int i in index) row.Add(s.Values != null && i < s.Values.Length ? Num(s.Values[i]) : null);
            samples.Add(row);
        }
        return new JsonObject { ["channels"] = names, ["samples"] = samples };
    }

    /// The run's file, packed (for the plugin) or as text; null for no such run.
    public byte[] RunFile(long id, bool packed)
    {
        RunRow r = RunById(id);
        byte[] file = r != null ? _store.RunBytes(r.SegmentId, id) : null;
        if (file == null || RunPack.Is(file) == packed) return file;
        bool big = (packed ? file.Length : RunPack.TextLength(file)) > BigRunText;
        if (big) Big.Wait();
        try { return packed ? RunPack.Packed(file) : RunPack.Unpack(file, RunPack.MaxRun); }
        finally { if (big) Big.Release(); }
    }

    // --- rows -----------------------------------------------------------------

    private sealed class RouteRow
    {
        public string Segment, Route, Name, Category, Block, FirstSeen, LastRun, By, Owner, Sent = "";
        public bool Community;
        public int Runs, Runners;
        public float Best = float.NaN;
    }

    private sealed class RunRow
    {
        public long Id;
        public string SegmentId, Route, Runner, Name, Recorded;
        public float Duration;
        public float[] Splits;
        public bool Flagged, ModApi;
        public string Mods = "";

        public Attempt AsAttempt() => new Attempt { Duration = Duration, Splits = Splits, Completed = true };
    }

    /// The current route: a community one, else the one the owner sent last
    /// (T-1321: a run on an older copy must not bring the old zones back),
    /// else the one run most recently.
    private static bool Newer(RouteRow a, RouteRow b)
    {
        if (a.Community != b.Community) return a.Community;
        if (a.Sent != b.Sent) return string.CompareOrdinal(a.Sent, b.Sent) > 0;
        // A route whose runs are all held back, hidden or deleted is not current over one that shows some.
        if ((a.Runs > 0) != (b.Runs > 0)) return a.Runs > 0;
        return string.CompareOrdinal(a.LastRun ?? a.FirstSeen, b.LastRun ?? b.FirstSeen) > 0;
    }

    private List<RouteRow> Routes(string segmentId)
    {
        using var c = _store.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"
SELECT r.segment_id, r.route, r.name, r.category, r.block, r.community, r.first_seen,
       COUNT(x.id),
       COUNT(DISTINCT COALESCE((SELECT 'src:' || l.src_id FROM src_links l JOIN runners p ON p.id = l.runner_id
                                WHERE l.runner_id = x.runner_id AND p.banned = 0), x.runner_id)), MIN(x.duration), MAX(x.uploaded),
       COALESCE((SELECT o.runner_name FROM runs o WHERE o.runner_id = r.owner AND o.held = 0 ORDER BY o.id DESC LIMIT 1),
                (SELECT n.name FROM runners n WHERE n.id = r.owner), ''), r.owner, r.sent
FROM routes r LEFT JOIN runs x ON x.segment_id = r.segment_id AND x.route = r.route AND x.hidden = 0 AND x.held = 0
" + (segmentId != null ? "WHERE r.segment_id = $s " : "") + "GROUP BY r.segment_id, r.route";
        if (segmentId != null) cmd.Parameters.AddWithValue("$s", segmentId);
        var list = new List<RouteRow>();
        using var rd = cmd.ExecuteReader();
        while (rd.Read())
            list.Add(new RouteRow
            {
                Segment = rd.GetString(0), Route = rd.GetString(1), Name = rd.GetString(2), Category = rd.GetString(3),
                Block = rd.GetString(4), Community = rd.GetInt64(5) == 1, FirstSeen = rd.GetString(6),
                Runs = rd.GetInt32(7), Runners = rd.GetInt32(8),
                Best = rd.IsDBNull(9) ? float.NaN : (float)rd.GetDouble(9),
                LastRun = rd.IsDBNull(10) ? null : rd.GetString(10),
                By = rd.GetString(11), Owner = rd.IsDBNull(12) ? "" : rd.GetString(12), Sent = rd.GetString(13),
            });
        return list;
    }

    private const string RunColumns = "id, segment_id, route, runner_id, runner_name, duration, splits, recorded, flagged, modapi, mods";

    private List<RunRow> RunsOn(string segmentId, string route)
    {
        using var c = _store.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT " + RunColumns + " FROM runs WHERE segment_id = $s AND route = $r AND hidden = 0 AND held = 0 ORDER BY duration";
        cmd.Parameters.AddWithValue("$s", segmentId);
        cmd.Parameters.AddWithValue("$r", route);
        return ReadRuns(cmd);
    }

    private RunRow RunById(long id)
    {
        using var c = _store.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT " + RunColumns + " FROM runs WHERE id = $id AND hidden = 0 AND held = 0";
        cmd.Parameters.AddWithValue("$id", id);
        return ReadRuns(cmd).FirstOrDefault();
    }

    private static List<RunRow> ReadRuns(SqliteCommand cmd)
    {
        var list = new List<RunRow>();
        using var rd = cmd.ExecuteReader();
        while (rd.Read())
            list.Add(new RunRow
            {
                Id = rd.GetInt64(0), SegmentId = rd.GetString(1), Route = rd.GetString(2), Runner = rd.GetString(3),
                Name = rd.GetString(4), Duration = (float)rd.GetDouble(5), Splits = Json.ParseFloats(rd.GetString(6)),
                Recorded = rd.GetString(7), Flagged = rd.GetInt64(8) == 1, ModApi = rd.GetInt64(9) == 1, Mods = rd.GetString(10),
            });
        return list;
    }

    // --- JSON -------------------------------------------------------------------

    private static JsonObject RunJson(RunRow r, int rows, string name, int attempts)
    {
        var o = new JsonObject
        {
            ["id"] = r.Id, ["runner"] = r.Runner, ["name"] = name, ["duration"] = Num(r.Duration),
            ["splits"] = Floats(SplitStats.SplitsOf(r.AsAttempt(), rows)), ["recorded"] = r.Recorded,
        };
        if (attempts > 0) o["attempts"] = attempts;
        if (r.Flagged) o["flagged"] = true;
        if (r.ModApi) o["modApi"] = true;
        string mods = ExternalMods.Shown(r.Mods);
        if (mods.Length > 0) o["mods"] = mods;
        return o;
    }

    private static JsonObject TriggerJson(Trigger t)
    {
        var o = new JsonObject { ["text"] = TriggerParser.Write(t) };
        switch (t.Kind)
        {
            case TriggerKind.Zone:
                o["kind"] = t.Shape == ZoneShape.Box ? "box" : t.Shape == ZoneShape.Polygon ? "poly" : "zone";
                o["at"] = Vec(t.Position);
                if (t.Shape == ZoneShape.Box) { o["size"] = Vec(t.Extents); o["yaw"] = R(t.Yaw); }
                else if (t.Shape == ZoneShape.Polygon)
                {
                    // [[x, z], ...] around the outline; "half" the half height
                    // around at[1], as a box's size[1].
                    var pts = new JsonArray();
                    foreach (Vector2 p in t.Points ?? new Vector2[0]) pts.Add(new JsonArray(R(p.x), R(p.y)));
                    o["points"] = pts;
                    o["half"] = R(t.Extents.y);
                }
                else o["radius"] = R(t.Radius);
                break;
            case TriggerKind.Item: o["kind"] = "item"; break;
            case TriggerKind.Event: o["kind"] = "event"; break;
            case TriggerKind.Manual: o["kind"] = "manual"; break;
            default: o["kind"] = "none"; break;
        }
        return o;
    }

    private static JsonArray Vec(Vector3 v) => new(R(v.x), R(v.y), R(v.z));

    /// What the runner did (plugin replays), for the maps: [t, kind, label, x, y, z,
    /// group], time order; the label in the run audit's words and the
    /// group its colour (Data/RunAudit).
    private static JsonArray EventsJson(IList<RunEvent> list)
    {
        var events = new JsonArray();
        foreach (RunEvent e in list)
            events.Add(new JsonArray(R(e.T), e.Kind, Clip(RunAudit.Line(e.Kind, e.Detail), 80),
                                     R(e.P.x), R(e.P.y), R(e.P.z), RunAudit.Group(e.Kind)));
        return events;
    }

    /// Structures placed / finished, for the spot's and the run's pages' maps:
    /// [t, state, kind, x, y, z, yaw, sx, sy, sz, cx, cy, cz, rx, rz, until].
    /// yaw / rx / rz: Unity's Euler angles (degrees); s: the box's size and
    /// c its centre in the structure's own frame; until: when a placed
    /// blueprint stops showing (ReplayMarks.Until, as the in-game replay) - or
    /// null (finished ones, blueprints never finished).
    public static JsonArray BuildingsJson(IList<RunBuilding> list)
    {
        var buildings = new JsonArray();
        float[] ends = ReplayMarks.Until(list);
        for (int i = 0; i < list.Count; i++)
        {
            RunBuilding b = list[i];
            BuildingBox.Cover(ref b);
            JsonNode until = float.IsPositiveInfinity(ends[i]) ? null : R(ends[i]);
            buildings.Add(new JsonArray(R(b.T), b.State, RunAudit.Say(RunAudit.Built, b.Kind), R(b.P.x), R(b.P.y), R(b.P.z), R(b.Euler.y),
                                        R(b.Size.x), R(b.Size.y), R(b.Size.z), R(b.Center.x), R(b.Center.y), R(b.Center.z),
                                        R(b.Euler.x), R(b.Euler.z), until));
        }
        return buildings;
    }

    private static JsonArray Floats(float[] f)
    {
        var a = new JsonArray();
        foreach (float x in f) a.Add(Num(x));
        return a;
    }

    /// NaN (unknown) as null.
    private static JsonNode Num(float f) => float.IsNaN(f) || float.IsInfinity(f) ? null : JsonValue.Create(Math.Round((double)f, 3));

    /// A number for the pages; null for NaN / infinity, which JSON cannot hold:
    /// one in a stored run or zone made its whole page a 500 (I-0590).
    private static JsonNode R(float f) => Num(f);

    private static bool Finite(Vector3 v) => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);

    private const string NotPlaced = "a zone or the spawn has a position or size that is not a number";

    /// Every zone and the spawn are real places.
    private static bool Placed(Segment seg)
    {
        bool Real(Trigger t) => Finite(t.Position) && Finite(t.Extents) && float.IsFinite(t.Radius) && float.IsFinite(t.Yaw) &&
                                (t.Points ?? new Vector2[0]).All(p => float.IsFinite(p.x) && float.IsFinite(p.y));
        return Real(seg.Start) && Real(seg.End) && seg.Checkpoints.All(Real) && (!seg.HasSpawn || Finite(seg.SpawnPosition));
    }

    public static Segment ParseBlock(string block)
    {
        List<Segment> found = SegmentFormat.ParseAll(block.Replace("\r\n", "\n").Split('\n'), null);
        return found.Count > 0 ? found[0] : new Segment();
    }

    private static string BlockOf(Segment s)
    {
        var sb = new StringBuilder();
        SegmentFormat.WriteSegment(sb, s, "\n");
        return sb.ToString();
    }

    private static string Clip(string s, int n)
    {
        s = (s ?? "").Trim();
        return s.Length > n ? s.Substring(0, n) : s;
    }
}

/// One line of the account page's BEST RUNS: Kind "run" (a category's board)
/// or "spot"; Href the page it opens.
public sealed record BestRun(string Kind, string Href, string Name, string Difficulty, long Ms, int Place, bool Flagged);

public static class Json
{
    public static string Floats(float[] f)
    {
        var sb = new StringBuilder("[");
        for (int i = 0; i < (f?.Length ?? 0); i++)
        {
            if (i > 0) sb.Append(',');
            sb.Append(f[i].ToString("R", CultureInfo.InvariantCulture));
        }
        return sb.Append(']').ToString();
    }

    public static float[] ParseFloats(string s)
    {
        s = s.Trim().TrimStart('[').TrimEnd(']');
        if (s.Length == 0) return new float[0];
        string[] p = s.Split(',');
        var f = new float[p.Length];
        for (int i = 0; i < p.Length; i++) f[i] = float.Parse(p[i], CultureInfo.InvariantCulture);
        return f;
    }
}
