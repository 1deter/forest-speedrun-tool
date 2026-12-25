using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using ForestOverlay.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using UnityEngine;
using Xunit;

namespace ForestSite.Tests;

[Collection("site")]   // one site at a time: FOREST_DATA is process-wide
public sealed class ApiTests : IDisposable
{
    private readonly string _data;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _http;

    public ApiTests()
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

    private static Segment TestSegment(string id = "s-0123456789ab")
    {
        var s = new Segment { Id = id, Name = "Test dash", Category = "Test" };
        s.Start = new Trigger { Kind = TriggerKind.Zone, Position = new Vector3(0, 0, 0), Radius = 3 };
        s.Checkpoints.Add(new Trigger { Kind = TriggerKind.Zone, Position = new Vector3(0, 0, 20), Radius = 3 });
        s.CheckpointNames.Add("Rock");
        s.End = new Trigger { Kind = TriggerKind.Zone, Position = new Vector3(0, 0, 40), Radius = 3 };
        return s;
    }

    private static string RunText(Segment seg, string runner, float duration, float split, int minute = 0, string route = null, bool modApi = false)
    {
        var a = new Attempt
        {
            AnchorLabel = seg.Id, Route = route ?? seg.RouteFingerprint(), Duration = duration,
            RecordedUtc = new DateTime(2026, 9, 27, 12, minute, 0, DateTimeKind.Utc), Completed = true,
            Splits = new[] { split }, RunnerId = runner, RunnerName = "Runner " + runner.Substring(2, 4), ModApi = modApi,
        };
        for (int i = 0; i <= 10; i++)
            a.Samples.Add(new RunSample { T = duration * i / 10, P = new Vector3(0, 0, 4 * i), Speed = 6 });
        // State channels as the game writes them: shown ones among internal ones.
        a.Channels = new[] { "HeartRate", "Stamina", "Health", "explodeHash", "item:Soda" };
        for (int i = 0; i <= 4; i++)
            a.States.Add(new StateSample { T = duration * i / 4, Values = new float[] { 70, 100 - 10 * i, 100, 12345, i / 2 } });
        a.Items.Add(new ItemChange { T = 0, Name = "Soda", Count = 3 });
        a.Items.Add(new ItemChange { T = duration / 2, Name = "Soda", Count = 2 });
        a.Events.Add(new RunEvent { T = 1, Kind = RunAudit.Crafted, Detail = "Bomb", P = new Vector3(0, 0, 4) });
        a.Buildings.Add(new RunBuilding { T = 2, State = RunBuilding.Placed, Kind = "LogCabin", P = new Vector3(1, 2, 3),
                                          Euler = new Vector3(0, 90, 0), Size = new Vector3(7, 5, 7) });
        a.Buildings.Add(new RunBuilding { T = 6, State = RunBuilding.Built, Kind = "LogCabin", P = new Vector3(1.5f, 2, 3),
                                          Euler = new Vector3(2, 90, 0), Center = new Vector3(0, 2.5f, 0.5f), Size = new Vector3(7, 5, 7) });
        return AttemptFormat.Write(a);
    }

    private static string Bundle(Segment seg, params string[] runs)
    {
        var b = new SegmentBundle { Segment = seg, Exported = "now", PluginVersion = "test" };
        b.Attempts.AddRange(runs);
        return b.Write();
    }

    private async Task<string> Register(string runner)
    {
        var r = await _http.PostAsJsonAsync("/api/register", new { runner, name = "Runner" });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return (await r.Content.ReadFromJsonAsync<JsonObject>())["token"].GetValue<string>();
    }

    private async Task<HttpResponseMessage> Upload(string token, string body, string path = "/api/runs")
    {
        var msg = new HttpRequestMessage(HttpMethod.Post, path) { Content = new StringContent(body, Encoding.UTF8, "text/plain") };
        if (token != null) msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _http.SendAsync(msg);
    }

    private const string A = "r-00000000000000aa";
    private const string B = "r-00000000000000bb";

    private async Task<HttpResponseMessage> UploadPacked(string token, byte[] packed)
    {
        var msg = new HttpRequestMessage(HttpMethod.Post, "/api/runs") { Content = new ByteArrayContent(packed) };
        msg.Content.Headers.ContentType = new MediaTypeHeaderValue(RunPack.ContentType);
        msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _http.SendAsync(msg);
    }

    // I-0590: JSON has no NaN or infinity; one in a zone or a sample made the page a 500.
    [Theory]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    [InlineData("1e39")]
    public async Task NumbersThatAreNone_AZoneIsRefused_ARunStillOpens(string bad)
    {
        string token = await Register(A);
        Segment seg = TestSegment();
        string bundle = Bundle(seg, RunText(seg, A, 10, 5));
        long id = (await (await Upload(token, bundle)).Content.ReadFromJsonAsync<JsonObject>())["added"].AsArray()[0].GetValue<long>();

        // Another runner's copy of the spot, a zone moved to nowhere: nothing of it is kept.
        string other = await Register(B);
        string moved = bundle.Replace("zone 0.00 0.00 20.00", "zone " + bad + " 0.00 20.00");
        Assert.NotEqual(bundle, moved);
        var refused = await Upload(other, moved);
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Contains("not a number", await refused.Content.ReadAsStringAsync());

        string spotOnly = moved.Substring(0, moved.IndexOf("[attempt]", StringComparison.Ordinal));
        Assert.Contains("not a number", await (await Upload(other, spotOnly, "/api/submissions")).Content.ReadAsStringAsync());

        // A copy stored before the refusal: the spot still opens.
        string block = _factory.Services.GetRequiredService<Store>().Scalar("SELECT block FROM routes") as string;
        _factory.Services.GetRequiredService<Store>().SeeRoute(seg.Id, "0badc0de", "x", "x", block.Replace("20.00", bad), false, A, true);
        var spot = await _http.GetAsync("/api/spots/" + seg.Id);
        Assert.Equal(HttpStatusCode.OK, spot.StatusCode);
        Assert.Equal(2, (await spot.Content.ReadFromJsonAsync<JsonObject>())["routes"].AsArray().Count);

        // A run with a bad place, a bad first speed (the pages read the first sample's) and a bad event: taken, those samples left out, the rest shown.
        string run = RunText(seg, A, 9, 5, 1);
        string broken = run.Replace("|4.000|6.000", "|" + bad + "|6.000").Replace("s|0.000|0.000|0.000|0.000|6.000", "s|0.000|0.000|0.000|0.000|" + bad).Replace("e|1.000|crafted|0.000", "e|1.000|crafted|" + bad);
        Assert.NotEqual(run, broken);
        long second = (await (await Upload(token, Bundle(seg, broken))).Content.ReadFromJsonAsync<JsonObject>())["added"].AsArray()[0].GetValue<long>();
        int samples = (await _http.GetFromJsonAsync<JsonObject>("/api/runs/" + id))["path"].AsArray().Count;
        var opened = await _http.GetAsync("/api/runs/" + second + "?all=1");
        Assert.Equal(HttpStatusCode.OK, opened.StatusCode);
        var json = await opened.Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal(samples - 2, json["path"].AsArray().Count);
        Assert.Null(json["events"].AsArray()[0].AsArray()[3]);
    }

    // T-1230: packed on the way in and out, the text in between.
    [Fact]
    public async Task PackedRunsAreTakenAndGiven()
    {
        string token = await Register(A);
        var seg = TestSegment();
        string bundle = Bundle(seg, RunText(seg, A, 12f, 5f, 0));
        var first = await UploadPacked(token, RunPack.Packed(Encoding.UTF8.GetBytes(bundle)));
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        long id = (await first.Content.ReadFromJsonAsync<JsonObject>())["added"].AsArray()[0].GetValue<long>();
        // The same run as text is the same run.
        var again = await (await Upload(token, bundle)).Content.ReadFromJsonAsync<JsonObject>();
        Assert.Empty(again["added"].AsArray());
        Assert.Equal(id, again["existing"].AsArray()[0].GetValue<long>());

        string text = await _http.GetStringAsync("/api/runs/" + id + "/file");
        Assert.StartsWith("anchor|", text);
        byte[] packed = await _http.GetByteArrayAsync("/api/runs/" + id + "/file?packed=1");
        Assert.Equal(text, Encoding.UTF8.GetString(RunPack.Unpack(packed, RunPack.MaxText)));
    }

    // Every replay kind's lines, sent packed and fetched both ways, are what the plugin wrote (T-1230).
    [Fact]
    public async Task PackedRuns_KeepEveryKindOfLine()
    {
        string token = await Register(A);
        var seg = TestSegment();
        string run = RunText(seg, A, 12f, 5f, 0) + ForestOverlay.Tests.EveryKind.Lines(12, 3);
        Assert.Equal("", ForestOverlay.Tests.EveryKind.Missing(run));
        var sent = await UploadPacked(token, RunPack.Packed(Encoding.UTF8.GetBytes(Bundle(seg, run))));
        Assert.Equal(HttpStatusCode.OK, sent.StatusCode);
        long id = (await sent.Content.ReadFromJsonAsync<JsonObject>())["added"].AsArray()[0].GetValue<long>();
        string text = await _http.GetStringAsync("/api/runs/" + id + "/file");
        Assert.Equal(run.TrimEnd().Split('\n'), text.TrimEnd().Split('\n').Select(l => l.TrimEnd('\r')));
        byte[] packed = await _http.GetByteArrayAsync("/api/runs/" + id + "/file?packed=1");
        Assert.Equal(text, Encoding.UTF8.GetString(RunPack.Unpack(packed, RunPack.MaxText)));
        Assert.Equal(HttpStatusCode.OK, (await _http.GetAsync("/api/runs/" + id)).StatusCode);
    }

    /// A run as the game sends one it packed while it was played.
    private static byte[] InParts(Segment seg, string runText, int samples = 0)
    {
        Attempt a = AttemptFormat.Parse(runText.Split('\n'));
        for (int i = 0; i < samples; i++) a.Samples.Add(new RunSample { T = 100 + i / 30f, P = new Vector3(i / 10f, 1, 2), Speed = 3 });
        var lines = new RunText(4096);
        new AttemptLines(a).All(lines);
        var run = new RunParts { Head = AttemptFormat.Header(a), Recording = RunPack.Packed(Encoding.UTF8.GetBytes(lines.ToString())), Tail = "perf|1|2\n" + AttemptFormat.EndKey + "\n" };   // Header says an end line comes (I-1260)
        return run.In(new SegmentBundle { Segment = seg, Exported = "now", PluginVersion = "test" }).Packed();
    }

