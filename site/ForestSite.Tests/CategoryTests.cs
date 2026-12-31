using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using ForestOverlay.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace ForestSite.Tests;

// Run categories (phase 4): speedrun.com's list, the moderators' versions,
// and an attempt judged against its category.
[Collection("site")]
public sealed class CategoryTests : IDisposable
{
    private readonly string _data;
    private readonly Store _store;
    private long _now = 1_000_000;

    public CategoryTests()
    {
        _data = Path.Combine(Path.GetTempPath(), "forest-site-test-" + Guid.NewGuid().ToString("N"));
        _store = new Store(_data);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_data, true); } catch { }
    }

    private Categories New() => new(_store, () => _now++);

    // The real answer (2026-12-27, links left out) of /games/w6j5341j/categories?embed=variables.
    private static List<Categories.Seed> RealSeeds() =>
        Categories.Seeds(JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "speedrun-categories.json"))));

    [Fact]
    public void Seeds_OnePerSubcategory_TheGameFromTheLabel()
    {
        var seeds = RealSeeds();
        var normal = seeds.Single(s => s.Name == "Any% (No Explosive Glitch) - Normal");
        Assert.Equal(("normal", "no", "no"), (normal.Difficulty, normal.Creative, normal.Multiplayer));
        var creative = seeds.Single(s => s.Name == "Any% (No Explosive Glitch) - Creative");
        Assert.Equal(("any", "yes"), (creative.Difficulty, creative.Creative));
        Assert.Equal("hard", seeds.Single(s => s.Name == "Any% (No Explosive Glitch) - Hardmode").Difficulty);
        // Not a game setting: the game is left open.
        Assert.Equal(("any", "any"), (seeds.Single(s => s.Name.EndsWith("Any% Bombs")).Difficulty, seeds.Single(s => s.Name.EndsWith("Any% Bombs")).Creative));
        Assert.All(seeds.Where(s => s.Name.StartsWith("Co-op")), s => Assert.Equal("yes", s.Multiplayer));
        // No subcategory: one, the runner picks the difficulty.
        var robe = seeds.Single(s => s.Name == "Bathrobe%");
        Assert.Equal(("any", "any"), (robe.Difficulty, robe.Creative));
        Assert.DoesNotContain(seeds, s => s.Src.Length == 0);
    }

    [Fact]
    public void Drafts_BathrobeSharkAndHundred_GetTheirClockAndEnd_CreativeStaysOpen()
    {
        var bathrobe = Categories.Draft(RealSeeds().First(s => s.Name.StartsWith("Bathrobe%")));
        Assert.Equal((RunCategory.ClockControl, "clothing-30", "any"), (bathrobe.Clock, bathrobe.EndEvent, bathrobe.Creative));
        var shark = Categories.Draft(new Categories.Seed("x/y", "Shark%", "rules", "any", "any", "no"));
        Assert.Equal((RunCategory.ClockControl, "shark-ragdoll", "any"), (shark.Clock, shark.EndEvent, shark.Creative));
        var hundred = Categories.Draft(new Categories.Seed("x/z", "100%", "rules", "any", "any", "no"));
        Assert.Equal((RunCategory.ClockFirstInput, "end-button-crash", true), (hundred.Clock, hundred.EndEvent, hundred.NeedsHundredPercent));
        // Bathrobe% and Shark% default to Creative (T-0695); the others do not.
        Assert.Equal(("creative", "creative", ""), (bathrobe.DefaultDifficulty, shark.DefaultDifficulty, hundred.DefaultDifficulty));
        Assert.Equal("creative", RunCategory.Parse(bathrobe.Format())[0].DefaultDifficulty);
        // What a draft says survives the published text.
        Assert.Contains("requires = 100-percent\n", hundred.Format());
        Assert.True(RunCategory.Parse(hundred.Format())[0].NeedsHundredPercent);
        // Any% and Co-op 100% keep the defaults.
        foreach (var name in new[] { "Any% - Normal", "Co-op 100%", "Any% Glitchless - Normal" })
        {
            var c = Categories.Draft(new Categories.Seed("x/" + name, name, "", "any", "any", "no"));
            Assert.Equal(("end-button", RunCategory.ClockFirstInput, false), (c.EndEvent, c.Clock, c.NeedsHundredPercent));
        }
    }

    [Fact]
    public void Sync_UntouchedOldDrafts_PickUpTheOfficialEnds_EditedKeepTheirs()
    {
        var cats = New();
        var seeds = RealSeeds();
        seeds.Add(new Categories.Seed("x/z", "100%", "rules", "any", "any", "no"));
        seeds.Add(new Categories.Seed("x/y", "Shark%", "rules", "any", "any", "no"));
        cats.Apply(seeds);
        // Drafts made before the seeds knew the ends: the defaults.
        foreach (var name in new[] { "Bathrobe%", "100%" })
        {
            string id = RunCategory.Slug(name);
            var c = cats.Current(id);
            c.Clock = RunCategory.ClockFirstInput; c.EndEvent = RunCategory.DefaultEndEvent; c.Requires = ""; c.DefaultDifficulty = "";
            Assert.Null(cats.Save(id, c.Format(), Categories.SyncUser).error);
        }
        // A moderator edited Shark%'s draft (still the defaults, but theirs).
        string shark = RunCategory.Slug("Shark%");
        var s2 = cats.Current(shark);
        s2.Clock = RunCategory.ClockFirstInput; s2.EndEvent = RunCategory.DefaultEndEvent; s2.Requires = ""; s2.DefaultDifficulty = "";
        Assert.Null(cats.Save(shark, s2.Format(), "maks").error);

        var done = cats.Apply(seeds);
        Assert.Equal("clothing-30", cats.Current(RunCategory.Slug("Bathrobe%")).EndEvent);
        Assert.True(cats.Current(RunCategory.Slug("100%")).NeedsHundredPercent);
        Assert.Equal(RunCategory.DefaultEndEvent, cats.Current(shark).EndEvent);
        Assert.Equal("creative", cats.Current(RunCategory.Slug("Bathrobe%")).DefaultDifficulty);
        Assert.Equal("", cats.Current(RunCategory.Slug("100%")).DefaultDifficulty);
        Assert.Equal("", cats.Current(shark).DefaultDifficulty);
        Assert.Equal(2, done.Count(d => d.StartsWith("set up from speedrun.com")));
        Assert.Empty(cats.Apply(seeds));
    }

    [Fact]
    public void Drafts_MovesTheRulesBanByName_AreBanned_TheOthersUndecided()   // T-2805
    {
        // The whole answer, over speedrun.com's real list: everything not named here is a moderator's.
        foreach (var d in RealSeeds().Select(Categories.Draft))
        {
            string banned = string.Join(",", RunCategory.Moves.Where(m => d.MovePolicy(m.Key) == RunCategory.MoveBanned).Select(m => m.Key));
            Assert.DoesNotContain(RunCategory.Moves, m => d.MovePolicy(m.Key) == RunCategory.Allowed);
            Assert.Equal(d.Name.Contains("Bombs") ? "" : d.Name.StartsWith("Any% (No Explosive Glitch)") ? "bomb-boost" : d.Name.Contains("Glitchless", StringComparison.OrdinalIgnoreCase) ? "clip" : "", banned);
            Assert.Empty(d.MoveRules());   // each is in the category's own words already
            Assert.Equal(d.Name.Contains("Bombs"), Categories.Clash(d, "bomb-boost") != null);
        }
        Assert.Equal(8, RealSeeds().Select(Categories.Draft).Count(d => d.MovePolicy("clip") == RunCategory.MoveBanned));
        Assert.Equal(4, RealSeeds().Select(Categories.Draft).Count(d => d.MovePolicy("bomb-boost") == RunCategory.MoveBanned));

        var inbounds = Categories.Draft(RealSeeds().Single(s => s.Name.StartsWith("Inbounds%")));
        Assert.Equal(new[] { "Out-of-bounds" }, inbounds.Banned.ToArray());
        var hundred = Categories.Draft(RealSeeds().Single(s => s.Name == "100%"));
        Assert.Equal((RunCategory.NormalOrHard, "no"), (hundred.Difficulty, hundred.Creative));
    }

    [Fact]
    public void Sync_OldDrafts_PickUpTheAnswers_ALiftedRuleTakesItsAnswerBack_EditedKeepTheirs()   // T-2805
    {
        var cats = New();
        var seeds = RealSeeds();
        cats.Apply(seeds);
        string normal = RunCategory.Slug("Any% (No Explosive Glitch) - Normal"), hard = RunCategory.Slug("Any% (No Explosive Glitch) - Hardmode"), hundred = RunCategory.Slug("100%");
        // As the site made them before: no answers, 100% open.
        foreach (var (id, by) in new[] { (normal, Categories.SyncUser), (hard, "maks"), (hundred, Categories.SyncUser) })
        {
            var c = cats.Current(id);
            c.SetMove("bomb-boost", ""); c.Difficulty = c.Creative = "any";
            Assert.Null(cats.Save(id, c.Format(), by).error);
        }
        Assert.Equal(2, cats.Apply(seeds).Count);
        Assert.Equal((RunCategory.MoveBanned, "normal", "draft"), (cats.Current(normal).MovePolicy("bomb-boost"), cats.Current(normal).Difficulty, cats.Current(normal).Status));
        Assert.Equal((RunCategory.NormalOrHard, "no"), (cats.Current(hundred).Difficulty, cats.Current(hundred).Creative));
        Assert.Equal(("", "any"), (cats.Current(hard).MovePolicy("bomb-boost"), cats.Current(hard).Difficulty));   // a moderator's
        Assert.Empty(cats.Apply(seeds));
        // speedrun.com drops the rule: an answer nobody gave goes with it.
        cats.Apply(seeds.Select(s => s with { Rules = s.Rules.Replace("-No explosives glitch", "") }).ToList());
        Assert.Equal("", cats.Current(normal).MovePolicy("bomb-boost"));
    }

    private static List<Categories.Seed> One(string rules) => new() { new("s1", "Any% - Normal", rules, "normal", "no", "no") };

    [Fact]
    public void Sync_RemovedThenHidden_IsNotFlaggedAgain()
    {
        var cats = New();
        var there = One("-No Coop");
        cats.Apply(there);
        string id = RunCategory.Slug("Any% - Normal");
        var none = new List<Categories.Seed>();
        cats.Apply(none);
        Assert.Equal("hidden", cats.AcceptSource(id, "maks").Status);
        Assert.Empty(cats.Apply(none));
        Assert.Null(cats.AcceptSource(id, "maks"));                    // nothing waiting
    }

    [Fact]
    public void Sync_AChangeSpeedrunComTookBack_NoLongerWaits()
    {
        var cats = New();
        var there = One("-No Coop");
        cats.Apply(there);
        string id = RunCategory.Slug("Any% - Normal");
        Assert.Null(cats.Save(id, cats.Current(id).Format(), "maks").error);
        cats.Apply(new List<Categories.Seed>());                       // gone for a day
        cats.Apply(there);
        Assert.Null(cats.AcceptSource(id, "maks"));                    // was: Hide this category
        cats.Apply(One("-No Coop\n-No OOB"));
        cats.Apply(there);
        Assert.Null(cats.AcceptSource(id, "maks"));                    // was: a rule speedrun.com no longer has
    }

    [Fact]
    public void Accept_ABanSpeedrunComDropped_LeavesWithItsRule()
    {
        var cats = New();
        cats.Apply(One("-No Coop\n-No OOB\n-No explosives glitch"));
        string id = RunCategory.Slug("Any% - Normal");
        var c = cats.Current(id);
        c.Banned.Add("Sequence breaks");                               // a moderator's own
        Assert.Null(cats.Save(id, c.Format(), "maks").error);
        cats.Apply(One("-No Coop\n-No explosives glitch\n-No water walking"));
        var after = cats.AcceptSource(id, "maks");
        Assert.Equal(new[] { "Explosives glitch", "Sequence breaks", "Water walking" }, after.Banned.OrderBy(b => b).ToArray());
        Assert.DoesNotContain(Categories.RuleLines(after), l => l.Contains("OOB"));
    }

    [Fact]
    public void Accept_AMoveARuleSettled_GoesAndComesWithTheRule()
    {
        var cats = New();
        cats.Apply(One("-No Coop\n-No explosives glitch"));
        string id = RunCategory.Slug("Any% - Normal");
        var c = cats.Current(id);
        Assert.Equal(RunCategory.MoveBanned, c.MovePolicy("bomb-boost"));
        c.SetMove("lift", RunCategory.MoveBanned);                     // a moderator's own answer, no rule says it
        c.Status = "published";
        Assert.Null(cats.Save(id, c.Format(), "maks").error);
        cats.Apply(One("-No Coop"));
        var after = cats.AcceptSource(id, "maks");
        Assert.Equal(("", RunCategory.MoveBanned), (after.MovePolicy("bomb-boost"), after.MovePolicy("lift")));
        Assert.DoesNotContain(CategoryList.Rules(Categories.AsShown(after)), l => l.Contains("bomb", StringComparison.OrdinalIgnoreCase));
        cats.Apply(One("-No Coop\n-No explosives glitch"));
        Assert.Equal(RunCategory.MoveBanned, cats.AcceptSource(id, "maks").MovePolicy("bomb-boost"));
    }

    [Fact]
    public void Save_OverAVersionSomebodyElseChanged_IsRefused()
    {
        var cats = New();
        string text = "[category]\nid = x\nname = X\n";
        Assert.Null(cats.Save("x", text, "a", 0).error);
        Assert.NotNull(cats.Save("x", text, "b", 0).error);                  // a "new" category that exists
        Assert.Null(cats.Save("x", text + "multiplayer = yes\n", "a", 1).error);
        Assert.NotNull(cats.Save("x", text + "difficulty = hard\n", "b", 1).error);   // b's form was read at version 1
        Assert.Equal(("yes", "any", 2), (cats.Current("x").Multiplayer, cats.Current("x").Difficulty, cats.Current("x").Version));
        Assert.Null(cats.Save("x", text, "b").error);                        // no version named: as before
    }

    [Fact]
    public void RuleLines_TheGameIsSentWhatTheSiteShows()   // T-2813; the twin of category.js rulesBand
    {
        var c = RunCategory.Parse("[category]\nid = glitchless-normal\nname = Any% Glitchless - Normal\nversion = 4\nstatus = published\ndifficulty = normal\ncreative = no\nmultiplayer = no\nstart = newgame\n" +
            "move clip = banned\nmove lift = banned\nbanned = OOB\nbanned = Sequence breaks\n" +
            "rule = -Time starts when player movement occurs\nrule = -Time ends when the \"E\" interact disappears from the screen, starting the cutscene.\nrule = - Normal\nrule = -No Coop\n" +
            "rule = -No OOB\nrule = -No clipping through walls (including if you stay in bounds i.e.: entering Sahara)\nrule = -No developer mode\nrule = -Limit 5 players\n")[0];
        Assert.Equal(new[]
        {
            "Time starts: First input after the plane crash", "Time ends: End button pressed (either ending)", "Difficulty: Normal", "Players: Single player",
            "No OOB", "No clipping through walls (including if you stay in bounds i.e.: entering Sahara)", "No developer mode", "No Sequence breaks", "Limit 5 players",
        }, Categories.RuleLines(c));

        // What the game prints: those lines, then the ticked move no written line bans; the written clip line stops a double.
        var sent = Categories.AsShown(c);
        var inGame = CategoryList.Rules(sent);
        Assert.Equal(Categories.RuleLines(c).Concat(new[] { "No log or wall boosts" }), inGame);
        // Nothing but the rule lines differs, and the stored category is not touched.
        Assert.Equal(4, sent.Version);
        Assert.Equal(c.Banned, sent.Banned);
        Assert.Equal("banned", sent.MovePolicy("clip"));
        Assert.Equal(8, c.Rules.Count);

        // By hand nothing says when the time starts: the written line stays. Creative is a difficulty.
        var coop = RunCategory.Parse("[category]\nid = coop\nname = Co-op\nversion = 1\ndifficulty = any\ncreative = yes\nmultiplayer = yes\nend = event shark-ragdoll\n" +
            "rule = -Time starts first player starts moving\nrule = Runner chooses difficulty.\n")[0];
        Assert.Equal(new[] { "Time starts first player starts moving", "Time ends: Shark killed", "Difficulty: Creative", "Players: Multiplayer" }, Categories.RuleLines(coop));
        Assert.Equal("Peaceful or Creative", Categories.GameWords(new RunCategory { Difficulty = "peaceful" }));
        Assert.Equal("Peaceful, Normal or Hard", Categories.GameWords(new RunCategory { Creative = "no" }));
        Assert.Equal("Normal or Hard", Categories.GameWords(new RunCategory { Difficulty = RunCategory.NormalOrHard }));
    }

    [Fact]
    public void EndWords_EveryOfferedEndIsAKnownEvent_AndAnotherEventKeepsAName()   // T-2811
    {
        foreach (var (evt, words) in Categories.Ends)
        {
            Assert.True(RunCategory.ParseEnd("event " + evt, out string name, out string error), error);
            Assert.Equal(evt, name);
            Assert.Equal(words, Categories.EndWords(evt));
            Assert.DoesNotContain(evt, words);   // a moderator never reads an event's name
        }
        Assert.Equal("End button pressed (either ending)", Categories.EndWords(new RunCategory().EndEvent));
        Assert.False(string.IsNullOrEmpty(Categories.EndWords("gold-door")));
        Assert.Null(Categories.EndWords(""));
        // The public view carries the words, for the rules band.
        var view = System.Text.Json.JsonSerializer.SerializeToNode(Categories.View(new RunCategory { Id = "x", Name = "X", EndEvent = "shark-ragdoll" }));
        Assert.Equal("Shark killed", (string)view["endWords"]);
    }

    [Fact]
    public void Sync_ADraftSomebodySaved_TakesWhatNobodyChanged_KeepsWhatTheyDid()   // T-2809: the live 100% draft
    {
        var cats = New();
        var seeds = RealSeeds();
        cats.Apply(seeds);
        string hundred = RunCategory.Slug("100%"), neg = RunCategory.Slug("Any% (No Explosive Glitch) - Normal"), glitchless = RunCategory.Slug("Any% Glitchless - Normal");
        RunCategory Old(string id)   // as the site drafted it before it knew the rules
        {
            var c = cats.Current(id);
            c.Difficulty = c.Creative = "any"; c.Start = RunCategory.StartByHand; c.EndEvent = RunCategory.DefaultEndEvent; c.Requires = "";
            foreach (var m in RunCategory.Moves) c.SetMove(m.Key, "");
            Assert.Null(cats.Save(id, c.Format(), Categories.SyncUser).error);
            return cats.Current(id);
        }
        // Saved with a feature changed only; with settings the rules have an answer for; with a rule taken out.
        var h = Old(hundred); h.SetPolicy("godmode", RunCategory.Allowed);
        Assert.Null(cats.Save(hundred, h.Format(), "maks").error);
        var n = Old(neg); n.Difficulty = "hard"; n.SetMove("bomb-boost", RunCategory.Allowed);
        Assert.Null(cats.Save(neg, n.Format(), "maks").error);
        var g = Old(glitchless); g.Rules.RemoveAll(r => r.Contains("clipping"));
        Assert.Null(cats.Save(glitchless, g.Format(), "maks").error);

        Assert.Equal(3, cats.Apply(seeds).Count);
        h = cats.Current(hundred);
        Assert.Equal((RunCategory.NormalOrHard, "no", true, "end-button-crash", true), (h.Difficulty, h.Creative, h.StartsAsNewGame, h.EndEvent, h.NeedsHundredPercent));
        Assert.Equal((RunCategory.Allowed, "draft"), (h.Policy("godmode"), h.Status));
        for (int day = 0; day < 2; day++)   // every later check too
        {
            n = cats.Current(neg);
            Assert.Equal(("hard", RunCategory.Allowed, "no", true), (n.Difficulty, n.MovePolicy("bomb-boost"), n.Creative, n.StartsAsNewGame));
            g = cats.Current(glitchless);
            Assert.DoesNotContain(g.Rules, r => r.Contains("clipping"));
            Assert.Equal(("", "normal"), (g.MovePolicy("clip"), g.Difficulty));   // the moves follow the rules they kept
            Assert.DoesNotContain(g.Banned, b => b.StartsWith("Clipping"));
            Assert.Empty(cats.Apply(seeds));
        }

        // speedrun.com's own change still waits, and one set aside (Keep ours) does not come back.
        var changed = seeds.Select(s => s.Name == "100%" ? s with { Rules = s.Rules.Replace("- Normal or Hardmode", "- Any mode") + "\n-New rule" } : s).ToList();
        cats.Apply(changed);
        Assert.DoesNotContain("-New rule", cats.Current(hundred).Rules);
        Assert.True(cats.DismissSource(hundred));
        Assert.Empty(cats.Apply(changed));
        Assert.Equal((false, RunCategory.NormalOrHard), (cats.Current(hundred).Rules.Contains("-New rule"), cats.Current(hundred).Difficulty));

        // A renamed subcategory, the new name declined: its game stays with the name it kept.
        string creative = RunCategory.Slug("Any% Glitchless - Creative");
        var e = cats.Current(creative); e.SetPolicy("godmode", RunCategory.Allowed);
        Assert.Null(cats.Save(creative, e.Format(), "maks").error);
        var renamed = changed.Select(s => s.Name == "Any% Glitchless - Creative" ? s with { Name = "Any% Glitchless - Hardmode 2", Difficulty = "hard", Creative = "no" } : s).ToList();
        cats.Apply(renamed);
        Assert.True(cats.DismissSource(creative));
        Assert.Empty(cats.Apply(renamed));
        Assert.Equal(("Any% Glitchless - Creative", "any", "yes"), (cats.Current(creative).Name, cats.Current(creative).Difficulty, cats.Current(creative).Creative));
        changed = renamed;

        // Published or hidden: not touched.
        foreach (string status in new[] { "published", "hidden" })
        {
            h = Old(hundred); h.Status = status;
            Assert.Null(cats.Save(hundred, h.Format(), "maks").error);
            Assert.Empty(cats.Apply(changed));
            Assert.Equal("any", cats.Current(hundred).Difficulty);
            h.Status = "draft";
            Assert.Null(cats.Save(hundred, h.Format(), "maks").error);
        }
    }

    [Fact]
    public void Moves_AnswersKeptAndServedOnceSaved()
    {
        var cats = New();
        cats.Apply(RealSeeds());
        string id = RunCategory.Slug("Any% (No Explosive Glitch) - Any% Bombs");
        var view = System.Text.Json.JsonSerializer.SerializeToNode(Categories.View(cats.Current(id)));
        Assert.Equal(("", "Explosives glitch"), (view["moves"][0]["policy"].GetValue<string>(), view["moves"][0]["written"].GetValue<string>()));
        Assert.Equal(("-No explosives glitch", true), (view["moves"][0]["rule"].GetValue<string>(), view["moves"][0]["clash"].GetValue<bool>()));
        Assert.Equal((true, false), (view["moves"][4]["rule"] == null, view["moves"][4]["clash"].GetValue<bool>()));

        var c = cats.Current(id);
        c.Status = "published";
        c.SetMove("bomb-boost", RunCategory.MoveBanned);
        c.SetMove("lift", RunCategory.MoveBanned);
        Assert.Null(cats.Save(id, c.Format(), "maks").error);
        Assert.Contains("move bomb-boost = banned\n", cats.PublishedText());
        view = System.Text.Json.JsonSerializer.SerializeToNode(Categories.View(cats.Current(id)));
        Assert.Equal("No log or wall boosts", view["moveRules"].AsArray().Single().GetValue<string>());
        // speedrun.com's new rules taken: the ticks stay.
        cats.Apply(RealSeeds().Select(s => s with { Rules = s.Rules + "\n-New rule" }).ToList());
        Assert.Equal(RunCategory.MoveBanned, cats.AcceptSource(id, "maks").MovePolicy("bomb-boost"));
    }

    [Fact]
    public void Drafts_StartAsANewGame_WithSpeedruncomsPlayers()
    {
        var drafts = RealSeeds().Select(Categories.Draft).ToList();
        // Co-op has no start by the tool yet, VR% neither; every other category is ready to publish.
        Assert.All(drafts, d => Assert.Equal(d.Multiplayer != "yes" && !d.Name.StartsWith("VR%"), d.StartsAsNewGame));
        Assert.Equal(8, drafts.Count(d => d.Multiplayer == "yes"));
        Assert.Equal(2, drafts.Count(d => d.Name.StartsWith("VR%")));
        // Up to 4 players on speedrun.com without being co-op categories: either is fine.
        Assert.Equal(new[] { "Bathrobe%", "Shark%" }, drafts.Where(d => d.Multiplayer == "any").Select(d => d.Name).OrderBy(n => n).ToArray());
        Assert.Equal("no", drafts.Single(d => d.Name == "100%").Multiplayer);
    }

    [Fact]
    public void Seeds_ASubcategorysOwnRules_OnlyWhenTheySayMoreThanTheDifficulty()
    {
        Assert.DoesNotContain(RealSeeds(), s => new[] { "Peaceful", "Normal", "Hardmode", "Creative" }.Any(d => s.Rules.Contains(d + " difficulty", StringComparison.OrdinalIgnoreCase)));
        var json = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "speedrun-categories.json")));
        var values = json["data"][0]["variables"]["data"][0]["values"]["values"];
        values["qke8j34q"]["rules"] = "-Bombs are allowed";
        var seeds = Categories.Seeds(json);
        Assert.EndsWith("-No explosives glitch\n-Bombs are allowed", seeds.Single(s => s.Name.EndsWith("Any% Bombs")).Rules);
        Assert.EndsWith("-No explosives glitch", seeds.Single(s => s.Name == "Any% (No Explosive Glitch) - Normal").Rules);
    }

    [Fact]
    public void Sync_OldDrafts_PickUpTheStartAndPlayers_EditedKeepTheirs()
    {
        var cats = New();
        var seeds = RealSeeds();
        cats.Apply(seeds);
        string normal = RunCategory.Slug("Any% (No Explosive Glitch) - Normal"), shark = RunCategory.Slug("Shark%"), robe = RunCategory.Slug("Bathrobe%");
        foreach (var (id, by) in new[] { (normal, Categories.SyncUser), (shark, Categories.SyncUser), (robe, "maks") })
        {
            var c = cats.Current(id);
            c.Start = RunCategory.StartByHand; c.Multiplayer = "no";
            Assert.Null(cats.Save(id, c.Format(), by).error);
        }
        Assert.Equal(2, cats.Apply(seeds).Count);
        Assert.True(cats.Current(normal).StartsAsNewGame);
        Assert.Equal((true, "any", "draft"), (cats.Current(shark).StartsAsNewGame, cats.Current(shark).Multiplayer, cats.Current(shark).Status));
        Assert.Equal((false, "no"), (cats.Current(robe).StartsAsNewGame, cats.Current(robe).Multiplayer));   // a moderator's
        Assert.Empty(cats.Apply(seeds));
    }

    [Fact]
    public void Drafts_TakeTheRules_BannedMovesFromTheNoLines()
    {
        var glitchless = Categories.Draft(RealSeeds().First(s => s.Name.StartsWith("Any% Glitchless")));
        Assert.Equal("draft", glitchless.Status);
        Assert.Contains("OOB", glitchless.Banned);
        Assert.Contains(glitchless.Banned, b => b.StartsWith("Clipping through walls"));
        // Co-op, software and the developer mode are checked otherwise, not moves.
        Assert.DoesNotContain(glitchless.Banned, b => b.Contains("Coop") || b.Contains("software") || b.Contains("developer"));
        Assert.Contains("-No developer mode", glitchless.Rules);
        Assert.DoesNotContain("", glitchless.Rules);
        Assert.Equal("any-glitchless-normal", RunCategory.Slug("Any% Glitchless - Normal"));
    }

    [Fact]
    public void Sync_NewAreDrafts_UntouchedFollow_EditedWait_RemovedMarked()
    {
        var cats = New();
        var seeds = RealSeeds();
        var done = cats.Apply(seeds);
        Assert.Equal(seeds.Count, done.Count);
        Assert.Empty(cats.Apply(seeds));   // the same list again: nothing
        Assert.Equal("", cats.PublishedText());   // drafts are not served

        // Speedrun.com changes two: one untouched, one a moderator edited.
        string normalId = RunCategory.Slug("Any% (No Explosive Glitch) - Normal");
        string robeId = RunCategory.Slug("Bathrobe%");
        var edited = cats.Current(robeId);
        edited.Status = "published";
        edited.SetPolicy("godmode", RunCategory.Allowed);
        Assert.Null(cats.Save(robeId, edited.Format(), "maks").error);

        var changed = seeds.Select(s => s.Name.StartsWith("Any% (No Explosive Glitch)") || s.Name == "Bathrobe%"
            ? s with { Rules = s.Rules + "\n-New rule" } : s).Where(s => s.Name != "Co-op Any% - Peaceful").ToList();
        done = cats.Apply(changed);
        Assert.Contains(cats.Current(normalId).Rules, r => r == "-New rule");   // followed
        var robe = cats.Current(robeId);
        Assert.DoesNotContain("-New rule", robe.Rules);   // kept as the moderators left it
        Assert.Equal(RunCategory.Allowed, robe.Policy("godmode"));
        Assert.Contains(done, d => d == "speedrun.com changed: " + robeId);
        Assert.Contains(done, d => d.StartsWith("removed from speedrun.com"));

        // Accept: the rules taken, the moderators' settings kept, a new version.
        int before = robe.Version;
        var accepted = cats.AcceptSource(robeId, "maks");
        Assert.Contains("-New rule", accepted.Rules);
        Assert.Equal(RunCategory.Allowed, accepted.Policy("godmode"));
        Assert.Equal(before + 1, accepted.Version);
        Assert.Null(cats.AcceptSource(robeId, "maks"));   // nothing waiting now
        Assert.Contains("[category]\nid = bathrobe", cats.PublishedText());

        // The old version stays readable (an attempt names it).
        Assert.DoesNotContain("-New rule", cats.Version(robeId, before).Rules);
    }

    [Fact]
    public void Delete_TakesEveryVersion_RefusedWithRuns_SpeedrunOnesStayDeleted()
    {
        var cats = New();
        var c = new RunCategory { Id = "test-cat", Name = "Test" };
        cats.Save("test-cat", c.Format(), "a");
        cats.Save("test-cat", c.Format(), "a");
        // No attempts table yet (Attempts makes it): no runs.
        Assert.Equal(0, cats.Runs("test-cat", "Test"));
        Assert.Null(cats.Delete("test-cat").error);
        Assert.Null(cats.Current("test-cat"));
        Assert.Null(cats.Version("test-cat", 1));
        Assert.True(cats.Delete("test-cat").notFound);

        // An attempt naming it, by id or by name (a run spot's `run = `): refused, nothing deleted.
        new Attempts(_store, _data, () => _now, cats);
        cats.Save("test-cat", c.Format(), "a");
        _store.Update("INSERT INTO attempts (id, runner_id, category, spot_id) VALUES ('a1', 'r', 'test', '')");
        var (error, notFound) = cats.Delete("test-cat");
        Assert.False(notFound);
        Assert.Equal("Test has 1 run - a category with runs is not deleted", error);
        Assert.NotNull(cats.Version("test-cat", 1));

        // A speedrun.com category, deleted: the next check does not bring it back.
        var seeds = RealSeeds();
        cats.Apply(seeds);
        string robeId = RunCategory.Slug("Bathrobe%");
        Assert.Null(cats.Delete(robeId).error);
        Assert.DoesNotContain(cats.Apply(seeds), d => d.Contains("Bathrobe"));
        Assert.DoesNotContain(cats.Apply(seeds.Select(s => s with { Rules = s.Rules + "\n-New rule" }).ToList()), d => d.Contains("Bathrobe"));
        Assert.Null(cats.Current(robeId));
    }

    [Fact]
    public void Save_BumpsTheVersion_RefusesAnotherId()
    {
        var cats = New();
        var c = new RunCategory { Id = "test-cat", Name = "Test" };
        Assert.Equal(1, cats.Save("test-cat", c.Format(), "a").saved.Version);
        Assert.Equal(2, cats.Save("test-cat", c.Format(), "a").saved.Version);
        Assert.NotNull(cats.Save("other", c.Format(), "a").error);
        Assert.NotNull(cats.Save("test-cat", "nonsense", "a").error);
    }

    // --- T-0536: the run's start rule and end ---------------------------------------------

    [Fact]
    public void ThreePublishedSaves_AreServedOnceEach_AndReadBackOnceEach()
    {
        var cats = New();
        foreach (var (id, name) in new[] { ("any", "Any%"), ("bathrobe", "Bathrobe%"), ("shark", "Shark%") })
        {
            var c = new RunCategory { Id = id, Name = name, Status = "published" };
            Assert.Null(cats.Save(id, c.Format(), "admin").error);
        }
        string text = cats.PublishedText();
        var read = RunCategory.Parse(text);
        Assert.Equal(new[] { "any", "bathrobe", "shark" }, read.Select(c => c.Id).ToArray());
        Assert.Equal(3, text.Split("[category]").Length - 1);
    }

    [Fact]
    public void ClockAndEnd_SavedReadBackAndServed_DefaultsNotWritten()
    {
        var cats = New();
        var c = new RunCategory { Id = "bathrobe", Name = "Bathrobe%", Status = "published", Start = RunCategory.StartNewGame,
                                  Clock = RunCategory.ClockControl, EndEvent = "clothing-12" };
        var (saved, error) = cats.Save("bathrobe", c.Format(), "a");
        Assert.Null(error);
        Assert.Equal((RunCategory.ClockControl, "clothing-12"), (saved.Clock, saved.EndEvent));
        var now = cats.Current("bathrobe");
        Assert.True(now.StartsAtControl);
        Assert.Equal("clothing-12", now.EndEvent);
        // The plugin's list and the version an attempt names carry both.
        Assert.Contains("clock = control\n", cats.PublishedText());
        Assert.Contains("end = event clothing-12\n", cats.PublishedText());
        Assert.Equal("clothing-12", cats.Version("bathrobe", 1).EndEvent);
        // The page's view (the admin form reads it).
        var view = System.Text.Json.JsonSerializer.SerializeToNode(Categories.View(now));
        Assert.Equal("control", view!["clock"]!.GetValue<string>());
        Assert.Equal("clothing-12", view["end"]!.GetValue<string>());

        // Back to the defaults: a new version, neither line written.
        now.Clock = RunCategory.ClockFirstInput;
        now.EndEvent = RunCategory.DefaultEndEvent;
        Assert.Equal(2, cats.Save("bathrobe", now.Format(), "a").saved.Version);
        Assert.DoesNotContain("clock =", cats.PublishedText());
        Assert.DoesNotContain("end =", cats.PublishedText());
        view = System.Text.Json.JsonSerializer.SerializeToNode(Categories.View(cats.Current("bathrobe")));
        Assert.Equal(("first-input", "end-button"), (view!["clock"]!.GetValue<string>(), view["end"]!.GetValue<string>()));
        Assert.Equal("clothing-12", cats.Version("bathrobe", 1).EndEvent);   // the old version still says what it said
    }

    [Theory]
    [InlineData("end = zone 147 -405 1290 3", "a zone cannot end an official run")]
    [InlineData("end = box 1 2 3 4 5 6", "a zone cannot end an official run")]
    [InlineData("end = item 31 >= 1", "an item count cannot end an official run")]
    [InlineData("end = manual", "a manual end cannot end an official run")]
    [InlineData("end = event End_Button", "an event name is lowercase letters, digits and dashes")]
    [InlineData("end = whenever", "is not an end")]
    [InlineData("end = event end-buton", "is not a game event the tool knows")]
    [InlineData("end = event manual", "is not a game event the tool knows")]
    [InlineData("clock = moving", "first-input or control")]
    public void ClockAndEnd_ABadValueIsRefused_NothingSaved(string line, string why)
    {
        var cats = New();
        var c = new RunCategory { Id = "test-cat", Name = "Test", Start = RunCategory.StartNewGame };
        Assert.Null(cats.Save("test-cat", c.Format(), "a").error);
        var (saved, error) = cats.Save("test-cat", c.Format() + line + "\n", "a");
        Assert.Null(saved);
        Assert.Contains(why, error);
        Assert.Equal(1, cats.Current("test-cat").Version);   // no new version
    }

    [Fact]
    public void Presets_Manhunt_OnceAsADraft()
    {
        var cats = New();
        cats.SeedPresets();
        cats.SeedPresets();
        var m = cats.Current("manhunt");
        Assert.Equal(1, m.Version);
        Assert.True(m.IsForced("logs"));
        Assert.False(m.AntiSplice);
        Assert.Equal("yes", m.Multiplayer);
    }

    // --- an attempt against its category -------------------------------------

    private static string Report(string category = "any-normal v1", string difficulty = "Normal", params string[] used)
    {
        var r = new RunReport { GameHash = RunReport.KnownGameHashes[0], Difficulty = difficulty };
        int v = category.LastIndexOf(" v");
        if (v > 0) { r.Category = category.Substring(0, v); r.CategoryVersion = int.Parse(category.Substring(v + 2)); }
        r.Used.AddRange(used);
        return r.Format();
    }

    private static RunCategory Normal(bool antiSplice = true, bool amber = true) =>
        new() { Id = "any-normal", Name = "Any% - Normal", Version = 1, Difficulty = "normal", Creative = "no", Multiplayer = "no",
                AntiSplice = antiSplice, AmberAccepted = amber };

    [Fact]
    public void CheatsLine_ForCreative_SaysCreativeSwitchesItselfOn()
    {
        var allowed = new HashSet<(string, string)>();
        var plain = new RunReport { GameHash = RunReport.KnownGameHashes[0], Difficulty = "Normal" };
        var (_, f) = Attempts.JudgeReport(plain.Format(), allowed, null, null);
        Assert.Contains(f, x => x.Text == "The game's own cheats were off.");
        var creative = new RunReport { GameHash = RunReport.KnownGameHashes[0], Difficulty = "Peaceful", Creative = true };
        (_, f) = Attempts.JudgeReport(creative.Format(), allowed, null, null);
        Assert.DoesNotContain(f, x => x.Text == "The game's own cheats were off.");
        Assert.Contains(f, x => x.Text == "The game's own cheats were off, apart from the ones Creative mode turns on itself.");
    }

    [Fact]
    public void CreativeEnemies_OnIsANote_VerdictUnchanged()   // T-0708
    {
        const string Note = "Enemies were on in Creative (the game's own option).";
        var allowed = new HashSet<(string, string)>();
        var off = new RunReport { GameHash = RunReport.KnownGameHashes[0], Difficulty = "Peaceful", Creative = true, CreativeEnemies = "no" };
        var on = new RunReport { GameHash = RunReport.KnownGameHashes[0], Difficulty = "Peaceful", Creative = true, CreativeEnemies = "yes" };
        var (vOff, fOff) = Attempts.JudgeReport(off.Format(), allowed, null, null);
        var (vOn, fOn) = Attempts.JudgeReport(on.Format(), allowed, null, null);
        Assert.DoesNotContain(fOff, x => x.Text == Note);
        Assert.Contains(fOn, x => x.Level == "note" && x.Text == Note);
        Assert.Equal(vOff, vOn);
    }

    [Fact]
    public void Judge_TheGameMustMatch_UsedFeaturesNamed()
    {
        var allowed = new HashSet<(string, string)>();
        Assert.Equal("green", Attempts.JudgeReport(Report(), allowed, null, Normal()).verdict);
        var (v, f) = Attempts.JudgeReport(Report(difficulty: "Hard"), allowed, null, Normal());
        Assert.Equal("red", v);
        Assert.Contains(f, x => x.Text.Contains("played on Normal, the game was Hard"));

        var cat = Normal();
        cat.SetPolicy("godmode", RunCategory.Allowed);
        (v, f) = Attempts.JudgeReport(Report(used: "godmode"), allowed, null, cat);
        Assert.Equal("green", v);
        Assert.Contains(f, x => x.Level == "allowed" && x.Text.StartsWith("God mode was used"));
        Assert.Equal("red", Attempts.JudgeReport(Report(used: "godmode"), allowed, null, Normal()).verdict);
        cat.SetPolicy("logs", RunCategory.Forced);
        (v, f) = Attempts.JudgeReport(Report(used: "logs"), allowed, null, cat);
        Assert.Contains(f, x => x.Level == "allowed" && x.Text == "Logs in the inventory was on, as Any% - Normal asks of everyone.");

        // A category the site does not have: amber, said.
        (v, f) = Attempts.JudgeReport(Report("gone v4"), allowed, null, null);
        Assert.Equal("amber", v);
        // None chosen: a note only.
        Assert.Equal("green", Attempts.JudgeReport(Report(""), allowed, null, null).verdict);
    }

    private static string NewGameReport(string difficulty = "Normal", string spawn = "planecrashPos14", string hash = null)
    {
        var r = new RunReport { GameHash = RunReport.KnownGameHashes[0], Difficulty = difficulty, Category = "any-normal", CategoryVersion = 1,
                                NewGameDifficulty = difficulty, NewGameSpawn = spawn };
        r.NewGameHash = hash ?? r.ExpectedNewGameHash() ?? "0000";
        return r.Format();
    }

    [Fact]
    public void Judge_NewGameStart_HashMustMatchDifficultyAndSpawn()
    {
        var allowed = new HashSet<(string, string)>();
        var cat = Normal();
        cat.Start = RunCategory.StartNewGame;
        var (v, f) = Attempts.JudgeReport(NewGameReport(), allowed, null, cat);
        Assert.Equal("green", v);
        Assert.Contains(f, x => x.Level == "ok" && x.Text.Contains("own new game"));
        // The runner sees the spawn's name, never its marker (T-0596).
        Assert.Contains(f, x => x.Text.Contains("(Normal, Geese Lake)"));
        Assert.DoesNotContain(f, x => x.Text.Contains("planecrash"));

        (v, f) = Attempts.JudgeReport(NewGameReport(hash: "deadbeef"), allowed, null, cat);
        Assert.Equal("red", v);
        Assert.Contains(f, x => x.Level == "bad" && x.Text.Contains("does not match its difficulty and spawn"));

        // T-1061: a run from a tool version before the plane axe at control (mechanism 6) keeps its green and says so;
        // an older world's start (mechanism 5) stays red.
        string old = Segment.StateHash(RunPreset.NewGameIdentity("Normal", "planecrashPos14", 6));
        (v, f) = Attempts.JudgeReport(NewGameReport(hash: old), allowed, null, cat);
        Assert.Equal("green", v);
        Assert.Contains(f, x => x.Level == "ok" && x.Text.Contains("own new game") && x.Text.Contains("the start did not give the plane axe"));
        (v, f) = Attempts.JudgeReport(NewGameReport(), allowed, null, cat);
        Assert.DoesNotContain(f, x => x.Text.Contains("plane axe"));
        Assert.Equal("red", Attempts.JudgeReport(NewGameReport(hash: Segment.StateHash(RunPreset.NewGameIdentity("Normal", "planecrashPos14", 5))), allowed, null, cat).verdict);

        // A spawn that is not one of the twelve has no hash to match.
        (v, f) = Attempts.JudgeReport(NewGameReport(spawn: "planecrashPos99", hash: "deadbeef"), allowed, null, cat);
        Assert.Equal("red", v);

        // The line is judged whatever the category says.
        Assert.Equal("red", Attempts.JudgeReport(NewGameReport(hash: "deadbeef"), allowed, null, Normal()).verdict);
        Assert.Equal("green", Attempts.JudgeReport(NewGameReport(), allowed, null, Normal()).verdict);

        // The difficulty is still the category's: a Hard new game in Any% Normal.
        (v, f) = Attempts.JudgeReport(NewGameReport(difficulty: "Hard"), allowed, null, cat);
        Assert.Equal("red", v);
        Assert.Contains(f, x => x.Text.Contains("played on Normal, the game was Hard"));
    }

    [Fact]
    public void Judge_NewGameCategory_NoNewGameLine_IsAmber()
    {
        var allowed = new HashSet<(string, string)>();
        var cat = Normal();
        cat.Start = RunCategory.StartNewGame;
        var (v, f) = Attempts.JudgeReport(Report(), allowed, null, cat);
        Assert.Equal("amber", v);
        Assert.Contains(f, x => x.Level == "warn" && x.Text.Contains("starts as the game's own new game"));
        // A by-hand category says nothing of it.
        Assert.Equal("green", Attempts.JudgeReport(Report(), allowed, null, Normal()).verdict);
    }

    [Fact]
    public async Task Api_AdminSavesStartNewGame_RoundTrips()
    {
        Environment.SetEnvironmentVariable("FOREST_DATA", Path.Combine(_data, "start"));
        Environment.SetEnvironmentVariable("FOREST_SRC_SYNC", "off");
        Environment.SetEnvironmentVariable("FOREST_ADMIN_TOKEN", "admin-secret");
        using var factory = new WebApplicationFactory<Program>();
        using var http = factory.CreateClient();
        // The text /admin's form writes: "start = newgame" only for a new game.
        string text = "[category]\nid = any-normal\nname = Any% - Normal\nversion = 0\nstatus = published\ndifficulty = normal\n" +
                      "creative = any\nmultiplayer = any\nstart = newgame\nantisplice = on\namber = accepted\n";
        var put = new HttpRequestMessage(HttpMethod.Put, "/api/admin/categories/any-normal") { Content = new StringContent(text, Encoding.UTF8) };
        put.Headers.Add("X-Admin-Token", "admin-secret");
        Assert.Equal(HttpStatusCode.OK, (await http.SendAsync(put)).StatusCode);
        Assert.True(RunCategory.Parse(await http.GetStringAsync("/api/categories.txt"))[0].StartsAsNewGame);
        Assert.Equal("newgame", (string)(await http.GetFromJsonAsync<JsonObject>("/api/categories/any-normal/1"))["start"]);

        // By hand writes nothing: the next version is by hand again.
        put = new HttpRequestMessage(HttpMethod.Put, "/api/admin/categories/any-normal") { Content = new StringContent(text.Replace("start = newgame\n", ""), Encoding.UTF8) };
        put.Headers.Add("X-Admin-Token", "admin-secret");
        Assert.Equal(HttpStatusCode.OK, (await http.SendAsync(put)).StatusCode);
        Assert.False(RunCategory.Parse(await http.GetStringAsync("/api/categories.txt"))[0].StartsAsNewGame);
    }

    [Fact]
    public void Overall_NoAntiSplice_TimingNotJudged_RedStays_AmberRefused()
    {
        var allowed = new HashSet<(string, string)>();
        string report = Report();
        var offline = new[] { "Started offline: ..." };
        Assert.Equal("amber", Attempts.Overall("amber", offline, report, allowed, Normal()).verdict);
        var (v, why) = Attempts.Overall("amber", offline, report, allowed, Normal(antiSplice: false));
        Assert.Equal("green", v);
        Assert.Contains(why, w => w.Contains("does not use the anti-splice codes"));
        Assert.DoesNotContain(offline[0], why);
        Assert.Equal("red", Attempts.Overall("red", new[] { "spliced" }, report, allowed, Normal(antiSplice: false)).verdict);

        (v, why) = Attempts.Overall("amber", offline, report, allowed, Normal(amber: false));
        Assert.Equal("red", v);
        Assert.Contains(why, w => w.Contains("does not accept"));
    }

    // --- the API ------------------------------------------------------------

    [Fact]
    public async Task Api_AdminSaves_PluginReadsPublished()
    {
        Environment.SetEnvironmentVariable("FOREST_DATA", Path.Combine(_data, "api"));
        Environment.SetEnvironmentVariable("FOREST_SRC_SYNC", "off");
        Environment.SetEnvironmentVariable("FOREST_ADMIN_TOKEN", "admin-secret");
        using var factory = new WebApplicationFactory<Program>();
        using var http = factory.CreateClient();

        var c = new RunCategory { Id = "any-normal", Name = "Any% - Normal", Status = "published", Difficulty = "normal" };
        var put = new HttpRequestMessage(HttpMethod.Put, "/api/admin/categories/any-normal") { Content = new StringContent(c.Format(), Encoding.UTF8) };
        Assert.Equal(HttpStatusCode.Forbidden, (await http.SendAsync(put)).StatusCode);
        put = new HttpRequestMessage(HttpMethod.Put, "/api/admin/categories/any-normal") { Content = new StringContent(c.Format(), Encoding.UTF8) };
        put.Headers.Add("X-Admin-Token", "admin-secret");
        var res = await http.SendAsync(put);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);

        var first = await http.GetAsync("/api/categories.txt");
        var list = RunCategory.Parse(await first.Content.ReadAsStringAsync());
        Assert.Equal(new[] { "any-normal" }, list.Select(x => x.Id));
        // The game's 2-minute check: the same list answers 304 with no body.
        var etag = first.Headers.ETag;
        Assert.NotNull(etag);
        var again = new HttpRequestMessage(HttpMethod.Get, "/api/categories.txt");
        again.Headers.TryAddWithoutValidation("If-None-Match", etag.Tag);
        Assert.Equal(HttpStatusCode.NotModified, (await http.SendAsync(again)).StatusCode);
        Assert.Equal(1, list[0].Version);
        var v1 = await http.GetFromJsonAsync<JsonObject>("/api/categories/any-normal/1");
        Assert.Equal("normal", (string)v1["difficulty"]);

        var get = new HttpRequestMessage(HttpMethod.Get, "/api/admin/categories");
        get.Headers.Add("X-Admin-Token", "admin-secret");
        var admin = await (await http.SendAsync(get)).Content.ReadFromJsonAsync<JsonObject>();
        Assert.Contains(admin["list"].AsArray(), x => (string)x["id"] == "manhunt");   // the preset, a draft

        // A new version (a manhunt's numbers) changes the ETag: the game gets the new list.
        c.SetPolicy("logs", RunCategory.Forced);
        c.LogCap = 10;
        c.SetItemCap("Rock", 50);
        put = new HttpRequestMessage(HttpMethod.Put, "/api/admin/categories/any-normal") { Content = new StringContent(c.Format(), Encoding.UTF8) };
        put.Headers.Add("X-Admin-Token", "admin-secret");
        Assert.Equal(HttpStatusCode.OK, (await http.SendAsync(put)).StatusCode);
        var changed = new HttpRequestMessage(HttpMethod.Get, "/api/categories.txt");
        changed.Headers.TryAddWithoutValidation("If-None-Match", etag.Tag);
        var got = await http.SendAsync(changed);
        Assert.Equal(HttpStatusCode.OK, got.StatusCode);
        var v2 = RunCategory.Parse(await got.Content.ReadAsStringAsync())[0];
        Assert.Equal((2, 10, "Rock", 50), (v2.Version, v2.LogCap, v2.ItemCaps[0].Key, v2.ItemCaps[0].Value));
        var view = await http.GetFromJsonAsync<JsonObject>("/api/categories/any-normal/2");
        Assert.Equal(10, (int)view["logcap"]);
        Assert.Equal("Rock", (string)view["caps"][0]["name"]);

        // A draft is nobody's to read (security audit, 2026-10-11): a preset,
        // and a published category taken back to a draft - every version.
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync("/api/categories/manhunt/1")).StatusCode);
        c.Status = "draft";
        put = new HttpRequestMessage(HttpMethod.Put, "/api/admin/categories/any-normal") { Content = new StringContent(c.Format(), Encoding.UTF8) };
        put.Headers.Add("X-Admin-Token", "admin-secret");
        Assert.Equal(HttpStatusCode.OK, (await http.SendAsync(put)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync("/api/categories/any-normal/2")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync("/api/categories/any-normal/3")).StatusCode);
        // Delete (T-0250): any admin; gone from the game's list; a second delete is a 404.
        HttpRequestMessage Delete(string token)
        {
            var d = new HttpRequestMessage(HttpMethod.Delete, "/api/admin/categories/any-normal");
            if (token != null) d.Headers.Add("X-Admin-Token", token);
            return d;
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await http.SendAsync(Delete(null))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await http.SendAsync(Delete("admin-secret"))).StatusCode);
        Assert.Equal("", await http.GetStringAsync("/api/categories.txt"));
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync("/api/categories/any-normal/2")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await http.SendAsync(Delete("admin-secret"))).StatusCode);
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
    }
}
