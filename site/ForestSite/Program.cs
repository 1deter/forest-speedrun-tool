using System.Text;
using System.Text.Json.Nodes;
using System.Threading.RateLimiting;
using ForestOverlay.Data;
using ForestSite;
using Microsoft.AspNetCore.RateLimiting;

// ------------------------------------------------------------------
// forest.deter.cloud (docs/website.md). One process: the JSON API under
// /api and the pages from wwwroot. Behind Caddy + Cloudflare in Docker.
//
//   FOREST_DATA         where the database and uploads live (default ./data)
//   FOREST_ADMIN_TOKEN  the owner's admin token (the author's; unset = no
//                       owner). The owner makes named tokens for other
//                       admins on /admin; they can do everything but that.
//   FOREST_ORIGIN_SECRET  when set, every request must carry it in the
//                       X-Forest-Origin header - a Cloudflare Transform Rule
//                       adds it, so a request straight to the VPS (past
//                       Cloudflare, with a made-up CF-Connecting-IP) is
//                       refused (site/deploy/README.md *Origin lock*).
//   FOREST_BOT_TOKEN    the knowledge bot's own token (X-Bot-Token): it reads its
//                       settings and reports what it applies (BotSettings).
//                       Unset = those two endpoints answer 403.
//   FOREST_DISCORD_WEBHOOK  a Discord webhook URL, the fallback: a new PB on
//                       a community spot or a run spot is posted there
//                       while the owner's PB posts tab on /admin leaves that
//                       kind's webhook empty (PbSettings, T-0294). Unset and
//                       empty = off. Env or appsettings.json. PBs on runners'
//                       own spots: that tab too (PbSettings).
//   FOREST_SITE_URL     the public address for links in those posts and
//                       in link previews' og:url (default
//                       https://forest.deter.cloud) - never the request's
//                       Host header.
// ------------------------------------------------------------------
const int MaxBody = 4 * 1024 * 1024;
const long MaxRunBody = 20L * 1024 * 1024;   // only /api/runs: a bundle sent as text is up to 16 MB (plugins before T-1230); packed it unfolds to RunPack.MaxText at most, a run in parts to RunPack.MaxRun

var builder = WebApplication.CreateBuilder(args);
// No `Server: Kestrel` header: nothing to gain from naming the server
// (security audit, 2026-10-11).
builder.WebHost.ConfigureKestrel(k => { k.Limits.MaxRequestBodySize = MaxBody; k.AddServerHeader = false; });

string dataDir = Environment.GetEnvironmentVariable("FOREST_DATA") ?? Path.Combine(AppContext.BaseDirectory, "data");
string adminToken = Environment.GetEnvironmentVariable("FOREST_ADMIN_TOKEN") ?? "";
string originSecret = Environment.GetEnvironmentVariable("FOREST_ORIGIN_SECRET") ?? "";
var store = new Store(dataDir);
var categories = new Categories(store);
// speedrun.com's verified runs (T-0639), a linked account ranked as its runner (T-0653's links).
var speedrunRuns = new SpeedrunRuns(store, store.RunnerOfSrc);
var bot = new BotSettings(store);
string botToken = Environment.GetEnvironmentVariable("FOREST_BOT_TOKEN") ?? "";
var runs = new Runs(store, c => categories.IsPublished(c));
var attempts = new Attempts(store, dataDir, null, categories);
var problems = new ProblemReports(store);   // the runners' problem reports, relayed to Discord (T-0549)
var live = new LiveSessions();   // in memory: a restart ends every live session (T-0488)
var webhook = new PbWebhook(builder.Configuration["FOREST_DISCORD_WEBHOOK"], builder.Configuration["FOREST_SITE_URL"]);
var pbPosts = new PbPosts(webhook, new PbWebhook("", builder.Configuration["FOREST_SITE_URL"], "Discord webhook (runners' spots)"),
                          new PbSettings(store));
// Link previews name the configured address, not the request's Host
// (security audit, 2026-10-04: a Host header is the client's to choose).
string siteUrl = PbNews.SiteUrl(builder.Configuration["FOREST_SITE_URL"]);
builder.Services.AddSingleton(store);
builder.Services.AddSingleton(runs);
builder.Services.AddSingleton(webhook);
builder.Services.AddSingleton(pbPosts);
builder.Services.AddSingleton(problems);
builder.Services.AddSingleton(attempts);
var srcProfile = new SpeedrunProfile();
builder.Services.AddSingleton(srcProfile);

// Cloudflare names the visitor; everything else sees Caddy's address.
// The header is only as honest as the origin lock (FOREST_ORIGIN_SECRET):
// without it a request straight to the VPS can name any address.
static string ClientIp(HttpContext c) =>
    c.Request.Headers["CF-Connecting-IP"].FirstOrDefault() ?? c.Connection.RemoteIpAddress?.ToString() ?? "?";

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.AddPolicy("read", c => RateLimitPartition.GetFixedWindowLimiter(ClientIp(c),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 600, Window = TimeSpan.FromMinutes(1) }));
    o.AddPolicy("register", c => RateLimitPartition.GetFixedWindowLimiter(ClientIp(c),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromHours(1) }));
    // Runner sign-in (T-0652): a code and its use per sign-in; codes are
    // 128-bit, so the limit is about load, not guessing.
    o.AddPolicy("signin", c => RateLimitPartition.GetFixedWindowLimiter(ClientIp(c),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromHours(1) }));
    // Uploads are automatic, one per finished attempt: a busy practice
    // session is a few hundred an hour at most. Keyed on the address, not
    // the Authorization header: a made-up header per request would be a
    // fresh limiter each (kept an hour - memory), before the token is even
    // checked.
    o.AddPolicy("upload", c => RateLimitPartition.GetFixedWindowLimiter(ClientIp(c),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 600, Window = TimeSpan.FromHours(1) }));
    // Run mode attempts (docs/run-mode.md phase 2): a start, a checkpoint a
    // minute and a log per attempt - a runner resetting every few seconds
    // makes a few hundred an hour.
    o.AddPolicy("attempt", c => RateLimitPartition.GetFixedWindowLimiter(ClientIp(c),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 3000, Window = TimeSpan.FromHours(1) }));
    // The admin page makes a few calls per view; a long random token is
    // out of reach of guessing at this rate.
    o.AddPolicy("admin", c => RateLimitPartition.GetFixedWindowLimiter(ClientIp(c),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 120, Window = TimeSpan.FromMinutes(1) }));
    // The bot polls about once a minute and reports as often.
    o.AddPolicy("bot", c => RateLimitPartition.GetFixedWindowLimiter(ClientIp(c),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1) }));
    // Live sessions (T-0488): a game polls twice a second and posts its
    // output as often - about 250 calls a minute; opening one is a click.
    o.AddPolicy("live", c => RateLimitPartition.GetFixedWindowLimiter(ClientIp(c),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 600, Window = TimeSpan.FromMinutes(1) }));
    // Problem reports (T-0549): a few an hour per install and a global cap
    // inside ProblemReports; this one only bounds what one address can make
    // the site read and check.
    o.AddPolicy("problems", c => RateLimitPartition.GetFixedWindowLimiter(ClientIp(c),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromHours(1) }));
    o.AddPolicy("liveopen", c => RateLimitPartition.GetFixedWindowLimiter(ClientIp(c),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromHours(1) }));
});

var app = builder.Build();
problems.Log = m => app.Logger.LogWarning("{m}", m);
webhook.Log = pbPosts.RunnerSpots.Log = m => app.Logger.LogWarning("{m}", m);

// The origin lock (above): nothing else runs for a request that did not
// come through Cloudflare. Constant-time, like the admin token.
if (originSecret.Length > 0)
{
    byte[] expected = Encoding.UTF8.GetBytes(originSecret);
    app.Use((c, next) =>
    {
        string given = c.Request.Headers["X-Forest-Origin"].FirstOrDefault() ?? "";
        if (System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(given), expected))
            return next(c);
        c.Response.StatusCode = 403;
        return Task.CompletedTask;
    });
}

// Security headers on every answer (docs/website.md *Security*). Scripts
// are the site's own only - three.js is served from wwwroot/vendor, not a
// CDN - so a script injected anywhere could not run, and the admin token
// in localStorage stays out of reach. Fonts are Google's. The one frame
// allowed is YouTube's no-cookie player (/compare, compare.js), driven by
// postMessage - no YouTube script runs on the page.
const string Csp = "default-src 'self'; script-src 'self'; style-src 'self' https://fonts.googleapis.com; " +
                   "frame-src https://www.youtube-nocookie.com; " +
                   "font-src https://fonts.gstatic.com; img-src 'self' data: blob:; connect-src 'self'; " +
                   "worker-src 'self' blob:; object-src 'none'; base-uri 'none'; form-action 'self'; frame-ancestors 'none'";