    // T-1235: a run in parts is kept as it came, shows like any, and moves with its runner.
    [Fact]
    public async Task RunsInPartsAreTakenShownMovedAndDeleted()
    {
        const string New = "r-00000000000000cc";
        string token = await Register(A);
        var seg = TestSegment();
        var first = await UploadPacked(token, InParts(seg, RunText(seg, A, 12f, 5f, 0), 80000));
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        long id = (await first.Content.ReadFromJsonAsync<JsonObject>())["added"].AsArray()[0].GetValue<long>();
        // The same run as text is the same run.
        var again = await (await Upload(token, Bundle(seg, RunText(seg, A, 12f, 5f, 0)))).Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal(id, again["existing"].AsArray()[0].GetValue<long>());

        // The page: thinned, its first and last sample kept, the rest as of a run sent as text.
        var page = await _http.GetFromJsonAsync<JsonObject>("/api/runs/" + id);
        var path = page["path"].AsArray();
        Assert.InRange(path.Count, 26000, 36001);
        Assert.Equal(0, path[0][0].GetValue<double>());
        Assert.Equal(100 + 79999 / 30.0, path[path.Count - 1][0].GetValue<double>(), 1);
        Assert.Equal(2, page["buildings"].AsArray().Count);

        string text = await _http.GetStringAsync("/api/runs/" + id + "/file");
        Assert.StartsWith("anchor|", text);
        Assert.DoesNotContain("[attempt]", text);
        byte[] packed = await _http.GetByteArrayAsync("/api/runs/" + id + "/file?packed=1");
        Assert.Equal(text, Encoding.UTF8.GetString(RunPack.Unpack(packed, RunPack.MaxRun)));
        Assert.True(AttemptReader.Read(packed, RunPack.MaxRun).Samples.Count > 80000);

        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, "/api/runner/rekey", token, new { runner = New })).StatusCode);
        text = await _http.GetStringAsync("/api/runs/" + id + "/file");
        Assert.Contains("runner|" + New + "|", text);
        Assert.DoesNotContain(A, text);

        Assert.Equal(HttpStatusCode.OK, (await DeleteSpot(token, seg.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/runs/" + id + "/file")).StatusCode);
    }

    [Fact]
    public async Task RunsInParts_BadOnesAreRefused()
    {
        string token = await Register(A);
        var seg = TestSegment();
        // Someone else's, damaged, no recording, two attempts in the header, one that would fill the memory.
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await UploadPacked(token, InParts(seg, RunText(seg, B, 12f, 5f)))).StatusCode);
        byte[] bad = InParts(seg, RunText(seg, A, 12f, 5f));
        bad[bad.Length / 2] ^= 4;
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await UploadPacked(token, bad)).StatusCode);
        byte[] P(string text) => RunPack.Packed(Encoding.UTF8.GetBytes(text));
        string head = Bundle(seg, "anchor|x\n");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await UploadPacked(token, RunPack.Joined(P(head), P("e|1\n")))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await UploadPacked(token, RunPack.Joined(P(Bundle(seg, "anchor|x\n", "anchor|y\n")), P("s|0|0|0|0|0\n")))).StatusCode);
        var greedy = await UploadPacked(token, RunPack.Joined(P(head), P(string.Concat(Enumerable.Repeat("i|1|a:1\n", 4_000_000)))));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, greedy.StatusCode);
        Assert.Contains("too large", await greedy.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task PackedRuns_DamagedOrTooLongAreRefused()
    {
        string token = await Register(A);
        byte[] bad = RunPack.Packed(Encoding.UTF8.GetBytes("ForestOverlay segment 1\nexported = now\n"));
        bad[bad.Length / 2 + 6] ^= 4;
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await UploadPacked(token, bad)).StatusCode);
        // A small body that says it unfolds to more than the limit, sent twice: the turn is given back.
        byte[] bomb = RunPack.Packed(new byte[RunPack.MaxText + 1]);
        Assert.True(bomb.Length < 1024 * 1024);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await UploadPacked(token, bomb)).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await UploadPacked(token, bomb)).StatusCode);
    }

    [Fact]
    public async Task BodyLimit_RunsTakeTwentyMb_OtherRoutesFourMb()
    {
        string token = await Register(A);
        // 5 MB: over the global 4 MB, under the run route's 20 MB - read (junk content, so 4xx, never 413).
        var mid = await Upload(token, new string('x', 5 * 1024 * 1024));
        Assert.NotEqual(HttpStatusCode.RequestEntityTooLarge, mid.StatusCode);
        Assert.NotEqual(HttpStatusCode.OK, mid.StatusCode);
        // Over 20 MB: refused.
        bool refused;
        try { refused = (await Upload(token, new string('x', 21 * 1024 * 1024))).StatusCode == HttpStatusCode.RequestEntityTooLarge; }
        catch (Exception) { refused = true; }   // the test server may abort the read instead
        Assert.True(refused);
        // Another route stays at 4 MB.
        bool other;
        try { other = (await Upload(token, new string('x', 5 * 1024 * 1024), "/api/submissions")).StatusCode == HttpStatusCode.RequestEntityTooLarge; }
        catch (Exception) { other = true; }
        Assert.True(other);
    }

    // A body of unknown length: sent chunked, so only the bytes read count.
    private sealed class ChunkedContent : HttpContent
    {
        private readonly byte[] _bytes;
        public ChunkedContent(byte[] bytes) { _bytes = bytes; }
        protected override async Task SerializeToStreamAsync(Stream stream, TransportContext context)
        {
            for (int i = 0; i < _bytes.Length; i += 64 * 1024)
                await stream.WriteAsync(_bytes, i, Math.Min(64 * 1024, _bytes.Length - i));
        }
        protected override bool TryComputeLength(out long length) { length = -1; return false; }
    }

    [Fact]
    public async Task Body_WithAByteOrderMark_Parses()   // T-0642: a file saved by PowerShell 5.1 starts with EF BB BF
    {
        var c = new RunCategory { Id = "any-normal", Name = "Any% - Normal", Status = "published", Difficulty = "normal" };
        byte[] withBom = new byte[] { 0xEF, 0xBB, 0xBF }.Concat(Encoding.UTF8.GetBytes(c.Format())).ToArray();
        var put = new HttpRequestMessage(HttpMethod.Put, "/api/admin/categories/any-normal") { Content = new ByteArrayContent(withBom) };
        put.Headers.Add("X-Admin-Token", "admin-secret");
        var r = await _http.SendAsync(put);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var list = RunCategory.Parse(await _http.GetStringAsync("/api/categories.txt"));
        Assert.Equal(new[] { "any-normal" }, list.Select(x => x.Id));
        Assert.Equal("Any% - Normal", list[0].Name);

        // A JSON body: System.Text.Json refuses a leading U+FEFF, so the mark must be gone before it parses.
        byte[] json = new byte[] { 0xEF, 0xBB, 0xBF }.Concat(Encoding.UTF8.GetBytes("{\"webhook\":\"\"}")).ToArray();
        var problems = new HttpRequestMessage(HttpMethod.Put, "/api/admin/problems") { Content = new ByteArrayContent(json) };
        problems.Headers.Add("X-Admin-Token", "admin-secret");
        var pr = await _http.SendAsync(problems);
        Assert.Equal(HttpStatusCode.OK, pr.StatusCode);
    }

    [Fact]
    public async Task Body_ChunkedOverTheLimit_IsStillRefused()   // T-0488's limit, kept by T-0642
    {
        string token = await Register(A);
        var bytes = new byte[5 * 1024 * 1024];
        bytes[0] = 0xEF; bytes[1] = 0xBB; bytes[2] = 0xBF;
        for (int i = 3; i < bytes.Length; i++) bytes[i] = (byte)'x';
        var msg = new HttpRequestMessage(HttpMethod.Post, "/api/submissions") { Content = new ChunkedContent(bytes) };
        msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        bool refused;
        try { refused = (await _http.SendAsync(msg)).StatusCode == HttpStatusCode.RequestEntityTooLarge; }
        catch (Exception) { refused = true; }   // the test server may abort the read instead
        Assert.True(refused);
    }

    [Fact]
    public async Task Register_OwnsTheId()
    {
        await Register(A);
        var again = await _http.PostAsJsonAsync("/api/register", new { runner = A, name = "Thief" });
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);

        var bad = await _http.PostAsJsonAsync("/api/register", new { runner = "76561198000000000", name = "x" });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        // The same id in upper case is not a second runner (security audit, 2026-10-11).
        var upper = await _http.PostAsJsonAsync("/api/register", new { runner = A.ToUpperInvariant().Replace("R-", "r-"), name = "Thief" });
        Assert.Equal(HttpStatusCode.BadRequest, upper.StatusCode);
        Assert.True(RunnerIds.Valid("r-0123456789abcdef"));
        Assert.False(RunnerIds.Valid("r-0123456789ABCDEF"));
    }

    /// A run with the enemies' and breaks' lines (T-1074) uploads like any
    /// other: the site reads past them, keeps the file whole and serves
    /// it back with them, for a plugin that can play them.
    [Fact]
    public async Task ARunWithActorLines_IsAcceptedAndServedWhole()
    {
        Segment seg = TestSegment();
        string ta = await Register(A);
        string plain = RunText(seg, A, 9f, 4.5f, 2);
        var actors = new ActorSet();
        var cannibal = new ActorSample { Key = 7, Kind = "mutant_male", Look = "1.00;3f", P = new Vector3(1, 0, 8), Health = 100 };
        cannibal.Anim.Size(1, new[] { "Speed" });
        cannibal.Anim.Hash[0] = 111; cannibal.Anim.Rate[0] = 1f; cannibal.Anim.Weight[0] = 1f;
        cannibal.Anim.Held = new int[0];
        actors.Add(1f, new[] { cannibal }, 1, true);
        actors.AddBreak(2f, WorldBreak.Panel, new Vector3(1, 0, 9), 17, new Vector3(0, 0, 8));
        var sb = new RunText(256).Append(plain);
        new AttemptLines(new Attempt { Actors = actors }).All(sb);
        string with = sb.ToString();
        Assert.Contains("\nx|0|", with);
        Assert.Contains("\nw|", with);
        await Upload(ta, Bundle(seg, with));

        List<BoardEntry> board = SiteBoard.Parse(await _http.GetStringAsync(SiteBoard.Url("", seg.Id, seg.RouteFingerprint())));
        Assert.Single(board);
        string run = Encoding.UTF8.GetString(RunPack.Unpack(await _http.GetByteArrayAsync(SiteBoard.RunFileUrl("", board[0].RunId)), RunPack.MaxText));
        Attempt back = AttemptFormat.Parse(run.Split('\n'));
        Assert.Equal(9f, back.Duration, 3);
        Assert.Single(back.Actors.Actors);
        Assert.Equal(0, back.Actors.Breaks[0].By);
    }

    [Fact]
    public async Task BoardText_EachRunnersBest_ForThePlugin()
    {
        Segment seg = TestSegment();
        string ta = await Register(A), tb = await Register(B);
        await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 4f, 1), RunText(seg, A, 9f, 4.5f, 2)));
        await Upload(tb, Bundle(seg, RunText(seg, B, 9.5f, 3.5f)));

        string url = SiteBoard.Url("", seg.Id, seg.RouteFingerprint());
        List<BoardEntry> board = SiteBoard.Parse(await _http.GetStringAsync(url));
        Assert.Equal(2, board.Count);
        Assert.Equal(A, board[0].RunnerId);
        Assert.Equal(new[] { 4.5f, 9f }, board[0].Splits);
        Assert.Equal(B, board[1].RunnerId);

        // The run file behind an entry is an ordinary .run (the ghost).
        string run = Encoding.UTF8.GetString(RunPack.Unpack(await _http.GetByteArrayAsync(SiteBoard.RunFileUrl("", board[0].RunId)), RunPack.MaxText));
        Assert.Equal(9f, AttemptFormat.Parse(run.Split('\n')).Duration, 3);

        // Another route, or no spot at all: an empty board, not an error.
        Assert.Empty(SiteBoard.Parse(await _http.GetStringAsync(SiteBoard.Url("", seg.Id, "other"))));
        Assert.Empty(SiteBoard.Parse(await _http.GetStringAsync(SiteBoard.Url("", "s-none", "x"))));
    }

    [Fact]
    public async Task Board_MarksARunFromAModApiSession()
    {
        Segment seg = TestSegment();
        string ta = await Register(A);
        string tb = await Register(B);
        await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 4f, 1, modApi: true)));
        await Upload(tb, Bundle(seg, RunText(seg, B, 11f, 4f, 2)));
        JsonObject spot = await _http.GetFromJsonAsync<JsonObject>("/api/spots/" + seg.Id);
        var board = spot["routes"][0]["board"].AsArray();
        Assert.Equal(2, board.Count);
        Assert.True(board[0]["modApi"]?.GetValue<bool>() ?? false);
        Assert.Null(board[1]["modApi"]);
    }

    /// T-1597: our own replay patch was stamped as a mod; the board leaves out that name alone, the run keeps it.
    [Fact]
    public async Task Board_LeavesOutOurOwnPatchFromTheMods()
    {
        Segment seg = TestSegment();
        string ta = await Register(A);
        string tb = await Register(B);
        string own = "flags|Mods Detected: forestoverlay.nightswap";
        await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 4f, 1).Replace("duration|", own + "\n" + "duration|")));
        await Upload(tb, Bundle(seg, RunText(seg, B, 11f, 4f, 2).Replace("duration|", own + ", Foo.dll" + "\n" + "duration|")));
        JsonObject spot = await _http.GetFromJsonAsync<JsonObject>("/api/spots/" + seg.Id);
        var board = spot["routes"][0]["board"].AsArray();
        Assert.Null(board[0]["mods"]);
        Assert.Equal("Foo.dll", board[1]["mods"]?.GetValue<string>());
        string saved = await _http.GetStringAsync("/api/runs/" + board[0]["id"] + "/file");
        Assert.Contains(own, saved);
    }

    [Fact]
    public async Task Board_NamesTheModsOfARun()
    {
        Segment seg = TestSegment();
        string ta = await Register(A);
        string tb = await Register(B);
        string text = RunText(seg, A, 10f, 4f, 1).Replace("duration|", "flags|Mods Detected: Cool Cheats, Foo.dll" + "\n" + "duration|");
        await Upload(ta, Bundle(seg, text));
        await Upload(tb, Bundle(seg, RunText(seg, B, 11f, 4f, 2)));
        JsonObject spot = await _http.GetFromJsonAsync<JsonObject>("/api/spots/" + seg.Id);
        var board = spot["routes"][0]["board"].AsArray();
        Assert.Equal(2, board.Count);
        Assert.Equal("Cool Cheats, Foo.dll", board[0]["mods"]?.GetValue<string>());
        Assert.Null(board[1]["mods"]);
    }

    [Fact]
    public async Task WebsiteSpots_ListAndFoseg_ForThePlugin()
    {
        Segment seg = TestSegment();
        string ta = await Register(A);
        await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 4f, 1)));

        List<SiteSpot> list = SiteSpots.Parse(await _http.GetStringAsync(SiteSpots.ListUrl("", null)));
        SiteSpot spot = Assert.Single(list);
        Assert.Equal(seg.Id, spot.Id);
        Assert.Equal(1, spot.Runs);

        // The spot as a .foseg: the same route, so the board matches in game.
        string text = await _http.GetStringAsync(SiteSpots.FileUrl("", seg.Id));
        SegmentBundle b = SegmentBundle.Parse(text, out string error, null);
        Assert.NotNull(b);
        Assert.Equal(seg.RouteFingerprint(), b.Segment.RouteFingerprint());
        Assert.Empty(b.Attempts);

        var none = await _http.GetAsync(SiteSpots.FileUrl("", "s-none"));
        Assert.Equal(HttpStatusCode.NotFound, none.StatusCode);
    }

    [Fact]
    public async Task StartState_KeptPerRoute_WhenItsHashMatches()
    {
        var state = new SavestateFile { Name = "boost", Level = "TheForest", Data = "level data 1" };
        string stateText = state.Write();
        Segment seg = TestSegment();
        seg.StartState = Segment.HashText(state.Data);
        string ta = await Register(A), tb = await Register(B);

        // Uploaded without its state: the site asks its owner for it.
        var first = await (await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 4f, 1)))).Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal("wanted", first["startstate"]?.GetValue<string>());
        Assert.Null(SegmentBundle.Parse(await _http.GetStringAsync(SiteSpots.FileUrl("", seg.Id)), out _, null).StartState);

        // Not the owner: never asked, and a state sent is not kept.
        var bb = new SegmentBundle { Segment = seg, Exported = "now", PluginVersion = "test", StartState = stateText };
        bb.Attempts.Add(RunText(seg, B, 11f, 4f, 4));
        var notOwner = await (await Upload(tb, bb.Write())).Content.ReadFromJsonAsync<JsonObject>();
        Assert.Null(notOwner["startstate"]?.GetValue<string>());
        Assert.Null(SegmentBundle.Parse(await _http.GetStringAsync(SiteSpots.FileUrl("", seg.Id)), out _, null).StartState);

        // Another state than the route was timed from is refused.
        var wrong = new SavestateFile { Name = "boost", Level = "TheForest", Data = "level data 2" };
        var b = new SegmentBundle { Segment = seg, Exported = "now", PluginVersion = "test", StartState = wrong.Write() };
        b.Attempts.Add(RunText(seg, A, 10f, 4f, 1));
        var refused = await (await Upload(ta, b.Write())).Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal("wanted", refused["startstate"]?.GetValue<string>());
        Assert.Contains(refused["skipped"].AsArray(), x => x.GetValue<string>().Contains("start state"));

        // The matching one is kept and comes with the spot's .foseg.
        b.StartState = stateText;
        var stored = await (await Upload(ta, b.Write())).Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal("stored", stored["startstate"]?.GetValue<string>());
        SegmentBundle got = SegmentBundle.Parse(await _http.GetStringAsync(SiteSpots.FileUrl("", seg.Id)), out _, null);
        Assert.Equal(stateText, got.StartState);
        Assert.Equal(seg.RouteFingerprint(), got.Segment.RouteFingerprint());

        // Kept: later uploads are not asked again.
        var later = await (await Upload(ta, Bundle(seg, RunText(seg, A, 9f, 4f, 2)))).Content.ReadFromJsonAsync<JsonObject>();
        Assert.Null(later["startstate"]?.GetValue<string>());

        // A teleport-only spot is never asked for one.
        Segment plain = TestSegment("s-0123456789cd");
        var p = await (await Upload(ta, Bundle(plain, RunText(plain, A, 10f, 4f, 3)))).Content.ReadFromJsonAsync<JsonObject>();
        Assert.Null(p["startstate"]?.GetValue<string>());

        // Deleting the spot (an admin: B has a run on it) takes its state with it.
        var del = new HttpRequestMessage(HttpMethod.Delete, "/api/admin/spots/" + seg.Id);
        del.Headers.Add("X-Admin-Token", "admin-secret");
        Assert.Equal(HttpStatusCode.OK, (await _http.SendAsync(del)).StatusCode);
        Assert.Empty(Directory.GetFiles(Path.Combine(_data, "startstates")));
    }

    // I-0330: a version per spot in the list, for the game to see a stale copy with one request.
    [Fact]
    public async Task SpotList_VersionChangesWithTheFoseg()
    {
        var state = new SavestateFile { Name = "boost", Level = "TheForest", Data = "level data 1" };
        Segment seg = TestSegment();
        seg.StartState = Segment.HashText(state.Data);
        string ta = await Register(A);
        async Task<string> Version()
        {
            string list = await _http.GetStringAsync(SiteSpots.ListUrl("", null));
            Assert.Single(SiteSpots.Parse(list));   // a plugin that knows no version line reads the same spot
            string line = Assert.Single(list.Split('\n'), l => l.StartsWith("version|"));
            Assert.Matches("^version\\|" + seg.Id + "\\|[0-9a-f]{16}$", line);
            return line;
        }

        await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 4f, 1)));
        string first = await Version();
        // Another run changes the list, not the spot's file.
        await Upload(ta, Bundle(seg, RunText(seg, A, 9f, 4f, 2)));
        Assert.Equal(first, await Version());

        // The start state arriving does, with the same route hash.
        var b = new SegmentBundle { Segment = seg, Exported = "now", PluginVersion = "test", StartState = state.Write() };
        b.Attempts.Add(RunText(seg, A, 8f, 4f, 3));
        Assert.Equal(HttpStatusCode.OK, (await Upload(ta, b.Write())).StatusCode);
        string withState = await Version();
        Assert.NotEqual(first, withState);

        // And a rename by the owner.
        seg.Name = "Renamed dash";
        await Upload(ta, Bundle(seg, RunText(seg, A, 7f, 4f, 4)));
        Assert.NotEqual(withState, await Version());
    }

    // T-0638: a run file's official run on a spot makes a route of its own
    // (the category's end, no state kept); ?state= still finds the save.
    [Fact]
    public async Task Foseg_ByState_FindsTheRouteThatHoldsIt()
    {
        var state = new SavestateFile { Name = "boost", Level = "TheForest", Data = "level data 1" };
        string stateText = state.Write();
        Segment seg = TestSegment();
        seg.StartState = Segment.HashText(state.Data);
        string ta = await Register(A);
        var b = new SegmentBundle { Segment = seg, Exported = "now", PluginVersion = "test", StartState = stateText };
        b.Attempts.Add(RunText(seg, A, 10f, 4f, 1));
        await Upload(ta, b.Write());

        Segment run = TestSegment();
        run.StartState = seg.StartState;
        TriggerParser.Parse("event end-button", out run.End);
        Assert.NotEqual(seg.RouteFingerprint(), run.RouteFingerprint());
        await Upload(ta, Bundle(run, RunText(run, A, 12f, 4f, 2)));

        // The newest route has no state: ?state= has it, and so does the plain
        // read (T-0734: the newest route's own start hash stands in for ?state=).
        SegmentBundle plain = SegmentBundle.Parse(await _http.GetStringAsync(SiteSpots.FileUrl("", seg.Id)), out _, null);
        Assert.Equal(stateText, plain.StartState);
        Assert.Equal(seg.RouteFingerprint(), plain.Segment.RouteFingerprint());
        SegmentBundle got = SegmentBundle.Parse(await _http.GetStringAsync(SiteSpots.FileUrl("", seg.Id, seg.StartState)), out _, null);
        Assert.Equal(stateText, got.StartState);
        Assert.Equal(seg.RouteFingerprint(), got.Segment.RouteFingerprint());
        // Another hash: the current route, as without it.
        Assert.Null(SegmentBundle.Parse(await _http.GetStringAsync(SiteSpots.FileUrl("", seg.Id, new string('0', 64))), out _, null).StartState);
    }

    // T-0734: a plain read never borrows a save made for another start: the
    // newest route names a start the site holds no save for, so it comes as
    // it is, without the older route's state.
    [Fact]
    public async Task Foseg_Plain_KeepsTheNewestRouteWhenItsStartHasNoSave()
    {
        var state = new SavestateFile { Name = "boost", Level = "TheForest", Data = "level data 1" };
        Segment seg = TestSegment();
        seg.StartState = Segment.HashText(state.Data);
        string ta = await Register(A);
        var b = new SegmentBundle { Segment = seg, Exported = "now", PluginVersion = "test", StartState = state.Write() };
        b.Attempts.Add(RunText(seg, A, 10f, 4f, 1));
        await Upload(ta, b.Write());

        Segment other = TestSegment();
        other.StartState = new string('1', 64);
        TriggerParser.Parse("event end-button", out other.End);
        await Upload(ta, Bundle(other, RunText(other, A, 12f, 4f, 2)));

        SegmentBundle plain = SegmentBundle.Parse(await _http.GetStringAsync(SiteSpots.FileUrl("", seg.Id)), out _, null);
        Assert.Null(plain.StartState);
        Assert.Equal(other.RouteFingerprint(), plain.Segment.RouteFingerprint());
    }

    [Fact]
    public async Task OwnersRenameReachesTheSite_OthersDoNot()
    {
        Segment seg = TestSegment();
        string ta = await Register(A), tb = await Register(B);
        await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 4f, 1)));

        // The owner renames it in game and runs again.
        seg.Name = "Renamed dash"; seg.Category = "Mine"; seg.Notes = "new description";
        await Upload(ta, Bundle(seg, RunText(seg, A, 9f, 4f, 2)));
        // Someone else's copy under the same id changes nothing.
        seg.Name = "Stolen"; seg.Notes = "theirs";
        await Upload(tb, Bundle(seg, RunText(seg, B, 9.5f, 4f, 3)));

        JsonNode spot = (await _http.GetFromJsonAsync<JsonArray>("/api/spots")).Single(s => s["id"].GetValue<string>() == seg.Id);
        Assert.Equal("Renamed dash", spot["name"].GetValue<string>());
        Assert.Equal("Mine", spot["category"].GetValue<string>());
        Assert.Equal("Runner 0000", spot["by"].GetValue<string>());
        var detail = await _http.GetFromJsonAsync<JsonObject>("/api/spots/" + seg.Id);
        Assert.Equal("new description", detail["notes"].GetValue<string>());
        Assert.Equal("Runner 0000", detail["by"].GetValue<string>());
    }

    [Fact]
    public async Task SpotsTextNamesTheOwner_WhoseEditedRouteBecomesTheSpot()
    {
        // T-0265: the plugin adds a runner's own spot back as theirs, by the
        // owner the list names; their upload of an edited copy (same id, their
        // token) is the spot again, not a copy.
        Segment seg = TestSegment();
        string ta = await Register(A), tb = await Register(B);
        await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 4f, 1)));
        await Upload(tb, Bundle(seg, RunText(seg, B, 9f, 4f, 2)));

        SiteSpot listed = SiteSpots.Parse(await _http.GetStringAsync("/api/spots.txt")).Single(s => s.Id == seg.Id);
        Assert.Equal(A, listed.Owner);

        seg.End = new Trigger { Kind = TriggerKind.Zone, Position = new Vector3(0, 0, 45), Radius = 3 };
        seg.Name = "Edited dash";
        Assert.Equal(HttpStatusCode.OK, (await Upload(ta, Bundle(seg, RunText(seg, A, 11f, 4f, 3)))).StatusCode);

        SegmentBundle got = SegmentBundle.Parse(await _http.GetStringAsync(SiteSpots.FileUrl("", seg.Id)), out _, null);
        Assert.Equal(seg.RouteFingerprint(), got.Segment.RouteFingerprint());
        Assert.Equal("Edited dash", got.Segment.Name);
        Assert.True(SiteSpots.SameAsCopy(got.Segment, seg));
        listed = SiteSpots.Parse(await _http.GetStringAsync("/api/spots.txt")).Single(s => s.Id == seg.Id);
        Assert.Equal(A, listed.Owner);
        Assert.Equal("Edited dash", listed.Name);
    }

    // The tool saves a new-game category's runs under a spot of its own: in no
    // list a runner sees (/api/me/best too: AttemptTests), still in /admin's.
    [Fact]
    public async Task ANewGameCategorysSpot_IsInNoListButTheAdmins()
    {
        Segment seg = TestSegment(), game = TestSegment(OwnRunData.SegmentId("any-normal"));
        string ta = await Register(A);
        await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 4f, 1)));
        Assert.Equal(HttpStatusCode.OK, (await Upload(ta, Bundle(game, RunText(game, A, 9f, 4f, 2)))).StatusCode);

        static IEnumerable<string> Ids(string json) => JsonNode.Parse(json)!.AsArray().Select(s => (string)s!["id"]);
        Assert.Equal(new[] { seg.Id }, Ids(await _http.GetStringAsync("/api/spots")));
        Assert.Equal(new[] { seg.Id }, SiteSpots.Parse(await _http.GetStringAsync("/api/spots.txt")).Select(s => s.Id));
        Assert.Equal(HttpStatusCode.OK, (await _http.GetAsync("/api/spots/" + game.Id)).StatusCode);   // its page and runs stay

        Assert.Equal(HttpStatusCode.Forbidden, (await _http.GetAsync("/api/admin/spots")).StatusCode);
        var ask = new HttpRequestMessage(HttpMethod.Get, "/api/admin/spots");
        ask.Headers.Add("X-Admin-Token", "admin-secret");
        Assert.Equal(new[] { game.Id, seg.Id }.Order(), Ids(await (await _http.SendAsync(ask)).Content.ReadAsStringAsync()).Order());
    }

    // T-1321: the game sends its runner's edits of a spot already on the
    // site by themselves - the segment with no attempts.
    private static Segment Moved(float endZ, string name = "Test dash")
    {
        Segment s = TestSegment();
        s.Name = name;
        s.End = new Trigger { Kind = TriggerKind.Zone, Position = new Vector3(0, 0, endZ), Radius = 3 };
        return s;
    }

    private async Task<SiteSpot> Listed(string id, string asker = null) =>
        SiteSpots.Parse(await _http.GetStringAsync(SiteSpots.ListUrl("", asker))).SingleOrDefault(s => s.Id == id);

    private async Task<Segment> SpotNow(string id) =>
        SegmentBundle.Parse(await _http.GetStringAsync(SiteSpots.FileUrl("", id)), out _, null).Segment;

    [Fact]
    public async Task TheOwnersEditsArriveWithoutARun()
    {
        string ta = await Register(A), tb = await Register(B);
        Segment old = TestSegment();
        await Upload(ta, Bundle(old, RunText(old, A, 10f, 4f, 1)));

        // Renamed: the same route, so its runs stay on the board.
        Segment renamed = TestSegment();
        renamed.Name = "Renamed dash";
        var sent = await Upload(ta, Bundle(renamed));
        Assert.Equal(HttpStatusCode.OK, sent.StatusCode);
        var answer = await sent.Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal("taken", answer["spot"]?.GetValue<string>());
        Assert.Empty(answer["added"].AsArray());
        SiteSpot listed = await Listed(old.Id);
        Assert.Equal(("Renamed dash", 1, 10f), (listed.Name, listed.Runs, listed.Best));

        // A moved zone: the new route is the spot, listed with no times yet; the runs keep theirs.
        Segment moved = Moved(45);
        Assert.Equal(HttpStatusCode.OK, (await Upload(ta, Bundle(moved))).StatusCode);
        Assert.Equal(moved.RouteFingerprint(), (await SpotNow(old.Id)).RouteFingerprint());
        listed = await Listed(old.Id);
        Assert.Equal((0, true, A), (listed.Runs, float.IsNaN(listed.Best), listed.Owner));
        Assert.Single(SiteBoard.Parse(await _http.GetStringAsync(SiteBoard.Url("", old.Id, old.RouteFingerprint(), null))));

        // Someone who has the older copy still runs that one: it does not bring the old zones back.
        Assert.Equal(HttpStatusCode.OK, (await Upload(tb, Bundle(old, RunText(old, B, 9f, 4f, 2)))).StatusCode);
        Assert.Equal(moved.RouteFingerprint(), (await SpotNow(old.Id)).RouteFingerprint());

        // Nor does the owner's own run with the older copy (their other PC): not its zones, not its name.
        await Upload(ta, Bundle(Moved(45, "Newest name")));
        Assert.Equal(HttpStatusCode.OK, (await Upload(ta, Bundle(old, RunText(old, A, 8f, 4f, 4)))).StatusCode);
        Assert.Equal(moved.RouteFingerprint(), (await SpotNow(old.Id)).RouteFingerprint());
        Assert.Equal("Newest name", (await Listed(old.Id)).Name);
        await Upload(ta, Bundle(moved, RunText(moved, A, 8f, 4f, 5)));
        Assert.Equal("Newest name", (await SpotNow(old.Id)).Name);

        // The owner's run on zones the site has not seen moves it: the run came before the edit did.
        Segment again = Moved(50);
        Assert.Equal(HttpStatusCode.OK, (await Upload(ta, Bundle(again, RunText(again, A, 12f, 4f, 3)))).StatusCode);
        Assert.Equal(again.RouteFingerprint(), (await SpotNow(old.Id)).RouteFingerprint());
        Assert.Equal(1, (await Listed(old.Id)).Runs);
    }

    [Fact]
    public async Task ASpotWithNoRunIsTakenFromItsOwnerOnly_AndNeverPutsOneHere()
    {
        string ta = await Register(A), tb = await Register(B);
        Segment seg = TestSegment();

        var unknown = await Upload(ta, Bundle(seg));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, unknown.StatusCode);
        Assert.Contains("not on the site", await unknown.Content.ReadAsStringAsync());
        Assert.Null(await Listed(seg.Id));

        await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 4f, 1)));
        var theirs = await Upload(tb, Bundle(Moved(45, "Stolen")));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, theirs.StatusCode);
        Assert.Contains("not your spot", await theirs.Content.ReadAsStringAsync());
        Assert.Equal("Test dash", (await Listed(seg.Id)).Name);
        Assert.Equal(seg.RouteFingerprint(), (await SpotNow(seg.Id)).RouteFingerprint());
        Assert.Equal(HttpStatusCode.Unauthorized, (await Upload(null, Bundle(seg))).StatusCode);
    }

    [Fact]
    public async Task AnEditedStartIsAskedForAndKept()
    {
        string ta = await Register(A);
        Segment seg = TestSegment();
        await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 4f, 1)));

        var state = new SavestateFile { Name = "new start", Level = "TheForest", Data = "level data 3" };
        seg.StartState = Segment.HashText(state.Data);
        var asked = await (await Upload(ta, Bundle(seg))).Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal("wanted", asked["startstate"]?.GetValue<string>());

        string again = SiteProtocol.StartStateResend(Bundle(seg), state.Write(), out string why);
        Assert.NotNull(again);
        var kept = await (await Upload(ta, again)).Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal("stored", kept["startstate"]?.GetValue<string>());
        Assert.Equal(state.Write(), SegmentBundle.Parse(await _http.GetStringAsync(SiteSpots.FileUrl("", seg.Id)), out _, null).StartState);
    }

    // T-1321 / T-1059: a second install linked to the same speedrun.com account is the same maker.
    [Fact]
    public async Task ALinkedInstallEditsAndDeletesTheSpot()
    {
        var store = _factory.Services.GetRequiredService<Store>();
        string ta = await Register(A), tb = await Register(B);
        Segment seg = TestSegment();
        await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 4f, 1)));
        Assert.Equal(HttpStatusCode.Forbidden, (await DeleteSpot(tb, seg.Id)).StatusCode);

        store.LinkSrc("", A, "uAAA", "Denis");
        store.LinkSrc("", B, "uAAA", "Denis");
        Assert.Equal(B, (await Listed(seg.Id, B)).Owner);
        Assert.Equal(A, (await Listed(seg.Id)).Owner);
        Assert.Equal(A, (await Listed(seg.Id, "r-00000000000000cc")).Owner);

        Assert.Equal(HttpStatusCode.OK, (await Upload(tb, Bundle(Moved(45, "From the other PC")))).StatusCode);
        Assert.Equal("From the other PC", (await Listed(seg.Id)).Name);
        Assert.Equal(HttpStatusCode.OK, (await DeleteSpot(tb, seg.Id)).StatusCode);
        Assert.Null(await Listed(seg.Id));
    }

    [Fact]
    public async Task APolygonZoneReachesTheMapAsItsOutline()
    {
        Segment seg = TestSegment();
        Assert.True(TriggerParser.Parse("poly 5 2 -3 18 3 18 3 22 -3 22", out Trigger poly));
        seg.Checkpoints[0] = poly;
        string ta = await Register(A);
        Assert.Equal(HttpStatusCode.OK, (await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 4f, 1)))).StatusCode);

        var detail = await _http.GetFromJsonAsync<JsonObject>("/api/spots/" + seg.Id);
        JsonNode route = detail["routes"][0];
        Assert.Equal(seg.RouteFingerprint(), route["route"].GetValue<string>());
        JsonNode check = route["checks"][0];
        Assert.Equal("poly", check["kind"].GetValue<string>());
        Assert.Equal(4, check["points"].AsArray().Count);
        Assert.Equal(3.0, check["points"][1][0].GetValue<double>());
        Assert.Equal(18.0, check["points"][1][1].GetValue<double>());
        Assert.Equal(2.0, check["half"].GetValue<double>());
        Assert.Equal(5.0, check["at"][1].GetValue<double>());
        Assert.Equal(20.0, check["at"][2].GetValue<double>());
    }

    [Fact]
    public async Task Upload_ThenBoardShowsEachRunnersBest()
    {
        Segment seg = TestSegment();
        string ta = await Register(A), tb = await Register(B);

        var up = await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 4f, 1), RunText(seg, A, 9f, 4.5f, 2).Replace("Runner 0000", "Alice")));
        Assert.Equal(HttpStatusCode.OK, up.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Upload(tb, Bundle(seg, RunText(seg, B, 9.5f, 3.5f)))).StatusCode);

        var spots = await _http.GetFromJsonAsync<JsonArray>("/api/spots");
        JsonNode spot = spots.Single(s => s["id"].GetValue<string>() == seg.Id);
        Assert.Equal(3, spot["runs"].GetValue<int>());
        Assert.Equal(2, spot["runners"].GetValue<int>());
        Assert.Equal(9.0, spot["best"].GetValue<double>());
        Assert.Equal("Alice", spot["bestBy"].GetValue<string>());   // T-1311: who holds it

        var detail = await _http.GetFromJsonAsync<JsonObject>("/api/spots/" + seg.Id);
        JsonNode route = detail["routes"][0];
        Assert.Equal(seg.RouteFingerprint(), route["route"].GetValue<string>());
        Assert.Equal("Rock", route["splitNames"][0].GetValue<string>());
        Assert.Equal("End", route["splitNames"][1].GetValue<string>());
        JsonArray board = route["board"].AsArray();
        Assert.Equal(2, board.Count);
        Assert.Equal(A, board[0]["runner"].GetValue<string>());
        Assert.Equal(9.0, board[0]["duration"].GetValue<double>());
        Assert.Equal(2, board[0]["attempts"].GetValue<int>());
        // Golds across everyone: 3.5 (B) to the rock, 4.5 (A's 9.0 - 4.5) after.
        Assert.Equal(3.5, route["bestSegments"][0].GetValue<double>());
        Assert.Equal(4.5, route["bestSegments"][1].GetValue<double>());
        Assert.Equal(8.0, route["sumOfBest"].GetValue<double>());

        long id = board[0]["id"].GetValue<long>();
        var run = await _http.GetFromJsonAsync<JsonObject>("/api/runs/" + id);
        Assert.Equal(11, run["path"].AsArray().Count);
        Assert.Equal(40.0, run["path"][10][3].GetValue<double>());
        // Only the shown channels, in the page's order (Health before Stamina).
        var state = run["state"].AsObject();
        Assert.Equal(new[] { "Health", "Stamina", "item:Soda" }, state["channels"].AsArray().Select(n => n.GetValue<string>()));
        Assert.Equal(5, state["samples"].AsArray().Count);
        Assert.Equal(new[] { 9.0, 100, 60, 2 }, state["samples"][4].AsArray().Select(n => n.GetValue<double>()));
        Assert.Equal(2, run["items"].AsArray().Count);
        Assert.Equal("Soda", run["items"][1][1].GetValue<string>());
        Assert.Equal(2, run["items"][1][2].GetValue<int>());
        Assert.Equal("Crafted: Bomb", run["events"][0][2].GetValue<string>());
        Assert.Equal(4.0, run["events"][0][5].GetValue<double>());
        Assert.Equal("Log cabin", run["buildings"][0][2].GetValue<string>());
        Assert.Equal(90.0, run["buildings"][0][6].GetValue<double>());
        // The maps' extras: the event's group (its colour), each box's centre,
        // tilt, and a blueprint's end - when it was finished at that place.
        Assert.Equal("items", run["events"][0][6].GetValue<string>());
        Assert.Equal(2, run["buildings"].AsArray().Count);
        Assert.Equal(6.0, run["buildings"][0][15].GetValue<double>());
        Assert.Null(run["buildings"][1][15]);
        Assert.Equal(2.5, run["buildings"][1][11].GetValue<double>());
        Assert.Equal(0.5, run["buildings"][1][12].GetValue<double>());
        Assert.Equal(2.0, run["buildings"][1][13].GetValue<double>());
        // A run from before load-removed time: no LRT to show.
        Assert.Null(run["lrt"]);
        Assert.Null(run["loads"]);
        var every = await _http.GetFromJsonAsync<JsonObject>("/api/runs/" + id + "?all=1");
        Assert.Equal(5, every["state"]["channels"].AsArray().Count);

        string file = await _http.GetStringAsync("/api/runs/" + id + "/file");
        Assert.Contains("duration|9.000", file);
    }

    [Fact]
    public async Task SpotPage_CarriesItsPreviewTags()
    {
        Segment seg = TestSegment();
        seg.Name = "Dash <to> the rock";
        string ta = await Register(A);
        Assert.Equal(HttpStatusCode.OK, (await Upload(ta, Bundle(seg, RunText(seg, A, 75.5f, 4f)))).StatusCode);

        string html = await _http.GetStringAsync("/spot/" + seg.Id);
        Assert.Contains("<title>Dash &lt;to&gt; the rock - Forest Overlay</title>", html);
        Assert.Contains("<meta property=\"og:title\" content=\"Dash &lt;to&gt; the rock - Forest Overlay\">", html);
        Assert.Contains("1 run by 1 runner, best 1:15.500 by Runner 0000", html);
        Assert.Contains("og:url\" content=\"https://forest.deter.cloud/spot/" + seg.Id, html);

        string plain = await (await _http.GetAsync("/spot/s-nothere")).Content.ReadAsStringAsync();
        Assert.DoesNotContain("og:title", plain);
        Assert.Contains("<title>Forest Overlay</title>", plain);
    }

    [Fact]
    public async Task Upload_SameAttemptTwice_IsStoredOnce()
    {
        Segment seg = TestSegment();
        string ta = await Register(A);
        string body = Bundle(seg, RunText(seg, A, 10f, 4f));
        await Upload(ta, body);
        var second = await (await Upload(ta, body)).Content.ReadFromJsonAsync<JsonObject>();
        Assert.Empty(second["added"].AsArray());
        Assert.Single(second["existing"].AsArray());
    }

    [Fact]
    public async Task Upload_Refusals()
    {
        Segment seg = TestSegment();
        string ta = await Register(A);

        Assert.Equal(HttpStatusCode.Unauthorized, (await Upload(null, Bundle(seg, RunText(seg, A, 10f, 4f)))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Upload("ft_nope", Bundle(seg, RunText(seg, A, 10f, 4f)))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Upload(ta, "not a bundle")).StatusCode);

        // Another route version, another runner's attempt: nothing stored.
        var wrongRoute = await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 4f, route: "deadbeef")));
        Assert.Equal((HttpStatusCode)422, wrongRoute.StatusCode);
        Assert.Contains("another version", await wrongRoute.Content.ReadAsStringAsync());
        Assert.Equal((HttpStatusCode)422, (await Upload(ta, Bundle(seg, RunText(seg, B, 10f, 4f)))).StatusCode);

        // ... and no route either: an upload with no good attempt leaves no empty spot.
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/spots/" + seg.Id)).StatusCode);
    }

    [Fact]
    public async Task MovedZone_IsANewRoute_OldRunsKeptApart()
    {
        Segment v1 = TestSegment();
        string ta = await Register(A);
        await Upload(ta, Bundle(v1, RunText(v1, A, 10f, 4f, 1)));

        Segment v2 = TestSegment();
        v2.End.Position = new Vector3(0, 0, 50);
        await Upload(ta, Bundle(v2, RunText(v2, A, 12f, 4f, 2)));

        var detail = await _http.GetFromJsonAsync<JsonObject>("/api/spots/" + v1.Id);
        JsonArray routes = detail["routes"].AsArray();
        Assert.Equal(2, routes.Count);
        Assert.True(routes[0]["current"].GetValue<bool>());
        Assert.Equal(v2.RouteFingerprint(), routes[0]["route"].GetValue<string>());
        Assert.Equal(12.0, routes[0]["board"][0]["duration"].GetValue<double>());
        Assert.Equal(10.0, routes[1]["board"][0]["duration"].GetValue<double>());
    }

    [Fact]
    public async Task FarFasterThanTheBest_IsFlagged()
    {
        Segment seg = TestSegment();
        string ta = await Register(A);
        await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 4f, 1), RunText(seg, A, 10.5f, 4f, 2), RunText(seg, A, 11f, 4f, 3)));
        await Upload(ta, Bundle(seg, RunText(seg, A, 5f, 2f, 4)));

        var admin = new HttpRequestMessage(HttpMethod.Get, "/api/admin/flagged");
        Assert.Equal(HttpStatusCode.Forbidden, (await _http.SendAsync(admin)).StatusCode);
        admin = new HttpRequestMessage(HttpMethod.Get, "/api/admin/flagged");
        admin.Headers.Add("X-Admin-Token", "admin-secret");
        var flagged = await (await _http.SendAsync(admin)).Content.ReadFromJsonAsync<JsonArray>();
        Assert.Single(flagged);
        Assert.Equal(5.0, flagged[0]["duration"].GetValue<double>());
    }

    [Fact]
    public async Task NoCommunityPacks_AreShipped()
    {
        var spots = await _http.GetFromJsonAsync<JsonArray>("/api/spots");
        Assert.DoesNotContain(spots, s => s["community"].GetValue<bool>());
    }

    [Fact]
    public async Task Page_LinksHashedAssets_ApiMissesAreJson()
    {
        var page = await _http.GetAsync("/");
        string html = await page.Content.ReadAsStringAsync();
        Assert.Equal("no-cache", page.Headers.CacheControl.ToString());
        Assert.Matches(@"src=""/app\.js\?v=[0-9a-f]{10}""", html);
        Assert.Matches(@"href=""/style\.css\?v=[0-9a-f]{10}""", html);
        // The 3D view's module, loaded on demand, is versioned the same way.
        Assert.Matches(@"data-map3d-src=""/map3d\.js\?v=[0-9a-f]{10}""", html);
        // ... and the world it imports (a plain import would carry no version).
        Assert.Matches(@"data-world3d-src=""/world3d\.js\?v=[0-9a-f]{10}""", html);

        // Nothing there: the same page (its script says NOT FOUND) as a 404. Old spot ids have dots:
        // the fallback alone would take them for files.
        foreach (string path in new[] { "/no-such-page", "/no/such/page", "/spot", "/spot/anything", "/spot/spot.my.new-spot-3/abc123",
                                        "/category/no-such-board", "/attempt", "/attempt/not-an-id", "/practice/x", "/compare/x" })
        {
            var none = await _http.GetAsync(path);
            Assert.True(none.StatusCode == HttpStatusCode.NotFound, path + ": " + none.StatusCode);
            Assert.Equal("no-cache", none.Headers.CacheControl.ToString());
            Assert.Equal(html, await none.Content.ReadAsStringAsync());
            Assert.Equal(HttpStatusCode.NotFound, (await _http.SendAsync(new HttpRequestMessage(HttpMethod.Head, path))).StatusCode);
        }
        // A link checker asks with HEAD: a page answers it as it does GET.
        foreach (string path in new[] { "/", "/practice", "/compare", "/install", "/about", "/signin", "/admin", "/admin/runners", "/attempt/a-00000000000000fe" })
        {
            var head = await _http.SendAsync(new HttpRequestMessage(HttpMethod.Head, path));
            Assert.True(head.StatusCode == HttpStatusCode.OK, "HEAD " + path + ": " + head.StatusCode);
        }
        Assert.Equal(html, await _http.GetStringAsync("/admin"));
        Assert.Equal(html, await _http.GetStringAsync("/admin/runners"));
        foreach (string path in new[] { "/practice", "/install", "/signin" }) Assert.Equal(html, await _http.GetStringAsync(path));
        Assert.Equal(html, await _http.GetStringAsync("/about"));   // INSTALL's old name: redirected
        Assert.Matches(@"href=""/old\.css\?v=[0-9a-f]{10}""", html);
        var missing = await _http.GetAsync("/api/nope");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Contains("no such endpoint", await missing.Content.ReadAsStringAsync());

        foreach (string name in new[] { @"/app\.js", @"/map3d\.js", @"/style\.css" })
        {
            var asset = await _http.GetAsync(System.Text.RegularExpressions.Regex.Match(html, name + @"\?v=[0-9a-f]{10}").Value);
            Assert.Contains("immutable", asset.Headers.CacheControl.ToString());
        }
        Assert.Contains("immutable", (await _http.GetAsync("/vendor/three-0.170.0.module.min.js?v=0.170.0")).Headers.CacheControl.ToString());
        // Another build's address (a tab open since before a deploy) is answered, never kept: a roll back links it again.
        var another = await _http.GetAsync("/map3d.js?v=747dec75a9");
        Assert.Equal(HttpStatusCode.OK, another.StatusCode);
        Assert.Equal("no-cache", another.Headers.CacheControl.ToString());
    }

    [Fact]
    public async Task Installer_IsServedAsText()
    {
        // `irm .../install.ps1 | iex` needs the script as text, not the page (T-0529).
        var r = await _http.GetAsync("/install.ps1");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal("text/plain", r.Content.Headers.ContentType.MediaType);
        string body = await r.Content.ReadAsStringAsync();
        Assert.Contains("BepInEx", body);
        Assert.DoesNotContain("<html", body);
    }

    [Fact]
    public async Task Submission_ReachesTheAuthor()
    {
        string ta = await Register(A);
        var r = await Upload(ta, Bundle(TestSegment("s-bbbbbbbbbbbb")), "/api/submissions");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);

        var list = new HttpRequestMessage(HttpMethod.Get, "/api/admin/submissions");
        list.Headers.Add("X-Admin-Token", "admin-secret");
        var subs = await (await _http.SendAsync(list)).Content.ReadFromJsonAsync<JsonArray>();
        Assert.Equal("s-bbbbbbbbbbbb", subs[0]["segment"].GetValue<string>());
    }

    private async Task<JsonNode> Admin(string path)
    {
        var msg = new HttpRequestMessage(HttpMethod.Get, path);
        msg.Headers.Add("X-Admin-Token", "admin-secret");
        var r = await _http.SendAsync(msg);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return await r.Content.ReadFromJsonAsync<JsonNode>();
    }

    [Fact]
    public async Task Submission_SecondSubmitReplacesTheWaitingOne()
    {
        string ta = await Register(A);
        var seg = TestSegment("s-cccccccccccc");
        var first = await (await Upload(ta, Bundle(seg), "/api/submissions")).Content.ReadFromJsonAsync<JsonObject>();
        Assert.False(first["replaced"].GetValue<bool>());

        seg.Name = "Test dash, fixed";
        var second = await (await Upload(ta, Bundle(seg), "/api/submissions")).Content.ReadFromJsonAsync<JsonObject>();
        Assert.True(second["replaced"].GetValue<bool>());
        Assert.Equal(first["id"].GetValue<long>(), second["id"].GetValue<long>());

        var subs = (await Admin("/api/admin/submissions")).AsArray();
        Assert.Single(subs);
        Assert.Equal("Test dash, fixed", subs[0]["name"].GetValue<string>());
        Assert.Equal("Runner", subs[0]["runnerName"].GetValue<string>());
        Assert.False(subs[0]["startState"].GetValue<bool>());

        // Once the author has decided, a new submit is a new entry.
        var set = new HttpRequestMessage(HttpMethod.Post, "/api/admin/submissions/" + first["id"] + "/rejected");
        set.Headers.Add("X-Admin-Token", "admin-secret");
        Assert.Equal(HttpStatusCode.OK, (await _http.SendAsync(set)).StatusCode);
        var third = await (await Upload(ta, Bundle(seg), "/api/submissions")).Content.ReadFromJsonAsync<JsonObject>();
        Assert.False(third["replaced"].GetValue<bool>());
        Assert.Equal(2, (await Admin("/api/admin/submissions")).AsArray().Count);
    }

    [Fact]
    public async Task Submission_RefusesOldIdsAndAttempts()
    {
        string ta = await Register(A);
        var old = await Upload(ta, Bundle(TestSegment("spot.my.new-spot-3")), "/api/submissions");
        Assert.Equal(HttpStatusCode.BadRequest, old.StatusCode);
        Assert.Contains("Duplicate", await old.Content.ReadAsStringAsync());

        var seg = TestSegment("s-dddddddddddd");
        var timed = await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 5f)), "/api/submissions");
        Assert.Equal(HttpStatusCode.BadRequest, timed.StatusCode);
    }

    private async Task<HttpResponseMessage> AdminSend(HttpMethod method, string path, string token = "admin-secret", string body = null)
    {
        var msg = new HttpRequestMessage(method, path);
        msg.Headers.Add("X-Admin-Token", token);
        if (body != null) msg.Content = new StringContent(body, Encoding.UTF8, "text/plain");
        return await _http.SendAsync(msg);
    }

    [Fact]
    public async Task Admins_OwnerMakesAndRevokesTokens_ChangesAreLogged()
    {
        var made = await (await AdminSend(HttpMethod.Post, "/api/admin/admins", body: "maks")).Content.ReadFromJsonAsync<JsonObject>();
        string token = made["token"].GetValue<string>();
        Assert.StartsWith("fa_", token);

        var me = await (await AdminSend(HttpMethod.Get, "/api/admin/check", token)).Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal("maks", me["name"].GetValue<string>());
        Assert.False(me["owner"].GetValue<bool>());

        // An admin does the work, but cannot manage admins.
        string ta = await Register(A);
        Assert.Equal(HttpStatusCode.OK, (await AdminSend(HttpMethod.Post, "/api/admin/runners/" + A + "/ban", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await AdminSend(HttpMethod.Get, "/api/admin/admins", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await AdminSend(HttpMethod.Post, "/api/admin/admins", token, "x")).StatusCode);

        var log = (await Admin("/api/admin/log")).AsArray();
        Assert.Contains(log, l => l["admin"].GetValue<string>() == "maks" && l["action"].GetValue<string>().EndsWith("/ban")
                                  && l["status"].GetValue<long>() == 200);
        Assert.Contains(log, l => l["admin"].GetValue<string>() == "owner" && l["action"].GetValue<string>() == "POST /api/admin/admins");

        Assert.Equal(HttpStatusCode.OK, (await AdminSend(HttpMethod.Delete, "/api/admin/admins/" + made["id"])).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await AdminSend(HttpMethod.Get, "/api/admin/check", token)).StatusCode);
        Assert.True((await Admin("/api/admin/admins")).AsArray()[0]["revoked"].GetValue<bool>());
    }

    [Fact]
    public async Task Admin_DeletesARunnersSpot_NotACommunityOne()
    {
        string ta = await Register(A);
        var seg = TestSegment("s-eeeeeeeeeeee");
        await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 5f), RunText(seg, A, 11f, 5f, 1)));
        Assert.Equal(HttpStatusCode.OK, (await _http.GetAsync("/api/spots/s-eeeeeeeeeeee")).StatusCode);

        var del = await AdminSend(HttpMethod.Delete, "/api/admin/spots/s-eeeeeeeeeeee");
        Assert.Equal(2, (await del.Content.ReadFromJsonAsync<JsonObject>())["runs"].GetValue<int>());
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/spots/s-eeeeeeeeeeee")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await AdminSend(HttpMethod.Delete, "/api/admin/spots/s-eeeeeeeeeeee")).StatusCode);

        var pack = TestSegment("s-ffffffffffff");
        MakeCommunity(pack);
        var spots = await _http.GetFromJsonAsync<JsonArray>("/api/spots");
        var community = spots.First(s => s["community"].GetValue<bool>())["id"].GetValue<string>();
        Assert.Equal(HttpStatusCode.BadRequest, (await AdminSend(HttpMethod.Delete, "/api/admin/spots/" + community)).StatusCode);
    }

    [Fact]
    public async Task Admin_ListsRunnersAndChecksTheToken()
    {
        string ta = await Register(A);
        var seg = TestSegment();
        await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 5f)));

        Assert.True((await Admin("/api/admin/check"))["ok"].GetValue<bool>());
        var runners = (await Admin("/api/admin/runners")).AsArray();
        Assert.Single(runners);
        Assert.Equal(A, runners[0]["id"].GetValue<string>());
        Assert.Equal(1, runners[0]["runs"].GetValue<long>());
        Assert.True(runners[0]["hasToken"].GetValue<bool>());

        var wrong = new HttpRequestMessage(HttpMethod.Get, "/api/admin/check");
        wrong.Headers.Add("X-Admin-Token", "nope");
        Assert.Equal(HttpStatusCode.Forbidden, (await _http.SendAsync(wrong)).StatusCode);
    }

    [Fact]
    public async Task AerialTilesUploadByTheOwnerOnly()
    {
        byte[] Zip(params string[] names)
        {
            using var ms = new MemoryStream();
            using (var zip = new System.IO.Compression.ZipArchive(ms, System.IO.Compression.ZipArchiveMode.Create, true))
                foreach (string n in names)
                {
                    using var w = new StreamWriter(zip.CreateEntry(n).Open());
                    w.Write("jpg bytes");
                }
            return ms.ToArray();
        }
        async Task<HttpResponseMessage> Post(byte[] body, string token)
        {
            var req = new HttpRequestMessage(HttpMethod.Post, "/api/admin/aerial?clear=1") { Content = new ByteArrayContent(body) };
            req.Headers.Add("X-Admin-Token", token);
            return await _http.SendAsync(req);
        }

        Assert.Equal(HttpStatusCode.NoContent, (await _http.GetAsync("/aerial/aerial.json")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Post(Zip("canopy/6/1_2.jpg"), "wrong")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(Zip("../evil.jpg"), "admin-secret")).StatusCode);
        var ok = await Post(Zip("canopy/6/1_2.jpg", "aerial.json"), "admin-secret");
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal("jpg bytes", await _http.GetStringAsync("/aerial/canopy/6/1_2.jpg"));
        Assert.Equal(HttpStatusCode.OK, (await _http.GetAsync("/aerial/aerial.json")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/aerial/canopy/6/9_9.jpg")).StatusCode);
        // A refused upload clears and writes nothing, ?clear=1 or not
        // (security audit, 2026-10-11): not a zip, a bad name after good ones.
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(Encoding.UTF8.GetBytes("not a zip"), "admin-secret")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(Zip("canopy/6/3_4.jpg", "../evil.jpg"), "admin-secret")).StatusCode);
        Assert.Equal("jpg bytes", await _http.GetStringAsync("/aerial/canopy/6/1_2.jpg"));
        Assert.Equal(HttpStatusCode.OK, (await _http.GetAsync("/aerial/aerial.json")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/aerial/canopy/6/3_4.jpg")).StatusCode);

        // The 3D world: its own folder and names; .bin served as bytes.
        Assert.Equal(HttpStatusCode.NoContent, (await _http.GetAsync("/world/world.json")).StatusCode);
        async Task<HttpResponseMessage> PostWorld(byte[] body)
        {
            var req = new HttpRequestMessage(HttpMethod.Post, "/api/admin/world?clear=1") { Content = new ByteArrayContent(body) };
            req.Headers.Add("X-Admin-Token", "admin-secret");
            return await _http.SendAsync(req);
        }
        Assert.Equal(HttpStatusCode.BadRequest, (await PostWorld(Zip("canopy/6/1_2.jpg"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PostWorld(Zip("world.json", "m/3.bin", "t/0.jpg", "t/0.png", "c/caves_-2_5.bin", "c/caves_0_0_L.bin"))).StatusCode);
        var bin = await _http.GetAsync("/world/c/caves_-2_5.bin");
        Assert.Equal(HttpStatusCode.OK, bin.StatusCode);
        Assert.Equal("application/octet-stream", bin.Content.Headers.ContentType?.MediaType);
        Assert.Equal("jpg bytes", await _http.GetStringAsync("/aerial/canopy/6/1_2.jpg"));   // untouched
    }

    [Fact]
    public async Task WorldFilesOfAnotherBuildAreRefused()
    {
        // Files are named by index: a page holding the previous upload's
        // world.json must not get this upload's m/3.bin in its place.
        async Task Upload(string query, params (string Name, string Text)[] files)
        {
            using var ms = new MemoryStream();
            using (var zip = new System.IO.Compression.ZipArchive(ms, System.IO.Compression.ZipArchiveMode.Create, true))
                foreach (var (name, text) in files)
                {
                    using var w = new StreamWriter(zip.CreateEntry(name).Open());
                    w.Write(text);
                }
            var req = new HttpRequestMessage(HttpMethod.Post, "/api/admin/world" + query) { Content = new ByteArrayContent(ms.ToArray()) };
            req.Headers.Add("X-Admin-Token", "admin-secret");
            Assert.Equal(HttpStatusCode.OK, (await _http.SendAsync(req)).StatusCode);
        }

        await Upload("?clear=1", ("m/3.bin", "mesh A"), ("world.json", "{\"version\":1,\"build\":1790815322}"));
        Assert.Equal("mesh A", await _http.GetStringAsync("/world/m/3.bin?v=1790815322"));
        Assert.Equal("mesh A", await _http.GetStringAsync("/world/m/3.bin"));   // no version: served
        var old = await _http.GetAsync("/world/m/3.bin?v=1790000000");
        Assert.Equal(HttpStatusCode.NotFound, old.StatusCode);
        Assert.Contains("no-store", old.Headers.CacheControl?.ToString());

        // Mid-upload (?clear=1 removed the json, which goes last): no version is served.
        await Upload("?clear=1", ("m/3.bin", "mesh B"));
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/world/m/3.bin?v=1790815322")).StatusCode);
        await Upload("", ("world.json", "{\"version\":1,\"build\":1790900000}"));
        Assert.Equal("mesh B", await _http.GetStringAsync("/world/m/3.bin?v=1790900000"));
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/world/m/3.bin?v=1790815322")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _http.GetAsync("/world/world.json")).StatusCode);

        // A json without a stamp (an older export) refuses nothing.
        await Upload("", ("world.json", "{\"version\":1}"));
        Assert.Equal("mesh B", await _http.GetStringAsync("/world/m/3.bin?v=123"));
    }

    [Fact]
    public async Task WorldFilesAreServedGzipped()
    {
        // The upload gzips each .bin / .json once (Precompressed); a client
        // taking gzip gets that copy, labelled as the original.
        async Task Upload(string query, params (string Name, string Text)[] files)
        {
            using var ms = new MemoryStream();
            using (var zip = new System.IO.Compression.ZipArchive(ms, System.IO.Compression.ZipArchiveMode.Create, true))
                foreach (var (name, text) in files)
                {
                    using var w = new StreamWriter(zip.CreateEntry(name).Open());
                    w.Write(text);
                }
            var req = new HttpRequestMessage(HttpMethod.Post, "/api/admin/world" + query) { Content = new ByteArrayContent(ms.ToArray()) };
            req.Headers.Add("X-Admin-Token", "admin-secret");
            Assert.Equal(HttpStatusCode.OK, (await _http.SendAsync(req)).StatusCode);
        }
        async Task<HttpResponseMessage> Get(string url, string accept)
        {
            var req = new HttpRequestMessage(HttpMethod.Get, url);
            if (accept != null) req.Headers.TryAddWithoutValidation("Accept-Encoding", accept);
            return await _http.SendAsync(req);
        }
        static string Gunzip(byte[] b)
        {
            using var z = new System.IO.Compression.GZipStream(new MemoryStream(b), System.IO.Compression.CompressionMode.Decompress);
            using var r = new StreamReader(z);
            return r.ReadToEnd();
        }
        static string Unbrotli(byte[] b)
        {
            using var z = new System.IO.Compression.BrotliStream(new MemoryStream(b), System.IO.Compression.CompressionMode.Decompress);
            using var r = new StreamReader(z);
            return r.ReadToEnd();
        }

        string pack = string.Concat(Enumerable.Repeat("mesh bytes ", 400));
        string json = "{\"version\":2,\"build\":1790815322,\"packs\":[\"p/0.bin\"],\"pad\":\"" + new string('x', 2000) + "\"}";
        await Upload("?clear=1", ("p/0.bin", pack), ("t/0.jpg", "jpg bytes"), ("world.json", json));

        // Brotli first when the client takes it (every browser over HTTPS).
        var br = await Get("/world/p/0.bin?v=1790815322", "gzip, deflate, br, zstd");
        Assert.Equal(HttpStatusCode.OK, br.StatusCode);
        Assert.Equal("br", string.Join(",", br.Content.Headers.ContentEncoding));
        Assert.Equal("application/octet-stream", br.Content.Headers.ContentType?.MediaType);
        Assert.Contains("Accept-Encoding", br.Headers.Vary);
        Assert.Equal(pack, Unbrotli(await br.Content.ReadAsByteArrayAsync()));
        Assert.Equal("gzip", string.Join(",", (await Get("/world/p/0.bin", "gzip, br;q=0")).Content.Headers.ContentEncoding));

        var gz = await Get("/world/p/0.bin?v=1790815322", "gzip, deflate");
        Assert.Equal(HttpStatusCode.OK, gz.StatusCode);
        Assert.Equal("gzip", string.Join(",", gz.Content.Headers.ContentEncoding));
        Assert.Equal("application/octet-stream", gz.Content.Headers.ContentType?.MediaType);
        Assert.Contains("Accept-Encoding", gz.Headers.Vary);
        Assert.Contains("max-age=86400", gz.Headers.CacheControl?.ToString());
        byte[] body = await gz.Content.ReadAsByteArrayAsync();
        Assert.True(body.Length < pack.Length / 10);
        Assert.Equal(pack, Gunzip(body));

        var plain = await Get("/world/p/0.bin?v=1790815322", null);
        Assert.Empty(plain.Content.Headers.ContentEncoding);
        Assert.Contains("Accept-Encoding", plain.Headers.Vary);
        Assert.Equal(pack, await plain.Content.ReadAsStringAsync());
        Assert.Empty((await Get("/world/p/0.bin", "gzip;q=0, identity")).Content.Headers.ContentEncoding);

        var meta = await Get("/world/world.json", "gzip");
        Assert.Equal("gzip", string.Join(",", meta.Content.Headers.ContentEncoding));
        Assert.Equal("application/json", meta.Content.Headers.ContentType?.MediaType);
        Assert.Equal(json, Gunzip(await meta.Content.ReadAsByteArrayAsync()));
        // A revalidation (world.json is fetched no-cache) still answers 304.
        var again = new HttpRequestMessage(HttpMethod.Get, "/world/world.json");
        again.Headers.TryAddWithoutValidation("Accept-Encoding", "gzip");
        again.Headers.IfNoneMatch.Add(meta.Headers.ETag!);
        Assert.Equal(HttpStatusCode.NotModified, (await _http.SendAsync(again)).StatusCode);

        // Textures are never compressed; another build's ?v= is still refused.
        Assert.Empty((await Get("/world/t/0.jpg", "gzip, br")).Content.Headers.ContentEncoding);
        var old = await Get("/world/p/0.bin?v=1790000000", "gzip");
        Assert.Equal(HttpStatusCode.NotFound, old.StatusCode);
        Assert.Contains("no-store", old.Headers.CacheControl?.ToString());
        Assert.Equal(HttpStatusCode.NotFound, (await Get("/world/p/9.bin", "gzip")).StatusCode);

        // An upload over a file replaces its .gz; one too small to shrink leaves none.
        await Upload("", ("p/0.bin", "tiny"));
        Assert.Equal("tiny", await (await Get("/world/p/0.bin", null)).Content.ReadAsStringAsync());
        var tiny = await Get("/world/p/0.bin", "gzip, br");
        Assert.Empty(tiny.Content.Headers.ContentEncoding);
        Assert.Equal("tiny", await tiny.Content.ReadAsStringAsync());
    }

    [Fact]
    public void Precompressed_BackfillWritesMissingBrotliOnly()
    {
        // A world uploaded before Brotli: .gz copies only; the startup pass
        // adds the .br ones, leaves textures and tiny files alone, and a
        // second pass writes nothing.
        string dir = Path.Combine(Path.GetTempPath(), "fo-br-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(Path.Combine(dir, "b"));
            string big = Path.Combine(dir, "b", "0.bin"), small = Path.Combine(dir, "b", "1.bin"), tex = Path.Combine(dir, "t.jpg");
            File.WriteAllText(big, string.Concat(Enumerable.Repeat("mesh bytes ", 400)));
            File.WriteAllText(small, "x");
            File.WriteAllText(tex, string.Concat(Enumerable.Repeat("jpg ", 400)));
            Assert.Equal(1, Precompressed.Backfill(dir));   // big only
            Assert.True(File.Exists(big + ".br"));
            Assert.False(File.Exists(small + ".br"));
            Assert.False(File.Exists(tex + ".br"));
            Assert.Empty(Directory.GetFiles(dir, "*.tmp", SearchOption.AllDirectories));
            Assert.Equal(0, Precompressed.Backfill(dir));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Theory]
    [InlineData("gzip, deflate, br, zstd", true)]
    [InlineData("br;q=1.0, GZIP;q=0.5", true)]
    [InlineData("gzip;q=0", false)]
    [InlineData("gzip; q=0.0, *", false)]
    [InlineData("*", true)]
    [InlineData("identity", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void AcceptsGzip(string header, bool taken) => Assert.Equal(taken, Precompressed.AcceptsGzip(header));

    [Theory]
    [InlineData("gzip, deflate, br, zstd", true)]
    [InlineData("BR;q=0.9", true)]
    [InlineData("gzip, deflate", false)]
    [InlineData("br;q=0, *", false)]
    [InlineData("*", true)]
    public void AcceptsBrotli(string header, bool taken) => Assert.Equal(taken, Precompressed.Accepts(header, "br"));

    // --- security review (2026-10-01) ------------------------------------------

    [Fact]
    public async Task SecurityHeaders_OnPagesApiAndFiles()
    {
        foreach (string path in new[] { "/", "/api/spots", "/app.js", "/vendor/three-0.170.0.module.min.js?v=0.170.0" })
        {
            var r = await _http.GetAsync(path);
            Assert.Equal(HttpStatusCode.OK, r.StatusCode);
            string csp = string.Join(";", r.Headers.GetValues("Content-Security-Policy"));
            Assert.Contains("script-src 'self';", csp);
            Assert.Contains("frame-ancestors 'none'", csp);
            Assert.DoesNotContain("unsafe", csp);
            Assert.Equal("nosniff", r.Headers.GetValues("X-Content-Type-Options").Single());
            Assert.Equal("DENY", r.Headers.GetValues("X-Frame-Options").Single());
        }
        // Admin answers are never cached (security audit, 2026-10-11): a
        // refused one too.
        foreach (string token in new[] { "admin-secret", "wrong" })
        {
            var get = new HttpRequestMessage(HttpMethod.Get, "/api/admin/check");
            get.Headers.Add("X-Admin-Token", token);
            var r = await _http.SendAsync(get);
            Assert.True(r.Headers.CacheControl?.NoStore, token);
        }
        // No script from anywhere but the site: the CSP would block it.
        string root = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(root, "ForestSite", "wwwroot"))) root = Path.GetDirectoryName(root);
        root = Path.Combine(root, "ForestSite", "wwwroot");
        foreach (string js in Directory.GetFiles(root, "*.js"))
            Assert.DoesNotMatch(@"import[^;]*""https?://", File.ReadAllText(js));
    }

    // --- /compare: two YouTube runs side by side (maks, QA 1554074251831672943) ---

    [Fact]
    public async Task Compare_PageWithPreviewAndYouTubeFrameOnly()
    {
        var r = await _http.GetAsync("/compare?a=dQw4w9WgXcQ~60~1000~5000&n=Cave");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        string html = await r.Content.ReadAsStringAsync();
        Assert.Contains("<title>Compare runs", html);
        Assert.Contains("og:title", html);
        Assert.Matches(@"src=""/compare\.js\?v=[0-9a-f]{10}""", html);
        Assert.Contains(@"href=""/compare""", html);   // in the nav

        // The one frame allowed is YouTube's no-cookie player; its script
        // is not (the player is driven by postMessage).
        string csp = string.Join(";", r.Headers.GetValues("Content-Security-Policy"));
        var frame = Regex.Match(csp, @"frame-src ([^;]*);");
        Assert.True(frame.Success, csp);
        Assert.Equal("https://www.youtube-nocookie.com", frame.Groups[1].Value.Trim());
        Assert.Contains("script-src 'self';", csp);
        Assert.DoesNotContain("youtube.com/iframe_api", csp);

        string root = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(root, "ForestSite", "wwwroot"))) root = Path.GetDirectoryName(root);
        string js = File.ReadAllText(Path.Combine(root, "ForestSite", "wwwroot", "compare.js"));
        // Every YouTube address the script names is the no-cookie origin,
        // and it never adds a script element.
        foreach (Match m in Regex.Matches(js, @"https://[a-z0-9.-]*youtube[a-z0-9.-]*"))
            Assert.Equal("https://www.youtube-nocookie.com", m.Value);
        Assert.DoesNotContain("\"script\"", js);
        Assert.DoesNotContain("innerHTML", js);
    }

    [Fact]
    public async Task OriginLock_RefusesRequestsWithoutCloudflaresHeader()
    {
        Environment.SetEnvironmentVariable("FOREST_ORIGIN_SECRET", "edge-secret");
        try
        {
            using var factory = new WebApplicationFactory<Program>();
            using var http = factory.CreateClient();
            Assert.Equal(HttpStatusCode.Forbidden, (await http.GetAsync("/api/spots")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await http.GetAsync("/")).StatusCode);
            var wrong = new HttpRequestMessage(HttpMethod.Get, "/api/spots");
            wrong.Headers.Add("X-Forest-Origin", "edge-secreT");
            Assert.Equal(HttpStatusCode.Forbidden, (await http.SendAsync(wrong)).StatusCode);
            var right = new HttpRequestMessage(HttpMethod.Get, "/api/spots");
            right.Headers.Add("X-Forest-Origin", "edge-secret");
            Assert.Equal(HttpStatusCode.OK, (await http.SendAsync(right)).StatusCode);
        }
        finally { Environment.SetEnvironmentVariable("FOREST_ORIGIN_SECRET", null); }
    }

    [Fact]
    public async Task AnotherRunnersRoute_CannotRenameTheSpot()
    {
        Segment seg = TestSegment();
        seg.Notes = "A's description";
        string ta = await Register(A), tb = await Register(B);
        await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 4f, 1)));

        // B takes A's id, moves a zone (a new route) and labels it as theirs.
        // B's run is the newest, so B's route is the spot's current one.
        Segment copy = TestSegment();
        copy.End = new Trigger { Kind = TriggerKind.Zone, Position = new Vector3(0, 0, 50), Radius = 3 };
        copy.Name = "Defaced"; copy.Category = "Spam"; copy.Notes = "visit my site";
        Assert.NotEqual(seg.RouteFingerprint(), copy.RouteFingerprint());
        Assert.Equal(HttpStatusCode.OK, (await Upload(tb, Bundle(copy, RunText(copy, B, 9f, 4f, 2)))).StatusCode);

        var detail = await _http.GetFromJsonAsync<JsonObject>("/api/spots/" + seg.Id);
        Assert.Equal(copy.RouteFingerprint(), detail["routes"][0]["route"].GetValue<string>());   // B's zones, shown
        Assert.Equal("Test dash", detail["name"].GetValue<string>());
        Assert.Equal("Test", detail["category"].GetValue<string>());
        Assert.Equal("A's description", detail["notes"].GetValue<string>());
        Assert.Equal("Runner 0000", detail["by"].GetValue<string>());

        // A's later rename still reaches the whole spot, B's copy included.
        seg.Name = "Renamed dash";
        await Upload(ta, Bundle(seg, RunText(seg, A, 9.5f, 4f, 3)));
        await Upload(tb, Bundle(copy, RunText(copy, B, 8.5f, 4f, 4)));
        detail = await _http.GetFromJsonAsync<JsonObject>("/api/spots/" + seg.Id);
        Assert.Equal("Renamed dash", detail["name"].GetValue<string>());
    }

    [Fact]
    public async Task Submissions_CappedPerRunner()
    {
        string ta = await Register(A);
        for (int i = 0; i < Runs.MaxOpenSubmissions; i++)
            Assert.Equal(HttpStatusCode.OK, (await Upload(ta, Bundle(TestSegment("s-" + i.ToString("x12"))), "/api/submissions")).StatusCode);
        var over = await Upload(ta, Bundle(TestSegment("s-ffffffffffff")), "/api/submissions");
        Assert.Equal(HttpStatusCode.BadRequest, over.StatusCode);
        Assert.Contains("already waiting", await over.Content.ReadAsStringAsync());
        // A waiting one can still be fixed (it replaces itself).
        Assert.Equal(HttpStatusCode.OK, (await Upload(ta, Bundle(TestSegment("s-" + 3.ToString("x12"))), "/api/submissions")).StatusCode);
    }

    [Theory]
    [InlineData("m/1.bin", true)]
    [InlineData("c/caves_-3_12_L.bin", true)]
    [InlineData("p/12.bin", true)]
    [InlineData("p/12.bin.gz", false)]
    [InlineData("p/12.bin.br", false)]
    [InlineData("q/3.bin", true)]
    [InlineData("q/3.png", false)]
    [InlineData("b/230.bin", true)]
    [InlineData("b/1.jpg", false)]
    [InlineData("world.json.gz", false)]
    [InlineData("m/1.bin\n", false)]
    [InlineData("../m/1.bin", false)]
    [InlineData("m/../../x.bin", false)]
    [InlineData("m/\u0661.bin", false)]
    [InlineData("/etc/m/1.bin", false)]
    [InlineData("m\\1.bin", false)]
    public void WorldUploadPaths(string path, bool allowed) => Assert.Equal(allowed, UploadPath.IsWorld(path));

    // --- a runner deleting their own spot --------------------------------------------

    private async Task<HttpResponseMessage> DeleteSpot(string token, string id)
    {
        var msg = new HttpRequestMessage(HttpMethod.Delete, "/api/spots/" + id);
        if (token != null) msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _http.SendAsync(msg);
    }

    private async Task<HttpResponseMessage> AdminPost(string path)
    {
        var msg = new HttpRequestMessage(HttpMethod.Post, path);
        msg.Headers.Add("X-Admin-Token", "admin-secret");
        return await _http.SendAsync(msg);
    }

    private async Task<HttpResponseMessage> Send(HttpMethod method, string path, string token, object json = null)
    {
        var msg = new HttpRequestMessage(method, path);
        if (json != null) msg.Content = JsonContent.Create(json);
        if (token != null) msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _http.SendAsync(msg);
    }

    // T-0478: a runner moves from the Steam-id hash to a random id; their
    // rows and stored run texts follow, the token keeps working.
    [Fact]
    public async Task Rekey_MovesTheRunnersRowsAndRunTexts()
    {
        const string New = "r-0123456789abcdef";
        string ta = await Register(A), tb = await Register(B);
        var seg = TestSegment("s-eeeeeeeeeeee");
        var up = await (await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 5f)))).Content.ReadFromJsonAsync<JsonObject>();
        long runId = up["added"][0].GetValue<long>();

        Assert.Equal(HttpStatusCode.Unauthorized, (await Send(HttpMethod.Post, "/api/runner/rekey", null, new { runner = New })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, "/api/runner/rekey", ta, new { runner = "76561198000000000" })).StatusCode);
        // Someone else's id is never taken over.
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, "/api/runner/rekey", ta, new { runner = B })).StatusCode);

        var moved = await Send(HttpMethod.Post, "/api/runner/rekey", ta, new { runner = New });
        Assert.Equal(HttpStatusCode.OK, moved.StatusCode);
        // Again (the answer was lost): the same id is fine.
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, "/api/runner/rekey", ta, new { runner = New })).StatusCode);

        string file = await _http.GetStringAsync("/api/runs/" + runId + "/file");
        Assert.Contains("runner|" + New + "|", file);
        Assert.DoesNotContain(A, file);
        string board = await _http.GetStringAsync(SiteBoard.Url("", seg.Id, seg.RouteFingerprint()));
        Assert.Equal(New, Assert.Single(SiteBoard.Parse(board)).RunnerId);
        var runners = (await Admin("/api/admin/runners")).AsArray();
        Assert.DoesNotContain(runners, r => r["id"].GetValue<string>() == A);
        Assert.Contains(runners, r => r["id"].GetValue<string>() == New && r["runs"].GetValue<long>() == 1);
        // The old id is free and no longer names anyone; the log never names it.
        var log = (await Admin("/api/admin/log")).AsArray();
        Assert.DoesNotContain(log, l => l["admin"].GetValue<string>().Contains(A) || l["action"].GetValue<string>().Contains(A));

        // The token works under the new id: uploads, the owner's rename.
        Assert.Equal(HttpStatusCode.OK, (await Upload(ta, Bundle(seg, RunText(seg, New, 9f, 4f, 1)))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await DeleteSpot(tb, seg.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await DeleteSpot(ta, seg.Id)).StatusCode);
    }

    // T-1059: a reinstall registered the same person again. Linked to one
    // speedrun.com account, both ids are one row with the better time.
    [Fact]
    public async Task TwoInstallsLinkedToOneAccount_AreOneRunner_TheSlowerTimeIsNoPb()
    {
        const string C = "r-00000000000000cc";
        var hook = _factory.Services.GetRequiredService<PbWebhook>();
        FakeWebhook();
        var store = _factory.Services.GetRequiredService<Store>();
        string old = await Register(A), again = await Register(B), other = await Register(C);
        var seg = TestSegment("s-ffffffffffff");
        MakeCommunity(seg);
        string board = $"/api/spots/{seg.Id}/{seg.RouteFingerprint()}/board.txt";
        await Upload(old, Bundle(seg, RunText(seg, A, 10f, 5f)));
        await Upload(other, Bundle(seg, RunText(seg, C, 10.2f, 5f, 1)));
        await Upload(again, Bundle(seg, RunText(seg, B, 10.5f, 5f, 2).Replace("Runner 0000", "Newest name")));

        // Not linked: nothing says they are one person.
        Assert.Equal(3, SiteBoard.Parse(await _http.GetStringAsync(board)).Count);

        store.LinkSrc("", A, "uAAA", "Denis");
        store.LinkSrc("", C, "uCCC", "Other");
        Assert.Equal(3, SiteBoard.Parse(await _http.GetStringAsync(board)).Count);
        store.LinkSrc("", B, "uAAA", "Denis");

        var route = (await _http.GetFromJsonAsync<JsonObject>("/api/spots/" + seg.Id))["routes"][0];
        Assert.Equal(new[] { 10.0, 10.2 }, route["board"].AsArray().Select(r => r["duration"].GetValue<double>()));
        Assert.Equal(2, route["board"][0]["attempts"].GetValue<int>());
        var spot = Assert.Single((await _http.GetFromJsonAsync<JsonArray>("/api/spots")), s => s["id"].GetValue<string>() == seg.Id);
        Assert.Equal(2, spot["runners"].GetValue<int>());
        // T-1311: the best run's holder, by the name the spot's board shows (their newest run's).
        Assert.Equal(("Newest name", "Newest name"), (spot["bestBy"].GetValue<string>(), route["board"][0]["name"].GetValue<string>()));
        foreach (string id in new[] { A, B })
        {
            var rows = SiteBoard.Parse(await _http.GetStringAsync(board + "?runner=" + id));
            Assert.Equal((id, 10f), (rows[0].RunnerId, rows[0].Duration));   // the game asking knows its row
            Assert.Equal((C, 10.2f), (rows[1].RunnerId, rows[1].Duration));
            Assert.Equal(2, (await _http.GetFromJsonAsync<JsonArray>($"/api/spots/{seg.Id}/{seg.RouteFingerprint()}/runner/{id}")).Count);
        }

        // The account page's line (T-1283): the person's best and place, from either install.
        var runsOf = _factory.Services.GetRequiredService<Runs>();
        foreach (var (id, ms, place) in new[] { (A, 10_000L, 1), (B, 10_000L, 1), (C, 10_200L, 2) })
        {
            var line = Assert.Single(runsOf.BestOf(id));
            Assert.Equal(("spot", "/spot/" + seg.Id, seg.Name, ms, place), (line.Kind, line.Href, line.Name, line.Ms, line.Place));
        }

        // Slower than the other install's best: no PB; faster: one, first of two runners.
        int before = hook.Recent.Count;
        await PbUpload(again, Bundle(seg, RunText(seg, B, 10.1f, 5f, 3)));
        Assert.Equal(before, hook.Recent.Count);
        var res = _factory.Services.GetRequiredService<Runs>().Upload(B, Bundle(seg, RunText(seg, B, 9.9f, 5f, 4)));
        Assert.Equal((10f, 1, 2, 10.2f), (res.Pb.PreviousBest, res.Pb.Rank, res.Pb.Runners, res.Pb.OtherBest));

        // A banned runner stands apart.
        store.Ban(A, true);
        Assert.Equal(3, SiteBoard.Parse(await _http.GetStringAsync(board)).Count);
    }

    // T-1059: an admin joins a runner whose token is lost into their new entry.
    [Fact]
    public async Task Merge_JoinsTwoRunners_BestKept_CopiesOnce_AdminOnly()
    {
        string ta = await Register(A), tb = await Register(B);
        var seg = TestSegment("s-dddddddddddd");
        await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 5f), RunText(seg, A, 11f, 5f, 1)));
        await Upload(tb, Bundle(seg, RunText(seg, B, 10.5f, 5f, 2), RunText(seg, B, 11f, 5f, 1)));   // the 11 s attempt twice

        Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Post, $"/api/admin/runners/{A}/merge/{B}", tb)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await AdminPost($"/api/admin/runners/{A}/merge/r-00000000000000ff")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await AdminPost($"/api/admin/runners/{A}/merge/{A}")).StatusCode);
        await AdminPost($"/api/admin/runners/{A}/ban");
        Assert.Equal(HttpStatusCode.Conflict, (await AdminPost($"/api/admin/runners/{A}/merge/{B}")).StatusCode);
        await AdminPost($"/api/admin/runners/{A}/unban");
        Assert.Equal(HttpStatusCode.OK, (await AdminPost($"/api/admin/runners/{A}/merge/{B}")).StatusCode);

        var row = Assert.Single((await _http.GetFromJsonAsync<JsonObject>("/api/spots/" + seg.Id))["routes"][0]["board"].AsArray());
        Assert.Equal((B, 10.0, 3), (row["runner"].GetValue<string>(), row["duration"].GetValue<double>(), row["attempts"].GetValue<int>()));
        string file = await _http.GetStringAsync("/api/runs/" + row["id"].GetValue<long>() + "/file");
        Assert.Contains("runner|" + B + "|", file);
        var left = Assert.Single((await Admin("/api/admin/runners")).AsArray());
        Assert.Equal((B, 3L), (left["id"].GetValue<string>(), left["runs"].GetValue<long>()));

        // The lost entry's token is dead; the kept one works and owns the spot.
        Assert.Equal(HttpStatusCode.Unauthorized, (await Upload(ta, Bundle(seg, RunText(seg, A, 9f, 4f, 3)))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await DeleteSpot(tb, seg.Id)).StatusCode);
    }

    // T-0478: a runner deletes one of their runs, or all of them; never another's.
    [Fact]
    public async Task Runner_DeletesTheirOwnRuns_NotAnothers()
    {
        string ta = await Register(A), tb = await Register(B);
        var mine = TestSegment("s-ffffffffffff");
        var shared = TestSegment("s-999999999999");
        long a1 = (await (await Upload(ta, Bundle(mine, RunText(mine, A, 10f, 5f)))).Content.ReadFromJsonAsync<JsonObject>())["added"][0].GetValue<long>();
        await Upload(ta, Bundle(mine, RunText(mine, A, 11f, 5f, 1)));
        await Upload(ta, Bundle(shared, RunText(shared, A, 10f, 5f)));
        long b1 = (await (await Upload(tb, Bundle(shared, RunText(shared, B, 12f, 5f)))).Content.ReadFromJsonAsync<JsonObject>())["added"][0].GetValue<long>();

        Assert.Equal(HttpStatusCode.Unauthorized, (await Send(HttpMethod.Delete, "/api/runs/" + a1, null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Delete, "/api/runs/" + b1, ta)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _http.GetAsync("/api/runs/" + b1)).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Delete, "/api/runs/" + a1, ta)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/runs/" + a1)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Delete, "/api/runs/" + a1, ta)).StatusCode);

        // All of it: the runs go, and the spot that only they ran with them;
        // the spot B ran on stays with B's run.
        var all = await Send(HttpMethod.Delete, "/api/runner/data", ta);
        Assert.Equal(HttpStatusCode.OK, all.StatusCode);
        Assert.Equal(2, (await all.Content.ReadFromJsonAsync<JsonObject>())["runs"].GetValue<int>());
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/spots/" + mine.Id)).StatusCode);
        var board = SiteBoard.Parse(await _http.GetStringAsync(SiteBoard.Url("", shared.Id, shared.RouteFingerprint())));
        Assert.Equal(B, Assert.Single(board).RunnerId);
        // The registration stays: the token still uploads.
        Assert.Equal(HttpStatusCode.OK, (await Upload(ta, Bundle(mine, RunText(mine, A, 10f, 5f)))).StatusCode);
        var log = (await Admin("/api/admin/log")).AsArray();
        Assert.Contains(log, l => l["admin"].GetValue<string>() == "runner " + A && l["action"].GetValue<string>().StartsWith("DELETE /api/runner/data"));
    }

    [Fact]
    public async Task Owner_DeletesTheirSpot_OthersCannot()
    {
        string ta = await Register(A), tb = await Register(B);
        var seg = TestSegment("s-dddddddddddd");
        await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 5f), RunText(seg, A, 11f, 5f, 1)));

        // No token, an unknown one, another runner: refused, the spot stays.
        Assert.Equal(HttpStatusCode.Unauthorized, (await DeleteSpot(null, seg.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await DeleteSpot("ft_made-up", seg.Id)).StatusCode);
        var notYours = await DeleteSpot(tb, seg.Id);
        Assert.Equal(HttpStatusCode.Forbidden, notYours.StatusCode);
        Assert.Contains("not your spot", await notYours.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, (await _http.GetAsync("/api/spots/" + seg.Id)).StatusCode);

        // The owner: gone, with its runs; the admins see who did it.
        var del = await DeleteSpot(ta, seg.Id);
        Assert.Equal(HttpStatusCode.OK, del.StatusCode);
        Assert.Equal(2, (await del.Content.ReadFromJsonAsync<JsonObject>())["runs"].GetValue<int>());
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/spots/" + seg.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await DeleteSpot(ta, seg.Id)).StatusCode);
        var log = (await Admin("/api/admin/log")).AsArray();
        Assert.Contains(log, l => l["admin"].GetValue<string>() == "runner " + A && l["status"].GetValue<long>() == 200
                                  && l["action"].GetValue<string>().StartsWith("DELETE /api/spots/" + seg.Id));

        // A banned owner's token no longer works.
        await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 5f)));
        await AdminSend(HttpMethod.Post, "/api/admin/runners/" + A + "/ban");
        Assert.Equal(HttpStatusCode.Unauthorized, (await DeleteSpot(ta, seg.Id)).StatusCode);
    }

    [Fact]
    public async Task Owner_CannotDeleteOtherRunnersTimes_OrACommunitySpot()
    {
        string ta = await Register(A), tb = await Register(B);
        var seg = TestSegment("s-dddddddddddd");
        await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 5f)));
        await Upload(tb, Bundle(seg, RunText(seg, B, 9f, 5f)));

        var busy = await DeleteSpot(ta, seg.Id);
        Assert.Equal(HttpStatusCode.Conflict, busy.StatusCode);
        Assert.Contains("1 run by other runners", await busy.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, (await _http.GetAsync("/api/spots/" + seg.Id)).StatusCode);

        MakeCommunity(TestSegment("s-ffffffffffff"));
        var spots = await _http.GetFromJsonAsync<JsonArray>("/api/spots");
        string community = spots.First(s => s["community"].GetValue<bool>())["id"].GetValue<string>();
        Assert.Equal(HttpStatusCode.Forbidden, (await DeleteSpot(ta, community)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await DeleteSpot(ta, "s-nothinghere0")).StatusCode);
    }

    // --- PB posts to Discord ---------------------------------------------------------------

    private const string OfficialHook = "https://discord.invalid/api/webhooks/test";
    private const string OwnHook = "https://discord.com/api/webhooks/1234567890/run-spot_TOKEN";
    private const string CommunityHook = "https://discord.com/api/webhooks/2234567890/community_TOKEN";
    private const string RunSpotsHook = "https://discord.com/api/webhooks/3234567890/run-spots_TOKEN";

    /// A fake Discord behind the site's HttpClient: every POST it got (URL + JSON body); it answers
    /// with Answer (204 by default). No real Discord call is ever made.
    private sealed class FakeDiscord : HttpMessageHandler
    {
        public readonly List<(string url, JsonObject body)> Posts = new();
        public Func<HttpRequestMessage, HttpResponseMessage> Answer = _ => new HttpResponseMessage(HttpStatusCode.NoContent);

        /// The embeds each post carried (what PbWebhook.Recent holds), oldest first.
        public List<JsonObject> Contents(string url = null)
        {
            lock (Posts) return Posts.Where(p => url == null || p.url == url)
                .Select(p => new JsonObject { ["content"] = (string)p.body["content"], ["embeds"] = p.body["embeds"].DeepClone() }).ToList();
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var body = JsonNode.Parse(await r.Content.ReadAsStringAsync(ct)) as JsonObject;
            lock (Posts) Posts.Add((r.RequestUri.ToString(), body));
            return Answer(r);
        }
    }

    /// The official webhook switched on, both senders posting to a fake Discord.
    private FakeDiscord FakeWebhook()
    {
        var posts = _factory.Services.GetRequiredService<PbPosts>();
        var fake = new FakeDiscord();
        posts.Official.Url = OfficialHook;
        foreach (var hook in new[] { posts.Official, posts.RunnerSpots })
        {
            hook.SiteUrl = "https://forest.deter.cloud";
            hook.Http = new HttpClient(fake);
            hook.Gap = TimeSpan.FromMilliseconds(10);
        }
        return fake;
    }

    private static async Task Until(Func<bool> done)
    {
        for (int i = 0; i < 100 && !done(); i++) await Task.Delay(50);
    }

    private static JsonObject E(JsonObject post) => post["embeds"][0].AsObject();
    private static string Author(JsonObject post) => (string)E(post)["author"]["name"];
    private static string Name(JsonObject post) => Author(post).Substring(0, Author(post).IndexOf(" \u00B7 "));
    private static string Desc(JsonObject post) => (string)E(post)["description"];
    private static JsonObject Msg(string text) => new() { ["embeds"] = new JsonArray { new JsonObject { ["description"] = text } } };
    private static string Foot(JsonObject post) => (string)E(post)["footer"]["text"];
    private static string Field(JsonObject post, string name) =>
        E(post)["fields"]?.AsArray().Where(f => (string)f["name"] == name).Select(f => (string)f["value"]).FirstOrDefault();
    private static void SamePosts(List<JsonObject> a, List<JsonObject> b)
    {
        Assert.Equal(a.Count, b.Count);
        for (int i = 0; i < a.Count; i++) Assert.True(JsonNode.DeepEquals(a[i], b[i]), a[i].ToJsonString() + " != " + b[i].ToJsonString());
    }

    private void MakeCommunity(Segment seg)
    {
        var sb = new StringBuilder();
        SegmentFormat.WriteSegment(sb, seg, "\n");
        _factory.Services.GetRequiredService<Store>().SeeRoute(seg.Id, seg.RouteFingerprint(), seg.Name, seg.Category, sb.ToString(), true);
    }

    // A runner who switched Discord posts on (T-0479: SiteProtocol.RunsUrl, ?discord=1).
    private Task<HttpResponseMessage> PbUpload(string token, string body) => Upload(token, body, SiteProtocol.RunsUrl("", true));

    // T-0479: without the runner's yes, no post - however new the PB.
    [Fact]
    public async Task Webhook_PostsOnlyForARunnerWhoSwitchedPostsOn()
    {
        FakeWebhook();
        var hook = _factory.Services.GetRequiredService<PbWebhook>();
        string ta = await Register(A);
        var seg = TestSegment("s-cccccccccccd");
        MakeCommunity(seg);
        Assert.Equal("/api/runs", SiteProtocol.RunsUrl("", false));
        Assert.Equal(HttpStatusCode.OK, (await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 5f, 1)))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Upload(ta, Bundle(seg, RunText(seg, A, 9f, 5f, 2)), "/api/runs?discord=0")).StatusCode);
        Assert.Empty(hook.Recent);
        await PbUpload(ta, Bundle(seg, RunText(seg, A, 8f, 4f, 3)));
        Assert.Contains("new PB", Author(Assert.Single(hook.Recent)));
    }

    [Fact]
    public async Task Webhook_PostsANewPbOnACommunitySpot()
    {
        FakeDiscord discord = FakeWebhook();
        var hook = _factory.Services.GetRequiredService<PbWebhook>();
        string ta = await Register(A);
        var seg = TestSegment("s-cccccccccccc");
        seg.Name = "Plane to *cave*";
        MakeCommunity(seg);

        // The first run: "finished", with the run's link.
        await PbUpload(ta, Bundle(seg, RunText(seg, A, 10f, 5f, 1)));
        Assert.Single(hook.Recent);
        Assert.Contains("first run", Author(hook.Recent[0]));
        Assert.DoesNotContain("runner's spot", Author(hook.Recent[0]));
        Assert.Equal("Plane to \\*cave\\*", (string)E(hook.Recent[0])["title"]);
        Assert.Equal("**10.000**\nTheir first run here", Desc(hook.Recent[0]));
        Assert.Equal("Community spot", Foot(hook.Recent[0]));
        Assert.Equal(PbNews.CommunityColour, (int)E(hook.Recent[0])["color"]);
        Assert.Equal("Plane to \\*cave\\* first run: " + Name(hook.Recent[0]) + " 10.000", (string)hook.Recent[0]["content"]);
        Assert.Matches(@"^https://forest\.deter\.cloud/spot/s-cccccccccccc/[^/?]+\?run=\d+$", (string)E(hook.Recent[0])["url"]);
        Assert.Null(Field(hook.Recent[0], "Rank"));   // alone on the spot: no rank, no gap
        Assert.Null(Field(hook.Recent[0], "Next best"));
        Assert.Null(Field(hook.Recent[0], "Spot record"));

        // Slower: nothing. The same attempt again: nothing.
        await PbUpload(ta, Bundle(seg, RunText(seg, A, 11f, 5f, 2)));
        await PbUpload(ta, Bundle(seg, RunText(seg, A, 10f, 5f, 1)));
        Assert.Single(hook.Recent);

        // Two new ones, one faster: the fastest, against the old PB.
        await PbUpload(ta, Bundle(seg, RunText(seg, A, 9.5f, 5f, 3), RunText(seg, A, 8.75f, 4f, 4)));
        Assert.Equal(2, hook.Recent.Count);
        Assert.Contains("new PB", Author(hook.Recent[1]));
        Assert.Equal("**8.750**\n**1.250** faster than 10.000", Desc(hook.Recent[1]));
        Assert.Equal("Plane to \\*cave\\* PB: " + Name(hook.Recent[1]) + " 8.750", (string)hook.Recent[1]["content"]);

        // The queue delivers them to the webhook, mentions off.
        await Until(() => discord.Contents().Count >= 2);
        SamePosts(hook.Recent, discord.Contents(OfficialHook));
        Assert.All(discord.Posts, p => Assert.Empty(p.body["allowed_mentions"]["parse"].AsArray()));
        Assert.All(discord.Posts, p => Assert.NotEmpty((string)p.body["content"]));
    }

    [Fact]
    public async Task Webhook_RankAndGapAgainstOtherRunners()
    {
        FakeWebhook();
        var hook = _factory.Services.GetRequiredService<PbWebhook>();
        string ta = await Register(A), tb = await Register(B);
        var seg = TestSegment("s-gggggggggggg");
        seg.Category = "Cave 5";
        MakeCommunity(seg);

        await PbUpload(ta, Bundle(seg, RunText(seg, A, 10f, 5f, 1)));
        Assert.Equal("Cave 5", Field(hook.Recent[0], "Category"));
        // B is slower than A: rank 2 of 2, behind A's best.
        await PbUpload(tb, Bundle(seg, RunText(seg, B, 12f, 5f, 2)));
        Assert.Equal("#2 of 2 runners", Field(hook.Recent[1], "Rank"));
        Assert.Equal("10.000 (you: +2.000)", Field(hook.Recent[1], "Spot record"));
        Assert.Null(Field(hook.Recent[1], "Next best"));
        Assert.EndsWith(" first run: " + Name(hook.Recent[1]) + " 12.000", (string)hook.Recent[1]["content"]);
        // B beats A: first, ahead of A's best.
        await PbUpload(tb, Bundle(seg, RunText(seg, B, 9f, 5f, 3)));
        Assert.Equal("#1 of 2 runners", Field(hook.Recent[2], "Rank"));
        Assert.Equal("10.000 (+1.000)", Field(hook.Recent[2], "Next best"));
        Assert.Null(Field(hook.Recent[2], "Spot record"));
        Assert.EndsWith(" WR: " + Name(hook.Recent[2]) + " 9.000", (string)hook.Recent[2]["content"]);
    }

    // --- hold back (T-0292) ------------------------------------------------------------------

    private static string HeldBundle(Segment seg, params string[] runs)
    {
        var b = new SegmentBundle { Segment = seg, Exported = "now", PluginVersion = "test", Hold = true };
        b.Attempts.AddRange(runs);
        return b.Write();
    }

    private async Task<HttpResponseMessage> AsRunner(HttpMethod method, string path, string token) => await Send(method, path, token);

    [Fact]
    public async Task HeldRun_NotOnBoardsCountsRanksOrItsPage_NoPost_ReleasePostsOnceWithItsDate()
    {
        FakeWebhook();
        var hook = _factory.Services.GetRequiredService<PbWebhook>();
        string ta = await Register(A), tb = await Register(B);
        var seg = TestSegment("s-hhhhhhhhhhhh");
        MakeCommunity(seg);

        // An upload without the mark is as it always was: listed, posted.
        Assert.DoesNotContain("hold", Bundle(seg, RunText(seg, A, 10f, 5f, 1)));
        await PbUpload(ta, Bundle(seg, RunText(seg, A, 10f, 5f, 1)));
        Assert.Single(hook.Recent);

        // B holds a faster run back: stored (the answer carries its id), posted nowhere.
        var up = await (await PbUpload(tb, HeldBundle(seg, RunText(seg, B, 8f, 4f, 2)))).Content.ReadFromJsonAsync<JsonObject>();
        long heldId = up["added"][0].GetValue<long>();
        Assert.Single(hook.Recent);

        // Not on the spot's board, the spots list, the plugin's comparisons, its own page or file.
        var route = (await _http.GetFromJsonAsync<JsonObject>("/api/spots/" + seg.Id))["routes"][0];
        Assert.Equal(1, route["runs"].GetValue<int>());
        Assert.Equal(10.0, Assert.Single(route["board"].AsArray())["duration"].GetValue<double>());
        var listed = (await _http.GetFromJsonAsync<JsonArray>("/api/spots")).Single(x => x["id"].GetValue<string>() == seg.Id);
        Assert.Equal((1, 1, 10.0), (listed["runs"].GetValue<int>(), listed["runners"].GetValue<int>(), listed["best"].GetValue<double>()));
        Assert.Equal(A, Assert.Single(SiteBoard.Parse(await _http.GetStringAsync(SiteBoard.Url("", seg.Id, seg.RouteFingerprint())))).RunnerId);
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/runs/" + heldId)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/runs/" + heldId + "/file")).StatusCode);
        Assert.Empty(await _http.GetFromJsonAsync<JsonArray>("/api/spots/" + seg.Id + "/" + seg.RouteFingerprint() + "/runner/" + B));

        // Another runner's PB post knows nothing of it: no rank, no record from B's time.
        await PbUpload(ta, Bundle(seg, RunText(seg, A, 9f, 5f, 3)));
        Assert.Equal(2, hook.Recent.Count);
        Assert.Null(Field(hook.Recent[1], "Rank"));
        Assert.Null(Field(hook.Recent[1], "Next best"));
        Assert.Null(Field(hook.Recent[1], "Spot record"));
        Assert.DoesNotContain(" WR: ", (string)hook.Recent[1]["content"]);

        // The runner's count; another token's own.
        Assert.Equal(HttpStatusCode.Unauthorized, (await AsRunner(HttpMethod.Get, "/api/held", null)).StatusCode);
        var held = await (await AsRunner(HttpMethod.Get, "/api/held", tb)).Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal((1, 0), (held["runs"].GetValue<int>(), held["attempts"].GetValue<int>()));
        held = await (await AsRunner(HttpMethod.Get, "/api/held", ta)).Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal((0, 0), (held["runs"].GetValue<int>(), held["attempts"].GetValue<int>()));
        // A's release is A's: B's run stays held.
        var none = await (await AsRunner(HttpMethod.Post, "/api/held/release?discord=1", ta)).Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal(0, none["runs"].GetValue<int>());
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/runs/" + heldId)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await AsRunner(HttpMethod.Post, "/api/held/release", null)).StatusCode);
        Assert.Equal(2, hook.Recent.Count);

        // The release: listed, with its own date; one post, the day it was run, the rank worked out now.
        var rel = await (await AsRunner(HttpMethod.Post, "/api/held/release?discord=1", tb)).Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal((1, 0), (rel["runs"].GetValue<int>(), rel["attempts"].GetValue<int>()));
        Assert.Equal(3, hook.Recent.Count);
        var post = hook.Recent[2];
        Assert.Contains("held back until now", Desc(post));
        Assert.Contains("Run on 27 Sep 2026", Desc(post));
        Assert.Equal("2026-09-27T12:02:00Z", (string)E(post)["timestamp"]);
        Assert.Equal("#1 of 2 runners", Field(post, "Rank"));
        Assert.Equal("9.000 (+1.000)", Field(post, "Next best"));
        Assert.Contains(" WR: ", (string)post["content"]);
        Assert.Equal(HttpStatusCode.OK, (await _http.GetAsync("/api/runs/" + heldId)).StatusCode);
        route = (await _http.GetFromJsonAsync<JsonObject>("/api/spots/" + seg.Id))["routes"][0];
        Assert.Equal(new[] { 8.0, 9.0 }, route["board"].AsArray().Select(r => r["duration"].GetValue<double>()));
        Assert.Equal(2, (await _http.GetFromJsonAsync<JsonArray>("/api/spots")).Single(x => x["id"].GetValue<string>() == seg.Id)["runners"].GetValue<int>());
        Assert.Equal(2, SiteBoard.Parse(await _http.GetStringAsync(SiteBoard.Url("", seg.Id, seg.RouteFingerprint()))).Count);
        // Again: nothing left, no second post.
        var again = await (await AsRunner(HttpMethod.Post, "/api/held/release?discord=1", tb)).Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal(0, again["runs"].GetValue<int>());
        Assert.Equal(3, hook.Recent.Count);

        // A release without the runner's yes to Discord posts nothing, but shows the run.
        await Upload(tb, HeldBundle(seg, RunText(seg, B, 7f, 3f, 5)));
        await AsRunner(HttpMethod.Post, "/api/held/release", tb);
        Assert.Equal(3, hook.Recent.Count);
        Assert.Equal(7.0, (await _http.GetFromJsonAsync<JsonObject>("/api/spots/" + seg.Id))["routes"][0]["board"][0]["duration"].GetValue<double>());

        // A held run an admin hid: released but still hidden - not counted, never posted.
        var hiddenUp = await (await Upload(tb, HeldBundle(seg, RunText(seg, B, 6f, 3f, 6)))).Content.ReadFromJsonAsync<JsonObject>();
        long hiddenId = hiddenUp["added"][0].GetValue<long>();
        var hide = new HttpRequestMessage(HttpMethod.Post, "/api/admin/runs/" + hiddenId + "/hide");
        hide.Headers.Add("X-Admin-Token", "admin-secret");
        Assert.Equal(HttpStatusCode.OK, (await _http.SendAsync(hide)).StatusCode);
        var relHidden = await (await AsRunner(HttpMethod.Post, "/api/held/release?discord=1", tb)).Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal(0, relHidden["runs"].GetValue<int>());
        Assert.Equal(3, hook.Recent.Count);
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/runs/" + hiddenId)).StatusCode);
        var heldAfter = await (await AsRunner(HttpMethod.Get, "/api/held", tb)).Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal(0, heldAfter["runs"].GetValue<int>());
    }

    // A newer route with nothing to show (its runs held back, hidden or deleted) was the spot's
    // current one: the spot left the list with everyone's runs on the route before.
    [Fact]
    public async Task ARouteWithNoRunsToShow_DoesNotTakeTheSpotOffTheList()
    {
        string ta = await Register(A), tb = await Register(B);
        var seg = TestSegment("s-0a0a0a0a0a0a");
        await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 4f, 1)));

        var moved = TestSegment(seg.Id);   // B's import with a moved end, held back
        moved.End.Position = new Vector3(0, 0, 41);
        await Upload(tb, HeldBundle(moved, RunText(moved, B, 9f, 4f, 2)));
        async Task Shown()
        {
            var spot = (await _http.GetFromJsonAsync<JsonArray>("/api/spots")).Single(x => x["id"].GetValue<string>() == seg.Id);
            Assert.Equal((1, 10.0), (spot["runs"].GetValue<int>(), spot["best"].GetValue<double>()));
            Assert.Contains(SiteSpots.Parse(await _http.GetStringAsync("/api/spots.txt")), x => x.Id == seg.Id && x.Runs == 1);
            var page = await _http.GetFromJsonAsync<JsonObject>("/api/spots/" + seg.Id);
            Assert.Equal(seg.RouteFingerprint(), page["routes"][0]["route"].GetValue<string>());
        }
        await Shown();

        // The owner tries another end, then deletes that run.
        moved.End.Position = new Vector3(0, 0, 42);
        var up = await (await Upload(ta, Bundle(moved, RunText(moved, A, 8f, 4f, 3)))).Content.ReadFromJsonAsync<JsonObject>();
        await AsRunner(HttpMethod.Delete, "/api/runs/" + up["added"][0].GetValue<long>(), ta);
        await Shown();
    }

    [Fact]
    public async Task HeldRun_NotInTheReviewBest_ShownToAdminsTagged_SurvivesRekeyAndTheRunnersDelete()
    {
        const string New = "r-0123456789abcdef";
        var seg = TestSegment("s-iiiiiiiiiiii");
        string ta = await Register(A), tb = await Register(B);
        await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 4f, 1), RunText(seg, A, 10.5f, 4f, 2), RunText(seg, A, 11f, 4f, 3)));
        // B's held 5 s is far under the best: flagged for the admins, tagged held back, and no board has it.
        var up = await (await Upload(tb, HeldBundle(seg, RunText(seg, B, 5f, 2f, 4)))).Content.ReadFromJsonAsync<JsonObject>();
        long heldId = up["added"][0].GetValue<long>();
        // A's 7.9 s is flagged against the public best (10), not against the held run's 5.
        await Upload(ta, Bundle(seg, RunText(seg, A, 7.9f, 3f, 5)));
        var flagged = (await Admin("/api/admin/flagged")).AsArray();
        Assert.Equal(2, flagged.Count);
        Assert.Contains(flagged, f => f["duration"].GetValue<double>() == 5.0 && f["held"].GetValue<bool>());
        Assert.Contains(flagged, f => Math.Abs(f["duration"].GetValue<double>() - 7.9) < 0.001 && !f["held"].GetValue<bool>());
        var board = (await _http.GetFromJsonAsync<JsonObject>("/api/spots/" + seg.Id))["routes"][0]["board"].AsArray();
        Assert.Equal(new[] { A }, board.Select(r => r["runner"].GetValue<string>()));

        // The id move and the runner's own delete work on held rows.
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, "/api/runner/rekey", tb, new { runner = New })).StatusCode);
        var held = await (await Send(HttpMethod.Get, "/api/held", tb)).Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal(1, held["runs"].GetValue<int>());
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Delete, "/api/runs/" + heldId, tb)).StatusCode);
        held = await (await Send(HttpMethod.Get, "/api/held", tb)).Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal(0, held["runs"].GetValue<int>());
    }

    [Fact]
    public async Task Webhook_QuietForOwnSpotsFlaggedRunsAndWhenOff()
    {
        var hook = _factory.Services.GetRequiredService<PbWebhook>();
        string ta = await Register(A), tb = await Register(B);

        // Off (no URL): nothing queued, the upload is fine.
        var com = TestSegment("s-bbbbbbbbbbbb");
        MakeCommunity(com);
        Assert.Equal(HttpStatusCode.OK, (await PbUpload(ta, Bundle(com, RunText(com, A, 10f, 5f)))).StatusCode);
        Assert.Empty(hook.Recent);

        FakeDiscord discord = FakeWebhook();
        // A runner's own practice spot is not posted (the default; /admin's PB posts tab).
        var own = TestSegment("s-aaaaaaaaaaaa");
        await PbUpload(ta, Bundle(own, RunText(own, A, 10f, 5f)));
        Assert.Empty(hook.Recent);

        // A run under review (far under the route's best of 3+) posts nothing.
        await PbUpload(tb, Bundle(com, RunText(com, B, 10f, 5f, 1), RunText(com, B, 10.5f, 5f, 2)));
        Assert.Single(hook.Recent);   // B's first run
        await PbUpload(tb, Bundle(com, RunText(com, B, 3f, 1f, 3)));
        Assert.Single(hook.Recent);

        // A failing webhook never fails an upload.
        discord.Answer = _ => throw new HttpRequestException("down");
        Assert.Equal(HttpStatusCode.OK, (await PbUpload(ta, Bundle(com, RunText(com, A, 9f, 5f, 4)))).StatusCode);
    }

    [Fact]
    public void PbNews_Decisions()
    {
        Assert.Equal(9f, PbNews.NewPb(float.NaN, new[] { (9f, false), (10f, false) }));
        Assert.Equal(9f, PbNews.NewPb(9.5f, new[] { (9f, false) }));
        Assert.Null(PbNews.NewPb(9f, new[] { (9f, false) }));          // a tie is not a PB
        Assert.Null(PbNews.NewPb(8f, new[] { (9f, false) }));
        Assert.Null(PbNews.NewPb(10f, new[] { (5f, true), (9f, false) }));   // the fastest is under review
        Assert.Null(PbNews.NewPb(10f, Array.Empty<(float, bool)>()));

        Assert.True(PbNews.Announces(true, "", null));
        Assert.False(PbNews.Announces(false, "", _ => true));
        Assert.False(PbNews.Announces(false, "Any%", _ => false));
        Assert.True(PbNews.Announces(false, " Any% ", c => c == "Any%"));

        Assert.Equal("1:02.345", PbNews.Time(62.345));
        Assert.Equal("1:00:00.000", PbNews.Time(3600));
        Assert.Equal("0.250", PbNews.Time(0.25));
        Assert.Equal("@everyone \\[x\\]\\(http\\://e\\) \\_a\\_ b", PbNews.Escape("@everyone [x](http://e) _a_\nb"));
        string url = PbNews.RunLink("https://x/", "s-1", "r", 7);
        var post = PbNews.Embed(new Runs.PbFound("deter", "Cave 5", "s-1", "r", 7, 59f, 60f, true, "Any%", 1, 3, 61.5f, true), url,
                                new DateTime(2026, 10, 10, 12, 30, 0, DateTimeKind.Utc));
        const string expected = @"{""content"":""Cave 5 WR: deter 59.000"",""embeds"":[{""author"":{""name"":""deter \u00B7 new PB""},""title"":""Cave 5"",""url"":""https://x/spot/s-1/r?run=7"",""description"":""**59.000**\n**1.000** faster than 1:00.000"",""color"":3055195,""footer"":{""text"":""Run category""},""fields"":[{""name"":""Category"",""value"":""Any%"",""inline"":true},{""name"":""Rank"",""value"":""#1 of 3 runners"",""inline"":true},{""name"":""Next best"",""value"":""1:01.500 (+2.500)"",""inline"":true}],""timestamp"":""2026-10-10T12:30:00Z""}]}";
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(expected), post), post.ToJsonString());
        // A runner's spot, first run, not first on the spot: marked, no category, no PB line.
        var other = PbNews.Embed(new Runs.PbFound("deter", "Mine", "s-2", "r", 8, 20f, float.NaN, false, "", 2, 2, 19f), url);
        Assert.Equal("deter \u00B7 first run on a runner's spot", Author(other));
        Assert.Equal("Runner's spot", Foot(other));
        Assert.Null(E(other)["timestamp"]);
        Assert.Null(Field(other, "Category"));
        Assert.Equal("19.000 (you: +1.000)", Field(other, "Spot record"));
        Assert.Equal("Mine first run: deter 20.000", (string)other["content"]);
        // The plugin's default labels and "Community" are not categories.
        foreach (string dull in new[] { "", "My spots", "my spots", "Segments", "Spots", "Community", "  " })
            Assert.False(PbNews.RealCategory(dull), dull);
        Assert.True(PbNews.RealCategory("Cave 5"));
    }

    // --- PB posts from runners' own spots (T-0232) -----------------------------------------

    private Task<HttpResponseMessage> PutPbPosts(string json, string token = "admin-secret") =>
        AdminSend(HttpMethod.Put, "/api/admin/pbposts", token, json);

    private static string PbPostsJson(bool runnerSpots, string channel, string webhook) =>
        new JsonObject { ["runnerSpots"] = runnerSpots, ["channel"] = channel, ["webhook"] = webhook }.ToJsonString();

    [Fact]
    public async Task Webhook_RunnerSpots_OffThenSameChannelThenOwnChannel()
    {
        FakeDiscord discord = FakeWebhook();
        var posts = _factory.Services.GetRequiredService<PbPosts>();
        string ta = await Register(A);
        var own = TestSegment("s-eeeeeeeeeeee");
        own.Name = "My *dash*";
        var com = TestSegment("s-ffffffffffff");
        MakeCommunity(com);

        // Off until the owner saves it on.
        await PbUpload(ta, Bundle(own, RunText(own, A, 10f, 5f, 1)));
        Assert.Empty(posts.RunnerSpots.Recent);

        // The same channel as community / run spot PBs - through their own sender (own caps).
        Assert.Equal(HttpStatusCode.OK, (await PutPbPosts(PbPostsJson(true, "same", ""))).StatusCode);
        await PbUpload(ta, Bundle(own, RunText(own, A, 9f, 5f, 2)));
        Assert.Single(posts.RunnerSpots.Recent);
        Assert.Empty(posts.Official.Recent);
        var marked = posts.RunnerSpots.Recent[0];
        Assert.Equal("My \\*dash\\*", (string)E(marked)["title"]);
        Assert.Equal("**9.000**\n**1.000** faster than 10.000", Desc(marked));
        // Marked apart from a main-category PB: the author line, the footer and the colour.
        Assert.Contains("new PB on a runner's spot", Author(marked));
        Assert.Equal("Runner's spot", Foot(marked));
        Assert.Equal(PbNews.RunnerSpotColour, (int)E(marked)["color"]);
        await Until(() => discord.Contents().Count >= 1);
        SamePosts(posts.RunnerSpots.Recent, discord.Contents(OfficialHook));

        // Their own channel: runners' spots there, community spots still in the official one.
        Assert.Equal(HttpStatusCode.OK, (await PutPbPosts(PbPostsJson(true, "own", OwnHook))).StatusCode);
        await PbUpload(ta, Bundle(own, RunText(own, A, 8f, 4f, 3)));
        await PbUpload(ta, Bundle(com, RunText(com, A, 10f, 5f, 4)));
        await Until(() => discord.Contents().Count >= 3);
        var ownPost = Assert.Single(discord.Contents(OwnHook));
        Assert.StartsWith("**8.000**", Desc(ownPost));
        Assert.Equal("Runner's spot", Foot(ownPost));   // marked apart also in their own channel
        Assert.Equal(2, discord.Contents(OfficialHook).Count);
        Assert.Contains("first run", Author(discord.Contents(OfficialHook)[1]));
        Assert.Equal("Community spot", Foot(discord.Contents(OfficialHook)[1]));
        Assert.Equal(PbNews.CommunityColour, (int)E(discord.Contents(OfficialHook)[1])["color"]);
        Assert.Contains("first run: ", (string)discord.Contents(OfficialHook)[1]["content"]);
        Assert.All(discord.Posts, p => Assert.Empty(p.body["allowed_mentions"]["parse"].AsArray()));

        // Off again: nothing more; the webhook is kept for next time.
        Assert.Equal(HttpStatusCode.OK, (await PutPbPosts(PbPostsJson(false, "own", OwnHook))).StatusCode);
        await PbUpload(ta, Bundle(own, RunText(own, A, 7f, 4f, 5)));
        Assert.Equal(2, posts.RunnerSpots.Recent.Count);
        var view = (await Admin("/api/admin/pbposts")).AsObject();
        Assert.False((bool)view["settings"]["runnerSpots"]);
        Assert.Equal(OwnHook, (string)view["settings"]["webhook"]);
        Assert.True((bool)view["official"]);
    }

    [Fact]
    public async Task PbPostsSettings_OwnerOnly_Validated_SecretKeptOutOfTheLog()
    {
        var posts = _factory.Services.GetRequiredService<PbPosts>();
        var made = await (await AdminSend(HttpMethod.Post, "/api/admin/admins", body: "maks")).Content.ReadFromJsonAsync<JsonObject>();
        string named = (string)made["token"];

        // The owner only: a named admin neither reads the secret nor changes it.
        Assert.Equal(HttpStatusCode.Forbidden, (await AdminSend(HttpMethod.Get, "/api/admin/pbposts", named)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await PutPbPosts(PbPostsJson(true, "same", ""), named)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await AdminSend(HttpMethod.Get, "/api/admin/pbposts", "")).StatusCode);

        // Before a save: off, the same channel, no webhook; the official one is off in tests.
        var view = (await Admin("/api/admin/pbposts")).AsObject();
        Assert.False((bool)view["settings"]["runnerSpots"]);
        Assert.Equal("same", (string)view["settings"]["channel"]);
        Assert.Equal(0, (int)view["rev"]);
        Assert.False((bool)view["official"]);

        // Refused: nothing saved.
        foreach (string bad in new[]
        {
            "not json", "[]", "{\"runnerSpots\":\"yes\"}", "{\"channel\":\"same\"}", PbPostsJson(true, "elsewhere", ""),
            PbPostsJson(true, "own", ""),                                                  // their own channel needs one
            PbPostsJson(true, "own", "https://example.com/api/webhooks/1/x"),              // only Discord (no SSRF)
            PbPostsJson(true, "own", "http://discord.com/api/webhooks/1/x"),
            PbPostsJson(true, "own", "https://discord.com.evil.io/api/webhooks/1/x"),
            PbPostsJson(true, "own", "https://discord.com/api/webhooks/1/x?wait=true"),
            PbPostsJson(false, "same", "https://discord.com/api/webhooks/1/x/../../../x"),
            "{\"runnerSpots\":true,\"url\":\"x\"}",
        })
            Assert.Equal(HttpStatusCode.BadRequest, (await PutPbPosts(bad)).StatusCode);
        Assert.Equal(0, (int)(await Admin("/api/admin/pbposts"))["rev"]);
        Assert.False(posts.Settings.Current.RunnerSpots);

        // Discord's other hosts and a versioned path are webhooks too; spaces around are trimmed.
        foreach (string good in new[] { "https://canary.discord.com/api/v10/webhooks/1/x", "https://discordapp.com/api/webhooks/1/x", " " + OwnHook + " " })
            Assert.Equal(HttpStatusCode.OK, (await PutPbPosts(PbPostsJson(true, "own", good))).StatusCode);
        Assert.Equal(3, (int)(await Admin("/api/admin/pbposts"))["rev"]);
        Assert.Equal(OwnHook, posts.Settings.Current.RunnerSpotsWebhook);

        // Kept across a restart (read back from the database).
        var again = new PbSettings(_factory.Services.GetRequiredService<Store>());
        Assert.Equal(new PbSettings.Values(true, true, OwnHook), again.Current);

        // The activity log names the save, never the URL; the public API has no trace of it.
        string log = (await Admin("/api/admin/log")).ToJsonString();
        Assert.Contains("PUT /api/admin/pbposts", log);
        Assert.DoesNotContain("run-spot_TOKEN", log);
        Assert.DoesNotContain("run-spot_TOKEN", await _http.GetStringAsync("/api/spots"));
    }

    [Fact]
    public async Task Webhook_CommunityAndRunSpots_TheirOwnWebhooks_TheEnvOneTheFallback()
    {
        FakeDiscord discord = FakeWebhook();   // FOREST_DISCORD_WEBHOOK = OfficialHook
        string ta = await Register(A);
        var com = TestSegment("s-111111111111");
        MakeCommunity(com);
        var put = new HttpRequestMessage(HttpMethod.Put, "/api/admin/categories/any-normal")
        {
            Content = new StringContent(new RunCategory { Id = "any-normal", Name = "Any% - Normal", Status = "published" }.Format(), Encoding.UTF8),
        };
        put.Headers.Add("X-Admin-Token", "admin-secret");
        Assert.Equal(HttpStatusCode.OK, (await _http.SendAsync(put)).StatusCode);
        var run = TestSegment("s-222222222222");
        run.RunCategory = "any-normal";
        var own = TestSegment("s-333333333333");

        // Nothing set on /admin (a site from before T-0294): both kinds post to the env webhook.
        await PbUpload(ta, Bundle(com, RunText(com, A, 10f, 5f, 1)));
        await PbUpload(ta, Bundle(run, RunText(run, A, 10f, 5f, 2)));
        await Until(() => discord.Contents().Count >= 2);
        Assert.Equal(new[] { "Community spot", "Run category" }, discord.Contents(OfficialHook).Select(Foot));

        // Each kind its own channel; runners' spots on "the same channel" follow the community spots'.
        var both = new JsonObject
        {
            ["runnerSpots"] = true, ["channel"] = "same", ["webhook"] = "", ["communityWebhook"] = " " + CommunityHook + " ", ["runSpotsWebhook"] = RunSpotsHook,
        };
        Assert.Equal(HttpStatusCode.OK, (await PutPbPosts(both.ToJsonString())).StatusCode);
        await PbUpload(ta, Bundle(com, RunText(com, A, 9f, 5f, 3)));
        await PbUpload(ta, Bundle(run, RunText(run, A, 9f, 5f, 4)));
        await PbUpload(ta, Bundle(own, RunText(own, A, 9f, 5f, 5)));
        await Until(() => discord.Contents().Count >= 5);
        Assert.Equal(2, discord.Contents(OfficialHook).Count);
        Assert.Equal(new[] { "Community spot", "Runner's spot" }, discord.Contents(CommunityHook).Select(Foot).OrderBy(f => f));
        Assert.Equal("Run category", Foot(Assert.Single(discord.Contents(RunSpotsHook))));
        var view = (await Admin("/api/admin/pbposts")).AsObject();
        Assert.Equal(CommunityHook, (string)view["settings"]["communityWebhook"]);
        Assert.Equal(RunSpotsHook, (string)view["settings"]["runSpotsWebhook"]);

        // A page from before T-0294 leaves them out: kept. Empty: back to the env webhook.
        Assert.Equal(HttpStatusCode.OK, (await PutPbPosts(PbPostsJson(false, "same", ""))).StatusCode);
        Assert.Equal(CommunityHook, _factory.Services.GetRequiredService<PbPosts>().Settings.Current.CommunityWebhook);
        both["communityWebhook"] = "";
        Assert.Equal(HttpStatusCode.OK, (await PutPbPosts(both.ToJsonString())).StatusCode);
        await PbUpload(ta, Bundle(com, RunText(com, A, 8f, 4f, 6)));
        await Until(() => discord.Contents(OfficialHook).Count >= 3);
        Assert.Equal("Community spot", Foot(discord.Contents(OfficialHook)[2]));

        // Validated like their own channel's: Discord webhooks only (no SSRF); a string or null.
        foreach (string bad in new[]
        {
            "{\"runnerSpots\":false,\"communityWebhook\":\"https://example.com/api/webhooks/1/x\"}",
            "{\"runnerSpots\":false,\"runSpotsWebhook\":\"http://discord.com/api/webhooks/1/x\"}",
            "{\"runnerSpots\":false,\"runSpotsWebhook\":5}",
        })
            Assert.Equal(HttpStatusCode.BadRequest, (await PutPbPosts(bad)).StatusCode);
        Assert.Equal(RunSpotsHook, _factory.Services.GetRequiredService<PbPosts>().Settings.Current.RunSpotsWebhook);
        Assert.Equal(HttpStatusCode.OK, (await PutPbPosts("{\"runnerSpots\":false,\"runSpotsWebhook\":null}")).StatusCode);
        Assert.Equal("", _factory.Services.GetRequiredService<PbPosts>().Settings.Current.RunSpotsWebhook);

        // Secrets: never in the activity log.
        string log = (await Admin("/api/admin/log")).ToJsonString();
        Assert.DoesNotContain("community_TOKEN", log);
        Assert.DoesNotContain("run-spots_TOKEN", log);
    }

    [Fact]
    public async Task Webhook_Sender_RetriesA429_AndLogsNoUrl()
    {
        var fake = new FakeDiscord();
        int calls = 0;
        fake.Answer = _ =>
        {
            if (Interlocked.Increment(ref calls) > 1) return new HttpResponseMessage(HttpStatusCode.NoContent);
            var limited = new HttpResponseMessage((HttpStatusCode)429);
            limited.Headers.Add("Retry-After", "1");
            return limited;
        };
        var logged = new List<string>();
        var hook = new PbWebhook(OwnHook, null, "Discord webhook (runners' spots)")
        {
            Http = new HttpClient(fake), Gap = TimeSpan.FromMilliseconds(10), Log = m => { lock (logged) logged.Add(m); },
        };

        // A 429: one retry after Discord's retry-after, the same post again.
        Assert.True(hook.Enqueue(Msg("first")));
        await Until(() => fake.Posts.Count >= 2);
        Assert.Equal(new[] { "first", "first" }, fake.Contents(OwnHook).Select(Desc));
        Assert.Empty(logged);

        // A refused post is dropped and logged - by the sender's name, never its URL.
        fake.Answer = _ => new HttpResponseMessage(HttpStatusCode.NotFound);
        Assert.True(hook.Enqueue(Msg("second")));
        await Until(() => logged.Count >= 1);
        Assert.Equal("Discord webhook (runners' spots): post failed (HTTP 404), dropped.", Assert.Single(logged));
        fake.Answer = _ => throw new HttpRequestException("Connection refused (discord.com:443)");
        Assert.True(hook.Enqueue(Msg("third")));
        await Until(() => logged.Count >= 2);
        Assert.Equal(2, logged.Count);
        Assert.All(logged, l => Assert.DoesNotContain("TOKEN", l));

        // No URL: off, nothing queued.
        Assert.False(new PbWebhook("", null).Enqueue(Msg("nothing")));
    }

    [Fact]
    public void PbNews_Target()
    {
        var off = PbSettings.Values.Off;
        var same = new PbSettings.Values(true, false, OwnHook);
        var own = new PbSettings.Values(true, true, OwnHook);
        // Community / run spots with nothing set on /admin: FOREST_DISCORD_WEBHOOK, whatever runners' spots do.
        Assert.Equal(OfficialHook, PbNews.Target(true, false, off, OfficialHook));
        Assert.Equal(OfficialHook, PbNews.Target(true, true, off, OfficialHook));
        Assert.Equal(OfficialHook, PbNews.Target(true, false, own, OfficialHook));
        Assert.Null(PbNews.Target(true, false, own, ""));
        Assert.Null(PbNews.Target(true, true, own, ""));
        // Runners' spots: off, the same channel, their own.
        Assert.Null(PbNews.Target(false, false, off, OfficialHook));
        Assert.Null(PbNews.Target(false, false, new PbSettings.Values(false, true, OwnHook), OfficialHook));
        Assert.Equal(OfficialHook, PbNews.Target(false, false, same, OfficialHook));
        Assert.Null(PbNews.Target(false, false, same, ""));                 // the same channel, and there is none
        Assert.Equal(OwnHook, PbNews.Target(false, false, own, ""));        // their own works without the official one
        Assert.Null(PbNews.Target(false, false, new PbSettings.Values(true, true, ""), OfficialHook));

        // T-0294: each kind's own webhook from /admin wins over the env one; an empty one falls back.
        var kinds = new PbSettings.Values(true, false, "", CommunityHook, RunSpotsHook);
        Assert.Equal(CommunityHook, PbNews.Target(true, false, kinds, OfficialHook));
        Assert.Equal(RunSpotsHook, PbNews.Target(true, true, kinds, OfficialHook));
        Assert.Equal(RunSpotsHook, PbNews.Target(true, true, kinds, ""));   // no env needed
        Assert.Equal(CommunityHook, PbNews.Target(false, false, kinds, OfficialHook));   // "the same channel" = the community spots'
        var communityOnly = new PbSettings.Values(false, false, "", CommunityHook, "");
        Assert.Equal(OfficialHook, PbNews.Target(true, true, communityOnly, OfficialHook));
        Assert.Null(PbNews.Target(true, true, communityOnly, ""));
    }

    // --- security audit (2026-10-04) -------------------------------------------------

    [Fact]
    public async Task OwnerDelete_OfALookAlikeId_LeavesTheOtherSpotsRunFiles()
    {
        string ta = await Register(A), tb = await Register(B);
        var seg = TestSegment("s-0123456789ab");
        await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 5f)));
        long runId = (await _http.GetFromJsonAsync<JsonObject>("/api/spots/" + seg.Id))["routes"][0]["board"][0]["id"].GetValue<long>();

        // B's own spot whose id makes the same folder name (the dot is trimmed).
        var twin = TestSegment(".s-0123456789ab");
        Assert.Equal(Store.SafeName(seg.Id), Store.SafeName(twin.Id));
        Assert.Equal(HttpStatusCode.OK, (await Upload(tb, Bundle(twin, RunText(twin, B, 12f, 5f)))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await DeleteSpot(tb, twin.Id)).StatusCode);

        // A's run is still downloadable: only B's file went.
        var file = await _http.GetAsync("/api/runs/" + runId + "/file");
        Assert.Equal(HttpStatusCode.OK, file.StatusCode);
        Assert.Contains("duration", (await file.Content.ReadAsStringAsync()).ToLowerInvariant());
        var detail = await _http.GetFromJsonAsync<JsonObject>("/api/runs/" + runId);
        Assert.True(detail["path"].AsArray().Count > 0);
    }

    [Fact]
    public async Task LinkPreview_DollarSignsInRunnerText_AreText()
    {
        string ta = await Register(A);
        var seg = TestSegment("s-0123456789ac");
        seg.Name = "$_ $` $' $$ $0";
        await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 5f)));
        string html = await _http.GetStringAsync("/spot/" + seg.Id);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(html, "<script src=\"/app\\.js"));
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(html, "<title>"));
        Assert.Contains("<title>$_ $` $&#39; $$ $0 - Forest Overlay</title>", html);
    }

    [Fact]
    public void PbPost_ClipsLongNames()
    {
        var post = PbNews.Embed(new Runs.PbFound(new string('r', 500) + "\n@everyone", new string('s', 100_000), "s-1", "r", 7, 59f, 60f,
                                                 true, new string('c', 5000), 1, 2, 70f), "https://x/spot/s-1/r?run=7");
        string m = post.ToJsonString();
        Assert.True(m.Length < 900, "post is " + m.Length + " characters");
        Assert.Equal(new string('s', 80), (string)E(post)["title"]);
        Assert.Equal(PbNews.MaxRunner, Author(post).IndexOf(" \u00B7 "));
        Assert.Equal(new string('c', 40), Field(post, "Category"));
    }

    [Fact]
    public async Task Webhook_CapsEachRunnersPostsAnHour()
    {
        FakeWebhook();
        var hook = _factory.Services.GetRequiredService<PbWebhook>();
        DateTime now = new DateTime(2026, 10, 4, 12, 0, 0, DateTimeKind.Utc);
        hook.Now = () => now;
        string ta = await Register(A), tb = await Register(B);
        var seg = TestSegment("s-dddddddddddd");
        MakeCommunity(seg);

        // A sets a PB after PB: five posts, then nothing for the hour.
        for (int i = 0; i < 7; i++)
            Assert.Equal(HttpStatusCode.OK, (await PbUpload(ta, Bundle(seg, RunText(seg, A, 20f - i, 5f, i)))).StatusCode);
        Assert.Equal(PbWebhook.PerRunnerPerHour, hook.Recent.Count);
        // Another runner still posts.
        await PbUpload(tb, Bundle(seg, RunText(seg, B, 30f, 5f, 1)));
        Assert.Equal(PbWebhook.PerRunnerPerHour + 1, hook.Recent.Count);
        Assert.Contains("Runner 0000", Author(hook.Recent[^1]));
        // An hour on, A posts again.
        now = now.AddMinutes(61);
        await PbUpload(ta, Bundle(seg, RunText(seg, A, 13f, 2f, 20)));
        Assert.Equal(PbWebhook.PerRunnerPerHour + 2, hook.Recent.Count);
    }

    [Fact]
    public async Task LinkPreview_NamesTheSitesAddress_NotTheHostHeader()
    {
        string ta = await Register(A);
        var seg = TestSegment("s-0123456789ad");
        await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 5f)));
        foreach (string path in new[] { "/spot/" + seg.Id, "/compare" })
        {
            var msg = new HttpRequestMessage(HttpMethod.Get, path);
            msg.Headers.Host = "evil.example";
            string html = await (await _http.SendAsync(msg)).Content.ReadAsStringAsync();
            Assert.Contains("og:url\" content=\"https://forest.deter.cloud/", html);
            Assert.DoesNotContain("evil.example", html);
        }
    }

    [Fact]
    public async Task Upload_SegmentIdsAreCapped_OldAndRandomOnesFit()
    {
        string ta = await Register(A);
        // The plugin's ids - random (12 to 32 hex) and legacy slugs - go in.
        foreach (string id in new[] { "s-0123456789ae", "s-" + new string('f', 32), "spot.my.new-spot-3",
                                      "spot." + new string('c', 30) + "." + new string('n', 40) })
        {
            var seg = TestSegment(id);
            Assert.True(id.Length <= Runs.MaxSegmentId, id);
            Assert.Equal(HttpStatusCode.OK, (await Upload(ta, Bundle(seg, RunText(seg, A, 10f, 5f)))).StatusCode);
        }
        // Past the cap: refused (400 - the plugin sets the file aside, no retry),
        // and nothing is stored.
        var tooLong = TestSegment("s-" + new string('a', Runs.MaxSegmentId));
        var r = await Upload(ta, Bundle(tooLong, RunText(tooLong, A, 10f, 5f)));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("segment id", await r.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/spots/" + tooLong.Id)).StatusCode);
        Assert.Equal(UploadOutcome.Refused, SiteProtocol.Classify(400));
    }

    [Theory]
    [InlineData("ground-dry/3/12_7.jpg", true)]
    [InlineData("ground/3/12_7.jpg\n", false)]
    [InlineData("ground/3/../../12_7.jpg", false)]
    public void AerialUploadPaths(string path, bool allowed) => Assert.Equal(allowed, UploadPath.IsTile(path));

    /// scripts/site-smoke.py seeds the throwaway site with smoke-run.foseg;
    /// this keeps it uploadable as the formats move. Rewrite it with
    /// FOREST_WRITE_SMOKE_FIXTURE=1 dotnet test --filter SmokeFixture.
    [Fact]
    public async Task SmokeFixture_Uploads()
    {
        string dir = AppContext.BaseDirectory;
        while (dir != null && !Directory.Exists(Path.Combine(dir, "site", "ForestSite.Tests"))) dir = Path.GetDirectoryName(dir);
        Assert.NotNull(dir);
        string path = Path.Combine(dir, "site", "ForestSite.Tests", "smoke-run.foseg");
        if (Environment.GetEnvironmentVariable("FOREST_WRITE_SMOKE_FIXTURE") == "1")
        {
            Segment seg = TestSegment("s-5a0ce0000001");
            File.WriteAllText(path, Bundle(seg, RunText(seg, A, 12.5f, 6.25f)));
        }
        var r = await Upload(await Register(A), File.ReadAllText(path));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Single((await r.Content.ReadFromJsonAsync<JsonObject>())["added"].AsArray());
    }
}
