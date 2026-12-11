using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace ForestSite;

// ------------------------------------------------------------------
// Automatic problem reports (T-0549; docs/decisions.md *Automatic problem
// reports*). A runner's plugin that hit a problem (and whose runner said yes
// to reports) POSTs the report zip to /api/problems; the site relays it to a
// Discord channel through a webhook only the owner sets (/admin -> Problems)
// and keeps nothing but a per-install count. The zip is never stored.
//
// Wire format (the plugin side is built to the same text):
//   POST /api/problems, body = the zip, Content-Type: application/zip
//   X-Install-Id (required, <= 64, [A-Za-z0-9-]), X-Problem-Fingerprint
//   (required, hex <= 64), X-Problem-Count (int), X-Problem-Summary (one
//   line <= 200, percent-encoded UTF-8), X-Plugin-Version, X-Runner-Token
//   (optional: a runner's token names them in the post).
//   200 sent, 400 bad input, 413 over 8 MB, 429 rate limited, 503 no webhook
//   set or Discord failed (the plugin keeps it pending and retries).
//   A bundle (T-0619): one request, several problems, one zip, one post.
//   X-Problems = one problem per line ("\n"), each "<fingerprint>\t<count>\t
//   <summary>", the whole value percent-encoded UTF-8, at most 30 lines (more
//   = 400). When it is there the three single-problem headers are ignored;
//   without it they work as before (v0.24.453 installs). The caps count
//   requests, so a bundle is one.
//
// The webhook URL is a secret: never logged, never returned to a browser
// (the admin page gets "set" and the last 4 characters), and only a
// discord.com webhook address is accepted (PbSettings.IsWebhook) - no SSRF.
// Everything a runner typed that reaches Discord is cleaned first (control
// characters out, markdown and mentions defused), and the post carries
// allowed_mentions: none besides.
// ------------------------------------------------------------------
public sealed class ProblemReports
{
    public const int MaxZipBytes = 8 * 1024 * 1024;
    /// A broken install loops; a few an hour is a real one's most.
    public const int PerInstallPerHour = 5;
    /// Every install together: a flood cannot fill the channel.
    public const int GlobalPerHour = 30;
    /// Problems in one bundle; more is a 400.
    public const int MaxBundle = 30;
    /// The X-Problems value's size, as sent (percent-encoded): the plugin cuts at
    /// 7000 bytes (proxies refuse bigger headers), 8 KB is the site's own limit.
    public const int MaxBundleHeader = 8 * 1024;
    /// Discord's message limit is 2000 characters; the list is cut to fit.
    public const int MaxContent = 2000;

    private static readonly Regex InstallId = new(@"\A[A-Za-z0-9-]{1,64}\z", RegexOptions.Compiled);
    private static readonly Regex Fingerprint = new(@"\A[0-9A-Fa-f]{1,64}\z", RegexOptions.Compiled);

    public readonly record struct Result(int Status, string Error = null, int RetryAfter = 0);

    private readonly Store _store;
    private readonly Queue<DateTime> _global = new();
    private readonly Dictionary<string, Queue<DateTime>> _byInstall = new();

    /// Where Discord calls go (tests give it a fake handler).
    public HttpClient Http { get; set; } = new() { Timeout = TimeSpan.FromSeconds(20) };
    /// The clock for the caps (tests move it).
    public Func<DateTime> Now { get; set; } = () => DateTime.UtcNow;
    /// Where warnings go (never the webhook URL).
    public Action<string> Log { get; set; } = _ => { };

    public ProblemReports(Store store)
    {
        _store = store;
        _store.Update("CREATE TABLE IF NOT EXISTS problem_settings (k TEXT PRIMARY KEY, v TEXT NOT NULL)");
        _store.Update("CREATE TABLE IF NOT EXISTS problem_installs (install TEXT PRIMARY KEY, reports INTEGER NOT NULL, problems INTEGER NOT NULL, first TEXT NOT NULL, last TEXT NOT NULL)");
    }

    // --- the owner's setting ------------------------------------------------------

    private string Webhook => _store.Scalar("SELECT v FROM problem_settings WHERE k = 'webhook'") as string ?? "";

    public bool On => Webhook.Length > 0;

    /// What the admin page may see: whether it is set and its last 4
    /// characters (to tell two apart), never the URL.
    public JsonObject Status()
    {
        string url = Webhook;
        return new JsonObject
        {
            ["set"] = url.Length > 0,
            ["hint"] = url.Length > 0 ? "..." + url.Substring(Math.Max(0, url.Length - 4)) : "",
            ["installs"] = Convert.ToInt64(_store.Scalar("SELECT COUNT(*) FROM problem_installs") ?? 0L, CultureInfo.InvariantCulture),
            ["reports"] = Convert.ToInt64(_store.Scalar("SELECT COALESCE(SUM(reports), 0) FROM problem_installs") ?? 0L, CultureInfo.InvariantCulture),
        };
    }