app.Use((c, next) =>
{
    var h = c.Response.Headers;
    h.ContentSecurityPolicy = Csp;
    h.XContentTypeOptions = "nosniff";
    h.XFrameOptions = "DENY";
    h["Referrer-Policy"] = "strict-origin-when-cross-origin";
    h["Cross-Origin-Opener-Policy"] = "same-origin";
    h["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=(), usb=()";
    h.StrictTransportSecurity = "max-age=31536000";
    return next(c);
});

app.UseRateLimiter();
// Scripts and styles are linked as `/app.js?v=<hash of the file>`, so each
// deploy changes their URLs: Cloudflare's Browser Cache TTL (4 h, it
// overrides the origin's no-cache) can never pair an old app.js with a new
// API. The page itself is served with no-cache and never edge-cached.
// The map's terrain height grid (scripts/terrain-bake.py) is raw uint16s.
var contentTypes = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider();
contentTypes.Mappings[".u16"] = "application/octet-stream";
// The one-command installer (`irm https://forest.deter.cloud/install.ps1 | iex`).
contentTypes.Mappings[".ps1"] = "text/plain; charset=utf-8";
string indexHtml = Pages.Index(app.Environment.WebRootPath);
app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = contentTypes,
    OnPrepareResponse = f =>
        f.Context.Response.Headers.CacheControl = f.Context.Request.Query.ContainsKey("v") && !Pages.AnotherBuilds(f.Context.Request, indexHtml)
            ? "public, max-age=31536000, immutable" : "no-cache",
});
// The map's aerial photo tiles (scripts/aerial-bake.py, uploaded by the
// owner through /api/admin/aerial): too big for git, so they live with the
// data. A missing tile (open sea) is a plain 404, not the page.
// The 3D map's world (scripts/world-extract.py, /api/admin/world) the same
// way: meshes, textures and instance chunks read from the game's files.
string aerialDir = Path.Combine(dataDir, "aerial");
string worldDir = Path.Combine(dataDir, "world");
var binaryTypes = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider();
binaryTypes.Mappings[".bin"] = "application/octet-stream";
binaryTypes.Mappings[".gz"] = "application/gzip";
binaryTypes.Mappings[".br"] = "application/octet-stream";
foreach (var (dir, path, meta) in new[] { (aerialDir, "/aerial", "/aerial/aerial.json"), (worldDir, "/world", "/world/world.json") })
{
    Directory.CreateDirectory(dir);
    // A file asked for with another build's ?v= is refused: the files are
    // named by index, so a page still holding the previous upload's json
    // (open since before it, or mid-upload) would get this upload's file at
    // that index - leaves on a cave wall - and the browser / Cloudflare
    // would keep it for a day under the old URL. 404 + no-store: the page
    // re-reads the json (world3d.js) and nothing caches the miss. During an
    // upload (the json goes last; ?clear=1 deleted it) every ?v= is refused.
    var build = new MetaBuild(Path.Combine(dir, Path.GetFileName(meta)));
    app.Use((c, next) =>
    {
        if (!c.Request.Path.StartsWithSegments(path) || c.Request.Path == meta) return next(c);
        string v = c.Request.Query["v"];
        if (v == null || build.Accepts(v)) return next(c);
        c.Response.StatusCode = 404;
        c.Response.Headers.CacheControl = "no-store";
        return Task.CompletedTask;
    });
    // The world's .bin / .json: the upload's Brotli or gzip copy
    // (Precompressed, Brotli first) to a client that takes it - served as
    // that file by the static files below (ETag, ranges, 304s as before),
    // labelled as the original.
    var served = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(dir);
    app.Use((c, next) =>
    {
        if (!c.Request.Path.StartsWithSegments(path, out var rest) || !Precompressed.Compressible(rest.Value ?? "")) return next(c);
        c.Response.Headers.Vary = "Accept-Encoding";
        if (!binaryTypes.TryGetContentType(rest.Value!, out string type)) return next(c);
        string accept = c.Request.Headers.AcceptEncoding;
        foreach (var (suffix, coding) in Precompressed.Codings)
            if (Precompressed.Accepts(accept, coding) && served.GetFileInfo(rest.Value + suffix).Exists)
            {
                c.Items["encoded"] = (type, coding);
                c.Request.Path += suffix;
                break;
            }
        return next(c);
    });
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = served,
        RequestPath = path,
        ContentTypeProvider = binaryTypes,
        OnPrepareResponse = f =>
        {
            var r = f.Context.Response;
            r.Headers.CacheControl = "public, max-age=86400";
            if (f.Context.Items["encoded"] is (string type, string coding))
            {
                r.ContentType = type;
                r.Headers.ContentEncoding = coding;
            }
        },
    });
    // Not an endpoint: a matched endpoint makes the static files stand aside.
    app.Use((c, next) =>
    {
        if (!c.Request.Path.StartsWithSegments(path)) return next(c);
        // Nothing uploaded: "nothing here" without a 404 in every visitor's console.
        c.Response.StatusCode = c.Request.Path == meta ? 204 : 404;
        return Task.CompletedTask;
    });
}

// Run categories (phase 4): the presets once, speedrun.com a minute after
// start and then daily (FOREST_SRC_SYNC=off: never - the tests).
categories.SeedPresets();
if (Environment.GetEnvironmentVariable("FOREST_SRC_SYNC") != "off")
{
    var srcHttp = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
    _ = Task.Run(async () =>
    {
        await Task.Delay(TimeSpan.FromMinutes(1));
        while (true)
        {
            try
            {
                var done = await categories.Sync(srcHttp);
                if (done.Count > 0) store.LogAdmin(Categories.SyncUser, "sync: " + string.Join("; ", done), 200);
            }
            catch (Exception ex) { app.Logger.LogWarning("speedrun.com sync failed: {m}", ex.Message); }
            await Task.Delay(TimeSpan.FromDays(1));
        }
    });
    // speedrun.com's verified runs (T-0639): a minute after start, then every 6 h.
    // A network error is logged and the stored runs stay.
    _ = Task.Run(async () =>
    {
        await Task.Delay(TimeSpan.FromMinutes(1));
        while (true)
        {
            try
            {
                var done = await speedrunRuns.Poll(srcHttp, categories, TimeSpan.FromSeconds(1));
                app.Logger.LogInformation("speedrun.com runs: {d}", done.Count == 0 ? "none to read" : string.Join("; ", done));
            }
            catch (Exception ex) { app.Logger.LogWarning("speedrun.com runs failed: {m}", ex.Message); }
            await Task.Delay(TimeSpan.FromHours(6));
        }
    });
}

runs.ClearCommunityPacks();
app.Logger.LogInformation("Data in {dir}; admin {admin}; Discord PB posts: community spots {community}, run spots {runSpots}, runners' spots {spots}",
                          dataDir, adminToken.Length > 0 ? "on" : "off", pbPosts.KindState(false), pbPosts.KindState(true), pbPosts.RunnerSpotsState());
// The world uploaded before Brotli has .gz copies only: its .br ones, once.
_ = Task.Run(() =>
{
    try
    {
        var t = System.Diagnostics.Stopwatch.StartNew();
        int n = Precompressed.Backfill(worldDir);
        if (n > 0) app.Logger.LogInformation("World: {n} Brotli copies written in {s:0} s", n, t.Elapsed.TotalSeconds);
    }
    catch (Exception ex) { app.Logger.LogWarning("World Brotli copies failed: {m}", ex.Message); }
});

static async Task<string> Body(HttpRequest r, long limit = MaxBody)
{
    var (bytes, length) = await RawBody(r, limit);
    return BodyText(bytes, length);
}

// A leading UTF-8 byte-order mark is dropped, as StreamReader did (T-0642): files saved by PowerShell 5.1 carry one.
static string BodyText(byte[] bytes, int length)
{
    int start = length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF ? 3 : 0;
    return Encoding.UTF8.GetString(bytes, start, length - start);
}

static async Task<(byte[] bytes, int length)> RawBody(HttpRequest r, long limit)
{
    // Kestrel enforces its limit while reading; this also refuses by the declared length (and holds in the test server).
    if (r.ContentLength > limit) throw new Microsoft.AspNetCore.Http.BadHttpRequestException("request body too large", 413);
    // The declared length can be missing (chunked): count what is really read.
    using var buffer = new MemoryStream();
    var chunk = new byte[8192];
    int n;
    while ((n = await r.Body.ReadAsync(chunk)) > 0)
    {
        if (buffer.Length + n > limit) throw new Microsoft.AspNetCore.Http.BadHttpRequestException("request body too large", 413);
        buffer.Write(chunk, 0, n);
    }
    return (buffer.GetBuffer(), (int)buffer.Length);
}

static string Bearer(HttpRequest r)
{
    string h = r.Headers.Authorization.FirstOrDefault() ?? "";
    return h.StartsWith("Bearer ", StringComparison.Ordinal) ? h.Substring(7).Trim() : null;
}

static IResult Problem(int status, string message) => Results.Json(new { error = message }, statusCode: status);

// The runner's browser session (T-0652). Secure except on a local copy
// (http://localhost: the smoke run, dotnet run); the site behind its proxy
// is https only. Lax: a link from the game or Discord arrives signed in.
const string SessionCookie = "forest_runner";
static CookieOptions SessionCookieOptions(HttpRequest r, TimeSpan life) => new CookieOptions
{
    HttpOnly = true,
    Secure = r.IsHttps || !(r.Host.Host == "localhost" || r.Host.Host == "127.0.0.1"),
    SameSite = SameSiteMode.Lax,
    Path = "/",
    MaxAge = life > TimeSpan.Zero ? life : null,
};

var api = app.MapGroup("/api");

// --- reads -----------------------------------------------------------------

api.MapGet("/spots", () => Results.Json(runs.Spots())).RequireRateLimiting("read");

// The plugin's "Website spots" (src/Data/SiteSpots): the list as text, one
// spot's segment as a .foseg, with the route's start state when the site has
// one (T-0194). Read-only.
// `runner` = the game's own id, so its spots carry it (T-1321).
api.MapGet("/spots.txt", (string runner) => Results.Text(runs.SpotsText(RunnerIds.Valid(runner) ? runner : null), "text/plain; charset=utf-8")).RequireRateLimiting("read");

api.MapGet("/spots/{id}/foseg", (string id, string state) =>
    runs.SpotFoseg(id, state) is { } t ? Results.Text(t, "text/plain; charset=utf-8") : Problem(404, "no such spot")).RequireRateLimiting("read");

api.MapGet("/spots/{id}", (string id) =>
    runs.Spot(id) is { } s ? Results.Json(s) : Problem(404, "no such spot")).RequireRateLimiting("read");

api.MapGet("/spots/{id}/{route}/runner/{runner}", (string id, string route, string runner) =>
    Results.Json(runs.RunnerRuns(id, route, runner))).RequireRateLimiting("read");

// The plugin's comparisons: each runner's best on a route, as text
// (src/Data/SiteBoard). An unknown spot or route is an empty board.
// `runner` = the game's own id, so its row carries it (T-1059).
api.MapGet("/spots/{id}/{route}/board.txt", (string id, string route, string runner) =>
    Results.Text(runs.BoardText(id, route, RunnerIds.Valid(runner) ? runner : null), "text/plain; charset=utf-8")).RequireRateLimiting("read");

