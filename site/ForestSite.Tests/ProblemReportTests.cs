using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ForestSite.Tests;

// Automatic problem reports (T-0549): POST /api/problems relays the runner's
// zip to a Discord webhook the owner sets. Every answer of the wire format,
// the caps, the cleaning of what a runner typed, and that the webhook URL is
// never shown in full. Discord is a fake handler: no real call is made.
[Collection("site")]
public sealed class ProblemReportTests : IDisposable
{
    private const string Hook = "https://discord.com/api/webhooks/1234567890/problem_TOKEN-wxyz";

    private readonly string _data;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _http;
    private readonly ProblemReports _problems;
    private readonly FakeDiscord _discord = new();
    private DateTime _now = new(2026, 12, 11, 12, 0, 0, DateTimeKind.Utc);

    public ProblemReportTests()
    {
        _data = Path.Combine(Path.GetTempPath(), "forest-site-test-" + Guid.NewGuid().ToString("N"));
        Environment.SetEnvironmentVariable("FOREST_DATA", _data);
        Environment.SetEnvironmentVariable("FOREST_SRC_SYNC", "off");
        Environment.SetEnvironmentVariable("FOREST_ADMIN_TOKEN", "admin-secret");
        _factory = new WebApplicationFactory<Program>();
        _http = _factory.CreateClient();
        _problems = _factory.Services.GetRequiredService<ProblemReports>();
        _problems.Http = new HttpClient(_discord);
        _problems.Now = () => _now;
    }

