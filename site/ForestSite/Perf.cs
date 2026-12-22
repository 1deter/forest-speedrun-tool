using System.Globalization;
using ForestOverlay.Data;
using Microsoft.Data.Sqlite;

namespace ForestSite;

// ------------------------------------------------------------------
// Runner performance sampling (T-0953): the summary a run (.run text) or a
// run mode attempt (log's [perf] section) carries, parsed by the plugin's
// own Data/PerfSummary, kept in rows (one summary per run / attempt, child
// rows for areas, splits, hitches, loads) and read back across runners by
// the admin page. Read-only data: nothing here changes a run, a verdict or
// a board. A summary that does not parse is skipped; it never fails an upload.
// ------------------------------------------------------------------
public sealed class PerfData
{
    private readonly Store _store;

    /// Where a skipped summary is logged (Program sets it once the app is built).
    public ILogger Log { get; set; }

    public PerfData(Store store)
    {
        _store = store;
        using var c = store.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS perf_summaries (
  id INTEGER PRIMARY KEY AUTOINCREMENT, kind TEXT NOT NULL, ref TEXT NOT NULL, runner_id TEXT NOT NULL,
  plugin TEXT NOT NULL DEFAULT '', uploaded TEXT NOT NULL, ratio REAL, min_ms REAL,
  cpu TEXT NOT NULL DEFAULT '', threads INTEGER, ram_mb INTEGER, gpu TEXT NOT NULL DEFAULT '', vram_mb INTEGER,
  gfx TEXT NOT NULL DEFAULT '', width INTEGER, height INTEGER, fullscreen INTEGER, vsync INTEGER, fps_cap INTEGER,
  quality TEXT NOT NULL DEFAULT '', settings TEXT NOT NULL DEFAULT '',
  gc_count INTEGER, gc_pause_ms REAL, heap_start_kb INTEGER, heap_end_kb INTEGER, lost INTEGER NOT NULL DEFAULT 0);
CREATE UNIQUE INDEX IF NOT EXISTS perf_summaries_ref ON perf_summaries (kind, ref);
CREATE INDEX IF NOT EXISTS perf_summaries_runner ON perf_summaries (runner_id);
CREATE TABLE IF NOT EXISTS perf_areas (
  summary_id INTEGER NOT NULL, area TEXT NOT NULL, frames INTEGER, ms_total REAL, p50 REAL, p99 REAL, worst REAL,
  hitches INTEGER, hist TEXT);
CREATE INDEX IF NOT EXISTS perf_areas_summary ON perf_areas (summary_id);
CREATE TABLE IF NOT EXISTS perf_splits (
  summary_id INTEGER NOT NULL, split TEXT NOT NULL, frames INTEGER, ms_total REAL, p50 REAL, p99 REAL, worst REAL, hitches INTEGER);
CREATE INDEX IF NOT EXISTS perf_splits_summary ON perf_splits (summary_id);
CREATE TABLE IF NOT EXISTS perf_hitches (
  summary_id INTEGER NOT NULL, run_ms INTEGER, length_ms REAL, median_ms REAL, area TEXT NOT NULL,
  x REAL, y REAL, z REAL, cause TEXT NOT NULL DEFAULT '');
CREATE INDEX IF NOT EXISTS perf_hitches_summary ON perf_hitches (summary_id);
CREATE TABLE IF NOT EXISTS perf_bursts (
  summary_id INTEGER NOT NULL, start_ms INTEGER, span_ms REAL, count INTEGER, total_ms REAL, worst_ms REAL, area TEXT NOT NULL,
  x REAL, y REAL, z REAL, cause TEXT NOT NULL DEFAULT '');
CREATE INDEX IF NOT EXISTS perf_bursts_summary ON perf_bursts (summary_id);
CREATE TABLE IF NOT EXISTS perf_loads (
  summary_id INTEGER NOT NULL, kind TEXT NOT NULL, run_ms INTEGER, length_ms REAL);
CREATE INDEX IF NOT EXISTS perf_loads_summary ON perf_loads (summary_id);
CREATE TABLE IF NOT EXISTS perf_phases (
  summary_id INTEGER NOT NULL, scope TEXT NOT NULL, name TEXT NOT NULL, frames INTEGER, step_frames INTEGER,
  wait_ms REAL, physics_ms REAL, scripts_ms REAL, render_ms REAL);
CREATE INDEX IF NOT EXISTS perf_phases_summary ON perf_phases (summary_id);";
        cmd.ExecuteNonQuery();
        // Hitches past the plugin's burst cap, only tallied (perf.overflow): never ranked by span.
        if (!Store.HasColumn(c, "perf_summaries", "overflow_count"))
        {
            using var alter = c.CreateCommand();
            alter.CommandText = "ALTER TABLE perf_summaries ADD COLUMN overflow_count INTEGER NOT NULL DEFAULT 0; ALTER TABLE perf_summaries ADD COLUMN overflow_total_ms REAL NOT NULL DEFAULT 0; ALTER TABLE perf_summaries ADD COLUMN overflow_worst_ms REAL NOT NULL DEFAULT 0;";
            alter.ExecuteNonQuery();
        }
        // The biggest part of a hitch's frame (T-0967): wait / physics / scripts / render, '' = not known.
        foreach (string t in new[] { "perf_hitches", "perf_bursts" })
            if (!Store.HasColumn(c, t, "phase"))
            {
                using var alter = c.CreateCommand();
                alter.CommandText = "ALTER TABLE " + t + " ADD COLUMN phase TEXT NOT NULL DEFAULT ''";
                alter.ExecuteNonQuery();
            }
    }