api.MapGet("/runs/{id:long}", (long id, int? all) =>
    runs.Run(id, all == 1) is { } r ? Results.Json(r) : Problem(404, "no such run")).RequireRateLimiting("read");

// ?packed=1: the same text made small (src/Data/RunPack, T-1230), for the plugin.
api.MapGet("/runs/{id:long}/file", (long id, int? packed) =>
{
    byte[] file = runs.RunFile(id, packed == 1);
    return file == null ? Problem(404, "no such run")
        : packed == 1 ? Results.File(file, RunPack.ContentType, id + ".run.fpk")
        : Results.File(file, "text/plain; charset=utf-8", id + ".run");
}).RequireRateLimiting("read");

// --- the plugin --------------------------------------------------------------

// { "runner": "r-<16 hex>", "name": "..." } -> { "token": "..." }. The
// first registration owns the id; the plugin keeps the token.
api.MapPost("/register", async (HttpRequest req) =>
{
    RegisterRequest body;
    try { body = await req.ReadFromJsonAsync<RegisterRequest>(); }
    catch { return Problem(400, "expected JSON { runner, name }"); }
    if (body == null || !RunnerIds.Valid(body.runner)) return Problem(400, "runner must be r- and 16 lowercase hex digits");
    string name = ForestOverlay.Data.AttemptFormat.Clean(body.name ?? "");
    if (name.Length > 40) name = name.Substring(0, 40);
    string token = store.Register(body.runner, name);
    return token == null ? Problem(409, "this runner id is already registered") : Results.Json(new { token });
}).RequireRateLimiting("register");

// A .foseg (segment + attempts) in the body, as text or packed
// (src/Data/RunPack, told by its first bytes; T-1230); Authorization:
// Bearer <token>. What is kept is the text, gzipped, or a run in parts
// (src/Data/RunParts, T-1235) as it came.
api.MapPost("/runs", async (HttpRequest req) =>
{
    string runner = store.RunnerOf(Bearer(req));
    if (runner == null) return Problem(401, "unknown token");
    var size = req.HttpContext.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>();
    if (size != null && !size.IsReadOnly) size.MaxRequestBodySize = MaxRunBody;
    var (bytes, length) = await RawBody(req, MaxRunBody);
    bool big = false;
    Runs.UploadResult res = null;
    try
    {
        if (length >= RunPack.HeaderBytes && RunPack.Is(bytes))
        {
            if (RunPack.TextLength(bytes) > Runs.BigRunText)
            {
                await runs.Big.WaitAsync(req.HttpContext.RequestAborted);
                big = true;   // only once it has its turn: a client that hangs up while waiting has none to give back
            }
            try
            {
                Array.Resize(ref bytes, length);
                RunParts parts = RunParts.Read(bytes);
                if (parts != null) res = runs.Upload(runner, parts);
                else bytes = RunPack.Unpack(bytes, RunPack.MaxText);
                length = bytes.Length;
            }
            catch (FormatException ex) { return Problem(422, ex.Message); }
        }
        res ??= runs.Upload(runner, BodyText(bytes, length));
    }
    finally { if (big) runs.Big.Release(); }
    if (res.Error != null) return Problem(400, res.Error);
    if (res.Added.Count == 0 && res.Existing.Count == 0 && !res.SpotSent) return Problem(422, string.Join("; ", res.Skipped));
    // Only queued: the webhook never fails or slows an upload. Only for a
    // runner who switched posts on in the game (T-0479: ?discord=1, off by default).
    if (res.Pb is { } pb && req.Query["discord"] == "1")
        try { pbPosts.Post(pb, runner); }
        catch (Exception ex) { app.Logger.LogWarning("Discord webhook: {m}", ex.Message); }
    return Results.Json(new { added = res.Added, existing = res.Existing, skipped = res.Skipped, startstate = res.StartState, spot = res.SpotSent ? "taken" : null });
}).RequireRateLimiting("upload");

// A runner deleting their own spot (the game's Practice -> Share ->
// Delete from the website): the same token as uploads proves who asks.
// Logged in the admins' Activity tab as "runner <id>".
api.MapDelete("/spots/{id}", (HttpRequest req, string id) =>
{
    string runner = store.RunnerOf(Bearer(req));
    if (runner == null) return Problem(401, "unknown token");
    var (status, message, n) = runs.DeleteOwnSpot(runner, id);
    store.LogAdmin("runner " + runner, "DELETE /api/spots/" + (id.Length > 80 ? id.Substring(0, 80) : id) + " (" + message + ")", status);
    return status == 200 ? Results.Json(new { runs = n }) : Problem(status, message);
}).RequireRateLimiting("upload");

// The runner's own data (T-0478; REVIEW.md item 10). The token proves who
// asks; each is logged in the admins' Activity tab as "runner <id>".
// { "runner": "r-<16 hex>" }: this token's rows move to that id - the
// plugin's one request after its id stopped being a hash of the Steam id.
api.MapPost("/runner/rekey", async (HttpRequest req) =>
{
    string runner = store.RunnerOf(Bearer(req));
    if (runner == null) return Problem(401, "unknown token");
    RegisterRequest body;
    try { body = await req.ReadFromJsonAsync<RegisterRequest>(); }
    catch { return Problem(400, "expected JSON { runner }"); }
    if (body == null || !RunnerIds.Valid(body.runner)) return Problem(400, "runner must be r- and 16 lowercase hex digits");
    var (status, message) = store.Rekey(runner, body.runner);
    // The old id is not logged: it is the hash the move takes off the site.
    store.LogAdmin("runner " + body.runner, "POST /api/runner/rekey (" + message + ")", status);
    return status == 200 ? Results.Json(new { runner = body.runner }) : Problem(status, message);
}).RequireRateLimiting("register");

// Runner sign-in on the site (T-0652): the game asks for a one-time code
// with its token and opens /signin#code; the page spends the code for a
// browser session (an HttpOnly cookie, 30 days) that sees the runner's own
// private attempts (T-0650). The code rides in the fragment, so it is in no
// request line, log or referrer. Before it spends the code the page asks
// /signin/who whose it is and the visitor whether to sign in as them: a link
// somebody sent must not sign its reader in as the sender unasked.
const string OldSignInLink = "This sign-in link is used or too old. Make a new one in the game: Settings > General > Runs on the website.";
api.MapPost("/runner/signin", (HttpRequest req) =>
{
    string runner = store.RunnerOf(Bearer(req));
    if (runner == null) return Problem(401, "unknown token");
    return Results.Json(new { code = store.SignInCode(runner), seconds = (int)Store.SignInCodeLife.TotalSeconds });
}).RequireRateLimiting("signin");
// The game's own view of its speedrun.com link (T-0750): Settings > General shows the
// linked account's name in place of the typed one. Bearer; nothing else about the runner.
api.MapGet("/runner/src", (HttpRequest req) =>
{
    string runner = store.RunnerOf(Bearer(req));
    if (runner == null) return Problem(401, "unknown token");
    var src = store.SrcOf(runner);
    return Results.Json(new { linked = src != null, id = src?.id ?? "", name = src?.name ?? "" });
}).RequireRateLimiting("read");
// The game links its runner id to a speedrun.com account with the runner's
// key, pasted in Settings > GENERAL (T-1010, decisions.md *The send's
// design*, option B): no browser step. Checked with speedrun.com once, as
// the browser's link is; only the account id and name are kept, never the key.
api.MapPost("/runner/src", async (HttpContext ctx) =>
{
    string runner = store.RunnerOf(Bearer(ctx.Request));
    if (runner == null) return Problem(401, "unknown token");
    var (error, who) = await SrcWho(ctx.Request);
    if (error != null) return error;
    store.LinkSrc("", runner, who.id, who.name);
    store.LogAdmin("runner " + runner, "POST /api/runner/src (" + who.id + ")", 200);
    return Results.Json(new { linked = true, id = who.id, name = who.name });
}).RequireRateLimiting("signin");
api.MapPost("/signin/who", async (HttpContext ctx) =>
{
    SignInRequest body;
    try { body = await ctx.Request.ReadFromJsonAsync<SignInRequest>(); }
    catch { return Problem(400, "expected JSON { code }"); }
    if (store.SignInCodeRunner(body?.code) is not { } runner) return Problem(400, OldSignInLink);
    return Results.Json(new { runner, name = store.SrcOf(runner)?.name is { Length: > 0 } n ? n : store.RunnerName(runner) });
}).RequireRateLimiting("signin");
api.MapPost("/signin", async (HttpContext ctx) =>
{
    SignInRequest body;
    try { body = await ctx.Request.ReadFromJsonAsync<SignInRequest>(); }
    catch { return Problem(400, "expected JSON { code }"); }
    if (store.UseSignInCode(body?.code) is not { } s)
        return Problem(400, OldSignInLink);
    ctx.Response.Cookies.Append(SessionCookie, s.token, SessionCookieOptions(ctx.Request, Store.SessionLife));
    return Results.Json(new { runner = s.runner, name = store.RunnerName(s.runner) });
}).RequireRateLimiting("signin");
api.MapGet("/me", (HttpRequest req) =>
{
    string token = req.Cookies[SessionCookie];
    string runner = store.SessionRunner(token);
    string src = store.Session(token)?.src ?? "";
    return Results.Json(new
    {
        runner,
        name = runner == null ? null : store.RunnerName(runner),
        // The game's link can add a speedrun.com account (T-0653) only to a session that names a runner.
        canLink = !string.IsNullOrEmpty(store.Session(token)?.runner) && runner != null,
        src = src.Length == 0 || runner == null ? null : new { id = src, name = store.SrcName(src) },
        keyPage = SpeedrunProfile.KeyPage,
    });
}).RequireRateLimiting("read");
// The account page's BEST RUNS (T-1283): the signed-in runner's best on every
// published category's board, then on every spot, with its place there. The
// places are the boards' own (CategoryBoardView, Runs.Spot).
// `?spot=<id>`: that spot alone (its page marks the runner's own row by it).
api.MapGet("/me/best", (HttpRequest req, string spot) =>
    store.SessionRunner(req.Cookies[SessionCookie]) is { } runner
        ? Results.Json(string.IsNullOrEmpty(spot) ? attempts.BestOf(runner, speedrunRuns).Concat(runs.BestOf(runner)) : runs.BestOf(runner, spot))
        : Problem(401, "Sign in first.")).RequireRateLimiting("read");

