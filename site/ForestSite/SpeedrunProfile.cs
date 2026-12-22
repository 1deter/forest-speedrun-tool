using System.Net;
using System.Text.Json.Nodes;

namespace ForestSite;

/// Who a speedrun.com API key belongs to (T-0653): speedrun.com has no
/// OAuth, only a per-user key the user copies from www.speedrun.com/settings/api
/// (docs: github.com/speedruncomorg/api, authentication.md). The key is used
/// for this one call and never stored or logged.
public sealed class SpeedrunProfile
{
    public const string KeyPage = "https://www.speedrun.com/settings/api";
    public HttpClient Http { get; set; } = new() { Timeout = TimeSpan.FromSeconds(15) };

    /// (id, name) of the key's user; null when speedrun.com refuses the key.
    /// Throws HttpRequestException when speedrun.com does not answer.
    public async Task<(string id, string name)?> Who(string key)
    {
        key = (key ?? "").Trim();
        if (key.Length == 0 || key.Length > 250 || !key.All(char.IsAsciiLetterOrDigit)) return null;
        using var req = new HttpRequestMessage(HttpMethod.Get, "https://www.speedrun.com/api/v1/profile");
        req.Headers.UserAgent.ParseAdd("ForestSite/1.0 (+https://forest.deter.cloud)");
        req.Headers.Accept.ParseAdd("application/json");
        req.Headers.Add("X-API-Key", key);
        using var res = await Http.SendAsync(req);
        if (res.StatusCode == HttpStatusCode.Forbidden || res.StatusCode == HttpStatusCode.Unauthorized) return null;
        res.EnsureSuccessStatusCode();
        var data = JsonNode.Parse(await res.Content.ReadAsStringAsync())?["data"];
        string id = (string)data?["id"];
        string name = (string)data?["names"]?["international"] ?? (string)data?["name"];
        if (string.IsNullOrEmpty(id)) throw new HttpRequestException("speedrun.com sent no user id");
        return (id, string.IsNullOrEmpty(name) ? id : name);
    }
}