    /// { "webhook": "<url>" } sets it, { "webhook": "" } turns relaying off;
    /// anything else (or a URL that is not a Discord webhook) is refused.
    public string Save(string body)
    {
        JsonObject input;
        try { input = JsonNode.Parse(body ?? "") as JsonObject; } catch { input = null; }
        if (input == null) return "expected a JSON object";
        foreach (var kv in input)
            if (kv.Key != "webhook") return "unknown setting: " + (kv.Key.Length > 30 ? kv.Key.Substring(0, 30) : kv.Key);
        if (input["webhook"] is not JsonValue v || !v.TryGetValue(out string url)) return "webhook: a Discord webhook URL, or empty";
        url = url.Trim();
        if (url.Length > 0 && !PbSettings.IsWebhook(url)) return "webhook: a Discord webhook URL (https://discord.com/api/webhooks/...)";
        _store.Update("INSERT INTO problem_settings (k, v) VALUES ('webhook', $v) ON CONFLICT(k) DO UPDATE SET v = $v", ("$v", url));
        return null;
    }

    // --- a report -----------------------------------------------------------------

    /// A report's headers and bytes -> the answer. `runnerId` is the runner
    /// the optional token named (null = anonymous).
    public async Task<Result> Relay(Func<string, string> header, byte[] zip, string runnerId)
    {
        string install = header("X-Install-Id") ?? "";
        if (!InstallId.IsMatch(install)) return new(400, "X-Install-Id: 1-64 letters, digits or -");
        List<(string fp, int count, string summary)> problems;
        bool bundle = header("X-Problems") != null;
        if (bundle)
        {
            problems = ParseBundle(header("X-Problems"), out string bad);
            if (problems == null) return new(400, "X-Problems: " + bad);
        }
        else
        {
            string fp = header("X-Problem-Fingerprint") ?? "";
            if (!Fingerprint.IsMatch(fp)) return new(400, "X-Problem-Fingerprint: 1-64 hex digits");
            int count = 1;
            string countText = header("X-Problem-Count");
            if (!string.IsNullOrEmpty(countText)
                && (!int.TryParse(countText, NumberStyles.None, CultureInfo.InvariantCulture, out count) || count < 1))
                return new(400, "X-Problem-Count: a whole number, 1 or more");
            string one = Summary(header("X-Problem-Summary"));
            if (one == null) return new(400, "X-Problem-Summary: percent-encoded UTF-8");
            problems = new() { (fp, count, one) };
        }
        string version = new string((header("X-Plugin-Version") ?? "").Where(c => c < 128 && (char.IsLetterOrDigit(c) || c is '.' or '-' or '_' or '+')).Take(40).ToArray());
        if (zip.Length < 4 || zip[0] != 'P' || zip[1] != 'K' || zip[2] != 3 || zip[3] != 4)
            return new(400, "the body is not a zip");

        string url = Webhook;
        if (url.Length == 0) return new(503, "problem reports are not set up on this site");

        int wait = TakeSlot(install);
        if (wait > 0) return new(429, "too many problem reports", wait);

        string runner = runnerId == null ? "anonymous" : Defuse(_store.RunnerName(runnerId) is { Length: > 0 } n ? n : "runner", 40);
        string installShort = install.Substring(0, Math.Min(8, install.Length));
        string fpShort = ShortFp(problems[0].fp);
        long total = 0;
        foreach (var pr in problems) total += pr.count;
        total = Math.Min(total, int.MaxValue);
        long sent = Bump(install, (int)total);   // the reports this install has sent, this one included
        string meta = "Runner: " + runner + " | install `" + installShort + "` | report " + sent.ToString(CultureInfo.InvariantCulture) +
                      " from this install | plugin " + (version.Length > 0 ? version : "?");
        string fileName = (bundle ? "problems-" : "problem-") + fpShort + ".zip";

        var message = new JsonObject
        {
            ["content"] = bundle ? BundleText(problems, meta) :
                "**Problem report** - " + problems[0].summary + "\n" +
                "Runner: " + runner + " | install `" + installShort + "` | problem `" + fpShort + "` | seen " + problems[0].count.ToString(CultureInfo.InvariantCulture) +
                "x | report " + sent.ToString(CultureInfo.InvariantCulture) + " from this install | plugin " + (version.Length > 0 ? version : "?"),
            ["allowed_mentions"] = new JsonObject { ["parse"] = new JsonArray() },
            ["flags"] = 4,   // SUPPRESS_EMBEDS: no link previews from a runner's text
            ["attachments"] = new JsonArray { new JsonObject { ["id"] = 0, ["filename"] = fileName } },
        };
        try
        {
            using var form = new MultipartFormDataContent("forest-" + Guid.NewGuid().ToString("N"));
            form.Add(new StringContent(message.ToJsonString(), Encoding.UTF8, "application/json"), "payload_json");
            var file = new ByteArrayContent(zip);
            file.Headers.ContentType = new MediaTypeHeaderValue("application/zip");
            form.Add(file, "files[0]", fileName);
            using var r = await Http.PostAsync(url, form);
            if ((int)r.StatusCode is >= 200 and < 300) return new(200);
            Log("Problem reports: Discord answered HTTP " + (int)r.StatusCode);
        }
        catch (Exception ex) { Log("Problem reports: Discord post failed (" + ex.GetType().Name + ")"); }
        // Nothing was posted: the caps and the counts are not used up.
        GiveBack(install);
        Unbump(install, (int)total);
        return new(503, "could not post to Discord, try again later");
    }