// Sign in with speedrun.com (T-0653): the runner pastes their speedrun.com
// API key (speedrun.com has no OAuth); the site asks speedrun.com whose it
// is, once, and keeps only the account id and name - never the key.
// Link: from a browser the game signed in, ties that runner id to the
// account. Sign in: any browser, for an account linked from a game.
async Task<(IResult error, (string id, string name) who)> SrcWho(HttpRequest req)
{
    KeyRequest body;
    try { body = await req.ReadFromJsonAsync<KeyRequest>(); }
    catch { return (Problem(400, "expected JSON { key }"), default); }
    try
    {
        return await srcProfile.Who(body?.key) is { } who ? (null, who)
            : (Problem(400, "speedrun.com did not accept that key. Copy it again from speedrun.com's key page."), default);
    }
    catch (Exception) { return (Problem(502, "speedrun.com did not answer. Try again in a minute."), default); }
}
api.MapPost("/src/link", async (HttpContext ctx) =>
{
    string token = ctx.Request.Cookies[SessionCookie];
    string runner = store.Session(token)?.runner;
    if (string.IsNullOrEmpty(runner) || store.SessionRunner(token) == null)
        return Problem(401, "Sign in from the game first: Settings > General > Runs on the website.");
    var (error, who) = await SrcWho(ctx.Request);
    if (error != null) return error;
    store.LinkSrc(token, runner, who.id, who.name);
    store.LogAdmin("runner " + runner, "POST /api/src/link (" + who.id + ")", 200);
    return Results.Json(new { src = new { who.id, who.name } });
}).RequireRateLimiting("signin");
api.MapDelete("/src/link", (HttpContext ctx) =>
{
    string token = ctx.Request.Cookies[SessionCookie];
    string runner = store.Session(token)?.runner;
    bool had;
    if (!string.IsNullOrEmpty(runner)) had = store.UnlinkSrc(runner);
    // Signed in with the key (no game here): the account's owner drops every
    // link to it, and with them this sign-in (author, 2026-12-22: unlinking is
    // possible on the site too).
    else if (store.Session(token)?.src is { Length: > 0 } src) { runner = "speedrun.com " + src; had = store.UnlinkAccount(src) > 0; }
    else return Problem(401, "Sign in first.");
    store.LogAdmin("runner " + runner, "DELETE /api/src/link", had ? 200 : 404);
    return Results.Json(new { unlinked = had });
}).RequireRateLimiting("signin");
api.MapPost("/src/signin", async (HttpContext ctx) =>
{
    var (error, who) = await SrcWho(ctx.Request);
    if (error != null) return error;
    if (!store.SrcLinked(who.id))
        return Problem(404, "No game is linked to the speedrun.com account " + who.name + " yet. Link it once from the game: " +
                            "Settings > General, SPEEDRUN.COM.");
    string token = store.NewSession("", who.id);
    ctx.Response.Cookies.Append(SessionCookie, token, SessionCookieOptions(ctx.Request, Store.SessionLife));
    string runner = store.SessionRunner(token);
    return Results.Json(new { runner, name = runner == null ? null : store.RunnerName(runner), src = new { who.id, who.name } });
}).RequireRateLimiting("signin");
api.MapPost("/signout", (HttpContext ctx) =>
{
    store.EndSession(ctx.Request.Cookies[SessionCookie]);
    ctx.Response.Cookies.Delete(SessionCookie, SessionCookieOptions(ctx.Request, TimeSpan.Zero));
    return Results.Json(new { signedOut = true });
}).RequireRateLimiting("read");

// One of the runner's runs, one of their attempts (its log and checkpoints),
// or all of both. Someone else's id answers 404, as an unknown one does.
api.MapDelete("/runs/{id:long}", (HttpRequest req, long id) =>
{
    string runner = store.RunnerOf(Bearer(req));
    if (runner == null) return Problem(401, "unknown token");
    bool ok = store.DeleteOwnRun(runner, id);
    store.LogAdmin("runner " + runner, "DELETE /api/runs/" + id, ok ? 200 : 404);
    return ok ? Results.Json(new { runs = 1 }) : Problem(404, "no such run of yours");
}).RequireRateLimiting("upload");
api.MapDelete("/attempts/{id}", (HttpRequest req, string id) =>
{
    string runner = store.RunnerOf(Bearer(req));
    if (runner == null) return Problem(401, "unknown token");
    bool ok = attempts.DeleteOwn(runner, id);
    store.LogAdmin("runner " + runner, "DELETE /api/attempts/" + (id.Length > 40 ? id.Substring(0, 40) : id), ok ? 200 : 404);
    return ok ? Results.Json(new { attempts = 1 }) : Problem(404, "no such attempt of yours");
}).RequireRateLimiting("upload");
api.MapDelete("/runner/data", (HttpRequest req) =>
{
    string runner = store.RunnerOf(Bearer(req));
    if (runner == null) return Problem(401, "unknown token");
    int runCount = store.DeleteRunnerRuns(runner);
    int attemptCount = attempts.DeleteRunner(runner);
    store.Perf.DeleteRunner(runner);
    store.LogAdmin("runner " + runner, "DELETE /api/runner/data (" + runCount + " runs, " + attemptCount + " attempts)", 200);
    return Results.Json(new { runs = runCount, attempts = attemptCount });
}).RequireRateLimiting("upload");

// A runner's problem report (T-0549): the zip is relayed to Discord and not
// kept. No token needed (a crash may come before a registration); one, when
// given and known, names the runner in the post. Wire format and answers:
// ProblemReports.
api.MapPost("/problems", async (HttpRequest req) =>
{
    int max = ProblemReports.MaxZipBytes;
    var size = req.HttpContext.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>();
    if (size != null && !size.IsReadOnly) size.MaxRequestBodySize = max + 1;
    if (req.ContentLength > max) return Problem(413, "a problem report is at most 8 MB");
    if (!string.Equals(req.ContentType?.Split(';')[0].Trim(), "application/zip", StringComparison.OrdinalIgnoreCase))
        return Problem(400, "Content-Type: application/zip");
    using var buffer = new MemoryStream();
    var chunk = new byte[81920];
    try
    {
        int n;
        while ((n = await req.Body.ReadAsync(chunk)) > 0)
        {
            if (buffer.Length + n > max) return Problem(413, "a problem report is at most 8 MB");
            buffer.Write(chunk, 0, n);
        }
    }
    catch (Microsoft.AspNetCore.Http.BadHttpRequestException) { return Problem(413, "a problem report is at most 8 MB"); }
    string token = req.Headers["X-Runner-Token"].FirstOrDefault();
    string runner = string.IsNullOrWhiteSpace(token) ? null : store.RunnerOf(token.Trim());
    var res = await problems.Relay(name => req.Headers[name].FirstOrDefault(), buffer.ToArray(), runner);
    if (res.RetryAfter > 0) req.HttpContext.Response.Headers.RetryAfter = res.RetryAfter.ToString(System.Globalization.CultureInfo.InvariantCulture);
    return res.Status == 200 ? Results.Json(new { sent = true }) : Problem(res.Status, res.Error);
}).RequireRateLimiting("problems");

// A spot for the author to approve.
api.MapPost("/submissions", async (HttpRequest req) =>
{
    string runner = store.RunnerOf(Bearer(req));
    if (runner == null) return Problem(401, "unknown token");
    var (id, replaced, error) = runs.Submit(runner, await Body(req));
    return error != null ? Problem(400, error) : Results.Json(new { id, replaced });
}).RequireRateLimiting("upload");

// --- run mode attempts (Attempts; docs/run-mode.md phase 2) ----------------------

static IResult Answer(Attempts.Answer a) => Results.Json(a.Body, statusCode: a.Status);

// { attempt, category, spot } -> { nonce }: the attempt starts.
api.MapPost("/attempts", async (HttpRequest req) =>
{
    string runner = store.RunnerOf(Bearer(req));
    if (runner == null) return Problem(401, "unknown token");
    JsonObject body;
    try { body = await req.ReadFromJsonAsync<JsonObject>(); }
    catch { return Problem(400, "expected JSON { attempt, category, spot }"); }
    if (body == null) return Problem(400, "expected JSON { attempt, category, spot }");
    // "hold": true - the runner holds their runs back (T-0292): the attempt is judged as any, listed nowhere until released.
    bool hold = body["hold"] is JsonValue h && h.TryGetValue(out bool held) && held;
    return Answer(attempts.Start(runner, Str(body, "attempt"), Str(body, "category"), Str(body, "spot"), hold));
}).RequireRateLimiting("attempt");

// { step, head }: the chain's head after a step, about once a minute.
api.MapPost("/attempts/{id}/checkpoints", async (HttpRequest req, string id) =>
{
    string runner = store.RunnerOf(Bearer(req));
    if (runner == null) return Problem(401, "unknown token");
    JsonObject body;
    try { body = await req.ReadFromJsonAsync<JsonObject>(); }
    catch { return Problem(400, "expected JSON { step, head }"); }
    int step = body?["step"] is JsonValue v && v.TryGetValue(out int s) ? s : 0;
    return Answer(attempts.Checkpoint(runner, id, step, body == null ? null : Str(body, "head")));
}).RequireRateLimiting("attempt");

