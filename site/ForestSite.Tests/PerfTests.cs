using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using ForestOverlay.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using UnityEngine;
using Xunit;

namespace ForestSite.Tests;

// ------------------------------------------------------------------
// Runner performance sampling (T-0953), the site's side: a run's .run text
// and an attempt log's [perf] section are stored, the admin page's numbers
// are read across runners, old plugins' uploads (no section) and bad
// sections never fail, deletes take the rows with them.
// ------------------------------------------------------------------
[Collection("site")]
public sealed class PerfTests : IDisposable
{
    private readonly string _data;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _http;

    public PerfTests()
    {
        _data = Path.Combine(Path.GetTempPath(), "forest-site-test-" + Guid.NewGuid().ToString("N"));
        Environment.SetEnvironmentVariable("FOREST_DATA", _data);
        Environment.SetEnvironmentVariable("FOREST_SRC_SYNC", "off");
        Environment.SetEnvironmentVariable("FOREST_ADMIN_TOKEN", "admin-secret");
        _factory = new WebApplicationFactory<Program>();
        _http = _factory.CreateClient();
    }

    public void Dispose()
    {
        _http.Dispose();
        _factory.Dispose();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_data, true); } catch { }
    }

    private const string A = "r-00000000000000aa", B = "r-00000000000000bb", C = "r-00000000000000cc";

    private static Segment Seg()
    {
        var s = new Segment { Id = "s-0123456789ab", Name = "Test dash", Category = "Test" };
        s.Start = new Trigger { Kind = TriggerKind.Zone, Position = new Vector3(0, 0, 0), Radius = 3 };
        s.Checkpoints.Add(new Trigger { Kind = TriggerKind.Zone, Position = new Vector3(0, 0, 20), Radius = 3 });
        s.CheckpointNames.Add("Rock");
        s.End = new Trigger { Kind = TriggerKind.Zone, Position = new Vector3(0, 0, 40), Radius = 3 };
        return s;
    }

    /// A summary: one area of `frames` frames at 20 ms (50 fps), hitches (length, x, z, cause) and a cave load.
    private static PerfSummary Summary(string cpu, double caveLoad, params (float len, float x, float z, string cause)[] hitches)
    {
        var p = new PerfSummary { HasSys = true, Cpu = cpu, Threads = 8, RamMb = 16000, Gpu = "GPU", VramMb = 8000, GfxApi = "Direct3D 11",
                                  Width = 1920, Height = 1080, Fullscreen = true, Vsync = 0, FpsCap = 0, Quality = "High", HasGc = true,
                                  GcCount = 4, GcPauseMs = 12, HeapStartKb = 100, HeapEndKb = 200 };
        p.Settings.Add(new KeyValuePair<string, string>("core-limit", "off"));
        var area = new PerfStat { Name = "surface", Frames = 100, TotalMs = 2000, Worst = 40, Over = hitches.Length, Hist = new int[PerfSummary.HistBuckets] };
        area.Hist[16] = 100;
        PerfSummary.Finish(area);
        p.Areas.Add(area);
        foreach (var h in hitches)
            p.Hitches.Add(new PerfHitch { RunMs = 1000, LengthMs = h.len, MedianMs = 16, Area = "surface", X = h.x, Y = 1, Z = h.z, Cause = h.cause });
        p.Loads.Add(new PerfLoad { Kind = "cave", RunMs = 5000, LengthMs = (float)caveLoad });
        return p;
    }

    /// Puts the summary's hitches at these run ms, in order.
    private static PerfSummary At(PerfSummary p, params int[] runMs)
    {
        for (int i = 0; i < runMs.Length; i++) p.Hitches[i].RunMs = runMs[i];
        return p;
    }

    private static PerfData.HitchPt Pt(double ms, double len, string cause = "gc", int cx = 0) => new(ms, len, "surface", cx, 0, cause);

    [Fact]
    public void Bursts_AStreamOfSmallHitchesIsOneBurst()
    {
        // 5 hitches of 20 ms every 100 ms: each starts well within the window of the last one's end.
        var b = Assert.Single(PerfData.Bursts(new[] { Pt(5000, 20), Pt(5100, 20), Pt(5200, 20), Pt(5300, 20), Pt(5400, 20) }));
        Assert.Equal(5, b.Count);
        Assert.Equal(5000, b.StartMs);
        Assert.Equal(420, b.SpanMs);       // first start to last end
        Assert.Equal(100, b.TotalMs);
        Assert.Equal(20, b.WorstMs);
    }

    [Fact]
    public void Bursts_TwoHitchesThreeSecondsApartAreTwo_AndOneAloneIsOne()
    {
        var two = PerfData.Bursts(new[] { Pt(9000, 50), Pt(6000, 40) });   // any order in
        Assert.Equal(2, two.Count);
        Assert.Equal(6000, two[0].StartMs); Assert.Equal(40, two[0].SpanMs); Assert.Equal(1, two[0].Count);
        Assert.Equal(9000, two[1].StartMs);
        Assert.Empty(PerfData.Bursts(new PerfData.HitchPt[0]));
    }

    [Fact]
    public void Bursts_TheGapIsFromTheEndOfOneToTheStartOfTheNext()
    {
        // A 2.5 s hitch followed 0.9 s after its end joins it; 1.0 s after its end does not.
        Assert.Single(PerfData.Bursts(new[] { Pt(1000, 2500), Pt(4400, 30) }));
        Assert.Equal(2, PerfData.Bursts(new[] { Pt(1000, 2500), Pt(4500, 30) }).Count);
    }

    [Fact]
    public void Bursts_TheCausesAreTheUnionAndThePlaceIsTheFirstHitchs()
    {
        var b = Assert.Single(PerfData.Bursts(new[] { Pt(1000, 20, "gc", 1), Pt(1100, 30, "", 2), Pt(1200, 25, "scene-load", 3) }));
        Assert.Equal(new[] { "(none seen)", "gc", "scene-load" }, b.Causes.ToArray());
        Assert.Equal(1, b.Cx);
        Assert.Equal(30, b.WorstMs);
    }

    [Fact]
    public async Task BurstsAreAggregatedAcrossSummaries()
    {
        string a = await Register(A), b = await Register(B);
        // Runner A: a stream of 5 hitches (gc) in the first cell, then one 3 s later in another area cell.
        await UploadRun(a, A, 1, At(Summary("CPU X", 5000, (20, 10, 10, "gc"), (20, 10, 10, "gc"), (20, 10, 10, "gc"), (20, 10, 10, "gc"), (20, 10, 10, "gc"), (90, 900, 900, "scene-load")),
                                    5000, 5100, 5200, 5300, 5400, 8000));
        // Runner B: one lone hitch in the first cell.
        await UploadRun(b, B, 2, At(Summary("CPU X", 7000, (60, 20, 30, "gc")), 3000));
        var p = await Perf();
        Assert.Equal(1000, (double)p["burstGapMs"]);

        // Sorted by how long a burst lasts: the stream (span 420) leads, the lone 90 ms one trails.
        var places = p["burstsByPlace"].AsArray();
        Assert.Equal(2, places.Count);
        var first = places[0];
        Assert.Equal(2, (int)first["bursts"]); Assert.Equal(2, (int)first["runners"]);
        Assert.Equal(160, (double)first["totalMs"]); Assert.Equal(60, (double)first["worstMs"]);
        Assert.Equal(3, (double)first["medianCount"]);          // bursts of 5 and 1
        Assert.Equal(240, (double)first["medianSpanMs"]);       // spans 420 and 60
        Assert.Equal(420, (double)first["worstSpanMs"]);
        Assert.Equal(1, (int)places[1]["bursts"]);
        Assert.Equal(90, (double)places[1]["totalMs"]);

        var causes = p["burstsByCause"].AsArray().ToDictionary(x => (string)x["cause"]);
        Assert.Equal(2, (int)causes["gc"]["bursts"]);
        Assert.Equal(1, (int)causes["scene-load"]["bursts"]);
        Assert.Equal("gc", (string)p["burstsByCause"].AsArray()[0]["cause"]);
    }

    private static string RunText(string runner, int minute, string extra)
    {
        var a = new Attempt
        {
            AnchorLabel = "s-0123456789ab", Route = Seg().RouteFingerprint(), Duration = 12.5f + minute,
            RecordedUtc = new DateTime(2026, 9, 27, 12, minute, 0, DateTimeKind.Utc), Completed = true,
            Splits = new[] { 6f }, RunnerId = runner, RunnerName = "Runner",
        };
        for (int i = 0; i <= 10; i++) a.Samples.Add(new RunSample { T = a.Duration * i / 10, P = new Vector3(0, 0, 4 * i), Speed = 6 });
        string text = AttemptFormat.Write(a);
        return extra == null ? text : text.TrimEnd('\n') + "\n" + extra;
    }

    private static string Bundle(string runText)
    {
        var b = new SegmentBundle { Segment = Seg(), Exported = "now", PluginVersion = "0.24.999" };
        b.Attempts.Add(runText);
        return b.Write();
    }

    private async Task<string> Register(string runner)
    {
        var r = await _http.PostAsJsonAsync("/api/register", new { runner, name = "Runner" });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return (await r.Content.ReadFromJsonAsync<JsonObject>())["token"].GetValue<string>();
    }

    private async Task<HttpResponseMessage> Post(string token, string path, string body)
    {
        var msg = new HttpRequestMessage(HttpMethod.Post, path) { Content = new StringContent(body, Encoding.UTF8, "text/plain") };
        msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _http.SendAsync(msg);
    }

    private async Task<long> UploadRun(string token, string runner, int minute, PerfSummary perf, string raw = null)
    {
        var r = await Post(token, "/api/runs", Bundle(RunText(runner, minute, raw ?? perf?.Write())));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return (await r.Content.ReadFromJsonAsync<JsonObject>())["added"][0].GetValue<long>();
    }

    private static string AId(int n) => "a-" + n.ToString("x16");

    private async Task<HttpResponseMessage> UploadAttempt(string token, string runner, string id, string perf)
    {
        var c = new AttemptChain();
        c.Header(id, runner, "Runner", "0.24.999", "Any%", "s-0123456789ab", "h", "seed", DateTime.UtcNow);
        c.Step(1000, -1, true, 1, 2, 3);
        c.End(1100, "reset", -1);
        return await Post(token, "/api/attempts/" + id + "/log", AttemptChain.WithReport(c.Text, "", perf));
    }

    private async Task<HttpResponseMessage> Admin(HttpMethod m, string path, bool auth = true)
    {
        var msg = new HttpRequestMessage(m, path);
        if (auth) msg.Headers.Add("X-Admin-Token", "admin-secret");
        return await _http.SendAsync(msg);
    }

    private async Task<JsonNode> Perf(string query = "")
    {
        var r = await Admin(HttpMethod.Get, "/api/admin/perf" + query);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return await r.Content.ReadFromJsonAsync<JsonNode>();
    }

    private long _bRun;

    private async Task UploadThree()
    {
        string a = await Register(A), b = await Register(B), c = await Register(C);
        await UploadRun(a, A, 1, Summary("CPU X", 5000, (20, 10, 10, "gc"), (40, 12, 8, "gc"), (100, 900, 900, "scene-load")));
        _bRun = await UploadRun(b, B, 2, Summary("CPU X", 7000, (60, 20, 30, "gc")));
        var r = await UploadAttempt(c, C, AId(1), Summary("CPU Y", 9000, (30, 30, 40, "")).Write());
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
    }

    [Fact]
    public async Task UploadWithTheSection_IsStored()
    {
        string a = await Register(A);
        await UploadRun(a, A, 1, Summary("CPU X", 5000, (20, 10, 10, "gc")));
        var p = await Perf();
        Assert.Equal(1, (int)p["summaries"]);
        Assert.Equal(1, (int)p["runners"]);
        Assert.Equal(new[] { "0.24.999" }, p["versions"].AsArray().Select(v => (string)v).ToArray());
        var cause = Assert.Single(p["hitchesByCause"].AsArray());
        Assert.Equal("gc", (string)cause["cause"]);
        Assert.Equal(20, (double)cause["worstMs"]);
        var cpu = Assert.Single(p["fpsByCpu"].AsArray());
        Assert.Equal("CPU X", (string)cpu["key"]);
        Assert.Equal(50, (double)cpu["fps"]);
    }

    [Fact]
    public async Task ThreeUploads_AreAggregatedAcrossRunnersAndMachines()
    {
        await UploadThree();
        var p = await Perf();
        Assert.Equal(3, (int)p["summaries"]);
        Assert.Equal(3, (int)p["runners"]);

        var causes = p["hitchesByCause"].AsArray().ToDictionary(x => (string)x["cause"]);
        var gc = causes["gc"];
        Assert.Equal(3, (int)gc["count"]); Assert.Equal(2, (int)gc["runners"]);
        Assert.Equal(40, (double)gc["medianMs"]); Assert.Equal(60, (double)gc["worstMs"]);
        Assert.Equal(1, (int)causes["scene-load"]["count"]);
        Assert.Equal(1, (int)causes["(none seen)"]["count"]);

        // (10,10), (12,8), (20,30), (30,40) share the surface's first 50 m cell: 4 hitches, 3 runners; lengths 20 30 40 60.
        var place = p["hitchesByPlace"].AsArray()[0];
        Assert.Equal(4, (int)place["count"]); Assert.Equal(3, (int)place["runners"]);
        Assert.Equal(35, (double)place["medianMs"]); Assert.Equal(60, (double)place["worstMs"]);
        Assert.Equal("surface", (string)place["place"]["area"]);
        Assert.Equal(25, (int)place["place"]["x"]);
        Assert.Equal(2, p["hitchesByPlace"].AsArray().Count);

        var load = Assert.Single(p["loads"].AsArray());
        Assert.Equal("cave", (string)load["kind"]);
        Assert.Equal(3, (int)load["count"]); Assert.Equal(7000, (double)load["medianMs"]); Assert.Equal(9000, (double)load["worstMs"]);

        var area = Assert.Single(p["fpsByArea"].AsArray());
        Assert.Equal(3, (int)area["runners"]); Assert.Equal(300, (int)area["frames"]);
        Assert.Equal(50, (double)area["fps"]); Assert.Equal(17, (double)area["p99"]);
        var cpus = p["fpsByCpu"].AsArray().ToDictionary(x => (string)x["key"]);
        Assert.Equal(2, (int)cpus["CPU X"]["runners"]); Assert.Equal(200, (int)cpus["CPU X"]["frames"]);
        Assert.Equal(1, (int)cpus["CPU Y"]["runners"]);

        // A plugin filter that matches nothing is empty; the one that matches is the same.
        Assert.Equal(0, (int)(await Perf("?plugin=0.1"))["summaries"]);
        Assert.Equal(3, (int)(await Perf("?plugin=0.24.999"))["summaries"]);
    }

    private static PerfSummary Phased(PerfSummary p, double wait, double physics, double scripts, double render, int step, string hitchPhase)
    {
        p.AreaPhases.Add(new PerfPhase { Name = "surface", Frames = 100, StepFrames = step, WaitMs = wait, PhysicsMs = physics, ScriptsMs = scripts, RenderMs = render });
        foreach (var h in p.Hitches) h.Phase = hitchPhase;
        return p;
    }

    [Fact]
    public async Task ACappedSummary_IsNotLabelledGpuBound_AndMovesNoShare()
    {
        string a = await Register(A), b = await Register(B), c = await Register(C);
        await UploadRun(a, A, 1, Phased(Summary("CPU X", 5000, (20, 10, 10, "gc")), 100, 100, 1000, 700, 25, "scripts"));
        var vs = Phased(Summary("CPU X", 7000, (20, 10, 10, "gc")), 9000, 100, 400, 300, 25, "wait"); vs.Vsync = 1;
        await UploadRun(b, B, 2, vs);
        var cap = Phased(Summary("CPU X", 9000, (20, 10, 10, "gc")), 9000, 100, 400, 300, 25, "wait"); cap.FpsCap = 144;
        await UploadRun(c, C, 3, cap);
        var ph = (await Perf())["phases"];
        Assert.Equal(1, (int)ph["summaries"]);
        Assert.Equal(2, (int)ph["capped"]);
        var all = ph["all"];
        Assert.Equal(100, (int)all["frames"]);
        Assert.Equal(5.3, (double)all["waitPct"], 1);   // 100 of 1900: only the uncapped summary
        Assert.Equal("CPU: scripts", (string)all["label"]);
        Assert.Equal("CPU: scripts", (string)ph["byCpu"].AsArray().Single()["label"]);
    }

    [Fact]
    public async Task PhaseSharesPerAreaCpuAndGpu_OverThreeUploads_AndAnOldSummaryStillShows()
    {
        string a = await Register(A), b = await Register(B), c = await Register(C);
        await UploadRun(a, A, 1, Phased(Summary("CPU X", 5000, (20, 10, 10, "gc"), (40, 12, 8, "gc")), 200, 100, 1000, 700, 25, "scripts"));
        await UploadRun(b, B, 2, Phased(Summary("CPU X", 7000, (80, 20, 30, "gc")), 1700, 100, 400, 300, 50, "wait"));
        Assert.Equal(HttpStatusCode.OK, (await UploadAttempt(c, C, AId(1), Summary("CPU Y", 9000, (30, 30, 40, "")).Write())).StatusCode);   // before T-0967: no phase lines
        var p = await Perf();
        Assert.Equal(3, (int)p["summaries"]);
        var ph = p["phases"];
        Assert.Equal(2, (int)ph["summaries"]);
        var area = Assert.Single(ph["byArea"].AsArray());
        Assert.Equal("surface", (string)area["key"]);
        Assert.Equal(200, (int)area["frames"]);
        // wait 1900, physics 200, scripts 1400, render 1000 of 4500
        Assert.Equal(42.2, (double)area["waitPct"], 1); Assert.Equal(4.4, (double)area["physicsPct"], 1);
        Assert.Equal(31.1, (double)area["scriptsPct"], 1); Assert.Equal(22.2, (double)area["renderPct"], 1);
        Assert.Equal(35.6, (double)area["cpuPct"], 1); Assert.Equal(37.5, (double)area["stepPct"], 1);
        Assert.Equal("Graphics: GPU wait", (string)area["label"]);
        var cpus = ph["byCpu"].AsArray().ToDictionary(x => (string)x["key"]);
        Assert.Equal("Graphics: GPU wait", (string)cpus["CPU X"]["label"]);
        Assert.False(cpus.ContainsKey("CPU Y"));   // the old summary adds no phase row
        Assert.Equal("GPU", (string)Assert.Single(ph["byGpu"].AsArray())["key"]);
        // the summary of the old plugin still counts everywhere else
        Assert.Equal(300, (int)Assert.Single(p["fpsByArea"].AsArray())["frames"]);
        // hitches by cause: the old summary's hitch has no phase; "gc" hitches are 20 + 40 (scripts) and 80 (wait): mostly wait by time
        var causes = p["hitchesByCause"].AsArray().ToDictionary(x => (string)x["cause"]);
        Assert.Equal("wait", (string)causes["gc"]["mostly"]);
        Assert.Equal("", (string)causes["(none seen)"]["mostly"]);
    }

    [Fact]
    public void Label_NamesTheBiggestShareOnTheCpuOrTheGraphicsSide()
    {
        Assert.Equal("CPU: scripts", PerfData.Label(1, 2, 9, 3));
        Assert.Equal("CPU: physics", PerfData.Label(1, 9, 2, 3));
        Assert.Equal("Graphics: rendering", PerfData.Label(1, 2, 3, 9));
        Assert.Equal("Graphics: GPU wait", PerfData.Label(9, 2, 3, 1));
        Assert.Equal("", PerfData.Label(0, 0, 0, 0));
    }

    [Fact]
    public async Task UploadWithoutTheSection_WorksAsBefore()
    {
        string a = await Register(A);
        await UploadRun(a, A, 1, null);
        string c = await Register(C);
        Assert.Equal(HttpStatusCode.OK, (await UploadAttempt(c, C, AId(2), null)).StatusCode);
        Assert.Equal(0, (int)(await Perf())["summaries"]);
        Assert.Equal(HttpStatusCode.OK, (await Admin(HttpMethod.Get, "/api/attempts/" + AId(2))).StatusCode);
    }

    [Fact]
    public async Task BrokenSection_NeverFailsTheUpload()
    {
        string a = await Register(A), c = await Register(C);
        string broken = "perf|1|x\nperf.area|surface|nope|1\nperf.hitch|1|2\nperf.hist|surface|9,zz,-3\nperf.sys|a|b";
        await UploadRun(a, A, 1, null, broken);
        string headerOnly = "perf|1|2.5|4\nperf.area|surface|nope|1\nperf.hitch|1\nperf.hist|surface|9,zz,-3\nperf.load|cave|x";
        await UploadRun(a, A, 2, null, headerOnly);
        Assert.Equal(HttpStatusCode.OK, (await UploadAttempt(c, C, AId(3), broken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await UploadAttempt(c, C, AId(4), headerOnly)).StatusCode);
        var p = await Perf();   // the answer reads, whatever was kept
        Assert.True((int)p["summaries"] <= 4);
    }

    [Fact]
    public async Task BurstsAreRankedBySpan_AndAggregatesCountAsBurstsOfTheirOwn()
    {
        string a = await Register(A), b = await Register(B);
        // A: one 200 ms hitch in cell (0,0): total 200, span 200.
        await UploadRun(a, A, 1, At(Summary("CPU X", 5000, (200, 10, 10, "gc")), 1000));
        // B: an aggregate of the hitches past the row cap, in cell (2,2): 400 hitches of 5 ms (total 2000), lasting 30 s.
        var s = Summary("CPU X", 7000);
        s.Bursts.Add(new PerfBurst { StartMs = 90000, SpanMs = 30000, Count = 400, TotalMs = 2000, WorstMs = 9, Area = "surface", X = 120, Y = 1, Z = 130, Cause = "gc+load" });
        s.Bursts.Add(new PerfBurst { StartMs = 200000, SpanMs = 500, Count = 2, TotalMs = 90, WorstMs = 60, Area = "surface", X = 120, Y = 1, Z = 130, Cause = "gc+load" });
        await UploadRun(b, B, 2, s);
        var p = await Perf();
        var places = p["burstsByPlace"].AsArray();
        Assert.Equal(2, places.Count);
        // the aggregate's cell leads by span (30000 ms) though its hitches are small; the single 200 ms one trails
        Assert.Equal(2, (int)places[0]["bursts"]);
        Assert.Equal(30000, (double)places[0]["worstSpanMs"]);
        Assert.Equal(2090, (double)places[0]["totalMs"]);
        Assert.Equal(60, (double)places[0]["worstMs"]);
        Assert.Equal(200, (double)places[1]["worstSpanMs"]);
        Assert.Equal("gc+load", (string)p["burstsByCause"].AsArray()[0]["cause"]);
    }

    [Fact]
    public async Task HitchesPastTheBurstCap_AreStoredAndShownAsOneTally_NeverRanked()
    {
        string a = await Register(A), b = await Register(B);
        var s = Summary("CPU X", 7000);
        s.Bursts.Add(new PerfBurst { StartMs = 90000, SpanMs = 400, Count = 3, TotalMs = 150, WorstMs = 60, Area = "surface", X = 120, Y = 1, Z = 130, Cause = "gc" });
        s.OverflowCount = 700; s.OverflowTotalMs = 9000; s.OverflowWorstMs = 75;
        await UploadRun(a, A, 1, s);
        var t = Summary("CPU Y", 5000);
        t.OverflowCount = 20; t.OverflowTotalMs = 400; t.OverflowWorstMs = 90;
        await UploadRun(b, B, 2, t);
        var p = await Perf();
        Assert.Equal(720, (int)p["overflow"]["hitches"]);
        Assert.Equal(2, (int)p["overflow"]["summaries"]);
        Assert.Equal(9400, (double)p["overflow"]["totalMs"]);
        Assert.Equal(90, (double)p["overflow"]["worstMs"]);
        // not ranked: the only burst is the real one, its span is its own
        var places = p["burstsByPlace"].AsArray();
        Assert.Single(places);
        Assert.Equal(400, (double)places[0]["worstSpanMs"]);
        Assert.Equal(1, (int)places[0]["bursts"]);
    }

    [Fact]
    public void BySpan_LongestFirst_ThenHitchTime_ThenKey()
    {
        var rows = new[] { ("b", 100.0, 5.0), ("a", 100.0, 5.0), ("c", 100.0, 50.0), ("d", 900.0, 1.0) };
        var order = PerfData.BySpan(rows, r => r.Item2, r => r.Item3, r => r.Item1).Select(r => r.Item1).ToArray();
        Assert.Equal(new[] { "d", "c", "a", "b" }, order);
    }

    [Fact]
    public async Task Deletes_TakeThePerfRowsWithThem()
    {
        await UploadThree();
        string a = await Register("r-00000000000000dd");
        var withBurst = Summary("CPU Z", 1000, (10, 1, 1, "gc"));
        withBurst.Bursts.Add(new PerfBurst { StartMs = 90000, SpanMs = 7777, Count = 30, TotalMs = 300, WorstMs = 20, Area = "surface", X = 5000, Z = 5000, Cause = "gc" });
        long run = await UploadRun(a, "r-00000000000000dd", 3, withBurst);
        Assert.Equal(4, (int)(await Perf())["summaries"]);
        Assert.Contains(7777.0, (await Perf())["burstsByPlace"].AsArray().Select(x => (double)x["worstSpanMs"]));

        // The runner's own delete of a run; an admin's delete of an attempt; "delete my data".
        var del = new HttpRequestMessage(HttpMethod.Delete, "/api/runs/" + run);
        del.Headers.Authorization = new AuthenticationHeaderValue("Bearer", a);
        Assert.Equal(HttpStatusCode.OK, (await _http.SendAsync(del)).StatusCode);
        Assert.Equal(3, (int)(await Perf())["summaries"]);
        Assert.DoesNotContain(7777.0, (await Perf())["burstsByPlace"].AsArray().Select(x => (double)x["worstSpanMs"]));   // its burst rows went too

        Assert.Equal(HttpStatusCode.OK, (await Admin(HttpMethod.Delete, "/api/admin/attempts/" + AId(1))).StatusCode);
        Assert.Equal(2, (int)(await Perf())["summaries"]);

        var all = new HttpRequestMessage(HttpMethod.Delete, "/api/runner/data");
        all.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await RegisterAgain(A));
        Assert.Equal(HttpStatusCode.OK, (await _http.SendAsync(all)).StatusCode);
        var left = await Perf();
        Assert.Equal(1, (int)left["summaries"]);
        Assert.Equal(1, (int)left["runners"]);
        Assert.Equal(1, left["hitchesByCause"].AsArray().Sum(x => (int)x["count"]));   // runner B's one hitch

        // An admin's delete of a run takes its rows too.
        Assert.Equal(HttpStatusCode.OK, (await Admin(HttpMethod.Delete, "/api/admin/runs/" + _bRun)).StatusCode);
        Assert.Equal(0, (int)(await Perf())["summaries"]);
    }

    private async Task<string> RegisterAgain(string runner)
    {
        // The token a first Register gave is not kept: reset it as an admin, register again.
        Assert.Equal(HttpStatusCode.OK, (await Admin(HttpMethod.Post, "/api/admin/runners/" + runner + "/reset-token")).StatusCode);
        return await Register(runner);
    }

    [Fact]
    public async Task AdminEndpoint_NeedsTheAdminToken()
    {
        Assert.Equal(HttpStatusCode.Forbidden, (await Admin(HttpMethod.Get, "/api/admin/perf", auth: false)).StatusCode);
        var wrong = new HttpRequestMessage(HttpMethod.Get, "/api/admin/perf");
        wrong.Headers.Add("X-Admin-Token", "nope");
        Assert.Equal(HttpStatusCode.Forbidden, (await _http.SendAsync(wrong)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Admin(HttpMethod.Get, "/api/admin/perf")).StatusCode);
    }
}