    private static string ShortFp(string fp) => fp.Substring(0, Math.Min(12, fp.Length)).ToLowerInvariant();

    /// X-Problems -> its problems, or null with what is wrong. Each line is
    /// "<fingerprint>\t<count>\t<summary>" (the summary may be empty); a
    /// final newline is allowed, an empty line in the middle is not.
    public static List<(string fp, int count, string summary)> ParseBundle(string encoded, out string bad)
    {
        bad = null;
        string text;
        if (string.IsNullOrEmpty(encoded) || encoded.Length > MaxBundleHeader) { bad = "empty or over " + MaxBundleHeader + " bytes"; return null; }
        try { text = new UTF8Encoding(false, true).GetString(PercentDecode(encoded)); }
        catch (Exception) { bad = "percent-encoded UTF-8"; return null; }
        var lines = text.Split('\n').Select(l => l.TrimEnd('\r')).ToList();
        if (lines.Count > 0 && lines[^1].Length == 0) lines.RemoveAt(lines.Count - 1);
        if (lines.Count == 0) { bad = "no problems"; return null; }
        if (lines.Count > MaxBundle) { bad = "at most " + MaxBundle + " problems"; return null; }
        var list = new List<(string, int, string)>();
        for (int i = 0; i < lines.Count; i++)
        {
            string[] f = lines[i].Split('\t', 3);
            if (f.Length < 3) { bad = "line " + (i + 1) + ": fingerprint, count and summary with tabs between"; return null; }
            if (!Fingerprint.IsMatch(f[0])) { bad = "line " + (i + 1) + ": fingerprint is 1-64 hex digits"; return null; }
            if (!int.TryParse(f[1], NumberStyles.None, CultureInfo.InvariantCulture, out int count) || count < 1) { bad = "line " + (i + 1) + ": count is a whole number, 1 or more"; return null; }
            string summary = Defuse(f[2], 200);
            list.Add((f[0], count, summary.Length == 0 ? "(no summary)" : summary));
        }
        return list;
    }

    /// The bundle's post: a heading, one line per problem, then `meta` -
    /// within Discord's 2000 characters, the list cut with "and N more".
    public static string BundleText(List<(string fp, int count, string summary)> problems, string meta)
    {
        string head = "**Problem report** - " + problems.Count + (problems.Count == 1 ? " problem" : " problems") + "\n";
        string tail = "\n" + meta;
        const int reserve = 40;   // "...and 30 more"
        var sb = new StringBuilder(head);
        int shown = 0;
        foreach (var (fp, count, summary) in problems)
        {
            string line = "- " + summary + " (seen " + count.ToString(CultureInfo.InvariantCulture) + "x, `" + ShortFp(fp) + "`)\n";
            bool last = shown == problems.Count - 1;
            if (sb.Length + line.Length + tail.Length + (last ? 0 : reserve) > MaxContent) break;
            sb.Append(line);
            shown++;
        }
        if (shown < problems.Count) sb.Append("...and ").Append(problems.Count - shown).Append(" more");
        else if (sb.Length > 0 && sb[^1] == '\n') sb.Length--;
        return sb.Append(tail).ToString();
    }

    // --- the caps -----------------------------------------------------------------

    /// Takes one slot of the install's and the global hourly caps; 0 = taken,
    /// else the seconds until one frees.
    private int TakeSlot(string install)
    {
        DateTime now = Now();
        lock (_byInstall)
        {
            while (_global.Count > 0 && now - _global.Peek() >= TimeSpan.FromHours(1)) _global.Dequeue();
            foreach (string k in _byInstall.Where(kv => kv.Value.Count == 0 || now - kv.Value.Peek() >= TimeSpan.FromHours(1)).Select(kv => kv.Key).ToList())
                _byInstall.Remove(k);
            _byInstall.TryGetValue(install, out var times);
            if (times != null && times.Count >= PerInstallPerHour) return Seconds(times.Peek() + TimeSpan.FromHours(1) - now);
            if (_global.Count >= GlobalPerHour) return Seconds(_global.Peek() + TimeSpan.FromHours(1) - now);
            if (times == null) _byInstall[install] = times = new Queue<DateTime>();
            times.Enqueue(now);
            _global.Enqueue(now);
            return 0;
        }
    }