    /// The biggest share of the main thread's time as a plain label, "" when there is none.
    /// Physics and scripts are the CPU side; the wait at present (the GPU or the render thread behind)
    /// and the render submission are the graphics side. Unity 5.6 cannot time the GPU, so it is inferred.
    public static string Label(double wait, double physics, double scripts, double render)
    {
        double best = Math.Max(Math.Max(wait, physics), Math.Max(scripts, render));
        if (!(best > 0)) return "";
        if (best == scripts) return "CPU: scripts";
        if (best == physics) return "CPU: physics";
        if (best == render) return "Graphics: rendering";
        return "Graphics: GPU wait";
    }

    /// Cell size (m) the admin page groups hitch positions by.
    public const float CellMetres = 50f;

    /// Hitches closer than this (ms, from the end of one - run ms + length - to the
    /// start of the next) are one burst: a stream of small hitches is one stutter
    /// the runner lives through, not many (author 2026-12-19). A single hitch is a burst of 1.
    public const double BurstGapMs = 1000;

    /// One kept hitch, placed in its 50 m cell.
    public readonly record struct HitchPt(double RunMs, double Len, string Area, int Cx, int Cz, string Cause, string Phase = "");

    /// Hitches that follow each other: its start, span (first start to last end), the count,
    /// their total ms, the worst frame, and the area / cell / causes it touched.
    public sealed class Burst
    {
        public double StartMs, SpanMs, TotalMs, WorstMs;
        public int Count, Cx, Cz;
        public string Area = "", Phase = "";   // Phase: of the worst hitch's frame
        public readonly SortedSet<string> Causes = new(StringComparer.Ordinal);
    }

    /// The plugin's aggregate (`perf.burst`, the hitches past its row cap, already grouped by the same
    /// rule) as a burst of its own: it is not merged with a row-built burst next to it (the first
    /// aggregate may follow on from the last row's burst; counted twice as bursts at worst).
    public static Burst FromAggregate(double start, double span, int count, double total, double worst, string area, double x, double z, string cause, string phase = "")
    {
        var b = new Burst { StartMs = start, SpanMs = span, Count = count, TotalMs = total, WorstMs = worst, Area = area, Phase = phase ?? "",
                            Cx = (int)Math.Floor(x / CellMetres), Cz = (int)Math.Floor(z / CellMetres) };
        b.Causes.Add(cause.Length == 0 ? "(none seen)" : cause);
        return b;
    }

    /// Biggest first: how long the burst lasts, then the hitch time in it.
    public static IEnumerable<T> BySpan<T>(IEnumerable<T> rows, Func<T, double> span, Func<T, double> total, Func<T, string> key) =>
        rows.OrderByDescending(span).ThenByDescending(total).ThenBy(key, StringComparer.Ordinal);

    /// One summary's hitches (any order) grouped into bursts by `BurstGapMs`. The place
    /// is the first hitch's; the causes are the union.
    public static List<Burst> Bursts(IEnumerable<HitchPt> hitches)
    {
        var res = new List<Burst>();
        Burst cur = null;
        double end = 0;
        foreach (var h in hitches.OrderBy(x => x.RunMs))
        {
            if (cur == null || h.RunMs - end >= BurstGapMs)
            {
                cur = new Burst { StartMs = h.RunMs, Area = h.Area, Cx = h.Cx, Cz = h.Cz };
                res.Add(cur);
                end = h.RunMs;
            }
            cur.Count++;
            cur.TotalMs += h.Len;
            if (h.Len > cur.WorstMs) { cur.WorstMs = h.Len; cur.Phase = h.Phase ?? ""; }
            cur.Causes.Add(h.Cause.Length == 0 ? "(none seen)" : h.Cause);
            end = Math.Max(end, h.RunMs + h.Len);
            cur.SpanMs = end - cur.StartMs;
        }
        return res;
    }

    // --- ingest ---------------------------------------------------------------

    /// Keeps a summary for a run (kind "run", ref = the run id) or an attempt
    /// (kind "attempt", ref = the attempt id). `text` is the .run text or the
    /// log's perf section; null / without a header = nothing to keep. Never
    /// throws: a bad section is logged by the caller's warning and skipped.
    public bool Ingest(string kind, string reference, string runner, string plugin, string text) =>
        Ingest(kind, reference, runner, plugin, string.IsNullOrEmpty(text) || !PerfSummary.Has(text) ? null : TryParse(text));