// The attempt's log (src/Data/AttemptChain) when it ends -> { verdict, why }.
api.MapPost("/attempts/{id}/log", async (HttpRequest req, string id) =>
{
    string runner = store.RunnerOf(Bearer(req));
    if (runner == null) return Problem(401, "unknown token");
    // ?hold=1: an attempt started offline has only its log to carry the runner's hold back (T-0292).
    return Answer(attempts.Log(runner, id, await Body(req), req.Query["hold"] == "1"));
}).RequireRateLimiting("attempt");

// Hold back (T-0292; author, 2026-10-11 / 2026-12-12): the runner's runs and
// attempts uploaded with the mark are on no list until they release them.
// GET: how many are held now. POST release: all of them at once, each
// personal best posted to Discord with the day it was run (?discord=1, as
// for an upload). Logged in the admins' Activity tab as "runner <id>".
api.MapGet("/held", (HttpRequest req) =>
{
    string runner = store.RunnerOf(Bearer(req));
    if (runner == null) return Problem(401, "unknown token");
    return Results.Json(new { runs = runs.HeldRuns(runner), attempts = attempts.HeldCount(runner) });
}).RequireRateLimiting("upload");

api.MapPost("/held/release", (HttpRequest req) =>
{
    string runner = store.RunnerOf(Bearer(req));
    if (runner == null) return Problem(401, "unknown token");
    var (n, pbs) = runs.Release(runner);
    int a = attempts.Release(runner);
    store.LogAdmin("runner " + runner, "POST /api/held/release (" + n + " runs, " + a + " attempts)", 200);
    if (req.Query["discord"] == "1")
        foreach (var pb in pbs)
            try { if (!pbPosts.Post(pb, runner)) app.Logger.LogInformation("Discord webhook: a released PB was not posted (off, capped or full)"); }
            catch (Exception ex) { app.Logger.LogWarning("Discord webhook: {m}", ex.Message); }
    return Results.Json(new { runs = n, attempts = a });
}).RequireRateLimiting("upload");

// Which of a few attempts still exist (the plugin's Runs tab, T-0266):
// ?ids=<id>,<id> (at most Attempts.MaxExistIds) -> { there, gone }, no
// attempt data. Its own route wins over /attempts/{id}; a site from before
// it answers that route's 404, which the plugin takes as "ask each one".
api.MapGet("/attempts/exists", (HttpRequest req) =>
{
    string[] ids = (req.Query["ids"].FirstOrDefault() ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    if (ids.Length == 0) return Problem(400, "expected ?ids=<id>,<id>");
    if (ids.Length > Attempts.MaxExistIds) return Problem(400, "at most " + Attempts.MaxExistIds + " ids");
    var (there, gone) = attempts.Exist(ids);
    return Results.Json(new { there, gone });
}).RequireRateLimiting("read");

// A finished attempt is public; any other only its runner (the game's token,
// or a browser signed in from the game, T-0652) or an admin sees (T-0650) -
// to everyone else it is not there, the same 404.
bool MaySeeAttempt(HttpRequest r, string id)
{
    string given = r.Headers["X-Admin-Token"].FirstOrDefault() ?? "";
    bool admin = given.Length > 0 && ((adminToken.Length > 0 && System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
        Encoding.UTF8.GetBytes(given), Encoding.UTF8.GetBytes(adminToken))) || store.AdminOf(given) != null);
    string bearer = Bearer(r);
    if (!string.IsNullOrEmpty(bearer)) return attempts.MaySee(id, store.RunnerOf(bearer), admin);
    // A speedrun.com sign-in sees every runner id linked to the account (T-0653).
    var mine = store.SessionRunners(r.Cookies[SessionCookie]);
    if (mine.Count == 0) return attempts.MaySee(id, null, admin);
    foreach (string runner in mine)
        if (attempts.MaySee(id, runner, admin)) return true;
    return false;
}

api.MapGet("/attempts/{id}", (HttpRequest r, string id) =>
    MaySeeAttempt(r, id) && attempts.View(id, store.SessionRunner(r.Cookies[SessionCookie]), speedrunRuns) is { } a ? Results.Json(a) : Problem(404, "no such attempt")).RequireRateLimiting("read");

// The markers and buildings on its page's map, from the run it was saved as (T-2327): apart from the
// page's own answer, because a long run's file takes a moment to read.
api.MapGet("/attempts/{id}/marks", (HttpRequest r, string id) =>
    MaySeeAttempt(r, id) && attempts.RunOf(id) is { } of ? Results.Json(runs.MarksOf(of)) : Problem(404, "no such attempt")).RequireRateLimiting("read");

api.MapGet("/attempts/{id}/log", (HttpRequest r, string id) =>
    ForestOverlay.Data.AttemptChain.IsAttemptId(id) && MaySeeAttempt(r, id) && attempts.LogText(id) is { } t
        ? Results.Text(Attempts.WithoutTeamWord(t), "text/plain; charset=utf-8") : Problem(404, "no log for this attempt")).RequireRateLimiting("read");

// The run marks of a finished green or approved attempt (T-0644, src/Data/RunMarks):
// every named game event with the run timer at its frame. Plain text, ETag / 304.
api.MapGet("/attempts/{id}/marks.txt", (HttpContext c, string id) =>
{
    string text = attempts.MarksText(id);
    if (text == null) return Problem(404, "no marks for this attempt");
    string etag = Categories.ETag(text);
    c.Response.Headers.ETag = etag;
    c.Response.Headers.CacheControl = "no-cache";
    if (Categories.Unchanged(c.Request.Headers.IfNoneMatch.ToString(), etag)) return Results.StatusCode(304);
    return Results.Text(text, "text/plain; charset=utf-8");
}).RequireRateLimiting("read");

// The official runs (T-0223): finished attempts per published category; [] while none is published.
api.MapGet("/official", () => Results.Json(attempts.Official())).RequireRateLimiting("read");

// Where a code from the video shows in the log.
api.MapGet("/attempts/{id}/code/{code}", (HttpRequest r, string id, string code) =>
    !MaySeeAttempt(r, id) ? Problem(404, "no such attempt") : attempts.FindCode(id, code) is { } f ? Results.Json(f) : Problem(400, "a code is six characters (four on an older attempt)")).RequireRateLimiting("read");

// --- run categories (Categories; docs/run-mode.md phase 4) ----------------------

// The plugin's list: the published categories as text (src/Data/RunCategory).
// The game asks every 2 minutes with the last ETag: unchanged = 304, no body.
api.MapGet("/categories.txt", (HttpContext c) =>
{
    string text = categories.PublishedText();
    string etag = Categories.ETag(text);
    c.Response.Headers.ETag = etag;
    c.Response.Headers.CacheControl = "no-cache";
    if (Categories.Unchanged(c.Request.Headers.IfNoneMatch.ToString(), etag)) return Results.StatusCode(304);
    return Results.Text(text, "text/plain; charset=utf-8");
}).RequireRateLimiting("read");
// The RUNS page (T-1300): a line per published category, with the signed-in runner's best.
api.MapGet("/categories", (HttpRequest req) =>
    Results.Json(attempts.CategoryList(store.SessionRunner(req.Cookies[SessionCookie]), speedrunRuns))).RequireRateLimiting("read");
// A published category's board (T-0545; src/Data/CategoryBoard): the run
// file's Runs tab and the /category page. Unchanged = 304, no body. A
// draft, hidden or unknown category, or a difficulty it does not have: 404.
// ?speedrun=1 (T-0639, the run file from its slice 2): speedrun.com's rows too (CategoryBoard's src / tool / link lines).
api.MapGet("/categories/{id}/board.txt", (HttpContext c, string id, string difficulty, string view, string runner, string speedrun) =>
{
    string text = attempts.CategoryBoardText(id, difficulty, view, runner, speedrun == "1" ? speedrunRuns : null);
    if (text == null) return Problem(404, "no such board");
    string etag = Categories.ETag(text);
    c.Response.Headers.ETag = etag;
    c.Response.Headers.CacheControl = "no-cache";
    if (Categories.Unchanged(c.Request.Headers.IfNoneMatch.ToString(), etag)) return Results.StatusCode(304);
    return Results.Text(text, "text/plain; charset=utf-8");
}).RequireRateLimiting("read");
// ?speedrun=1 (opt-in, T-0639): speedrun.com's verified runs ranked in; without it the board is as it was.
// ?difficulty=default: the board the category opens on (Attempts.SiteBoard).
api.MapGet("/categories/{id}/board", (string id, string difficulty, string view, string runner, string speedrun) =>
    attempts.CategoryBoardView(id, difficulty, view, runner, speedrun == "1" ? speedrunRuns : null) is { } b ? Results.Json(b) : Problem(404, "no such board")).RequireRateLimiting("read");
api.MapGet("/categories/{id}/{version:int}", (string id, int version) =>
    Categories.View(categories.PublishedVersion(id, version)) is { } v ? Results.Json(v) : Problem(404, "no such category version")).RequireRateLimiting("read");

// --- the knowledge bot (BotSettings; docs/knowledge-bot.md) -----------------------
// The bot's own token, not an admin's: it can read the settings and report,
// nothing else. Constant-time compare; unset = refused.
bool IsBot(HttpContext c)
{
    string given = c.Request.Headers["X-Bot-Token"].FirstOrDefault() ?? "";
    return botToken.Length > 0 && System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
        Encoding.UTF8.GetBytes(given), Encoding.UTF8.GetBytes(botToken));
}
api.MapGet("/bot/settings", (HttpContext c) =>
{
    if (!IsBot(c)) return Problem(403, "bot token required");
    var (settings, rev) = bot.Current();
    return Results.Json(new { rev, settings });
}).RequireRateLimiting("bot");
api.MapPost("/bot/report", async (HttpContext c) =>
{
    if (!IsBot(c)) return Problem(403, "bot token required");
    string error = bot.SaveReport(await Body(c.Request));
    return error == null ? Results.Ok() : Problem(400, error);
}).RequireRateLimiting("bot");

static string Str(JsonObject o, string key) => o[key] is JsonValue v && v.TryGetValue(out string s) ? s : "";

store.Perf.Log = app.Logger;

// --- the author ----------------------------------------------------------------

