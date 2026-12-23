using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using ForestOverlay.Data;
using Xunit;

namespace ForestSite.Tests;

// speedrun.com's verified runs (T-0639 slice 1): the API parse, the stored
// poll over a fake handler, and the merge. The fixture is built in the shape
// speedrun.com's API docs give for /leaderboards/{game}/category/{category}
// ?embed=players - it is not a recorded response (the container cannot reach
// speedrun.com).
[Collection("site")]
public sealed class SpeedrunRunsTests : IDisposable
{
    private readonly string _data;
    private readonly Store _store;

    public SpeedrunRunsTests()
    {
        _data = Path.Combine(Path.GetTempPath(), "forest-site-test-" + Guid.NewGuid().ToString("N"));
        _store = new Store(_data);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_data, true); } catch { }
    }

    internal const string Leaderboard = @"{ ""data"": {
  ""weblink"": ""https://www.speedrun.com/the_forest"",
  ""runs"": [
    { ""place"": 1, ""run"": { ""id"": ""run1"", ""weblink"": ""https://www.speedrun.com/the_forest/run/run1"", ""date"": ""2026-01-05"",
        ""status"": { ""status"": ""verified"" }, ""players"": [ { ""rel"": ""user"", ""id"": ""uAAA"" } ],
        ""times"": { ""primary"": ""PT20M1.5S"", ""primary_t"": 1201.5 } } },
    { ""place"": 2, ""run"": { ""id"": ""run2"", ""weblink"": ""https://www.speedrun.com/the_forest/run/run2"", ""date"": ""2026-02-01"",
        ""status"": { ""status"": ""verified"" }, ""players"": [ { ""rel"": ""guest"", ""name"": ""Wanderer"" } ],
        ""times"": { ""primary_t"": 1300 } } },
    { ""place"": 3, ""run"": { ""id"": ""run3"", ""weblink"": ""https://www.speedrun.com/the_forest/run/run3"", ""date"": ""2026-03-01"",
        ""status"": { ""status"": ""verified"" }, ""players"": [ { ""rel"": ""user"", ""id"": ""uAAA"" } ],
        ""times"": { ""primary_t"": 1400 } } },
    { ""place"": 4, ""run"": { ""id"": ""run4"", ""weblink"": ""https://www.speedrun.com/the_forest/run/run4"", ""date"": ""2026-03-02"",
        ""status"": { ""status"": ""verified"" }, ""players"": [ { ""rel"": ""user"", ""id"": ""uBBB"" }, { ""rel"": ""user"", ""id"": ""uCCC"" } ],
        ""times"": { ""primary_t"": 1500.25 } } },
    { ""place"": 5, ""run"": { ""id"": ""rejected"", ""status"": { ""status"": ""rejected"" }, ""players"": [ { ""rel"": ""user"", ""id"": ""uBBB"" } ],
        ""times"": { ""primary_t"": 10 } } }
  ],
  ""players"": { ""data"": [
    { ""rel"": ""user"", ""id"": ""uAAA"", ""names"": { ""international"": ""Alpha"" } },
    { ""rel"": ""user"", ""id"": ""uBBB"", ""names"": { ""international"": ""Bravo"" } },
    { ""rel"": ""user"", ""id"": ""uCCC"", ""names"": { ""international"": ""Charlie"" } } ] } } }";

    private static List<SpeedrunRuns.SrcRun> Fixture() => SpeedrunRuns.Parse(JsonNode.Parse(Leaderboard), "any-normal");

    [Fact]
    public void Parse_VerifiedRuns_TimesInMs_PlayersNamed_AGuestHasNoId_RejectedSkipped()
    {
        var runs = Fixture();
        Assert.Equal(new[] { "run1", "run2", "run3", "run4" }, runs.Select(r => r.Id));
        Assert.Equal((1_201_500L, "2026-01-05", "https://www.speedrun.com/the_forest/run/run1"), (runs[0].TimeMs, runs[0].Date, runs[0].Weblink));
        Assert.Equal(("uAAA", "Alpha"), (runs[0].Players[0].Id, runs[0].Players[0].Name));
        Assert.Equal(("", "Wanderer"), (runs[1].Players[0].Id, runs[1].Players[0].Name));
        Assert.Equal(new[] { "Bravo", "Charlie" }, runs[3].Players.Select(p => p.Name));
        Assert.Equal(1_500_250L, runs[3].TimeMs);
    }

    [Fact]
    public void Targets_AVariableValueNamesTheVariable()
    {
        var json = JsonNode.Parse(@"{ ""data"": [
          { ""id"": ""cat1"", ""type"": ""per-game"", ""variables"": { ""data"": [
              { ""id"": ""var1"", ""is-subcategory"": true, ""values"": { ""values"": { ""val1"": { ""label"": ""Normal"" }, ""val2"": { ""label"": ""Hardmode"" } } } } ] } },
          { ""id"": ""cat2"", ""type"": ""per-game"", ""variables"": { ""data"": [] } },
          { ""id"": ""cat3"", ""type"": ""per-level"" } ] }");
        var t = SpeedrunRuns.Targets(json);
        Assert.Equal(new[] { "cat1/val1", "cat1/val2", "cat2" }, t.Select(x => x.Src));
        Assert.Equal(("cat1", "var1", "val2"), (t[1].Category, t[1].Variable, t[1].Value));
        Assert.Equal(("cat2", null, null), (t[2].Category, t[2].Variable, t[2].Value));
    }

    private sealed class FakeSrc : HttpMessageHandler
    {
        public readonly List<string> Urls = new();
        public bool Fail;
        public bool Gone, Empty;   // speedrun.com no longer lists cat1
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            string url = request.RequestUri!.ToString();
            Urls.Add(url);
            if (Fail) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
            string body = url.Contains("/leaderboards/") ? Leaderboard : Empty ? @"{ ""data"": [] }" : Gone ? @"{ ""data"": [ { ""id"": ""cat9"", ""type"": ""per-game"", ""variables"": { ""data"": [] } } ] }" : @"{ ""data"": [
              { ""id"": ""cat1"", ""type"": ""per-game"", ""variables"": { ""data"": [
                { ""id"": ""var1"", ""is-subcategory"": true, ""values"": { ""values"": { ""val1"": { ""label"": ""Normal"" } } } } ] } } ] }";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
        }
    }

    private Categories PublishedCategory()
    {
        var categories = new Categories(_store);
        var c = new RunCategory { Id = "any-normal", Name = "Any% - Normal", Status = "published", Source = "cat1/val1" };
        Assert.Null(categories.Save("any-normal", c.Format(), "admin").error);
        // A published category that does not follow speedrun.com is not read.
        Assert.Null(categories.Save("mine", new RunCategory { Id = "mine", Name = "Mine", Status = "published" }.Format(), "admin").error);
        return categories;
    }

    [Fact]
    public async Task Poll_StoresTheRuns_AskingTheVariableValue_AndAFailureKeepsThem()
    {
        var categories = PublishedCategory();
        var src = new SpeedrunRuns(_store);
        var fake = new FakeSrc();
        using var http = new HttpClient(fake);
        var done = await src.Poll(http, categories);
        Assert.Equal(new[] { "any-normal: 4 run(s)" }, done);
        Assert.Contains(fake.Urls, u => u.Contains("/leaderboards/" + Categories.SpeedrunGame + "/category/cat1?embed=players") && u.Contains("&var-var1=val1"));
        Assert.Equal(1, fake.Urls.Count(u => u.Contains("/leaderboards/")));   // "mine" has no source: not read
        Assert.Equal(new[] { "run1", "run2", "run3", "run4" }, src.Runs("any-normal").Select(r => r.Id));
        // The board's address on speedrun.com is the one its answer gave (T-1300).
        Assert.Equal("https://www.speedrun.com/the_forest", src.BoardUrl(categories.Current("any-normal")));
        Assert.Equal("", src.BoardUrl(categories.Current("mine")));
        Assert.Equal(new[] { "Bravo", "Charlie" }, src.Runs("any-normal")[3].Players.Select(p => p.Name));

        // The network fails: logged by the caller (it throws), the stored runs stay.
        fake.Fail = true;
        await Assert.ThrowsAnyAsync<Exception>(() => src.Poll(http, categories));
        Assert.Equal(4, src.Runs("any-normal").Count);

        // The category's source is gone from speedrun.com: its stored runs go, so the board stops ranking them.
        fake.Fail = false; fake.Gone = true;
        var gone = await src.Poll(http, categories);
        Assert.Equal(new[] { "any-normal: not on speedrun.com any more, its runs cleared" }, gone);
        Assert.Empty(src.Runs("any-normal"));

        // An empty category list is a broken read: it throws and nothing is cleared.
        src.Store("any-normal", Fixture());
        fake.Empty = true;
        await Assert.ThrowsAnyAsync<Exception>(() => src.Poll(http, categories));
        Assert.Equal(4, src.Runs("any-normal").Count);
    }

    [Fact]
    public void Merge_ARunnerLinkedFromTwoAccounts_KeepsTheFasterAccountsLink()
    {
        // uAAA (run1, 1201.5 s) and uBBB (run4, 1500.25 s) both link to r-TOOL1; Charlie stays apart.
        string Link(string id) => id == "uAAA" || id == "uBBB" ? "r-TOOL1" : null;
        foreach (var tool in new[] { new SpeedrunRuns.ToolRun[0], new[] { Tool("a1", "r-TOOL1", "Tooler", 1_600_000) } })
        {
            var rows = SpeedrunRuns.Merge(tool, Fixture(), Link);
            var own = Assert.Single(rows, r => r.RunnerId == "r-TOOL1");
            // run1 (the faster account's) is faster than any tool run here: the speedrun.com row, the tool run apart
            Assert.Equal(("speedrun.com", "run1", "Alpha"), (own.Source, own.SrcRunId, own.Name));
            Assert.Equal(tool.Length == 0 ? null : "a1", own.Tool?.AttemptId);
        }
    }

    private static SpeedrunRuns.ToolRun Tool(string attempt, string runner, string name, long ms) =>
        new(attempt, runner, name, ms, 1_000_000, "green", 1, new long[0]);

    [Fact]
    public void Merge_OneRowPerRunner_TheirBest_RankedAcrossSources_NoReplayOrVerdictOnSpeedrunComRows()
    {
        var tool = new[] { Tool("a1", "r-TOOL1", "Tooler", 1_250_000), Tool("a2", "r-TOOL2", "Other", 1_450_000) };
        var rows = SpeedrunRuns.Merge(tool, Fixture(), _ => null);
        // Alpha's best is run1 (run3 is slower), Wanderer a guest, Bravo and Charlie each their own row of the shared run.
        Assert.Equal(new[] { "Alpha", "Tooler", "Wanderer", "Other", "Bravo", "Charlie" }, rows.Select(r => r.Name));
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 5 }, rows.Select(r => r.Rank));
        Assert.Equal(new[] { "speedrun.com", "tool", "speedrun.com", "tool", "speedrun.com", "speedrun.com" }, rows.Select(r => r.Source));
        var a = rows[0];
        Assert.Equal(("", "", "run1", 1_201_500L), (a.AttemptId, a.Verdict, a.SrcRunId, a.TimerMs));
        Assert.Empty(a.SplitsMs);
        Assert.Equal("", rows[2].SrcPlayerId);   // the guest
    }

    [Fact]
    public void Merge_ALinkedRunner_GetsTheirFastestVerifiedTime()
    {
        // Alpha (uAAA) is r-TOOL1; Alpha's best speedrun.com run is run1, 1201.5 s (typed to the tenth).
        string Link(string id) => id == "uAAA" ? "r-TOOL1" : null;

        // speedrun.com is faster: its row ranks, the tool run rides along (BEST WITH THE TOOL), never mixed in.
        var slower = SpeedrunRuns.Merge(new[] { Tool("a1", "r-TOOL1", "Tooler", 1_210_000) }, Fixture(), Link);
        var src = Assert.Single(slower, r => r.RunnerId == "r-TOOL1");
        Assert.Equal(("speedrun.com", "", "Alpha", 1_201_500L, "run1", 1), (src.Source, src.AttemptId, src.Name, src.TimerMs, src.SrcRunId, src.Rank));
        Assert.Equal(("tool", "a1", 1_210_000L), (src.Tool.Source, src.Tool.AttemptId, src.Tool.TimerMs));
        Assert.Empty(src.SplitsMs);
        Assert.Equal(4, slower.Count);   // one row for Alpha / Tooler

        // The same run (the tool's time, cut to the tenth on speedrun.com): the tool row with the link.
        foreach (long same in new[] { 1_201_500L, 1_201_550L, 1_201_420L })
        {
            var rows = SpeedrunRuns.Merge(new[] { Tool("a1", "r-TOOL1", "Tooler", same) }, Fixture(), Link);
            var own = Assert.Single(rows, r => r.RunnerId == "r-TOOL1");
            Assert.Equal(("tool", "a1", "Alpha", "run1", "https://www.speedrun.com/the_forest/run/run1", same), (own.Source, own.AttemptId, own.Name, own.SrcRunId, own.SrcUrl, own.TimerMs));
            Assert.Null(own.Tool);
        }

        // The tool run is faster: a plain tool row, no link (the speedrun.com run is another, slower run).
        var faster = SpeedrunRuns.Merge(new[] { Tool("a1", "r-TOOL1", "Tooler", 1_100_000) }, Fixture(), Link);
        var t = Assert.Single(faster, r => r.RunnerId == "r-TOOL1");
        Assert.Equal(("tool", "a1", "", ""), (t.Source, t.AttemptId, t.SrcRunId, t.SrcUrl));

        // Unlinked: the same runner appears twice, apart.
        var apart = SpeedrunRuns.Merge(new[] { Tool("a1", "r-TOOL1", "Alpha", 1_201_500) }, Fixture(), _ => null);
        Assert.Equal(2, apart.Count(r => r.Name == "Alpha"));
    }

    [Theory]
    [InlineData(1_491_000, 1_491_320, true)]    // whole seconds: the tool's time cut
    [InlineData(1_491_000, 1_490_900, true)]    // ... or rounded up
    [InlineData(1_491_000, 1_492_000, false)]
    [InlineData(1_491_300, 1_491_320, true)]    // tenths
    [InlineData(1_491_300, 1_491_420, false)]
    [InlineData(1_491_320, 1_491_329, true)]    // hundredths
    [InlineData(1_491_321, 1_491_321, true)]    // ms: equal only
    [InlineData(1_491_321, 1_491_322, false)]
    public void SameRun_IsTheTimeToThePrecisionTypedOnSpeedrunCom(long src, long tool, bool same) =>
        Assert.Equal(same, SpeedrunRuns.SameRun(src, tool));

    [Fact]
    public void RunnerOfSrc_IsTheLatestLinkOfARunnerNotBanned()
    {
        Assert.NotNull(_store.Register("r-00000000000000a1", "one"));
        Assert.NotNull(_store.Register("r-00000000000000a2", "two"));
        Assert.Null(_store.RunnerOfSrc("uAAA"));
        _store.LinkSrc("", "r-00000000000000a1", "uAAA", "Alpha");
        Assert.Equal("r-00000000000000a1", _store.RunnerOfSrc("uAAA"));
        System.Threading.Thread.Sleep(5);
        _store.LinkSrc("", "r-00000000000000a2", "uAAA", "Alpha");
        Assert.Equal("r-00000000000000a2", _store.RunnerOfSrc("uAAA"));
        _store.Ban("r-00000000000000a2", true);
        Assert.Equal("r-00000000000000a1", _store.RunnerOfSrc("uAAA"));
        Assert.Null(_store.RunnerOfSrc(""));
    }

    [Fact]
    public async Task BoardApi_ListsSpeedrunComRowsOnlyWhenAsked()
    {
        var categories = PublishedCategory();
        new SpeedrunRuns(_store).Store("any-normal", Fixture());
        // The site (a factory) reads the same data dir.
        Environment.SetEnvironmentVariable("FOREST_DATA", _data);
        Environment.SetEnvironmentVariable("FOREST_SRC_SYNC", "off");
        using var factory = new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program>();
        using var http = factory.CreateClient();
        var plain = JsonNode.Parse(await http.GetStringAsync("/api/categories/any-normal/board"))!;
        Assert.Empty(plain["runs"]!.AsArray());
        Assert.Equal(0, (int)plain["runners"]!);
        Assert.DoesNotContain("speedrun.com", plain.ToJsonString());
        var text = await http.GetStringAsync("/api/categories/any-normal/board.txt");
        Assert.DoesNotContain("Alpha", text);

        var with = JsonNode.Parse(await http.GetStringAsync("/api/categories/any-normal/board?speedrun=1"))!;
        var runs = with["runs"]!.AsArray();
        Assert.Equal(new[] { "Alpha", "Wanderer", "Bravo", "Charlie" }, runs.Select(r => (string)r!["name"]!));
        Assert.All(runs, r => Assert.Equal(("speedrun.com", ""), ((string)r!["source"]!, (string)r["id"]!)));
        Assert.Equal("https://www.speedrun.com/the_forest/run/run1", (string)runs[0]!["srcUrl"]!);
        Assert.Equal("", (string)runs[0]!["verdict"]!);
        // It follows speedrun.com, which does not split it: one board on the site, whatever difficulty a link names (T-0738, T-1300).
        const string one = "Peaceful";
        foreach (string pick in new[] { one, "default" })
        {
            var board = JsonNode.Parse(await http.GetStringAsync("/api/categories/any-normal/board?speedrun=1&difficulty=" + pick))!;
            Assert.Equal(("", 0, 4), ((string)board["difficulty"]!, board["difficulties"]!.AsArray().Count, board["runs"]!.AsArray().Count));
            Assert.Equal("https://www.speedrun.com/the_forest?x=cat1", (string)board["srcUrl"]!);
        }
        // Recent: the same rows with their places, by day.
        var recent = JsonNode.Parse(await http.GetStringAsync("/api/categories/any-normal/board?speedrun=1&view=recent"))!;
        Assert.Equal("recent", (string)recent["view"]!);
        Assert.Equal(new[] { ("Bravo", "2026-03-02"), ("Charlie", "2026-03-02"), ("Wanderer", "2026-02-01"), ("Alpha", "2026-01-05") }.Select(x => x.Item1 + x.Item2),
            recent["runs"]!.AsArray().Select(r => (string)r!["name"]! + (string)r["at"]!));
        Assert.Equal(1, (int)recent["runs"]![3]!["rank"]!);
        // A category of the moderators' own keeps a board per difficulty and has no speedrun.com page.
        var mine = JsonNode.Parse(await http.GetStringAsync("/api/categories/mine/board?speedrun=1&difficulty=default"))!;
        Assert.Equal(("Normal", 3, ""), ((string)mine["difficulty"]!, mine["difficulties"]!.AsArray().Count, (string)mine["srcUrl"]!));
        // The RUNS list: speedrun.com's record, holder and latest day; no runs, no record.
        var list = JsonNode.Parse(await http.GetStringAsync("/api/categories"))!.AsArray();
        Assert.Equal(new[] { "any-normal", "mine" }, list.Select(c => (string)c!["id"]!));
        Assert.Equal((1_201_500L, "Alpha", 4, "2026-03-02"), ((long)list[0]!["record"]!["ms"]!, (string)list[0]!["record"]!["by"]!, (int)list[0]!["runners"]!, (string)list[0]!["latest"]!));
        Assert.Equal((null, "", 0), (list[1]!["record"], (string)list[1]!["latest"]!, (int)list[1]!["runners"]!));
        // The run file's text board carries them only when asked (speedrun=1), as src lines in board order.
        var asked = CategoryBoard.Parse(await http.GetStringAsync("/api/categories/any-normal/board.txt?speedrun=1"));
        Assert.Equal(new[] { "Alpha", "Wanderer", "Bravo", "Charlie" }, asked.Runs.Select(r => r.Name));
        Assert.All(asked.Runs, r => Assert.True(r.Src));
        Assert.Equal((1, "src:run1", "2026-01-05", "https://www.speedrun.com/the_forest/run/run1"), (asked.Runs[0].Rank, asked.Runs[0].AttemptId, asked.Runs[0].Day, asked.Runs[0].SrcUrl));
        Assert.Equal(4, asked.Runners);
        Assert.DoesNotContain("src|", await http.GetStringAsync("/api/categories/any-normal/board.txt?view=recent&speedrun=1"));
        Assert.DoesNotContain("src|", await http.GetStringAsync("/api/categories/any-normal/board.txt?speedrun=1&difficulty=" + one));
    }
}