    /// The same from an already parsed summary (a run's Attempt.Perf).
    public bool Ingest(string kind, string reference, string runner, string plugin, PerfSummary s)
    {
        if (s == null) return false;
        try
        {
            using var c = _store.Open();
            using var tx = c.BeginTransaction();
            long id;
            using (var cmd = c.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = @"
INSERT INTO perf_summaries (kind, ref, runner_id, plugin, uploaded, ratio, min_ms, cpu, threads, ram_mb, gpu, vram_mb, gfx,
  width, height, fullscreen, vsync, fps_cap, quality, settings, gc_count, gc_pause_ms, heap_start_kb, heap_end_kb, lost, overflow_count, overflow_total_ms, overflow_worst_ms)
VALUES ($k, $ref, $r, $pl, $now, $ratio, $min, $cpu, $th, $ram, $gpu, $vram, $gfx, $w, $h, $fs, $vs, $cap, $q, $set, $gcn, $gcp, $hs, $he, $lost, $oc, $ot, $ow)
ON CONFLICT DO NOTHING RETURNING id";
                void P(string n, object v) => cmd.Parameters.AddWithValue(n, v ?? DBNull.Value);
                P("$k", kind); P("$ref", reference); P("$r", runner); P("$pl", Clip(plugin, 40));
                P("$now", DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture));
                P("$ratio", (double)s.HitchRatio); P("$min", (double)s.HitchMinMs);
                P("$cpu", Clip(s.Cpu, 120)); P("$th", s.Threads); P("$ram", s.RamMb); P("$gpu", Clip(s.Gpu, 120)); P("$vram", s.VramMb);
                P("$gfx", Clip(s.GfxApi, 80)); P("$w", s.Width); P("$h", s.Height); P("$fs", s.Fullscreen ? 1 : 0);
                P("$vs", s.Vsync); P("$cap", s.FpsCap); P("$q", Clip(s.Quality, 80));
                P("$set", Clip(string.Join("|", s.Settings.Select(kv => kv.Key + "=" + kv.Value)), 2000));
                P("$gcn", s.HasGc ? s.GcCount : null); P("$gcp", s.HasGc ? s.GcPauseMs : null);
                P("$hs", s.HasGc ? s.HeapStartKb : null); P("$he", s.HasGc ? s.HeapEndKb : null); P("$lost", s.Lost);
                P("$oc", s.OverflowCount); P("$ot", (double)s.OverflowTotalMs); P("$ow", (double)s.OverflowWorstMs);
                object got = cmd.ExecuteScalar();
                if (got == null) return false;   // already kept
                id = (long)got;
            }
            Many(c, tx, id, "INSERT INTO perf_areas (summary_id, area, frames, ms_total, p50, p99, worst, hitches, hist) VALUES ($i,$a,$f,$t,$p5,$p9,$w,$o,$h)",
                s.Areas.Take(64), (cmd, a) =>
                {
                    cmd.Parameters.AddWithValue("$a", Clip(a.Name, 40)); cmd.Parameters.AddWithValue("$f", a.Frames);
                    cmd.Parameters.AddWithValue("$t", a.TotalMs); cmd.Parameters.AddWithValue("$p5", (double)a.P50);
                    cmd.Parameters.AddWithValue("$p9", (double)a.P99); cmd.Parameters.AddWithValue("$w", (double)a.Worst);
                    cmd.Parameters.AddWithValue("$o", a.Over);
                    cmd.Parameters.AddWithValue("$h", a.Hist == null ? DBNull.Value : PerfSummary.HistText(a.Hist));
                });
            Many(c, tx, id, "INSERT INTO perf_splits (summary_id, split, frames, ms_total, p50, p99, worst, hitches) VALUES ($i,$a,$f,$t,$p5,$p9,$w,$o)",
                s.Splits.Take(200), (cmd, a) =>
                {
                    cmd.Parameters.AddWithValue("$a", Clip(a.Name, 60)); cmd.Parameters.AddWithValue("$f", a.Frames);
                    cmd.Parameters.AddWithValue("$t", a.TotalMs); cmd.Parameters.AddWithValue("$p5", (double)a.P50);
                    cmd.Parameters.AddWithValue("$p9", (double)a.P99); cmd.Parameters.AddWithValue("$w", (double)a.Worst);
                    cmd.Parameters.AddWithValue("$o", a.Over);
                });
            Many(c, tx, id, "INSERT INTO perf_phases (summary_id, scope, name, frames, step_frames, wait_ms, physics_ms, scripts_ms, render_ms) VALUES ($i,$s,$n,$f,$t,$w,$p,$c,$r)",
                s.AreaPhases.Take(64).Select(p => ("area", p)).Concat(s.SplitPhases.Take(200).Select(p => ("split", p))), (cmd, sp) =>
                {
                    var p = sp.Item2;
                    cmd.Parameters.AddWithValue("$s", sp.Item1); cmd.Parameters.AddWithValue("$n", Clip(p.Name, 60));
                    cmd.Parameters.AddWithValue("$f", p.Frames); cmd.Parameters.AddWithValue("$t", p.StepFrames);
                    cmd.Parameters.AddWithValue("$w", p.WaitMs); cmd.Parameters.AddWithValue("$p", p.PhysicsMs);
                    cmd.Parameters.AddWithValue("$c", p.ScriptsMs); cmd.Parameters.AddWithValue("$r", p.RenderMs);
                });
            Many(c, tx, id, "INSERT INTO perf_hitches (summary_id, run_ms, length_ms, median_ms, area, x, y, z, cause, phase) VALUES ($i,$r,$l,$m,$a,$x,$y,$z,$c,$ph)",
                s.Hitches.Take(PerfSummary.HitchCap), (cmd, h) =>
                {
                    cmd.Parameters.AddWithValue("$r", h.RunMs); cmd.Parameters.AddWithValue("$l", (double)h.LengthMs);
                    cmd.Parameters.AddWithValue("$m", (double)h.MedianMs); cmd.Parameters.AddWithValue("$a", Clip(h.Area, 40));
                    cmd.Parameters.AddWithValue("$x", (double)h.X); cmd.Parameters.AddWithValue("$y", (double)h.Y);
                    cmd.Parameters.AddWithValue("$z", (double)h.Z); cmd.Parameters.AddWithValue("$c", Clip(h.Cause, 80));
                    cmd.Parameters.AddWithValue("$ph", Clip(h.Phase, 12));
                });
            Many(c, tx, id, "INSERT INTO perf_bursts (summary_id, start_ms, span_ms, count, total_ms, worst_ms, area, x, y, z, cause, phase) VALUES ($i,$s,$p,$n,$t,$w,$a,$x,$y,$z,$c,$ph)",
                s.Bursts.Take(1000), (cmd, b) =>
                {
                    cmd.Parameters.AddWithValue("$s", b.StartMs); cmd.Parameters.AddWithValue("$p", (double)b.SpanMs);
                    cmd.Parameters.AddWithValue("$n", b.Count); cmd.Parameters.AddWithValue("$t", (double)b.TotalMs);
                    cmd.Parameters.AddWithValue("$w", (double)b.WorstMs); cmd.Parameters.AddWithValue("$a", Clip(b.Area, 40));
                    cmd.Parameters.AddWithValue("$x", (double)b.X); cmd.Parameters.AddWithValue("$y", (double)b.Y);
                    cmd.Parameters.AddWithValue("$z", (double)b.Z); cmd.Parameters.AddWithValue("$c", Clip(b.Cause, 80));
                    cmd.Parameters.AddWithValue("$ph", Clip(b.Phase, 12));
                });
            Many(c, tx, id, "INSERT INTO perf_loads (summary_id, kind, run_ms, length_ms) VALUES ($i,$k,$r,$l)",
                s.Loads.Take(200), (cmd, l) =>
                {
                    cmd.Parameters.AddWithValue("$k", Clip(l.Kind, 30)); cmd.Parameters.AddWithValue("$r", l.RunMs);
                    cmd.Parameters.AddWithValue("$l", (double)l.LengthMs);
                });
            tx.Commit();
            return true;
        }
        catch (Exception ex)
        {
            Log?.LogWarning("performance summary of {k} {r} not kept: {m}", kind, reference, ex.Message);
            return false;
        }
    }

    private PerfSummary TryParse(string text)
    {
        try { return PerfSummary.Parse(text); }
        catch (Exception ex) { Log?.LogWarning("performance summary does not read: {m}", ex.Message); return null; }
    }

    private static void Many<T>(SqliteConnection c, SqliteTransaction tx, long id, string sql, IEnumerable<T> rows, Action<SqliteCommand, T> bind)
    {
        using var cmd = c.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        foreach (T row in rows)
        {
            cmd.Parameters.Clear();
            cmd.Parameters.AddWithValue("$i", id);
            bind(cmd, row);
            cmd.ExecuteNonQuery();
        }
    }

    private static string Clip(string s, int n) => s == null ? "" : s.Length <= n ? s : s.Substring(0, n);

    // --- deletes --------------------------------------------------------------

    /// A run's or an attempt's summary and its rows.
    public void Delete(string kind, string reference) =>
        Remove("kind = $k AND ref = $ref", ("$k", kind), ("$ref", reference));

    /// Every summary of a runner (their "delete my data").
    public void DeleteRunner(string runner) => Remove("runner_id = $r", ("$r", runner));

    /// The summaries of runs by id (a spot's delete).
    public void DeleteRuns(IEnumerable<long> ids)
    {
        foreach (long id in ids) Delete("run", id.ToString(CultureInfo.InvariantCulture));
    }

    private void Remove(string where, params (string, object)[] args)
    {
        string ids = "(SELECT id FROM perf_summaries WHERE " + where + ")";
        foreach (string t in new[] { "perf_areas", "perf_splits", "perf_hitches", "perf_bursts", "perf_loads", "perf_phases" })
            _store.Update("DELETE FROM " + t + " WHERE summary_id IN " + ids, args);
        _store.Update("DELETE FROM perf_summaries WHERE " + where, args);
    }

    /// A runner id changed (Store.Rename): the summaries follow it.
    public void Rename(string oldId, string newId) =>
        _store.Update("UPDATE perf_summaries SET runner_id = $n WHERE runner_id = $o", ("$o", oldId), ("$n", newId));

    /// The summary a run or attempt has, as the runner's own page shows it; null when none.
    public object Own(string kind, string reference)
    {
        using var c = _store.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"SELECT s.id, s.cpu, s.gpu, s.threads, s.ram_mb, s.gc_count, s.gc_pause_ms, s.lost, s.ratio, s.min_ms, s.overflow_count
                            FROM perf_summaries s WHERE s.kind = $k AND s.ref = $ref";
        cmd.Parameters.AddWithValue("$k", kind);
        cmd.Parameters.AddWithValue("$ref", reference);
        long id; string cpu, gpu; long threads, ram; long? gcn; double? gcp; long lost, overflow; double ratio, min;
        using (var r = cmd.ExecuteReader())
        {
            if (!r.Read()) return null;
            id = r.GetInt64(0); cpu = r.GetString(1); gpu = r.GetString(2); threads = r.GetInt64(3); ram = r.GetInt64(4);
            gcn = r.IsDBNull(5) ? null : r.GetInt64(5); gcp = r.IsDBNull(6) ? null : r.GetDouble(6); lost = r.GetInt64(7);
            ratio = r.GetDouble(8); min = r.GetDouble(9); overflow = r.GetInt64(10);
        }
        var areas = new List<object>();
        using (var a = c.CreateCommand())
        {
            a.CommandText = "SELECT area, frames, ms_total, p99, worst, hitches FROM perf_areas WHERE summary_id = $i";
            a.Parameters.AddWithValue("$i", id);
            using var r = a.ExecuteReader();
            while (r.Read())
                areas.Add(new { area = r.GetString(0), frames = r.GetInt64(1), fps = Fps(r.GetInt64(1), r.GetDouble(2)),
                                p99 = r.GetDouble(3), worst = r.GetDouble(4), hitches = r.GetInt64(5) });
        }
        long hitches = Convert.ToInt64(_store.Scalar("SELECT COUNT(*) FROM perf_hitches WHERE summary_id = $i", ("$i", id))) + lost + overflow
            + Convert.ToInt64(_store.Scalar("SELECT COALESCE(SUM(count), 0) FROM perf_bursts WHERE summary_id = $i", ("$i", id)));
        double worstHitch = Math.Max(Convert.ToDouble(_store.Scalar("SELECT COALESCE(MAX(length_ms), 0) FROM perf_hitches WHERE summary_id = $i", ("$i", id))),
                                     Convert.ToDouble(_store.Scalar("SELECT COALESCE(MAX(worst_ms), 0) FROM perf_bursts WHERE summary_id = $i", ("$i", id))));
        return new { cpu, gpu, threads, ramMb = ram, areas, hitches, worstHitchMs = worstHitch, gcCount = gcn, gcPauseMs = gcp,
                     hitchRatio = ratio, hitchMinMs = min };
    }

    private static double Fps(long frames, double ms) => ms > 0 ? Math.Round(frames * 1000.0 / ms, 1) : 0;

    // --- the admin page's numbers -----------------------------------------------

    private sealed class Sum { public long Id; public string Runner = "", Plugin = "", Cpu = "", Gpu = ""; public bool Capped; }

    /// Everything across runners and machines (a plugin version filter, "" = all).
    public object Aggregate(string plugin)
    {
        plugin ??= "";
        using var c = _store.Open();
        var sums = new Dictionary<long, Sum>();
        var versions = new SortedSet<string>(StringComparer.Ordinal);
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = "SELECT id, runner_id, plugin, cpu, gpu, vsync, fps_cap FROM perf_summaries";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                string pl = r.GetString(2);
                versions.Add(pl);
                if (plugin.Length > 0 && pl != plugin) continue;
                sums[r.GetInt64(0)] = new Sum { Id = r.GetInt64(0), Runner = r.GetString(1), Plugin = pl, Cpu = r.GetString(3), Gpu = r.GetString(4),
                    // vsync or an fps cap: the present wait is mostly idle time to the cap, not the GPU
                    Capped = (!r.IsDBNull(5) && r.GetInt64(5) > 0) || (!r.IsDBNull(6) && r.GetInt64(6) > 0) };
            }
        }

        // hitches past the plugin's burst cap: one tally, never placed or ranked
        long ovCount = 0, ovSummaries = 0; double ovTotal = 0, ovWorst = 0;
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = "SELECT id, overflow_count, overflow_total_ms, overflow_worst_ms FROM perf_summaries WHERE overflow_count > 0";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                if (!sums.ContainsKey(r.GetInt64(0))) continue;
                ovSummaries++; ovCount += r.GetInt64(1); ovTotal += r.GetDouble(2); ovWorst = Math.Max(ovWorst, r.GetDouble(3));
            }
        }

        // hitches: by cause and by place
        var byCause = new Dictionary<string, Group>();
        var byPlace = new Dictionary<string, Group>();
        var points = new Dictionary<long, List<HitchPt>>();
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = "SELECT summary_id, length_ms, area, x, z, cause, run_ms, phase FROM perf_hitches";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                if (!sums.TryGetValue(r.GetInt64(0), out var s)) continue;
                double len = r.GetDouble(1);
                string cause = r.GetString(5);
                string phase = r.GetString(7);
                Add(byCause, cause.Length == 0 ? "(none seen)" : cause, s.Runner, len, null, phase);
                int cx = (int)Math.Floor(r.GetDouble(3) / CellMetres), cz = (int)Math.Floor(r.GetDouble(4) / CellMetres);
                string area = r.GetString(2);
                Add(byPlace, area + "|" + cx + "|" + cz, s.Runner, len, new { area, x = (int)((cx + 0.5) * CellMetres), z = (int)((cz + 0.5) * CellMetres) }, phase);
                if (!points.TryGetValue(s.Id, out var list)) points[s.Id] = list = new List<HitchPt>();
                list.Add(new HitchPt(r.GetDouble(6), len, area, cx, cz, cause, phase));
            }
        }

        // the plugin's aggregates (hitches past its row cap), each a burst of its own
        var aggregates = new Dictionary<long, List<Burst>>();
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = "SELECT summary_id, start_ms, span_ms, count, total_ms, worst_ms, area, x, z, cause, phase FROM perf_bursts";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                if (!sums.TryGetValue(r.GetInt64(0), out var s)) continue;
                if (!aggregates.TryGetValue(s.Id, out var list)) aggregates[s.Id] = list = new List<Burst>();
                list.Add(FromAggregate(r.GetInt64(1), r.GetDouble(2), (int)r.GetInt64(3), r.GetDouble(4), r.GetDouble(5), r.GetString(6),
                                       r.GetDouble(7), r.GetDouble(8), r.GetString(9), r.GetString(10)));
            }
        }

        // bursts: per place (the first hitch's cell) and per cause (a burst counts under each of its causes)
        var burstPlace = new Dictionary<string, BGroup>();
        var burstCause = new Dictionary<string, BGroup>();
        foreach (var id in points.Keys.Union(aggregates.Keys))
        {
            string runner = sums[id].Runner;
            var all = points.TryGetValue(id, out var pts) ? Bursts(pts) : new List<Burst>();
            if (aggregates.TryGetValue(id, out var agg)) all.AddRange(agg);
            foreach (var b in all)
            {
                string pk = b.Area + "|" + b.Cx + "|" + b.Cz;
                if (!burstPlace.TryGetValue(pk, out var pg))
                    burstPlace[pk] = pg = new BGroup { Extra = new { area = b.Area, x = (int)((b.Cx + 0.5) * CellMetres), z = (int)((b.Cz + 0.5) * CellMetres) } };
                pg.Add(runner, b);
                foreach (string cause in b.Causes)
                {
                    if (!burstCause.TryGetValue(cause, out var cg)) burstCause[cause] = cg = new BGroup();
                    cg.Add(runner, b);
                }
            }
        }

        // loads by kind
        var byLoad = new Dictionary<string, Group>();
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = "SELECT summary_id, kind, length_ms FROM perf_loads";
            using var r = cmd.ExecuteReader();
            while (r.Read())
                if (sums.TryGetValue(r.GetInt64(0), out var s)) Add(byLoad, r.GetString(1), s.Runner, r.GetDouble(2), null);
        }

        // fps and p99 by area and by CPU (histograms merged, so p99 is of all frames, not of summaries)
        var areaAcc = new Dictionary<string, Acc>();
        var cpuAcc = new Dictionary<string, Acc>();
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = "SELECT summary_id, area, frames, ms_total, worst, hitches, hist FROM perf_areas";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                if (!sums.TryGetValue(r.GetInt64(0), out var s)) continue;
                string area = r.GetString(1);
                long frames = r.GetInt64(2);
                double ms = r.GetDouble(3), worst = r.GetDouble(4);
                long hitches = r.GetInt64(5);
                int[] hist = r.IsDBNull(6) ? null : PerfSummary.ParseHist(r.GetString(6));
                AccOf(areaAcc, area).Add(s.Runner, frames, ms, worst, hitches, hist);
                AccOf(cpuAcc, s.Cpu.Length == 0 ? "(unknown)" : s.Cpu).Add(s.Runner, frames, ms, worst, hitches, hist);
            }
        }

        // main-thread time by phase, per area / CPU / GPU (summed ms of the frames that had a split;
        // a summary from before T-0967 has none and adds nothing)
        var phaseArea = new Dictionary<string, PhaseAcc>();
        var phaseCpu = new Dictionary<string, PhaseAcc>();
        var phaseGpu = new Dictionary<string, PhaseAcc>();
        PhaseAcc phaseAll = new();
        int phaseSummaries = 0;
        var phaseSeen = new HashSet<long>();
        // Capped (vsync on or an fps cap): the wait at present is idle time to the cap, so the label and
        // the shares would read "GPU wait" on a fast PC. Counted, not labelled.
        int phaseCapped = 0;
        var phaseCappedSeen = new HashSet<long>();
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = "SELECT summary_id, name, frames, step_frames, wait_ms, physics_ms, scripts_ms, render_ms FROM perf_phases WHERE scope = 'area'";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                if (!sums.TryGetValue(r.GetInt64(0), out var s)) continue;
                if (s.Capped) { if (phaseCappedSeen.Add(s.Id)) phaseCapped++; continue; }
                if (phaseSeen.Add(s.Id)) phaseSummaries++;
                long fr = r.GetInt64(2), st = r.GetInt64(3);
                double w = r.GetDouble(4), p = r.GetDouble(5), sc = r.GetDouble(6), rn = r.GetDouble(7);
                PhaseOf(phaseArea, r.GetString(1)).Add(s.Runner, fr, st, w, p, sc, rn);
                PhaseOf(phaseCpu, s.Cpu.Length == 0 ? "(unknown)" : s.Cpu).Add(s.Runner, fr, st, w, p, sc, rn);
                PhaseOf(phaseGpu, s.Gpu.Length == 0 ? "(unknown)" : s.Gpu).Add(s.Runner, fr, st, w, p, sc, rn);
                phaseAll.Add(s.Runner, fr, st, w, p, sc, rn);
            }
        }

        return new
        {
            phases = new
            {
                summaries = phaseSummaries,
                capped = phaseCapped,
                all = phaseAll.Frames == 0 ? null : phaseAll.Row("all"),
                byArea = phaseArea.OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => kv.Value.Row(kv.Key)),
                byCpu = phaseCpu.OrderByDescending(kv => kv.Value.Frames).Take(50).Select(kv => kv.Value.Row(kv.Key)),
                byGpu = phaseGpu.OrderByDescending(kv => kv.Value.Frames).Take(50).Select(kv => kv.Value.Row(kv.Key)),
            },
            summaries = sums.Count,
            runners = sums.Values.Select(s => s.Runner).Distinct().Count(),
            plugin,
            versions,
            cellMetres = CellMetres,
            hitchesByCause = byCause.Select(kv => kv.Value.Row(kv.Key)).OrderByDescending(x => x.Count).ThenBy(x => x.Key, StringComparer.Ordinal).Take(50)
                .Select(x => new { cause = x.Key, count = x.Count, runners = x.Runners, medianMs = x.MedianMs, worstMs = x.WorstMs, mostly = x.Mostly }),
            hitchesByPlace = byPlace.Select(kv => kv.Value.Row(kv.Key)).OrderByDescending(x => x.Count).ThenBy(x => x.Key, StringComparer.Ordinal).Take(50)
                .Select(x => new { count = x.Count, runners = x.Runners, medianMs = x.MedianMs, worstMs = x.WorstMs, mostly = x.Mostly, place = x.Extra }),
            burstGapMs = BurstGapMs,
            overflow = new { summaries = ovSummaries, hitches = ovCount, totalMs = ovTotal, worstMs = ovWorst },
            burstsByCause = BySpan(burstCause.Select(kv => kv.Value.Row(kv.Key)), x => x.WorstSpanMs, x => x.TotalMs, x => x.Key).Take(50)
                .Select(x => new { cause = x.Key, x.Bursts, x.Runners, x.MedianSpanMs, x.WorstSpanMs, x.MedianCount, x.TotalMs, x.WorstMs, x.Mostly }),
            burstsByPlace = BySpan(burstPlace.Select(kv => kv.Value.Row(kv.Key)), x => x.WorstSpanMs, x => x.TotalMs, x => x.Key).Take(50)
                .Select(x => new { x.Bursts, x.Runners, x.MedianSpanMs, x.WorstSpanMs, x.MedianCount, x.TotalMs, x.WorstMs, x.Mostly, place = x.Extra }),
            loads = byLoad.Select(kv => kv.Value.Row(kv.Key)).OrderBy(x => x.Key, StringComparer.Ordinal)
                .Select(x => new { kind = x.Key, count = x.Count, runners = x.Runners, medianMs = x.MedianMs, worstMs = x.WorstMs }),
            fpsByArea = areaAcc.OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => kv.Value.Row(kv.Key)),
            fpsByCpu = cpuAcc.OrderByDescending(kv => kv.Value.Frames).Select(kv => kv.Value.Row(kv.Key)).Take(50),
        };
    }

    private static Acc AccOf(Dictionary<string, Acc> d, string key)
    {
        if (!d.TryGetValue(key, out var a)) d[key] = a = new Acc();
        return a;
    }

    private static void Add(Dictionary<string, Group> d, string key, string runner, double len, object extra, string phase = "")
    {
        if (!d.TryGetValue(key, out var g)) d[key] = g = new Group { Extra = extra };
        g.Lengths.Add(len);
        g.Runners.Add(runner);
        g.Phases.Add(len, phase);
    }

    private static PhaseAcc PhaseOf(Dictionary<string, PhaseAcc> d, string key)
    {
        if (!d.TryGetValue(key, out var a)) d[key] = a = new PhaseAcc();
        return a;
    }

    /// The phase that most hitch time (or most bursts) fell on: "wait", "physics", "scripts", "render"; "" when none was told.
    private sealed class PhaseTally
    {
        private readonly Dictionary<string, double> _w = new(StringComparer.Ordinal);
        public void Add(double weight, string phase)
        {
            if (string.IsNullOrEmpty(phase)) return;
            _w[phase] = (_w.TryGetValue(phase, out var v) ? v : 0) + weight;
        }
        public string Top => _w.Count == 0 ? "" : _w.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal).First().Key;
    }

    /// Time by phase over many summaries: shares of the main thread's frame time and a plain label.
    private sealed class PhaseAcc
    {
        public long Frames, StepFrames;
        public double Wait, Physics, Scripts, Render;
        public readonly HashSet<string> Runners = new();

        public void Add(string runner, long frames, long step, double w, double p, double s, double r)
        {
            Runners.Add(runner);
            Frames += frames; StepFrames += step; Wait += w; Physics += p; Scripts += s; Render += r;
        }

        public object Row(string key)
        {
            double t = Wait + Physics + Scripts + Render;
            double Pct(double v) => t > 0 ? Math.Round(v * 100 / t, 1) : 0;
            return new
            {
                key, runners = Runners.Count, frames = Frames,
                stepPct = Frames > 0 ? Math.Round(StepFrames * 100.0 / Frames, 1) : 0,
                waitPct = Pct(Wait), physicsPct = Pct(Physics), scriptsPct = Pct(Scripts), renderPct = Pct(Render),
                cpuPct = Pct(Physics + Scripts), graphicsPct = Pct(Wait + Render),
                msPerFrame = Frames > 0 ? Math.Round(t / Frames, 2) : 0,
                label = Label(Wait, Physics, Scripts, Render),
            };
        }
    }

    private sealed record GRow(string Key, int Count, int Runners, double MedianMs, double WorstMs, object Extra, string Mostly);

    private sealed class Group
    {
        public readonly List<double> Lengths = new();
        public readonly HashSet<string> Runners = new();
        public readonly PhaseTally Phases = new();
        public object Extra;

        public GRow Row(string key)
        {
            Lengths.Sort();
            int n = Lengths.Count;
            double med = n == 0 ? 0 : n % 2 == 1 ? Lengths[n / 2] : (Lengths[n / 2 - 1] + Lengths[n / 2]) / 2;
            return new GRow(key, n, Runners.Count, Math.Round(med, 1), n == 0 ? 0 : Lengths[n - 1], Extra, Phases.Top);
        }
    }

    private sealed record BRow(string Key, int Bursts, int Runners, double MedianSpanMs, double WorstSpanMs, double MedianCount, double TotalMs, double WorstMs, object Extra, string Mostly);

    private sealed class BGroup
    {
        private readonly PhaseTally _phases = new();
        private readonly List<double> _spans = new(), _counts = new();
        private readonly HashSet<string> _runners = new();
        private double _total, _worst;
        public object Extra;

        public void Add(string runner, Burst b)
        {
            _spans.Add(b.SpanMs); _counts.Add(b.Count); _runners.Add(runner);
            _phases.Add(b.TotalMs, b.Phase);
            _total += b.TotalMs;
            if (b.WorstMs > _worst) _worst = b.WorstMs;
        }

        private static double Median(List<double> l)
        {
            l.Sort();
            int n = l.Count;
            return n == 0 ? 0 : Math.Round(n % 2 == 1 ? l[n / 2] : (l[n / 2 - 1] + l[n / 2]) / 2, 1);
        }

        public BRow Row(string key) =>
            new(key, _spans.Count, _runners.Count, Median(_spans), _spans.Count == 0 ? 0 : _spans.Max(), Median(_counts), Math.Round(_total, 1), _worst, Extra, _phases.Top);
    }

    private sealed class Acc
    {
        public long Frames, Hitches;
        public double Ms, Worst;
        public readonly HashSet<string> Runners = new();
        private readonly int[] _hist = new int[PerfSummary.HistBuckets];
        private long _histFrames;

        public void Add(string runner, long frames, double ms, double worst, long hitches, int[] hist)
        {
            Runners.Add(runner);
            Frames += frames; Ms += ms; Hitches += hitches;
            if (worst > Worst) Worst = worst;
            if (hist == null) return;
            for (int i = 0; i < _hist.Length; i++) _hist[i] += hist[i];
            _histFrames += frames;
        }

        public object Row(string key) => new
        {
            key, runners = Runners.Count, frames = Frames, fps = Fps(Frames, Ms),
            p50 = _histFrames > 0 ? PerfSummary.Percentile(_hist, (int)_histFrames, 0.5, (float)Worst) : 0f,
            p99 = _histFrames > 0 ? PerfSummary.Percentile(_hist, (int)_histFrames, 0.99, (float)Worst) : 0f,
            worstMs = Worst, hitches = Hitches,
        };
    }
}