// Who is asking: "owner" (the env token) or a named admin. Every change
// (not a read) is logged with its answer's status.
var admin = api.MapGroup("/admin").AddEndpointFilter(async (ctx, next) =>
{
    var http = ctx.HttpContext;
    // Admin answers hold tokens (a new admin's), the runners' spots' webhook
    // URL and the runner list: never kept by a browser or a proxy (security
    // audit, 2026-10-11).
    http.Response.Headers.CacheControl = "no-store";
    string given = http.Request.Headers["X-Admin-Token"].FirstOrDefault() ?? "";
    bool owner = adminToken.Length > 0 && System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
        Encoding.UTF8.GetBytes(given), Encoding.UTF8.GetBytes(adminToken));
    string who = owner ? "owner" : store.AdminOf(given);
    if (who == null) return Problem(403, "admin token required");
    http.Items["admin"] = who;
    http.Items["owner"] = owner;

    object result = await next(ctx);
    if (!HttpMethods.IsGet(http.Request.Method))
        store.LogAdmin(who, http.Request.Method + " " + LogPath(http.Request.Path.Value) + Uri.UnescapeDataString(http.Request.QueryString.Value ?? ""),
                       result is IStatusCodeHttpResult s ? s.StatusCode ?? 200 : 200);
    return result;
}).RequireRateLimiting("admin");

// A live session's code is a half-secret: the log keeps the action, not the code.
static string LogPath(string path) =>
    System.Text.RegularExpressions.Regex.Replace(path ?? "", @"^(/api/admin/live/)[^/]+", "$1*");

static bool IsOwner(HttpContext c) => c.Items["owner"] is true;

// The admin page (/admin) asks this first: is the token right, and whose?
admin.MapGet("/check", (HttpContext c) => Results.Json(new { ok = true, name = c.Items["admin"], owner = IsOwner(c) }));
admin.MapGet("/submissions", () => Results.Json(store.Submissions()));
admin.MapGet("/submissions/{id:long}", (long id) =>
    store.SubmissionText(id) is { } t ? Results.File(Encoding.UTF8.GetBytes(t), "text/plain; charset=utf-8", "submission-" + id + ".foseg") : Problem(404, "no such submission"));
admin.MapPost("/submissions/{id:long}/{status}", (long id, string status) =>
    status is "open" or "approved" or "rejected" && store.SetSubmissionStatus(id, status) ? Results.Ok() : Problem(400, "open / approved / rejected"));
admin.MapGet("/flagged", () =>
{
    using var c = store.Open();
    using var cmd = c.CreateCommand();
    cmd.CommandText = @"SELECT id, segment_id, runner_id, runner_name, duration, hidden, route, uploaded,
                               held, COALESCE((SELECT name FROM routes x WHERE x.segment_id = runs.segment_id AND x.route = runs.route), '')
                        FROM runs WHERE flagged = 1 ORDER BY id DESC LIMIT 200";
    var list = new List<object>();
    using var r = cmd.ExecuteReader();
    while (r.Read())
        list.Add(new
        {
            id = r.GetInt64(0), segment = r.GetString(1), runner = r.GetString(2), name = r.GetString(3), duration = r.GetDouble(4),
            hidden = r.GetInt64(5) == 1, route = r.GetString(6), uploaded = r.GetString(7), held = r.GetInt64(8) == 1, spot = r.GetString(9),
        });
    return Results.Json(list);
});
admin.MapGet("/runners", () => Results.Json(store.Runners()));
// Runner performance sampling (T-0953): hitches by cause / place, loads, fps and p99 by area / CPU, across runners. Read-only.
admin.MapGet("/perf", (string plugin) => Results.Json(store.Perf.Aggregate(plugin)));
// Every spot, the new-game categories' too (/api/spots leaves those out).
admin.MapGet("/spots", () => Results.Json(runs.Spots(newGame: true)));
admin.MapDelete("/spots/{id}", (string id) =>
{
    var (n, error) = store.DeleteSpot(id);
    return error == "no such spot" ? Problem(404, error) : error != null ? Problem(400, error) : Results.Json(new { runs = n });
});
admin.MapGet("/log", () => Results.Json(store.AdminLog()));

// The knowledge bot's settings: the owner only (a named admin's token must
// not steer the bot).
admin.MapGet("/bot", (HttpContext c) =>
{
    if (!IsOwner(c)) return Problem(403, "only the owner changes the bot's settings");
    var (settings, rev) = bot.Current();
    return Results.Json(new { settings, rev, report = bot.Report(), botToken = botToken.Length > 0 });
});
admin.MapPut("/bot", async (HttpContext c) =>
{
    if (!IsOwner(c)) return Problem(403, "only the owner changes the bot's settings");
    var (rev, error) = bot.Save(await Body(c.Request));
    return error == null ? Results.Json(new { rev }) : Problem(400, error);
});

// Discord PB posts (T-0232, T-0294): the owner only - the answer holds the
// webhook URLs set here, secrets. `official` says whether
// FOREST_DISCORD_WEBHOOK is set (never its URL): the fallback for an empty one.
admin.MapGet("/pbposts", (HttpContext c) =>
{
    if (!IsOwner(c)) return Problem(403, "only the owner changes the PB posts");
    return Results.Json(new { settings = PbSettings.ToJson(pbPosts.Settings.Current), rev = pbPosts.Settings.Rev, official = webhook.On });
});
admin.MapPut("/pbposts", async (HttpContext c) =>
{
    if (!IsOwner(c)) return Problem(403, "only the owner changes the PB posts");
    var (rev, error) = pbPosts.Settings.Save(await Body(c.Request));
    return error == null ? Results.Json(new { rev }) : Problem(400, error);
});

// Problem reports (T-0549): the owner only. The answer says whether the
// webhook is set and its last 4 characters, never the URL.
admin.MapGet("/problems", (HttpContext c) =>
{
    if (!IsOwner(c)) return Problem(403, "only the owner changes the problem reports");
    return Results.Json(new { status = problems.Status(), installs = problems.Installs(), perInstall = ProblemReports.PerInstallPerHour, global = ProblemReports.GlobalPerHour });
});
admin.MapPut("/problems", async (HttpContext c) =>
{
    if (!IsOwner(c)) return Problem(403, "only the owner changes the problem reports");
    string error = problems.Save(await Body(c.Request));
    return error == null ? Results.Json(problems.Status()) : Problem(400, error);
});

// Admins: the owner only.
admin.MapGet("/admins", (HttpContext c) => IsOwner(c) ? Results.Json(store.Admins()) : Problem(403, "only the owner manages admins"));
admin.MapPost("/admins", async (HttpContext c) =>
{
    if (!IsOwner(c)) return Problem(403, "only the owner manages admins");
    string name = ForestOverlay.Data.AttemptFormat.Clean((await Body(c.Request)).Trim());
    if (name.Length == 0 || name.Length > 40) return Problem(400, "a name, 1-40 characters");
    var (id, token) = store.AddAdmin(name);
    return Results.Json(new { id, name, token });
});
admin.MapDelete("/admins/{id:long}", (HttpContext c, long id) =>
    !IsOwner(c) ? Problem(403, "only the owner manages admins") : store.RevokeAdmin(id) ? Results.Ok() : Problem(404, "no such admin"));