    private static int Seconds(TimeSpan t) => Math.Max(1, (int)Math.Ceiling(t.TotalSeconds));

    private void GiveBack(string install)
    {
        lock (_byInstall)
        {
            if (_byInstall.TryGetValue(install, out var times) && times.Count > 0)
            {
                var l = times.ToList();
                l.RemoveAt(l.Count - 1);
                _byInstall[install] = new Queue<DateTime>(l);
            }
            if (_global.Count > 0)
            {
                var l = _global.ToList();
                l.RemoveAt(l.Count - 1);
                _global.Clear();
                foreach (var t in l) _global.Enqueue(t);
            }
        }
    }

    // --- the per-install counts (the only thing kept) -----------------------------------

    private long Bump(string install, int problems)
    {
        string now = Now().ToString("o", CultureInfo.InvariantCulture);
        _store.Update(@"INSERT INTO problem_installs (install, reports, problems, first, last) VALUES ($i, 1, $p, $t, $t)
                        ON CONFLICT(install) DO UPDATE SET reports = reports + 1, problems = problems + $p, last = $t",
                      ("$i", install), ("$p", (long)problems), ("$t", now));
        return Convert.ToInt64(_store.Scalar("SELECT reports FROM problem_installs WHERE install = $i", ("$i", install)), CultureInfo.InvariantCulture);
    }

    private void Unbump(string install, int problems) =>
        _store.Update("UPDATE problem_installs SET reports = MAX(reports - 1, 0), problems = MAX(problems - $p, 0) WHERE install = $i",
                      ("$i", install), ("$p", (long)problems));

    /// The counts, newest first (the admin page); the install id is cut to
    /// its short form, like the post.
    public List<object> Installs()
    {
        using var c = _store.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT install, reports, problems, first, last FROM problem_installs ORDER BY last DESC LIMIT 200";
        var list = new List<object>();
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            string id = r.GetString(0);
            list.Add(new { install = id.Substring(0, Math.Min(8, id.Length)), reports = r.GetInt64(1), problems = r.GetInt64(2), first = r.GetString(3), last = r.GetString(4) });
        }
        return list;
    }

    // --- text that reaches Discord ----------------------------------------------------

    /// The percent-encoded summary -> one clean line (<= 200 characters); null
    /// when it is not valid percent-encoded UTF-8. A missing one is a placeholder.
    public static string Summary(string encoded)
    {
        if (string.IsNullOrEmpty(encoded)) return "(no summary)";
        if (encoded.Length > 2400) return null;
        string text;
        try { text = new UTF8Encoding(false, true).GetString(PercentDecode(encoded)); }
        catch (Exception) { return null; }
        string clean = Defuse(text, 200);
        return clean.Length == 0 ? "(no summary)" : clean;
    }

    private static byte[] PercentDecode(string s)
    {
        var bytes = new List<byte>(s.Length);
        for (int i = 0; i < s.Length; i++)
        {
            if (s[i] == '%')
            {
                if (i + 2 >= s.Length) throw new FormatException("short escape");
                bytes.Add(byte.Parse(s.AsSpan(i + 1, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture));
                i += 2;
            }
            else if (s[i] < 128) bytes.Add((byte)s[i]);
            else throw new FormatException("not encoded");   // a header is ASCII; raw non-ASCII is a bad encoding
        }
        return bytes.ToArray();
    }

    /// One line of a runner's text made safe for a Discord message: control
    /// and invisible format characters out, whitespace collapsed, clipped to
    /// `max` characters, then mention / markdown / link syntax escaped.
    public static string Defuse(string text, int max)
    {
        var sb = new StringBuilder();
        bool space = false;
        foreach (char ch in text ?? "")
        {
            UnicodeCategory cat = char.GetUnicodeCategory(ch);
            if (char.IsWhiteSpace(ch) || cat == UnicodeCategory.Control) { space = sb.Length > 0; continue; }
            if (cat is UnicodeCategory.Format or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator
                or UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned) continue;
            if (sb.Length >= max) break;
            if (space) { sb.Append(' '); space = false; }
            sb.Append(ch);
        }
        var o = new StringBuilder();
        foreach (char ch in sb.ToString().Trim())
        {
            if (ch == '@') o.Append("@​");   // @everyone, @here, <@id>
            else if ("\\*_~`|>#[]()<".IndexOf(ch) >= 0) o.Append('\\').Append(ch);
            else o.Append(ch);
        }
        return o.ToString();
    }
}