    public void Dispose()
    {
        _http.Dispose();
        _factory.Dispose();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_data, true); } catch { }
    }

    /// A fake Discord: every post it got (URL, the payload_json, the attached file's bytes).
    private sealed class FakeDiscord : HttpMessageHandler
    {
        public readonly List<(string url, JsonObject payload, byte[] file, string fileName)> Posts = new();
        public Func<HttpResponseMessage> Answer = () => new HttpResponseMessage(HttpStatusCode.OK);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            string boundary = r.Content.Headers.ContentType.Parameters.First(p => p.Name == "boundary").Value.Trim('"');
            var reader = new MultipartReader(boundary, await r.Content.ReadAsStreamAsync(ct));
            JsonObject payload = null;
            byte[] file = null;
            string fileName = null;
            while (await reader.ReadNextSectionAsync(ct) is { } section)
            {
                var cd = section.GetContentDispositionHeader();
                using var ms = new MemoryStream();
                await section.Body.CopyToAsync(ms, ct);
                if (cd.Name.Value == "payload_json") payload = JsonNode.Parse(Encoding.UTF8.GetString(ms.ToArray())) as JsonObject;
                else { file = ms.ToArray(); fileName = cd.FileName.Value; }
            }
            lock (Posts) Posts.Add((r.RequestUri.ToString(), payload, file, fileName));
            return Answer();
        }
    }

    private static byte[] Zip(string text = "log line")
    {
        using var ms = new MemoryStream();
        using (var z = new System.IO.Compression.ZipArchive(ms, System.IO.Compression.ZipArchiveMode.Create, true))
        using (var w = new StreamWriter(z.CreateEntry("report.txt").Open()))
            w.Write(text);
        return ms.ToArray();
    }

    private async Task SetHook(string url = Hook)
    {
        var msg = new HttpRequestMessage(HttpMethod.Put, "/api/admin/problems") { Content = JsonContent.Create(new { webhook = url }) };
        msg.Headers.Add("X-Admin-Token", "admin-secret");
        Assert.Equal(HttpStatusCode.OK, (await _http.SendAsync(msg)).StatusCode);
    }

    private Task<HttpResponseMessage> Send(string install = "abcd1234-ef56", string fp = "0123456789abcdef0123", string count = "3",
                                           string summary = "Crash%20in%20restore", string version = "0.24.453", string token = null,
                                           byte[] body = null, string contentType = "application/zip", string problems = null)
    {
        var msg = new HttpRequestMessage(HttpMethod.Post, "/api/problems") { Content = new ByteArrayContent(body ?? Zip()) };
        msg.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);
        void H(string k, string v) { if (v != null) msg.Headers.Add(k, v); }
        H("X-Install-Id", install); H("X-Problem-Fingerprint", fp); H("X-Problem-Count", count);
        H("X-Problem-Summary", summary); H("X-Plugin-Version", version); H("X-Runner-Token", token);
        H("X-Problems", problems);
        return _http.SendAsync(msg);
    }

    private static async Task<string> Error(HttpResponseMessage r) => (string)(await r.Content.ReadFromJsonAsync<JsonObject>())["error"];

    [Fact]
    public async Task NoWebhook_Answers503AndNothingIsPosted()
    {
        var r = await Send();
        Assert.Equal(HttpStatusCode.ServiceUnavailable, r.StatusCode);
        Assert.Empty(_discord.Posts);
        // Turned off again by saving it empty.
        await SetHook();
        await SetHook("");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await Send()).StatusCode);
        // A refused 503 used no cap slot: the install can still send five once it is set.
        await SetHook();
        for (int i = 0; i < ProblemReports.PerInstallPerHour; i++) Assert.Equal(HttpStatusCode.OK, (await Send()).StatusCode);
    }

    [Fact]
    public async Task Sent_PostsTheSummaryTheCountsAndTheZip_Anonymous()
    {
        await SetHook();
        byte[] zip = Zip("hello");
        var r = await Send(body: zip);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var p = Assert.Single(_discord.Posts);
        Assert.Equal(Hook, p.url);
        string content = (string)p.payload["content"];
        Assert.Contains("Crash in restore", content);
        Assert.Contains("anonymous", content);
        Assert.Contains("`abcd1234`", content);           // the install, short
        Assert.Contains("`0123456789ab`", content);       // the fingerprint, short
        Assert.Contains("seen 3x", content);
        Assert.Contains("0.24.453", content);
        Assert.Empty(p.payload["allowed_mentions"]["parse"].AsArray());
        Assert.Equal(zip, p.file);
        Assert.Equal("problem-0123456789ab.zip", p.fileName);
        Assert.DoesNotContain("abcd1234-ef56", content);   // never the whole install id
    }

    [Fact]
    public async Task ARunnersToken_NamesThem_AnUnknownOneIsAnonymous()
    {
        await SetHook();
        var reg = await _http.PostAsJsonAsync("/api/register", new { runner = "r-0123456789abcdef", name = "Speedy *Gonzales*" });
        string token = (string)(await reg.Content.ReadFromJsonAsync<JsonObject>())["token"];

        Assert.Equal(HttpStatusCode.OK, (await Send(token: token)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(install: "other-install", token: "not-a-real-token")).StatusCode);
        string named = (string)_discord.Posts[0].payload["content"], anon = (string)_discord.Posts[1].payload["content"];
        Assert.Contains("Speedy \\*Gonzales\\*", named);
        Assert.DoesNotContain("anonymous", named);
        Assert.Contains("anonymous", anon);
        Assert.DoesNotContain(token, named);
    }

    [Fact]
    public async Task WhatARunnerTyped_IsCleanedBeforeDiscord()
    {
        await SetHook();
        string nasty = "@everyone @here <@123456> <#99> **bold** [click](http://evil.example) `code` ||spoiler||\r\n# heading\u202E\u0000";
        var r = await Send(summary: Uri.EscapeDataString(nasty));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        string content = (string)_discord.Posts.Single().payload["content"];
        string first = content.Split('\n')[0];
        Assert.Equal(2, content.Split('\n').Length);                 // the summary is one line
        Assert.False(first.Contains("@everyone", StringComparison.Ordinal));   // a zero-width space cuts it (ordinal: culture compares ignore it)
        Assert.False(first.Contains("@here", StringComparison.Ordinal));
        Assert.False(first.Contains("<@1", StringComparison.Ordinal));                        // the id is cut from its "<@"
        Assert.False(first.Contains("<#9", StringComparison.Ordinal));
        Assert.DoesNotContain("**bold**", first);
        Assert.DoesNotContain("](", first);
        Assert.False(first.Contains((char)0x202E));
        Assert.False(first.Contains('\0'));
        Assert.Equal(4, (int)_discord.Posts.Single().payload["flags"]);   // no link previews
    }

    [Fact]
    public void Summary_DecodesClipsAndRefusesBadEncoding()
    {
        Assert.Equal("café crash", ProblemReports.Summary("caf%C3%A9%20crash"));
        Assert.Equal("(no summary)", ProblemReports.Summary(null));
        Assert.Equal("(no summary)", ProblemReports.Summary("%0A%0D"));
        Assert.Equal(200, ProblemReports.Summary(new string('a', 500)).Length);
        Assert.Null(ProblemReports.Summary("%zz"));
        Assert.Null(ProblemReports.Summary("abc%4"));
        Assert.Null(ProblemReports.Summary("%FF%FE"));      // not UTF-8
        Assert.Null(ProblemReports.Summary("café"));   // raw non-ASCII is not percent-encoded
    }

    [Fact]
    public async Task BadInput_Answers400()
    {
        await SetHook();
        string longId = new('a', 65);
        foreach (var (what, r) in new (string, Task<HttpResponseMessage>)[]
        {
            ("no install id", Send(install: null)), ("install id with a space", Send(install: "a b")), ("install id too long", Send(install: longId)),
            ("install id with a dot", Send(install: "a.b")),
            ("no fingerprint", Send(fp: null)), ("fingerprint not hex", Send(fp: "xyz")), ("fingerprint too long", Send(fp: new string('a', 65))),
            ("count not a number", Send(count: "many")), ("count zero", Send(count: "0")), ("count negative", Send(count: "-2")),
            ("summary badly encoded", Send(summary: "%zz")),
            ("not a zip", Send(body: Encoding.UTF8.GetBytes("just text"))), ("empty body", Send(body: new byte[0])),
            ("wrong content type", Send(contentType: "text/plain")),
        })
        {
            var a = await r;
            Assert.True(a.StatusCode == HttpStatusCode.BadRequest, what + " -> " + a.StatusCode);
            Assert.False(string.IsNullOrEmpty(await Error(a)), what);
        }
        Assert.Empty(_discord.Posts);
        // A refused report used no cap slot and left no count.
        Assert.Equal(0, (long)_problems.Status()["reports"]);
        for (int i = 0; i < ProblemReports.PerInstallPerHour; i++) Assert.Equal(HttpStatusCode.OK, (await Send()).StatusCode);
    }

    // --- bundles (T-0619): X-Problems, one post for the whole list ------------------------------

    /// The X-Problems value: lines "<fp>\t<count>\t<summary>", percent-encoded as a whole.
    private static string Bundle(params string[] lines) => Uri.EscapeDataString(string.Join("\n", lines));

    [Fact]
    public async Task ABundle_PostsOnceListingEveryProblem_AndCountsOnce()
    {
        await SetHook();
        byte[] zip = Zip("bundle");
        var r = await Send(body: zip, problems: Bundle("aaaa1111bbbb2222\t3\tCrash in restore", "cccc3333dddd4444\t1\tNullReference in **Map**", "eeee5555\t12\t@everyone caf\u00E9"));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var p = Assert.Single(_discord.Posts);              // one post, one zip
        Assert.Equal(zip, p.file);
        Assert.Equal("problems-aaaa1111bbbb.zip", p.fileName);
        string content = (string)p.payload["content"];
        Assert.Contains("3 problems", content);
        Assert.Contains("Crash in restore (seen 3x, `aaaa1111bbbb`)", content);
        Assert.Contains("(seen 1x, `cccc3333dddd`)", content);
        Assert.Contains("(seen 12x, `eeee5555`)", content);
        Assert.Contains("caf\u00E9", content);
        Assert.False(content.Contains("**Map**", StringComparison.Ordinal));        // cleaned as before
        Assert.False(content.Contains("@everyone", StringComparison.Ordinal));
        Assert.Contains("anonymous", content);
        Assert.Contains("`abcd1234`", content);
        Assert.Contains("0.24.453", content);
        Assert.Empty(p.payload["allowed_mentions"]["parse"].AsArray());
        // The old single-problem headers are ignored beside it, and the caps count the request.
        Assert.DoesNotContain("Crash in restore (seen 3x, `0123", content);
        var st = _problems.Status();
        Assert.Equal(1, (long)st["reports"]);
        var mine = JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(_problems.Installs())).AsArray().Single();
        Assert.Equal(16, (int)mine["problems"]);
        for (int i = 1; i < ProblemReports.PerInstallPerHour; i++) Assert.Equal(HttpStatusCode.OK, (await Send(problems: Bundle("aa\t1\tx"))).StatusCode);
        Assert.Equal((HttpStatusCode)429, (await Send(problems: Bundle("aa\t1\tx"))).StatusCode);
    }

    [Fact]
    public async Task ABundleOfOne_AndATrailingNewline_AreFine()
    {
        await SetHook();
        Assert.Equal(HttpStatusCode.OK, (await Send(problems: Uri.EscapeDataString("ab12\t2\tOnly one\n"))).StatusCode);
        string content = (string)_discord.Posts.Single().payload["content"];
        Assert.Contains("1 problem\n", content);
        Assert.Contains("Only one (seen 2x, `ab12`)", content);
    }

    [Fact]
    public async Task ALongBundle_IsCutToDiscordsLimit_WithAndNMore()
    {
        await SetHook();
        var lines = Enumerable.Range(0, ProblemReports.MaxBundle).Select(i => (i + 10).ToString("x2") + "\t" + (i + 1) + "\t" + new string((char)('a' + i % 26), 200)).ToArray();
        Assert.Equal(HttpStatusCode.OK, (await Send(problems: Bundle(lines))).StatusCode);
        string content = (string)_discord.Posts.Single().payload["content"];
        Assert.True(content.Length <= ProblemReports.MaxContent, content.Length + " characters");
        Assert.Matches(@"\.\.\.and \d+ more", content);
        Assert.Contains("30 problems", content);
        Assert.Contains("Runner: anonymous", content);   // the meta line survives the cut
        int shown = content.Split('\n').Count(l => l.StartsWith("- "));
        Assert.Contains("...and " + (ProblemReports.MaxBundle - shown) + " more", content);
        Assert.True(shown >= 5 && shown < ProblemReports.MaxBundle);
        // Short lines all fit: no cut.
        Assert.Equal(HttpStatusCode.OK, (await Send(install: "other-one", problems: Bundle(Enumerable.Range(0, 30).Select(i => "ab\t1\ts" + i).ToArray()))).StatusCode);
        Assert.DoesNotContain("more", (string)_discord.Posts[1].payload["content"]);
    }

    [Fact]
    public async Task ABadBundle_Answers400_AndUsesNothing()
    {
        await SetHook();
        string tooMany = Bundle(Enumerable.Range(0, ProblemReports.MaxBundle + 1).Select(i => "ab\t1\tx").ToArray());
        foreach (var (what, value) in new[]
        {
            ("31 lines", tooMany), ("over 8 KB", "ab%091%09" + new string('x', ProblemReports.MaxBundleHeader)), ("only a newline", Uri.EscapeDataString("\n")),
            ("no tabs", Bundle("ab12 3 summary")), ("two fields", Bundle("ab12\t3")),
            ("fingerprint not hex", Bundle("zz\t1\tx")), ("fingerprint empty", Bundle("\t1\tx")), ("fingerprint too long", Bundle(new string('a', 65) + "\t1\tx")),
            ("count not a number", Bundle("ab\tmany\tx")), ("count zero", Bundle("ab\t0\tx")), ("count negative", Bundle("ab\t-1\tx")),
            ("bad line among good", Bundle("ab\t1\tgood", "nope", "cd\t1\tgood")), ("empty line between", Bundle("ab\t1\tx", "", "cd\t1\ty")),
            ("bad encoding", "%zz"), ("not UTF-8", "%FF%FE"), ("raw non-ASCII", "ab\t1\tcaf\u00E9"),
        })
        {
            var a = await Send(problems: value);
            Assert.True(a.StatusCode == HttpStatusCode.BadRequest, what + " -> " + a.StatusCode);
            Assert.StartsWith("X-Problems", await Error(a));
        }
        Assert.Empty(_discord.Posts);
        Assert.Equal(0, (long)_problems.Status()["reports"]);
        // Exactly 8 KB as sent is still accepted.
        string edge = "ab%091%09" + new string('x', ProblemReports.MaxBundleHeader - 9);
        Assert.Equal(ProblemReports.MaxBundleHeader, edge.Length);
        Assert.Equal(HttpStatusCode.OK, (await Send(problems: edge)).StatusCode);
        Assert.Single(_discord.Posts);
        // A bundle needs the same zip and install id as a single report.
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(problems: Bundle("ab\t1\tx"), body: Encoding.UTF8.GetBytes("text"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(problems: Bundle("ab\t1\tx"), install: "a b")).StatusCode);
    }

    [Fact]
    public async Task TheOldSingleForm_StillWorks_AndABundleNeedsNoOldHeaders()
    {
        await SetHook();
        Assert.Equal(HttpStatusCode.OK, (await Send(install: "old-install")).StatusCode);   // v0.24.453: no X-Problems
        string old = (string)_discord.Posts[0].payload["content"];
        Assert.Contains("**Problem report** - Crash in restore", old);
        Assert.Contains("problem `0123456789ab` | seen 3x", old);
        Assert.Equal("problem-0123456789ab.zip", _discord.Posts[0].fileName);
        // A bundle without the single-problem headers at all.
        Assert.Equal(HttpStatusCode.OK, (await Send(install: "new-install", fp: null, count: null, summary: null, problems: Bundle("ab12\t1\tNew form"))).StatusCode);
        Assert.Contains("New form", (string)_discord.Posts[1].payload["content"]);
    }

    [Fact]
    public async Task MissingCountAndSummary_AreFine()
    {
        await SetHook();
        Assert.Equal(HttpStatusCode.OK, (await Send(count: null, summary: null, version: null)).StatusCode);
        string content = (string)_discord.Posts.Single().payload["content"];
        Assert.Contains("(no summary)", content);
        Assert.Contains("seen 1x", content);
        Assert.Contains("plugin ?", content);
    }

    [Fact]
    public async Task OverEightMegabytes_Answers413()
    {
        await SetHook();
        var r = await Send(body: new byte[ProblemReports.MaxZipBytes + 1]);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, r.StatusCode);
        // Exactly 8 MB is allowed (a zip header and padding).
        var ok = new byte[ProblemReports.MaxZipBytes];
        ok[0] = (byte)'P'; ok[1] = (byte)'K'; ok[2] = 3; ok[3] = 4;
        Assert.Equal(HttpStatusCode.OK, (await Send(body: ok)).StatusCode);
        Assert.Single(_discord.Posts);
    }

    [Fact]
    public async Task PerInstallCap_Answers429WithRetryAfter_AndFreesAfterAnHour()
    {
        await SetHook();
        for (int i = 0; i < ProblemReports.PerInstallPerHour; i++) Assert.Equal(HttpStatusCode.OK, (await Send()).StatusCode);
        var limited = await Send();
        Assert.Equal((HttpStatusCode)429, limited.StatusCode);
        Assert.True(limited.Headers.RetryAfter?.Delta?.TotalSeconds is > 0 and <= 3600);
        Assert.Equal(ProblemReports.PerInstallPerHour, _discord.Posts.Count);
        // Another install is not held back by it.
        Assert.Equal(HttpStatusCode.OK, (await Send(install: "second-install")).StatusCode);
        // An hour later the first install can send again.
        _now = _now.AddMinutes(61);
        Assert.Equal(HttpStatusCode.OK, (await Send()).StatusCode);
    }

    [Fact]
    public async Task GlobalCap_StopsAFloodOfInstalls()
    {
        await SetHook();
        for (int i = 0; i < ProblemReports.GlobalPerHour; i++)
            Assert.Equal(HttpStatusCode.OK, (await Send(install: "install-" + i)).StatusCode);
        Assert.Equal((HttpStatusCode)429, (await Send(install: "one-more")).StatusCode);
        Assert.Equal(ProblemReports.GlobalPerHour, _discord.Posts.Count);
        _now = _now.AddMinutes(61);
        Assert.Equal(HttpStatusCode.OK, (await Send(install: "one-more")).StatusCode);
    }

    [Fact]
    public async Task DiscordFailing_Answers503_AndTheReportIsNotCounted()
    {
        await SetHook();
        _discord.Answer = () => new HttpResponseMessage(HttpStatusCode.InternalServerError);
        for (int i = 0; i < ProblemReports.PerInstallPerHour + 2; i++)
            Assert.Equal(HttpStatusCode.ServiceUnavailable, (await Send()).StatusCode);   // never 429: nothing was posted
        Assert.Equal(0, (long)_problems.Status()["reports"]);

        _discord.Answer = () => throw new HttpRequestException("no route");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await Send()).StatusCode);

        _discord.Answer = () => new HttpResponseMessage(HttpStatusCode.OK);
        Assert.Equal(HttpStatusCode.OK, (await Send()).StatusCode);
        Assert.Equal(1, (long)_problems.Status()["reports"]);
    }

    [Fact]
    public async Task OnlyPerInstallCountsAreKept()
    {
        await SetHook();
        await Send(count: "4");
        await Send(count: "2");
        await Send(install: "zzzzzzzz-9999");
        var st = _problems.Status();
        Assert.Equal(2, (long)st["installs"]);
        Assert.Equal(3, (long)st["reports"]);
        var mine = JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(_problems.Installs())).AsArray()
            .Single(o => (string)o["install"] == "abcd1234");
        Assert.Equal(2, (int)mine["reports"]);
        Assert.Equal(6, (int)mine["problems"]);
        // The zip is not kept anywhere in the data folder.
        Assert.DoesNotContain(Directory.GetFiles(_data, "*", SearchOption.AllDirectories), f => f.EndsWith(".zip"));
    }

    [Fact]
    public async Task AdminSetting_OwnerOnly_ValidatedAndNeverShownInFull()
    {
        string body = "{\"webhook\":\"" + Hook + "\"}";
        // No token, a wrong one: refused.
        var anon = await _http.PutAsync("/api/admin/problems", new StringContent(body, Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.Forbidden, anon.StatusCode);
        var get0 = new HttpRequestMessage(HttpMethod.Get, "/api/admin/problems");
        Assert.Equal(HttpStatusCode.Forbidden, (await _http.SendAsync(get0)).StatusCode);

        // Only a Discord webhook address is accepted (no SSRF).
        foreach (string bad in new[] { "http://localhost:5083/x", "https://evil.example/api/webhooks/1/abc", "https://discord.com.evil.example/api/webhooks/1/abc", "not a url" })
        {
            var m = new HttpRequestMessage(HttpMethod.Put, "/api/admin/problems") { Content = JsonContent.Create(new { webhook = bad }) };
            m.Headers.Add("X-Admin-Token", "admin-secret");
            Assert.Equal(HttpStatusCode.BadRequest, (await _http.SendAsync(m)).StatusCode);
        }
        Assert.False(_problems.On);

        await SetHook();
        Assert.True(_problems.On);
        var get = new HttpRequestMessage(HttpMethod.Get, "/api/admin/problems");
        get.Headers.Add("X-Admin-Token", "admin-secret");
        var res = await _http.SendAsync(get);
        string text = await res.Content.ReadAsStringAsync();
        Assert.DoesNotContain("1234567890", text);
        Assert.DoesNotContain("problem_TOKEN", text);
        Assert.DoesNotContain("discord.com", text);
        var json = JsonNode.Parse(text);
        Assert.True((bool)json["status"]["set"]);
        Assert.Equal("...wxyz", (string)json["status"]["hint"]);
        // The save's own answer does not echo it either.
        var put = new HttpRequestMessage(HttpMethod.Put, "/api/admin/problems") { Content = JsonContent.Create(new { webhook = Hook }) };
        put.Headers.Add("X-Admin-Token", "admin-secret");
        Assert.DoesNotContain("problem_TOKEN", await (await _http.SendAsync(put)).Content.ReadAsStringAsync());
        // The admin log names the request path, never its body.
        Assert.DoesNotContain("problem_TOKEN", System.Text.Json.JsonSerializer.Serialize(_factory.Services.GetRequiredService<Store>().AdminLog()));
    }
}