// Aerial tiles: a zip of <layer>/<level>/<x>_<y>.jpg (+ aerial.json),
// extracted over what is there; ?clear=1 empties the folder first (the
// first of several chunks - Cloudflare caps a request at 100 MB). The 3D
// world likewise (UploadPath.IsWorld).
admin.MapPost("/aerial", (Delegate)((HttpContext c) => Upload(c, aerialDir, UploadPath.IsTile)));   // Delegate: not a RequestDelegate, the IResult counts
admin.MapPost("/world", (Delegate)((HttpContext c) => Upload(c, worldDir, UploadPath.IsWorld, true)));
// gzip: each .bin / .json also written Brotli'd and gzipped beside it (Precompressed).
async Task<IResult> Upload(HttpContext c, string dir, Func<string, bool> allowed, bool gzip = false)
{
    if (!IsOwner(c)) return Problem(403, "only the owner uploads map files");
    var size = c.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>();
    if (size != null && !size.IsReadOnly) size.MaxRequestBodySize = 100L * 1024 * 1024;
    using var buffer = new MemoryStream();
    await c.Request.Body.CopyToAsync(buffer);
    int files = 0;
    try
    {
        using var zip = new System.IO.Compression.ZipArchive(buffer, System.IO.Compression.ZipArchiveMode.Read);
        // Every name is checked before anything is cleared or written: a
        // refused upload leaves the map as it was (security audit,
        // 2026-10-11: ?clear=1 emptied the folder first, a bad name half-way
        // left the files before it).
        var entries = zip.Entries.Where(e => !e.FullName.EndsWith("/")).ToList();
        if (entries.FirstOrDefault(e => !allowed(e.FullName)) is { } bad) return Problem(400, "not a map file: " + bad.FullName);
        if (c.Request.Query["clear"] == "1")
            foreach (string d in Directory.GetFileSystemEntries(dir))
                if (Directory.Exists(d)) Directory.Delete(d, true); else File.Delete(d);
        foreach (var entry in entries)
        {
            string to = Path.Combine(dir, entry.FullName.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            using (var from = entry.Open())
            using (var file = File.Create(to))
                await from.CopyToAsync(file);
            if (gzip && Precompressed.Compressible(to)) Precompressed.Write(to);
            files++;
        }
    }
    catch (InvalidDataException) { return Problem(400, "not a zip"); }
    return Results.Json(new { files });
}
admin.MapPost("/runs/{id:long}/unflag", (long id) =>
    store.Update("UPDATE runs SET flagged = 0 WHERE id = $id", ("$id", id)) == 1 ? Results.Ok() : Problem(404, "no such run"));
admin.MapPost("/runs/{id:long}/hide", (long id) => store.HideRun(id, true) ? Results.Ok() : Problem(404, "no such run"));
admin.MapPost("/runs/{id:long}/show", (long id) => store.HideRun(id, false) ? Results.Ok() : Problem(404, "no such run"));
admin.MapDelete("/runs/{id:long}", (long id) => store.DeleteRun(id) ? Results.Ok() : Problem(404, "no such run"));
// Attempts and their logs are never edited; deleting one is the owner's
// alone (docs/run-mode.md: reports public, never editable).
admin.MapDelete("/attempts/{id}", (HttpContext c, string id) =>
    !IsOwner(c) ? Problem(403, "only the owner deletes attempts")
    : attempts.Delete(id) ? Results.Ok() : Problem(404, "no such attempt"));
// An amber attempt approved by hand for the official boards (T-0456:
// they list green only otherwise); DELETE takes the approval back.
// The admin page's list of them (T-0484): amber attempts to approve and the approved ones.
admin.MapGet("/attempts/approvals", () => Results.Json(attempts.ForApproval()));
admin.MapPost("/attempts/{id}/approve", (HttpContext c, string id) =>
    attempts.Approve(id, c.Items["admin"] as string ?? "admin") is var (ok, status, error) && ok ? Results.Ok() : Problem(status, error));
admin.MapDelete("/attempts/{id}/approve", (string id) =>
    attempts.Approve(id, null) is var (ok, status, error) && ok ? Results.Ok() : Problem(status, error));

// Mods the moderators allow (phase 3): every mod / patcher / code / patch
// owner a report named, and the allowed ones. ?kind=mod&text=<exact entry>.
admin.MapGet("/allowed", () => Results.Json(attempts.AllowList()));
admin.MapPost("/allowed", (HttpContext c, string kind, string text) =>
    attempts.Allow(kind, text, c.Items["admin"] as string) ? Results.Ok() : Problem(400, "kind is mod, patcher, code or patches; text the exact entry"));
admin.MapDelete("/allowed", (string kind, string text) =>
    attempts.Disallow(kind, text) ? Results.Ok() : Problem(404, "not on the list"));
// Categories: any admin (author, 2026-10-02: one role at this size).
admin.MapGet("/categories", () => Results.Json(new { list = categories.AdminList(), lastSync = categories.LastSync(),
    features = RunCategory.Features.Select(f => new { key = f.Key, label = f.Label, toggle = f.Toggle, def = f.Default }),
    moves = RunCategory.Moves.Select(m => new { key = m.Key, rule = m.Rule, detects = m.Detects, stems = m.Stems }),
    ends = Categories.Ends.Select(e => new { @event = e.Event, words = e.Words }),
    spawns = PlaneSites.ByName().Select(i => new { marker = PlaneSites.All[i].Marker, name = PlaneSites.All[i].Name }) }));
admin.MapPut("/categories/{id}", async (HttpContext c, string id, int? from) =>
{
    var (saved, error) = categories.Save(id, await Body(c.Request), c.Items["admin"] as string ?? "?", from);
    return error != null ? Problem(400, error) : Results.Json(new { id = saved.Id, version = saved.Version });
});
// T-0250: refused (409) while any attempt names the category.
admin.MapDelete("/categories/{id}", (string id) =>
{
    var (error, notFound) = categories.Delete(id);
    return error == null ? Results.Ok() : Problem(notFound ? 404 : 409, error);
});
admin.MapPost("/categories/{id}/accept",(HttpContext c, string id) =>
    categories.AcceptSource(id, c.Items["admin"] as string ?? "?") is { } s ? Results.Json(new { id = s.Id, version = s.Version }) : Problem(404, "no change from speedrun.com waiting"));
admin.MapPost("/categories/{id}/dismiss", (string id) =>
    categories.DismissSource(id) ? Results.Ok() : Problem(404, "no change from speedrun.com waiting"));
admin.MapPost("/categories/sync", async () =>
{
    try
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        return Results.Json(new { done = await categories.Sync(http) });
    }
    catch (Exception ex) { return Problem(502, "speedrun.com did not answer: " + ex.Message); }
});
admin.MapPost("/runners/{id}/reset-token", (string id) => store.ResetToken(id) ? Results.Ok() : Problem(404, "no such runner"));
// A runner who lost their token and registered again (T-1059): {id} joins {to}, for good.
admin.MapPost("/runners/{id}/merge/{to}", (string id, string to) =>
{
    var (status, message) = store.Merge(id, to);
    return status == 200 ? Results.Json(new { message }) : Problem(status, message);
});
admin.MapPost("/runners/{id}/ban", (string id) => store.Ban(id, true) ? Results.Ok() : Problem(404, "no such runner"));
admin.MapPost("/runners/{id}/unban", (string id) => store.Ban(id, false) ? Results.Ok() : Problem(404, "no such runner"));

// Pages are paths the script routes (/spot/<id>, /practice, /admin), each
// mapped here by name; any other path is the NOT FOUND page as a 404 (NoPage),
// except under /api, which answers 404 as JSON. HEAD is mapped with GET: a
// link checker asks that way, and the fallback would call every page missing.
RouteHandlerBuilder MapPage(string path, Delegate page) => app.MapMethods(path, new[] { "GET", "HEAD" }, page);
IResult Page(HttpContext c)
{
    c.Response.Headers.CacheControl = "no-cache";
    return Results.Content(indexHtml, "text/html; charset=utf-8");
}
// An address with nothing at it: the same page, whose script says NOT FOUND, as a 404 (a search
// engine or a link checker reads only the status).
IResult NoPage(HttpContext c)
{
    c.Response.Headers.CacheControl = "no-cache";
    return Results.Content(indexHtml, "text/html; charset=utf-8", statusCode: 404);
}
// A spot's page carries its name and best time as OpenGraph tags, so a link
// pasted in Discord shows a preview (author, QA 2026-09-27). The script
// still builds the page itself.
IResult SpotPage(HttpContext c, string rest)
{
    c.Response.Headers.CacheControl = "no-cache";
    string id = (rest ?? "").Split('/')[0];
    JsonObject s = id.Length > 0 && id.Length <= 80 ? runs.Spot(id) : null;
    if (s == null) return NoPage(c);
    var (title, description) = Pages.SpotSummary(s);
    string url = siteUrl + "/spot/" + Uri.EscapeDataString(id);
    return Results.Content(Pages.WithMeta(indexHtml, title, description, url), "text/html; charset=utf-8");
}
// An attempt's page (run mode, phase 3): its verdict in the link preview.
IResult AttemptPage(HttpContext c, string id)
{
    c.Response.Headers.CacheControl = "no-cache";
    if (!ForestOverlay.Data.AttemptChain.IsAttemptId(id)) return NoPage(c);
    // A private one (T-0650): the plain page, no preview - its script asks with the admin's token if there is one.
    // A missing one answers the same 200: a 404 for it alone would tell which private runs exist.
    var a = attempts.MaySee(id, null, false) ? attempts.View(id) : null;
    if (a == null) return Results.Content(indexHtml, "text/html; charset=utf-8");
    var j = System.Text.Json.JsonSerializer.SerializeToNode(a)!.AsObject();
    var (title, description) = Pages.AttemptSummary(j);
    string url = siteUrl + "/attempt/" + id;
    return Results.Content(Pages.WithMeta(indexHtml, title, description, url), "text/html; charset=utf-8");
}
MapPage("/", Page);
MapPage("/spot/{**rest}", SpotPage).RequireRateLimiting("read");
MapPage("/admin/{**rest}", Page);
MapPage("/attempt/{id}", AttemptPage).RequireRateLimiting("read");
MapPage("/practice", Page);
MapPage("/install", Page);
MapPage("/signin", Page);
MapPage("/about", () => Results.Redirect("/install", permanent: true));   // INSTALL's old name (T-1283)
// A published category's full board (category.js; the Runs tab's website link).
MapPage("/category/{id}", (HttpContext c, string id) =>
{
    c.Response.Headers.CacheControl = "no-cache";
    var cat = categories.Published().FirstOrDefault(x => x.Id == id);
    if (cat == null) return NoPage(c);
    return Results.Content(Pages.WithMeta(indexHtml, cat.Name + " · Forest Overlay",
        "The " + cat.Name + " board: every verified run, fastest first.", siteUrl + "/category/" + id), "text/html; charset=utf-8");
}).RequireRateLimiting("read");
// Two YouTube runs side by side (compare.js): the whole comparison is in
// the query, nothing stored - the link preview says what the page is.
MapPage("/compare", (HttpContext c) =>
{
    c.Response.Headers.CacheControl = "no-cache";
    string url = siteUrl + "/compare";
    return Results.Content(Pages.WithMeta(indexHtml, "Compare runs · Forest Overlay",
        "Two YouTube runs side by side, frame-timed: each run's start, end and splits, played together.", url), "text/html; charset=utf-8");
});
// --- live sessions (LiveSessions, T-0488; docs/bridge.md *Live sessions*) -------
// The game's side holds the session's secret (Bearer), never a runner token:
// a runner whose upload registration is broken can still ask for help. The
// author's side is the admin group. Nothing here is written to disk.

api.MapPost("/live/open", (HttpContext c) =>
    live.Open(ClientIp(c)) is { } o ? Results.Json(new { code = o.Code, secret = o.Secret, idle = o.IdleSeconds })
                                    : Problem(503, "too many live sessions open")).RequireRateLimiting("liveopen");

static IResult LiveAnswer(LiveSessions.Access a) => a switch
{
    LiveSessions.Access.Ok => Results.NoContent(),
    LiveSessions.Access.Closed => Problem(410, "live session closed"),
    _ => Problem(403, "unknown live session"),
};

api.MapGet("/live/in", (HttpRequest r) =>
{
    var a = live.TakeInput(Bearer(r), out string lines);
    if (a != LiveSessions.Access.Ok) return LiveAnswer(a);
    r.HttpContext.Response.Headers.CacheControl = "no-store";
    return Results.Text(lines, "text/plain; charset=utf-8");
}).RequireRateLimiting("live");

