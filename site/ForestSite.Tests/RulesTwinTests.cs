using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using ForestOverlay.Data;
using ForestSite;
using Xunit;

/// The game's category list (Categories.AsShown through CategoryList.Rules) says what the site's
/// band says (wwwroot/category.js rulesBand, run under node) over many mixes of settings.
/// Without node on the PATH there is nothing to compare and the test does nothing.
public class RulesTwinTests
{
    private const string Harness = @"
const fs = require('fs'), vm = require('vm');
const el = (tag, attrs, ...kids) => ({ tag, kids: kids.flat(Infinity).filter(k => k !== null && k !== undefined) });
const ctx = { pages: {}, el };
vm.createContext(ctx);
vm.runInContext(fs.readFileSync(process.argv[1], 'utf8'), ctx);
const text = n => typeof n === 'string' ? [n] : n.kids.every(k => typeof k === 'string') ? [n.kids.join('')] : n.kids.flatMap(text);
const out = JSON.parse(fs.readFileSync(0, 'utf8')).map(c => {
  const kids = ctx.rulesBand('R', c).kids[1].kids, rows = {};
  for (let i = 0; i < kids.length; i += 2) rows[kids[i].kids[0]] = text(kids[i + 1]);
  return rows;
});
process.stdout.write(JSON.stringify(out));";

    private static string Capital(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

    /// The game's lines, arranged as the band's rows.
    private static Dictionary<string, List<string>> Rows(RunCategory c)
    {
        var rows = new Dictionary<string, List<string>>();
        void Add(string k, string v) { if (!rows.TryGetValue(k, out var l)) rows[k] = l = new(); l.Add(v); }
        var not = new List<string>();
        foreach (string line in CategoryList.Rules(Categories.AsShown(c)))
        {
            string head = new[] { "Time starts", "Time ends", "Difficulty", "Players", "Required" }.FirstOrDefault(h => line.StartsWith(h + ": "));
            var start = System.Text.RegularExpressions.Regex.Match(line, @"^time starts\b[\s:,]*", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (head != null) Add(head, line.Substring(head.Length + 2));
            else if (start.Success) Add("Time starts", Capital(line.Substring(start.Length)));
            else if (System.Text.RegularExpressions.Regex.IsMatch(line, @"^no\s+", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                not.Add(System.Text.RegularExpressions.Regex.Replace(line, @"^no\s+", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase));
            else Add("Also", Capital(line));
        }
        // The game lists the ticked moves last; the band lists them with the other bans.
        if (not.Count > 0) Add("Not allowed", Capital(string.Join(", ", not)));
        return rows;
    }

    [Fact]
    public void TheGameAndTheSiteShowTheSameRules()
    {
        string js = null;
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null && js == null; d = d.Parent)
            if (File.Exists(Path.Combine(d.FullName, "site", "ForestSite", "wwwroot", "category.js")))
                js = Path.Combine(d.FullName, "site", "ForestSite", "wwwroot", "category.js");
        Assert.NotNull(js);

        var random = new Random(7);
        T Pick<T>(params T[] from) => from[random.Next(from.Length)];
        string[] rules =
        {
            "-Time starts when player movement occurs", "-Time ends when the E interact disappears.", "Crashing the plane", "- Normal",
            "Normal or Hardmode", "Runner can choose any difficulty", "-No Coop", "-No OOB", "-No developer mode.", "-No explosives glitch",
            "-No clipping through walls (including if you stay in bounds)", "-Limit 5 players", "Player must stay inbounds - No out-of-bounds.",
            "-Record the run", "-", "  * Video required. ",
        };
        string[] banned = { "OOB", "Developer mode", "Explosives glitch", "Out-of-bounds", "Sequence breaks" };
        var cases = new List<RunCategory>();
        for (int i = 0; i < 4000; i++)
        {
            var c = new RunCategory
            {
                Id = "c", Name = "C", Difficulty = Pick("any", "peaceful", "normal", "hard", RunCategory.NormalOrHard),
                Creative = Pick("any", "yes", "no"), Multiplayer = Pick("any", "yes", "no"),
                Start = Pick(RunCategory.StartByHand, RunCategory.StartNewGame), Clock = Pick(RunCategory.ClockFirstInput, RunCategory.ClockControl),
                EndEvent = Pick("end-button", "end-button-crash", "end-button-shutdown", "clothing-30", "shark-ragdoll", "gold-door"),
                Requires = Pick("", RunCategory.RequiresHundred),
            };
            for (int n = random.Next(6); n > 0; n--) c.Rules.Add(Pick(rules));
            for (int n = random.Next(3); n > 0; n--) { string b = Pick(banned); if (!c.Banned.Contains(b)) c.Banned.Add(b); }
            foreach (var m in RunCategory.Moves) c.SetMove(m.Key, Pick("", "", RunCategory.Allowed, RunCategory.MoveBanned));
            cases.Add(c);
        }

        var start = new ProcessStartInfo("node") { RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        start.ArgumentList.Add("-e");
        start.ArgumentList.Add(Harness);
        start.ArgumentList.Add(js);
        Process node;
        try { node = Process.Start(start); }
        catch (System.ComponentModel.Win32Exception) { return; }   // no node here
        var output = node.StandardOutput.ReadToEndAsync();
        var errors = node.StandardError.ReadToEndAsync();
        node.StandardInput.Write(JsonSerializer.Serialize(cases.Select(Categories.View).ToList()));
        node.StandardInput.Close();
        node.WaitForExit();
        Assert.True(node.ExitCode == 0, errors.Result);
        var site = (JsonArray)JsonNode.Parse(output.Result);

        string Show(Dictionary<string, List<string>> r) => string.Join("\n", r.OrderBy(k => k.Key).Select(k => k.Key + ": " + string.Join(" / ", k.Value)));
        var different = new List<string>();
        for (int i = 0; i < cases.Count; i++)
        {
            var theirs = ((JsonObject)site[i]).ToDictionary(k => k.Key, k => ((JsonArray)k.Value).Select(v => (string)v).ToList());
            string a = Show(theirs), b = Show(Rows(cases[i]));
            if (a != b) different.Add(cases[i].Format() + "SITE\n" + a + "\nGAME\n" + b);
        }
        Assert.True(different.Count == 0, different.Count + " differ, the shortest:\n" + different.OrderBy(d => d.Length).FirstOrDefault());
    }
}