api.MapPost("/live/out", async (HttpRequest r) =>
    LiveAnswer(live.AddOutput(Bearer(r), await Body(r, LiveSessions.MaxOutPost)))).RequireRateLimiting("live");

api.MapPost("/live/file", async (HttpRequest r, string name) =>
{
    if (!LiveSessions.ValidName(name)) return Problem(400, "bad picture name");
    if (r.ContentLength > LiveSessions.MaxFile) return Problem(413, "picture too large");
    using var buffer = new MemoryStream();
    await r.Body.CopyToAsync(buffer);
    if (buffer.Length > LiveSessions.MaxFile) return Problem(413, "picture too large");
    byte[] png = buffer.ToArray();
    if (!LiveSessions.IsPng(png)) return Problem(400, "not a PNG");
    return LiveAnswer(live.AddFile(Bearer(r), name, png));
}).RequireRateLimiting("live");

api.MapPost("/live/close", (HttpRequest r) => LiveAnswer(live.CloseByRunner(Bearer(r)))).RequireRateLimiting("live");

// The runner consented to the owner ("Let deter see my game"), not to any admin.
var liveAdmin = admin.MapGroup("/live");
liveAdmin.AddEndpointFilter(async (ctx, next) =>
    IsOwner(ctx.HttpContext) ? await next(ctx) : Problem(403, "only the owner uses live sessions"));

liveAdmin.MapGet("", () => Results.Json(live.List()));
liveAdmin.MapPost("/{code}/send", async (HttpRequest r, string code) =>
    live.Send(code, await Body(r, LiveSessions.MaxPending)) switch
    {
        LiveSessions.SendResult.Ok => Results.NoContent(),
        LiveSessions.SendResult.Closed => Problem(410, "live session closed"),
        LiveSessions.SendResult.TooMuch => Problem(413, "too many lines waiting - the game has not taken them"),
        _ => Problem(404, "no such live session"),
    });
// `wait` (seconds, at most 15): a long poll - answered as soon as there is
// output past `after` (or the session ends), so the author's side makes one
// call per reply, not several a second against the admin limit.
liveAdmin.MapGet("/{code}/out", async (HttpContext c, string code, long? after, int? wait) =>
{
    long from = after ?? 0;
    var until = DateTime.UtcNow.AddSeconds(Math.Clamp(wait ?? 0, 0, 15));
    while (DateTime.UtcNow < until && !live.HasNews(code, from) && !c.RequestAborted.IsCancellationRequested)
        await Task.Delay(150, c.RequestAborted).ContinueWith(_ => { });
    var o = live.ReadOutput(code, from);
    if (o == null) return Problem(404, "no such live session");
    c.Response.Headers["X-Live-Offset"] = o.Offset.ToString(System.Globalization.CultureInfo.InvariantCulture);
    c.Response.Headers["X-Live-State"] = o.Open ? "open" : "closed";
    if (o.Trimmed) c.Response.Headers["X-Live-Trimmed"] = "1";
    return Results.Text(o.Text, "text/plain; charset=utf-8");
});
liveAdmin.MapGet("/{code}/file/{name}", (string code, string name) =>
    LiveSessions.ValidName(name) && live.File(code, name) is { } png ? Results.File(png, "image/png") : Problem(404, "no such picture"));
liveAdmin.MapPost("/{code}/close", (string code) =>
    live.CloseByAdmin(code) ? Results.NoContent() : Problem(404, "no such live session"));

api.MapFallback(() => Problem(404, "no such endpoint"));
app.MapFallback(NoPage);

app.Run();

public sealed class KeyRequest
{
    public string key { get; set; }
}

public sealed class SignInRequest
{
    public string code { get; set; }
}

public sealed class RegisterRequest
{
    public string runner { get; set; }
    public string name { get; set; }
}

public static class Pages
{
    /// A spot's title and one-line summary for link previews.
    public static (string title, string description) SpotSummary(JsonObject s)
    {
        string name = (string)s["name"] ?? "A spot";
        string by = (string)s["by"] ?? "";
        string category = (string)s["category"] ?? "";
        JsonNode route = s["routes"] is JsonArray r && r.Count > 0 ? r[0] : null;
        int runs = route?["runs"]?.GetValue<int>() ?? 0;
        JsonArray board = route?["board"] as JsonArray;
        var sb = new StringBuilder();
        // The plugin's default category says nothing about the spot.
        bool plain = category.Length == 0 || category.EndsWith("spots", StringComparison.OrdinalIgnoreCase) || category == "Segments";
        sb.Append(plain ? "A spot" : category + " spot");
        if (by.Length > 0) sb.Append(" by ").Append(by);
        sb.Append(" in The Forest. ");
        if (runs > 0 && board != null && board.Count > 0)
        {
            JsonNode best = board[0];
            sb.Append(runs).Append(runs == 1 ? " run" : " runs").Append(" by ").Append(board.Count).Append(board.Count == 1 ? " runner" : " runners");
            double d = best["duration"]?.GetValue<double>() ?? 0;
            sb.Append(", best ").Append(Time(d)).Append(" by ").Append((string)best["name"] ?? "a runner").Append(". ");
        }
        else sb.Append("No runs yet. ");
        sb.Append("Lines, ghosts and splits from ForestOverlay.");
        return (name + " - Forest Overlay", sb.ToString());
    }

    /// An attempt's title and verdict for link previews.
    public static (string title, string description) AttemptSummary(JsonObject a)
    {
        string category = (string)a["rules"]?["name"] ?? (string)a["category"] ?? "";
        string name = (string)a["runnerName"] ?? "";
        string verdict = (string)a["verdict"] ?? "";
        string title = (category.Length > 0 ? category + " attempt" : "Run attempt") + (name.Length > 0 ? " by " + name : "");
        string said = verdict switch
        {
            "green" => "Checked: the recording matches what the site saw during the run, and nothing else ran.",
            "amber" => "Partly checked: some of it can be checked by the video's codes only.",
            "red" => "Problems found: see the report.",
            _ => "Still running, or its log has not reached the site yet.",
        };
        if (a["finalTimerMs"] is JsonValue tv && tv.TryGetValue(out long timer) && timer > 0) said = Time(timer / 1000.0) + ". " + said;
        return (title + " - Forest Overlay", said + " ForestOverlay run mode.");
    }

    private static string Time(double seconds)
    {
        // Whole milliseconds first: 64.064 s is a hair under in binary, and the format cuts. A made-up log's timer can be past what a TimeSpan holds.
        var t = TimeSpan.FromMilliseconds(Math.Round(Math.Min(seconds, 1e9) * 1000.0));
        return t.TotalHours >= 1 ? ((int)t.TotalHours) + ":" + t.ToString(@"mm\:ss\.fff") : ((int)t.TotalMinutes) + ":" + t.ToString(@"ss\.fff");
    }

    /// The page with its title, description and OpenGraph / Twitter tags
    /// for this page (HTML-encoded).
    public static string WithMeta(string html, string title, string description, string url)
    {
        string t = System.Net.WebUtility.HtmlEncode(title), d = System.Net.WebUtility.HtmlEncode(description), u = System.Net.WebUtility.HtmlEncode(url);
        // Evaluators, not replacement strings: in a replacement string `$_`,
        // `$`` or `$'` in a runner's spot or name (HtmlEncode keeps `$`) would
        // paste the page's own HTML into the attribute (security audit,
        // 2026-10-04).
        html = System.Text.RegularExpressions.Regex.Replace(html, "<title>[^<]*</title>", _ => "<title>" + t + "</title>");
        html = System.Text.RegularExpressions.Regex.Replace(html, "<meta name=\"description\" content=\"[^\"]*\">", _ =>
            "<meta name=\"description\" content=\"" + d + "\">\n  " +
            "<meta property=\"og:type\" content=\"website\">\n  " +
            "<meta property=\"og:site_name\" content=\"Forest Overlay\">\n  " +
            "<meta property=\"og:title\" content=\"" + t + "\">\n  " +
            "<meta property=\"og:description\" content=\"" + d + "\">\n  " +
            "<meta property=\"og:url\" content=\"" + u + "\">\n  " +
            "<meta name=\"twitter:card\" content=\"summary\">");
        return html;
    }

    /// A page script asked for under another build's hash: a tab open since before a
    /// deploy loads its 3D view late. Never kept for a year under that address, or a
    /// roll back, which links it again, would get this build's file from the caches.
    public static bool AnotherBuilds(HttpRequest r, string indexHtml) =>
        r.Path.Value is { } p && p.LastIndexOf('/') == 0 && (p.EndsWith(".js") || p.EndsWith(".css")) && !indexHtml.Contains("\"" + p + "?v=" + r.Query["v"] + "\"");

    /// index.html with every local script / stylesheet link stamped with a
    /// hash of that file.
    public static string Index(string webRoot)
    {
        string html = File.ReadAllText(Path.Combine(webRoot, "index.html"));
        return System.Text.RegularExpressions.Regex.Replace(html, @"(src|href)=""/([a-z0-9_.-]+\.(?:js|css))""", m =>
        {
            string path = Path.Combine(webRoot, m.Groups[2].Value);
            if (!File.Exists(path)) return m.Value;
            byte[] hash = System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path));
            return m.Groups[1].Value + "=\"/" + m.Groups[2].Value + "?v=" + Convert.ToHexString(hash, 0, 5).ToLowerInvariant() + "\"";
        });
    }
}

public static class RunnerIds
{
    /// `r-` + 16 lowercase hex digits (Game/RunnerIdentity writes them so).
    /// Upper case was taken too: `r-00AB..` was a second runner beside
    /// `r-00ab..`, the same id to anyone reading it (security audit,
    /// 2026-10-11), as attempt ids already refuse.
    public static bool Valid(string id)
    {
        if (id == null || id.Length != 18 || !id.StartsWith("r-", StringComparison.Ordinal)) return false;
        for (int i = 2; i < id.Length; i++)
            if (!Uri.IsHexDigit(id[i]) || char.IsUpper(id[i])) return false;
        return true;
    }
}

public partial class Program { }
