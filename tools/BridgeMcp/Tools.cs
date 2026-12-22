using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace ForestOverlay.BridgeMcp
{
    // ------------------------------------------------------------------
    // The tools. Most are one bridge command with typed arguments; `run`
    // takes raw lines and reaches everything the bridge can do. The rest
    // work beside the bridge: screenshots as images, the logs, the IL
    // scanner, and closing / launching / updating the game.
    // ------------------------------------------------------------------
    internal sealed class Tools
    {
        /// The plugin's GameObject: stable across launches, unlike its #handle.
        private const string Plugin = "BepInEx_Manager";
        private const string Host = "OverlayPlugin._host";

        private readonly ForestPaths _paths;
        private readonly BridgeClient _local;
        private readonly HttpClient _http;
        /// Set while live_connect drives a runner's game (T-0491); null = the local files.
        private RemoteBridge _remote;
        public readonly List<Tool> All = new List<Tool>();

        public Tools(ForestPaths paths, BridgeClient bridge, HttpClient http = null)
        {
            _paths = paths;
            _local = bridge;
            _http = http ?? new HttpClient(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(5) })
            {
                Timeout = System.Threading.Timeout.InfiniteTimeSpan,
            };
            Register();
        }

        /// Where every bridge command goes: the runner's game while live, else the local files.
        private IBridgeTransport Bridge { get { return (IBridgeTransport)_remote ?? _local; } }
        private bool Remote { get { return _remote != null; } }

        private string RemoteRefusal(string what)
        {
            return what + " is not available in a remote session (live " + _remote.Code + ": the game runs on the " +
                   "runner's PC) - live_disconnect first to work on the local game.";
        }

        public const string Instructions =
            "Drives The Forest (running, with ForestOverlay's Developer -> Test bridge on) through the live test bridge: " +
            "each tool writes bridge commands to in.txt and returns the game's replies from out.txt. " +
            "Targets: #<handle> (printed by every listing; valid for this launch only), player, camera, static:<Type>, " +
            "or a GameObject name or path (BepInEx_Manager is the plugin: BepInEx_Manager OverlayPlugin._host...). " +
            "Paths: Component.field.sub[2].x - on a GameObject the first step is a component (GameObject = itself, Comp[1] = the second). " +
            "Values: numbers, true/false, enum names, x,y,z vectors (no spaces), null, #handle. " +
            "set / call / destroy / teleport / screenshot mark the session as practice (expected). " +
            "`run` sends raw bridge lines in order (one a frame; capture / restore / restart / wait hold the queue) - " +
            "use it for scripts and for anything without a typed tool (its `help` lists every command). " +
            "Instructions for the player go on the game screen with `notice` (6-8 s each), not in chat. " +
            "The bridge is in the plugin's Dev build only (T-0472: scripts/deploy.ps1 deploys it; a release has none). " +
            "`status` says why the bridge is not answering; `game` closes / launches / restarts the game, `update_game` installs a release. " +
            "`live_connect <code>` drives a consenting runner's game through forest.deter.cloud instead (the same tools; " +
            "`game` / `update_game` refuse, `log` asks the game) until `live_disconnect`; `live_status` says which.";

        // ------------------------------------------------------------------
        // Registration

        private void Register()
        {
            Add("status",
                "Game and bridge state: is TheForest.exe running, the bridge setting, the plugin version, the scene, " +
                "the player's position / cave state / action FSM state, practice flag, savestate idle, current spot. " +
                "Works with the game closed (says so). Start here when a call fails.",
                Schema(), Status);

            Add("run",
                "Runs raw bridge command lines in order and returns the transcript (each command, its output, ok / error). " +
                "For scripts (notice + wait + action sequences) and commands without a typed tool (`help` lists them all: " +
                "find, type, roots, types, members, inspect, fields, get, set, call, destroy, savestates, capture, restore, " +
                "spots, go, restart, tp, mark, anim, shot, dump, wait, waitidle, echo, status, player). " +
                "Quote an argument with spaces in double quotes. The timeout defaults to 30 s plus every wait plus 150 s " +
                "per capture / restore / restart / waitidle.",
                Schema(
                    P("commands", "string[]", "Command lines, e.g. [\"find _male 40\", \"wait 2\", \"get player Transform.position\"]."),
                    P("file", "string", "A file of command lines (one per line, # comments) to run before `commands`."),
                    P("timeout_s", "number", "Seconds to wait for every reply (default: estimated from the commands).")),
                Run);

            Add("find",
                "Lists GameObjects by name part (or `*`), or by component type, nearest to the player first, " +
                "each with its #handle, path, position and distance.",
                Schema(
                    P("name", "string", "Name part, case-insensitive, or * for all. Give this or `type`."),
                    P("type", "string", "A component type (short or full name) instead of a name."),
                    P("radius", "number", "Only within this many metres of the player."),
                    P("include_inactive", "boolean", "Inactive objects too (slower)."),
                    P("max", "integer", "At most this many (default 100).")),
                Find);

            Add("roots", "Scene root GameObjects per loaded scene, with handles.",
                Schema(P("filter", "string", "Name part."), P("max", "integer", "Per scene (default 60).")),
                a => Opt("roots", a.Str("filter"), MaxArg(a)));

            Add("types", "Loaded types whose name contains the text (every assembly, the game's included).",
                Schema(P("text", "string", "Part of the type name.", true), P("max", "integer", "Default 50.")),
                a => Opt("types", a.Need("text"), MaxArg(a)));

            Add("members", "A type's fields, properties and methods from the live runtime (static ones marked).",
                Schema(P("type", "string", "Type name, short or full.", true), P("filter", "string", "Member name part.")),
                a => Opt("members", a.Need("type"), a.Str("filter")));

            Add("inspect",
                "An object's summary: path, active state, layer, scene, transform and its components (depth > 1: " +
                "each component's fields too). On a static: target, its static fields.",
                Schema(P("target", "string", "Target (see the server instructions).", true),
                       P("depth", "integer", "1 = components only (default).")),
                a => Opt("inspect", a.Need("target"), IntArg(a, "depth")));

            Add("fields", "Every field and property value of a target, or of the object at a path under it.",
                Schema(P("target", "string", "Target.", true), P("path", "string", "Path under the target, e.g. PlayerStats.")),
                a => Opt("fields", a.Need("target"), a.Str("path")));

            Add("get",
                "Reads one or more values: each path under the target, e.g. target `static:TheForest.Utils.LocalPlayer`, " +
                "paths [\"ScriptSetup.pmControl.ActiveStateName\", \"Stats.Health\"].",
                Schema(P("target", "string", "Target.", true),
                       P("paths", "string[]", "Paths to read (one or many).", true)),
                Get);

            Add("set", "Writes a field or property (marks practice). Vectors as x,y,z; enums by name.",
                Schema(P("target", "string", "Target.", true), P("path", "string", "Member path.", true),
                       P("value", "string", "The new value.", true)),
                a => One(BridgeText.Command("set", a.Need("target"), a.Need("path"), a.Need("value"))));

            Add("call",
                "Calls a method (marks practice); an IEnumerator method is started as a coroutine. " +
                "Overloads are chosen by argument count. Returns the return value.",
                Schema(P("target", "string", "Target.", true),
                       P("method", "string", "Path ending in the method, e.g. Inventory.Equip.", true),
                       P("args", "string[]", "Arguments as strings (numbers, true/false, enum names, x,y,z, #handle, text).")),
                a =>
                {
                    List<string> parts = new List<string> { a.Need("target"), a.Need("method") };
                    parts.AddRange(a.List("args"));
                    return One(BridgeText.Command("call", parts.ToArray()));
                });

            Add("destroy", "Destroys a GameObject or component (marks practice).",
                Schema(P("target", "string", "Target.", true)),
                a => One(BridgeText.Command("destroy", a.Need("target"))));

            Add("savestates", "Lists the savestate files (config/ForestOverlay/savestates).",
                Schema(), a => One("savestates"));

            Add("capture", "Captures a savestate under a name; waits until it is written.",
                Schema(P("name", "string", "Savestate name.", true)),
                a => One(BridgeText.Command("capture", a.Need("name")), 200));

            Add("restore",
                "Restores a savestate and waits until it is done: Quick load (in place, default) or Full load (load = true, " +
                "with a scene load).",
                Schema(P("name", "string", "Savestate name.", true),
                       P("load", "boolean", "Full load instead of Quick load.")),
                a => One(BridgeText.Command("restore", a.Need("name"), a.Bool("load") ? "load" : null), 200));

            Add("spots", "Lists the Practice spots / segments (id, name, spawn, timed, start state, current).",
                Schema(P("filter", "string", "Id or name part.")),
                a => Opt("spots", a.Str("filter")));

            Add("go", "Teleports to a Practice spot (Go: teleport only, no restore).",
                Schema(P("id", "string", "Spot id.", true)),
                a => One(BridgeText.Command("go", a.Need("id"))));

            Add("restart_spot",
                "Restarts a spot like F7 (restores its start state if it has one, then teleports) and waits until idle. " +
                "No id: the current spot.",
                Schema(P("id", "string", "Spot id (default: the current spot).")),
                a => One(BridgeText.Command("restart", a.Str("id")), 200));

            Add("teleport", "Teleports the player (cave state follows the destination; marks practice).",
                Schema(P("x", "number", "", true), P("y", "number", "", true), P("z", "number", "", true),
                       P("yaw", "number", "Facing, degrees (default: keep).")),
                a => One(BridgeText.Command("tp", F(a.Num("x")), F(a.Num("y")), F(a.Num("z")),
                                            a.Has("yaw") ? F(a.Num("yaw")) : null)));

            Add("mark",
                "Puts a magenta beacon, visible through walls, on a target or a position - to point the player at " +
                "something (never give compass directions). clear = remove all (max 16).",
                Schema(P("target", "string", "Target to mark."),
                       P("x", "number", ""), P("y", "number", ""), P("z", "number", ""),
                       P("clear", "boolean", "Remove every beacon.")),
                Mark);

            Add("anim",
                "The player's animator: snapshot (layers, states, clips, parameters), watch (log every change for N seconds " +
                "in the background - later calls run meanwhile, the samples appear in later replies) or reset.",
                Schema(P("mode", "string", "snapshot (default), watch or reset.", false, "snapshot", "watch", "reset"),
                       P("seconds", "number", "For watch.")),
                Anim);

            Add("screenshot",
                "Takes an in-game screenshot (with the overlay's UI) and returns it as an image. The PNG stays in the " +
                "bridge folder. A shot on the frame of an action shows that frame - use delay_s to see its outcome.",
                Schema(P("name", "string", "File name without .png (default mcp-<time>)."),
                       P("delay_s", "number", "Seconds to wait before the shot."),
                       P("max_width", "integer", "Scale down to this width (default 1280; 0 = full size)."),
                       P("region", "integer[]", "Crop first: [x, y, width, height] in screen pixels (top-left origin) - " +
                                                "for reading small text at full resolution."),
                       P("png", "boolean", "PNG instead of JPEG (sharper text, bigger).")),
                Screenshot);

            Add("notice",
                "Shows text on the game screen (upper middle) for the player - how to give instructions mid-test. " +
                "At least 6-8 s per notice; the player reacts about 1 s after it appears.",
                Schema(P("text", "string", "What to show.", true),
                       P("seconds", "number", "How long (default 8).")),
                Notice);

            Add("replies",
                "Live session: the runner's answers to the steps panel (`reply step ...` lines) since the last call. " +
                "Every other tool call also shows them first.",
                Schema(),
                a => async ct =>
                {
                    BridgeReply r = await Send(new string[0], ct);
                    string text = r.Text(false);
                    return ToolResult.Text(r.Replies.Length == 0 && r.Problem == null ? "no replies from the runner yet" : text,
                                           r.Problem != null);
                });

            Add("open_tab",
                "Opens the ForestOverlay window on a tab by name (Practice, Map, Runs, Deaths, Views, " +
                "Inventory, 100%, Settings, QA, Updates, Developer...), opens the type explorer (`explorer`), or closes the window " +
                "(`close`). Unknown names list the tabs. `scroll_tour` scrolls each of the tab's scroll views from top " +
                "to end with a screenshot per frame (UI review: forest-ux), then puts the scroll back; a view the " +
                "tab is not drawing now (another sub-view) is named and skipped.",
                Schema(P("tab", "string", "Tab title or module id, or close.", true),
                       P("screenshot", "boolean", "Return a screenshot of it too."),
                       P("scroll_tour", "boolean", "Screenshot every scrolled frame of every scroll view on the tab."),
                       P("step", "number", "Scroll step between tour frames in GUI pixels (default 250; frames overlap)."),
                       P("max_frames", "number", "Most frames per scroll view (default 12; the step grows to fit - a low cap can step past a whole view and skip rows)."),
                       P("max_width", "integer", "Tour screenshots scaled to this width (default 1280)."),
                       P("region", "integer[]", "Crop each tour screenshot: [x, y, width, height] in screen pixels.")),
                OpenTab);

            Add("wait",
                "Holds for some seconds while the game runs, or until the savestates are idle (until_idle) - " +
                "the same wait the bridge uses between scripted steps.",
                Schema(P("seconds", "number", "Seconds to wait."),
                       P("until_idle", "boolean", "Until no restore / load is running (seconds = timeout).")),
                Wait);

            Add("log",
                "Searches or tails the BepInEx log (LogOutput.log): the plugin's evidence lines (Bridge #n, Restart '<id>', " +
                "Game event:, Perf (30 s):, Death, errors). session 0 = the current (or last) game session, 1 = the one " +
                "before, 2 = ... (the plugin keeps the last 3).",
                Schema(P("pattern", "string", "Case-insensitive regex (plain text works). Omit to tail."),
                       P("session", "integer", "0 = current (default), 1 = previous, 2 = ..."),
                       P("context", "integer", "Lines around each match (default 0)."),
                       P("max", "integer", "At most this many matches, the newest (default 80)."),
                       P("tail", "integer", "Without a pattern: the last N lines (default 60)."),
                       P("line_chars", "integer", "Cut each line to this many chars (default 300, marked '... (+N chars)'); 0 = whole lines.")),
                Log);

            Add("ilscan",
                "Offline IL query over the game's Assembly-CSharp.dll (tools/ILScan): refs (methods referencing a member), " +
                "writes (methods storing a field / property), body (disassembly of Type::Method), type (members, static " +
                "marked), strings (methods with a string literal - SendMessage / Invoke / StartCoroutine by name).",
                Schema(P("mode", "string", "refs, writes, body, type or strings.", true, "refs", "writes", "body", "type", "strings"),
                       P("needle", "string", "Case-insensitive substring of the full member name, e.g. PlayerStats::Hit.", true),
                       P("max", "integer", "Default 60.")),
                IlScan);

            Add("game",
                "Closes, launches or restarts The Forest and waits until the bridge answers again (the title screen is " +
                "enough). Unsaved progress is lost - fine while testing (author). Launch goes through Steam by default.",
                Schema(P("action", "string", "close, launch or restart.", true, "close", "launch", "restart"),
                       P("via", "string", "steam (default) or exe (TheForest.exe directly; always so for a test copy and while another copy runs).", false, "steam", "exe")),
                Game);

            Add("update_game",
                "Installs a GitHub release the way a runner does: the plugin's own update check, Download " +
                "(staged as ForestOverlay.dll.pending), then a game restart so the patcher swaps it in; reports the " +
                "version running afterwards. Calls the GitHub API once (60 an hour per IP, shared with the game): " +
                "never loop it. A release is a Release build with no test bridge (T-0472): once it is in, the bridge " +
                "tools stop answering until the Dev build is deployed again (scripts/deploy.ps1, game closed). " +
                "channel newest (default: the tag just released, a pre-release) or stable (what runners get: the " +
                "release scripts/promote.py made latest, T-0475); the download is checked against the release's SHA-256.",
                Schema(P("restart", "boolean", "Restart the game once staged (default true)."),
                       P("channel", "string", "newest (default) or stable.", false, "newest", "stable"),
                       P("via", "string", "steam (default) or exe.", false, "steam", "exe")),
                UpdateGame);

            Add("live_connect",
                "Drives a runner's game through the site's live connection instead of the local one: the runner opened a " +
                "live session in game and gave its code. Checks the site lists the code, then every bridge tool goes " +
                "there (status, run, get, screenshot, log, ...) until live_disconnect. Needs FOREST_SITE_ADMIN_TOKEN. " +
                "The live session is in the plugin's Dev build only (T-0472): a runner on a release has none.",
                Schema(P("code", "string", "The live session code the runner gave.", true)),
                LiveConnect);

            Add("live_status",
                "Which game the tools drive (local, or the live session's code, state and plugin version) and the open " +
                "live sessions on the site.",
                Schema(), LiveStatus);

            Add("live_disconnect",
                "Back to the local game. Closes the live session on the site too (the runner's game stops polling) " +
                "unless keep_open.",
                Schema(P("keep_open", "boolean", "Leave the session open on the site (default false: close it).")),
                LiveDisconnect);
        }

        private void Add(string name, string description, JsonObject schema, Func<Args, CancellationToken, Task<ToolResult>> run)
        {
            All.Add(new Tool { Name = name, Description = description, Schema = schema, Run = run });
        }

        private void Add(string name, string description, JsonObject schema, Func<Args, Func<CancellationToken, Task<ToolResult>>> run)
        {
            Add(name, description, schema, (a, ct) => run(a)(ct));
        }

        internal sealed class Prop
        {
            public string Name, Type, Description;
            public bool Required;
            public string[] Enum;
        }

        internal static Prop P(string name, string type, string description, bool required = false, params string[] values)
        {
            return new Prop { Name = name, Type = type, Description = description, Required = required, Enum = values };
        }

        internal static JsonObject Schema(params Prop[] props)
        {
            JsonObject properties = new JsonObject();
            JsonArray required = new JsonArray();
            foreach (Prop p in props)
            {
                JsonObject s;
                if (p.Type.EndsWith("[]"))
                    s = new JsonObject { ["type"] = "array", ["items"] = new JsonObject { ["type"] = p.Type.Substring(0, p.Type.Length - 2) } };
                else s = new JsonObject { ["type"] = p.Type };
                if (!string.IsNullOrEmpty(p.Description)) s["description"] = p.Description;
                if (p.Enum != null && p.Enum.Length > 0)
                {
                    JsonArray e = new JsonArray();
                    foreach (string v in p.Enum) e.Add(v);
                    s["enum"] = e;
                }
                properties[p.Name] = s;
                if (p.Required) required.Add(p.Name);
            }
            JsonObject schema = new JsonObject { ["type"] = "object", ["properties"] = properties };
            if (required.Count > 0) schema["required"] = required;
            return schema;
        }

        private static string F(double? v)
        {
            return v.HasValue ? v.Value.ToString("0.###", CultureInfo.InvariantCulture) : null;
        }

        private static string MaxArg(Args a)
        {
            double? m = a.Num("max");
            return m.HasValue ? "max=" + (int)m.Value : null;
        }

        private static string IntArg(Args a, string name)
        {
            double? v = a.Num(name);
            return v.HasValue ? ((int)v.Value).ToString(CultureInfo.InvariantCulture) : null;
        }

        // ------------------------------------------------------------------
        // Bridge helpers

        private Task<BridgeReply> Send(IList<string> commands, CancellationToken ct, double? timeoutSeconds = null,
                                       TimeSpan? readWithin = null)
        {
            double s = timeoutSeconds ?? BridgeText.EstimateSeconds(commands);
            return Bridge.Send(commands, TimeSpan.FromSeconds(s), ct, readWithin);
        }

        /// One command; its output is the tool's text and an error line
        /// makes it an error.
        private Func<CancellationToken, Task<ToolResult>> One(string command, double? timeoutSeconds = null)
        {
            return async ct => FromReply(await Send(new[] { command }, ct, timeoutSeconds), false);
        }

        /// A command whose trailing arguments are optional (nulls skipped).
        private Func<CancellationToken, Task<ToolResult>> Opt(string cmd, params string[] args)
        {
            return One(BridgeText.Command(cmd, args));
        }

        private static ToolResult FromReply(BridgeReply r, bool headers)
        {
            return ToolResult.Text(r.Text(headers), !r.Complete || r.Transcript.Errors > 0);
        }

        /// The single-command reply's lines, or null with the error set.
        private async Task<(List<string> lines, string error)> Lines(string command, CancellationToken ct, double? timeout = null)
        {
            BridgeReply r = await Send(new[] { command }, ct, timeout);
            if (!r.Complete || r.Transcript.Blocks.Count == 0) return (null, r.Problem ?? "no reply");
            BridgeText.Block b = r.Transcript.Blocks[0];
            return b.Error != null ? (null, b.Error) : (b.Lines, null);
        }

        /// Values of several `get`s in one batch; a failed one is null.
        private async Task<(List<string> values, string problem)> GetValues(IList<string> commands, CancellationToken ct)
        {
            BridgeReply r = await Send(commands, ct);
            if (!r.Complete) return (null, r.Problem);
            List<string> values = new List<string>();
            foreach (BridgeText.Block b in r.Transcript.Blocks)
                values.Add(b.Error == null && b.Lines.Count > 0 ? BridgeText.Value(b.Lines[b.Lines.Count - 1]) : null);
            return (values, null);
        }

        // ------------------------------------------------------------------
        // Tools

        private async Task<ToolResult> Status(Args a, CancellationToken ct)
        {
            if (Remote) return await RemoteStatus(ct);
            StringBuilder sb = new StringBuilder();
            using (Process p = GameProcess.Find())
            {
                if (p == null) sb.Append("game: not running\n");
                else
                {
                    string up;
                    try { up = ((int)(DateTime.Now - p.StartTime).TotalMinutes) + " min"; }
                    catch (Exception) { up = "?"; }
                    sb.Append("game: running (pid ").Append(p.Id).Append(", up ").Append(up).Append(")\n");
                }
            }
            string gpu = CheckRunningGame();
            if (gpu != null) sb.Append(gpu).Append('\n');
            sb.Append("game folder: ").Append(_paths.Root).Append('\n');
            sb.Append("bridge folder: ").Append(_paths.Bridge).Append('\n');
            sb.Append("TestBridge setting: ").Append(_paths.TestBridgeSetting() ?? "(not in the .cfg)").Append('\n');
            sb.Append("plugin (newest bridge banner): v").Append(Bridge.PluginVersionFromBanner() ?? "?").Append('\n');
            sb.Append("plugins folder: ").Append(string.Join(", ", PluginFiles())).Append('\n');

            if (!GameProcess.Running) return ToolResult.Text(sb.ToString().TrimEnd());

            BridgeReply r = await Send(new[]
            {
                "status", "player",
                "get static:TheForest.Utils.LocalPlayer ScriptSetup.pmControl.ActiveStateName",
            }, ct, 20, TimeSpan.FromSeconds(8));
            sb.Append('\n').Append(r.Text(false));
            return ToolResult.Text(sb.ToString().TrimEnd(), !r.Delivered);
        }

        /// The same bridge batch as the local status; the PC-side lines
        /// (process, folders, .cfg) are the runner's and not readable here.
        private async Task<ToolResult> RemoteStatus(CancellationToken ct)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("remote session: live ").Append(_remote.Code).Append(" on ").Append(_remote.Site.Base)
              .Append(_remote.Closed ? " (closed)" : "").Append('\n');
            sb.Append("game process, folders, .cfg: on the runner's PC (not checked)\n");
            BridgeReply r = await Send(new[]
            {
                "status", "player",
                "get static:TheForest.Utils.LocalPlayer ScriptSetup.pmControl.ActiveStateName",
            }, ct, 30, TimeSpan.FromSeconds(20));
            sb.Append("plugin (newest bridge banner): v").Append(Bridge.PluginVersionFromBanner() ?? "?").Append('\n');
            sb.Append('\n').Append(r.Text(false));
            return ToolResult.Text(sb.ToString().TrimEnd(), !r.Delivered);
        }

        private List<string> PluginFiles()
        {
            try
            {
                return Directory.GetFiles(_paths.Plugins).Select(Path.GetFileName)
                    .Where(f => f.StartsWith("ForestOverlay", StringComparison.OrdinalIgnoreCase)).ToList();
            }
            catch (IOException) { return new List<string> { "(not found)" }; }
        }

        private async Task<ToolResult> Run(Args a, CancellationToken ct)
        {
            List<string> commands = new List<string>();
            string file = a.Str("file");
            if (!string.IsNullOrEmpty(file))
            {
                if (!File.Exists(file)) return ToolResult.Fail("no file " + file);
                foreach (string line in File.ReadAllLines(file))
                    if (BridgeText.Line(line).Length > 0) commands.Add(line);
            }
            commands.AddRange(a.List("commands"));
            if (commands.Count == 0) return ToolResult.Fail("give `commands` or `file`");

            BridgeReply r = await Send(commands, ct, a.Num("timeout_s"));
            string text = r.Text(true);
            int n = r.Transcript.Blocks.Count, errors = r.Transcript.Errors;
            if (r.Delivered)
                text += "\n-- " + n + " command(s), " + errors + " error(s)" + (r.Complete ? "" : ", incomplete");
            return ToolResult.Text(text, !r.Delivered);
        }

        private Task<ToolResult> Find(Args a, CancellationToken ct)
        {
            string type = a.Str("type"), name = a.Str("name");
            if (string.IsNullOrEmpty(type) && string.IsNullOrEmpty(name)) throw new ArgumentException("give `name` or `type`");
            // `all` and `max=` are taken out wherever they stand; the radius
            // is the second positional argument.
            string cmd = BridgeText.Command(string.IsNullOrEmpty(type) ? "find" : "type",
                string.IsNullOrEmpty(type) ? name : type,
                a.Has("radius") ? F(a.Num("radius")) : null,
                a.Bool("include_inactive") ? "all" : null,
                MaxArg(a));
            return One(cmd)(ct);
        }

        private async Task<ToolResult> Get(Args a, CancellationToken ct)
        {
            string target = a.Need("target");
            List<string> paths = a.List("paths");
            if (paths.Count == 0 && a.Has("path")) paths.Add(a.Str("path"));
            if (paths.Count == 0) throw new ArgumentException("'paths' is required");
            List<string> cmds = paths.Select(p => BridgeText.Command("get", target, p)).ToList();
            return FromReply(await Send(cmds, ct), false);
        }

        private Task<ToolResult> Mark(Args a, CancellationToken ct)
        {
            if (a.Bool("clear")) return One("mark clear")(ct);
            if (a.Has("x")) return One(BridgeText.Command("mark", F(a.Num("x")), F(a.Num("y")), F(a.Num("z"))))(ct);
            return One(BridgeText.Command("mark", a.Need("target")))(ct);
        }

        private Task<ToolResult> Anim(Args a, CancellationToken ct)
        {
            string mode = a.Str("mode", "snapshot");
            if (mode == "watch") return One(BridgeText.Command("anim", "watch", F(a.Num("seconds", 5))))(ct);
            if (mode == "reset") return One("anim reset")(ct);
            return One("anim")(ct);
        }

        private async Task<ToolResult> Screenshot(Args a, CancellationToken ct)
        {
            string name = a.Str("name");
            if (string.IsNullOrEmpty(name)) name = "mcp-" + DateTime.Now.ToString("HHmmss-fff", CultureInfo.InvariantCulture);
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            name = name.Replace(' ', '_');

            List<string> cmds = new List<string>();
            double delay = a.Num("delay_s", 0);
            if (delay > 0) cmds.Add("wait " + F(delay));
            cmds.Add("shot " + name);

            if (Remote) return await RemoteScreenshot(name, delay, a, ct);

            string path = Path.Combine(_paths.Bridge, name + ".png");
            TryDelete(path);
            BridgeReply r = await Send(cmds, ct);
            if (!r.Complete || r.Transcript.Errors > 0) return WithGpuFault(FromReply(r, false), !r.Complete);

            byte[] png;
            try { png = await Images.ReadWhenComplete(path, TimeSpan.FromSeconds(10), ct); }
            catch (IOException ex) { return WithGpuFault(ToolResult.Fail(ex.Message), true); }

            ToolResult res = ShotResult(png, path, a);
            PruneShots();
            return res;
        }

        /// A remote `shot`: the game uploads the PNG to the site, fetched
        /// from /file/<name> (retried ~10 s); a local copy is kept in the
        /// temp folder for reference.
        private async Task<ToolResult> RemoteScreenshot(string name, double delay, Args a, CancellationToken ct)
        {
            // The game uploads `shot <name>` under LiveLink.ShotName's name:
            // use that name from the start so both sides agree.
            name = LiveEntry.FileName(name);
            if (name == null) throw new ArgumentException("a screenshot name needs a letter, digit, _ or -");
            List<string> cmds = new List<string>();
            if (delay > 0) cmds.Add("wait " + F(delay));
            cmds.Add("shot " + name);
            BridgeReply r = await Send(cmds, ct);
            if (!r.Complete || r.Transcript.Errors > 0) return FromReply(r, false);
            var (png, problem) = await _remote.FetchFile(name, TimeSpan.FromSeconds(10), ct);
            if (png == null) return ToolResult.Fail(problem);
            string dir = Path.Combine(Path.GetTempPath(), "forest-live", _remote.Code);
            string path = "live " + _remote.Code + ": " + name + ".png";
            try
            {
                Directory.CreateDirectory(dir);
                string local = Path.Combine(dir, name + ".png");
                File.WriteAllBytes(local, png);
                path = local;
                PruneShots(dir, "*.png");
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return ShotResult(png, path, a);
        }

        private static ToolResult ShotResult(byte[] png, string path, Args a)
        {
            Rectangle? region = null;
            List<string> reg = a.List("region");
            if (reg.Count > 0)
            {
                int[] v = reg.Select(s => (int)double.Parse(s, CultureInfo.InvariantCulture)).ToArray();
                if (v.Length != 4) throw new ArgumentException("region is [x, y, width, height]");
                region = new Rectangle(v[0], v[1], v[2], v[3]);
            }
            int maxWidth = (int)a.Num("max_width", region.HasValue ? 0 : 1280);
            Images.Prepared img;
            try { img = Images.Prepare(png, maxWidth, region, a.Bool("png"), 85); }
            catch (Exception ex) when (!OperatingSystem.IsWindows() &&
                                       (ex is PlatformNotSupportedException || ex is TypeInitializationException))
            {
                // System.Drawing is Windows only: elsewhere the PNG goes as it came.
                return ToolResult.Text(path + " (" + png.Length + " bytes, sent unscaled: no System.Drawing on this OS)")
                    .AddImage(png, "image/png");
            }

            return ToolResult.Text(path + " (" + img.SourceWidth + "x" + img.SourceHeight + ")" +
                                   (region.HasValue ? ", region " + string.Join(",", reg) : "") +
                                   ", sent as " + img.Width + "x" + img.Height)
                .AddImage(img.Data, img.Mime);
        }

        /// GpuFault.Check since the running game's launch; null when it is not running.
        private static string CheckRunningGame()
        {
            try
            {
                using (Process p = GameProcess.Find())
                    return p == null ? null : GpuFault.Check(p.StartTime.ToUniversalTime());
            }
            catch (Exception) { return null; }
        }

        /// A timed-out screenshot also names any GPU driver fault (T-0395).
        private static ToolResult WithGpuFault(ToolResult res, bool timedOut)
        {
            string gpu = timedOut ? CheckRunningGame() : null;
            return gpu == null ? res : res.AddText(gpu);
        }

        /// Keeps the newest 40 of this server's own screenshots (a live
        /// session's: every copy in its temp folder).
        private void PruneShots() { PruneShots(_paths.Bridge, "mcp-*.png"); }

        private static void PruneShots(string dir, string pattern)
        {
            try
            {
                FileInfo[] shots = new DirectoryInfo(dir).GetFiles(pattern)
                    .OrderByDescending(f => f.LastWriteTimeUtc).ToArray();
                for (int i = 40; i < shots.Length; i++) shots[i].Delete();
            }
            catch (IOException) { }
        }

        private static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch (IOException) { }
        }

        private Task<ToolResult> Notice(Args a, CancellationToken ct)
        {
            string seconds = F(a.Num("seconds", 8));
            return One(BridgeText.Command("notice", seconds, a.Need("text")))(ct);
        }

        private Task<ToolResult> Wait(Args a, CancellationToken ct)
        {
            if (a.Bool("until_idle"))
                return One(BridgeText.Command("waitidle", F(a.Num("seconds", 120))), a.Num("seconds", 120) + 30)(ct);
            double s = a.Num("seconds", 1);
            return One("wait " + F(s), s + 30)(ct);
        }

        // ------------------------------------------------------------------
        // Tabs: the module list read from the running plugin

        private sealed class ModuleInfo
        {
            public int Index;
            public string Id, Title;
            public bool HasTab, HasPanel;
        }

        private List<ModuleInfo> _modules;
        private int _modulesPid;

        private async Task<(List<ModuleInfo> list, string problem)> Modules(CancellationToken ct)
        {
            int pid;
            if (Remote) pid = -1;   // dropped on live_connect / live_disconnect
            else using (Process p = GameProcess.Find()) pid = p == null ? 0 : p.Id;
            if (_modules != null && pid == _modulesPid) return (_modules, null);

            var (count, problem) = await GetValues(new[] { BridgeText.Command("get", Plugin, Host + ".Count") }, ct);
            if (count == null) return (null, problem);
            int n;
            if (count[0] == null || !int.TryParse(count[0], out n)) return (null, "could not read the module count");

            List<string> cmds = new List<string>();
            for (int i = 0; i < n; i++)
                foreach (string member in new[] { "Id", "TabTitle", "HasTab", "HasPanel" })
                    cmds.Add(BridgeText.Command("get", Plugin, Host + "._modules[" + i + "]." + member));
            var (values, problem2) = await GetValues(cmds, ct);
            if (values == null) return (null, problem2);

            List<ModuleInfo> list = new List<ModuleInfo>();
            for (int i = 0; i < n && i * 4 + 3 < values.Count; i++)
                list.Add(new ModuleInfo
                {
                    Index = i,
                    Id = values[i * 4] ?? "",
                    Title = values[i * 4 + 1] ?? "",
                    HasTab = values[i * 4 + 2] == "True",
                    HasPanel = values[i * 4 + 3] == "True",
                });
            _modules = list;
            _modulesPid = pid;
            return (list, null);
        }

        private static string ModulePath(ModuleInfo m, string member)
        {
            return Host + "._modules[" + m.Id + "]." + member;
        }

        private async Task<ToolResult> OpenTab(Args a, CancellationToken ct)
        {
            string want = a.Need("tab").Trim();
            var (mods, problem) = await Modules(ct);
            if (mods == null) return ToolResult.Fail(problem);

            ModuleInfo main = mods.FirstOrDefault(m => m.Id == "mainwindow");
            string done;

            if (want.Equals("close", StringComparison.OrdinalIgnoreCase))
            {
                // The main window and any module's own window (the explorer).
                List<string> closed = new List<string>();
                foreach (ModuleInfo m in mods.Where(m => m.HasPanel && (m == main || !m.HasTab)))
                    if (await ClosePanel(m, ct)) closed.Add(m.Title);
                done = closed.Count == 0 ? "nothing was open" : "closed " + string.Join(", ", closed);
            }
            else
            {
                ModuleInfo pick = Match(mods, want);
                if (pick == null)
                    return ToolResult.Fail("no tab '" + want + "'. Tabs: " +
                                           string.Join(", ", mods.Where(m => m.HasTab).Select(m => m.Title + " (" + m.Id + ")")) +
                                           "; windows: " +
                                           string.Join(", ", mods.Where(m => !m.HasTab && m.HasPanel && m.Id != "mainwindow").Select(m => m.Title + " (" + m.Id + ")")) +
                                           "; or close");
                if (pick.HasTab)
                {
                    var (_, err) = await Lines(BridgeText.Command("call", Plugin, ModulePath(pick, "OpenMyTab")), ct);
                    if (err != null) return ToolResult.Fail(err);
                    done = "opened the " + pick.Title + " tab";
                }
                else
                {
                    var (open, err) = await GetValues(new[] { BridgeText.Command("get", Plugin, ModulePath(pick, "PanelOpen")) }, ct);
                    if (open == null) return ToolResult.Fail(err);
                    if (open[0] == "True") done = pick.Title + " already open";
                    else
                    {
                        var (_, err2) = await Lines(BridgeText.Command("call", Plugin, ModulePath(pick, "TogglePanel")), ct);
                        if (err2 != null) return ToolResult.Fail(err2);
                        done = "opened " + pick.Title;
                    }
                }
            }

            if (a.Bool("scroll_tour") && !want.Equals("close", StringComparison.OrdinalIgnoreCase))
                return await ScrollTour(Match(mods, want), done, a, ct);
            if (!a.Bool("screenshot")) return ToolResult.Text(done);
            ToolResult shot = await Screenshot(new Args(new JsonObject { ["delay_s"] = 0.3 }), ct);
            return shot.IsError ? ToolResult.Fail(done + "; the screenshot failed") : shot.AddText(done);
        }

        /// Far past any tab's end: a scroll view being drawn clamps it to its
        /// real end on the next frame; one not drawn keeps it (T-0252, seen
        /// live on Settings: _scroll -> 403, the hidden _hudScroll stayed).
        private const double PastTheEnd = 1000000;

        /// open_tab's scroll_tour: for each Vector2 *scroll* field of the
        /// tab's module, find its end, screenshot every step from the top to
        /// it, then put the scroll back where it was.
        private async Task<ToolResult> ScrollTour(ModuleInfo m, string done, Args a, CancellationToken ct)
        {
            string self = Host + "._modules[" + m.Id + "]";
            var (lines, err) = await Lines(BridgeText.Command("fields", Plugin, self), ct);
            if (lines == null) return ToolResult.Fail(done + "; could not read its fields: " + err);
            var views = BridgeText.ScrollFields(lines);
            if (views.Count == 0)
            {
                ToolResult one = await Screenshot(new Args(new JsonObject { ["delay_s"] = 0.3 }), ct);
                return one.AddText(done + "; no scroll view on this tab - one frame is all of it");
            }

            double step = a.Num("step", 250);
            int maxFrames = (int)a.Num("max_frames", 12);
            // Doubles, not ints: Args.Num reads a JSON number back as a double only.
            JsonObject shotArgs = new JsonObject { ["delay_s"] = 0.2, ["max_width"] = Math.Floor(a.Num("max_width", 1280)) };
            List<string> region = a.List("region");
            if (region.Count > 0)
            {
                JsonArray r = new JsonArray();
                foreach (string s in region) r.Add(Math.Floor(double.Parse(s, CultureInfo.InvariantCulture)));
                shotArgs["region"] = r;
            }

            ToolResult result = ToolResult.Text(done + "; scroll views: " + string.Join(", ", views.Select(v => v.Key)));
            foreach (var view in views)
            {
                string path = self + "." + view.Key;
                string back = F(view.Value[0]) + "," + F(view.Value[1]);
                var (end, problem) = await GetValues(new[]
                {
                    BridgeText.Command("set", Plugin, path, F(view.Value[0]) + "," + F(PastTheEnd)),
                    "wait 0.1",
                    BridgeText.Command("get", Plugin, path),
                }, ct);
                double[] clamped = end == null ? null : BridgeText.Vector2(end[end.Count - 1]);
                if (clamped == null || clamped[1] >= PastTheEnd - 1)
                {
                    await Lines(BridgeText.Command("set", Plugin, path, back), ct);
                    result.AddText(view.Key + ": not drawn now (a sub-view that is not open?) - skipped" +
                                   (clamped == null ? " (" + (problem ?? "no value") + ")" : ""));
                    continue;
                }

                List<double> offsets = BridgeText.TourOffsets(clamped[1], step, maxFrames);
                result.AddText(view.Key + ": end at " + F(clamped[1]) + " px, " + offsets.Count + " frame(s)");
                for (int i = 0; i < offsets.Count; i++)
                {
                    var (_, e) = await Lines(BridgeText.Command("set", Plugin, path, F(view.Value[0]) + "," + F(offsets[i])), ct);
                    if (e != null) { result.AddText(view.Key + ": scrolling failed: " + e); break; }
                    ToolResult shot = await Screenshot(new Args((JsonObject)shotArgs.DeepClone()), ct);
                    result.AddText(view.Key + " frame " + (i + 1) + "/" + offsets.Count + " at " + F(offsets[i]) + " px").AddFrom(shot);
                }
                await Lines(BridgeText.Command("set", Plugin, path, back), ct);
            }
            return result;
        }

        /// TogglePanel toggles: read PanelOpen first. True when it closed one.
        private async Task<bool> ClosePanel(ModuleInfo m, CancellationToken ct)
        {
            var (open, err) = await GetValues(new[] { BridgeText.Command("get", Plugin, ModulePath(m, "PanelOpen")) }, ct);
            if (open == null) throw new ArgumentException(err);
            if (open[0] != "True") return false;
            var (_, err2) = await Lines(BridgeText.Command("call", Plugin, ModulePath(m, "TogglePanel")), ct);
            if (err2 != null) throw new ArgumentException(err2);
            return true;
        }

        private static ModuleInfo Match(List<ModuleInfo> mods, string want)
        {
            Func<ModuleInfo, bool> usable = m => (m.HasTab || m.HasPanel) && m.Id != "mainwindow";
            string w = want.ToLowerInvariant();
            ModuleInfo exact = mods.FirstOrDefault(m => usable(m) &&
                (m.Title.ToLowerInvariant() == w || m.Id.ToLowerInvariant() == w));
            if (exact != null) return exact;
            if (w == "explorer" || w == "type explorer")
                return mods.FirstOrDefault(m => usable(m) && !m.HasTab && m.Title.ToLowerInvariant().Contains("explorer"));
            List<ModuleInfo> partial = mods.Where(m => usable(m) &&
                (m.Title.ToLowerInvariant().Contains(w) || m.Id.ToLowerInvariant().Contains(w))).ToList();
            return partial.Count == 1 ? partial[0] : partial.FirstOrDefault(m => m.HasTab && m.Title.ToLowerInvariant().StartsWith(w));
        }

        // ------------------------------------------------------------------
        // Logs and IL

        private Task<ToolResult> Log(Args a, CancellationToken ct)
        {
            if (Remote) return RemoteLog(a, ct);
            int session = (int)a.Num("session", 0);
            string file;
            if (session <= 0) file = _paths.LogOutput;
            else
            {
                // The plugin mirrors the running log into logs/, so the
                // newest kept copy is the current (or last) session.
                string[] kept = Directory.Exists(_paths.KeptLogs)
                    ? Directory.GetFiles(_paths.KeptLogs, "LogOutput-*.log").OrderByDescending(f => f, StringComparer.Ordinal).ToArray()
                    : new string[0];
                if (session >= kept.Length)
                    return Task.FromResult(ToolResult.Fail("no session " + session + " - " + kept.Length +
                                                           " kept log(s) in " + _paths.KeptLogs));
                file = kept[session];
            }
            if (!File.Exists(file)) return Task.FromResult(ToolResult.Fail("no log at " + file));

            string[] lines = ForestPaths.ReadShared(file).Replace("\r", "").Split('\n');
            if (lines.Length > 0 && lines[lines.Length - 1].Length == 0) Array.Resize(ref lines, lines.Length - 1);

            string pattern = a.Str("pattern");
            int lineChars = (int)a.Num("line_chars", LogSearch.DefaultLineChars);
            string head, body;
            if (string.IsNullOrEmpty(pattern))
            {
                int tail = (int)a.Num("tail", 60);
                body = LogSearch.Tail(lines, tail, lineChars);
                head = file + ": " + lines.Length + " lines, the last " + Math.Min(tail, lines.Length);
            }
            else
            {
                int max = (int)a.Num("max", 80);
                int matches;
                body = LogSearch.Grep(lines, pattern, (int)a.Num("context", 0), max, out matches, lineChars);
                head = file + ": " + lines.Length + " lines, " + matches + " match(es)" +
                       (matches > max ? ", the newest " + max : "");
            }
            return Task.FromResult(ToolResult.Text(head + "\n" + Cap(body, 60000)));
        }

        /// The runner's log, through the game's own `log [n] [filter]`
        /// command (it tails its BepInEx log): the current session only.
        private async Task<ToolResult> RemoteLog(Args a, CancellationToken ct)
        {
            if (a.Num("session", 0) > 0)
                return ToolResult.Fail("a remote session reads the current game session's log only (session 0) - the kept " +
                                       "older logs are on the runner's PC.");
            string pattern = a.Str("pattern");
            int n = string.IsNullOrEmpty(pattern) ? (int)a.Num("tail", 60) : (int)a.Num("max", 80);
            BridgeReply r = await Send(new[]
            {
                BridgeText.Command("log", n.ToString(CultureInfo.InvariantCulture), string.IsNullOrEmpty(pattern) ? null : pattern),
            }, ct, 60);
            ToolResult res = ToolResult.Text(LogSearch.CutLines(r.Text(false), (int)a.Num("line_chars", LogSearch.DefaultLineChars)),
                                             !r.Complete || r.Transcript.Errors > 0);
            if (a.Has("context")) res.AddText("(context is not supported remotely - the game's `log` command returns matching lines only)");
            return res;
        }

        private static string Cap(string text, int chars)
        {
            return text.Length <= chars ? text : "...(" + (text.Length - chars) + " chars cut)\n" + text.Substring(text.Length - chars);
        }

        internal static string RepoRoot()
        {
            DirectoryInfo d = new DirectoryInfo(AppContext.BaseDirectory);
            while (d != null && !File.Exists(Path.Combine(d.FullName, "ForestOverlay.csproj"))) d = d.Parent;
            return d == null ? null : d.FullName;
        }

        private async Task<ToolResult> IlScan(Args a, CancellationToken ct)
        {
            string repo = RepoRoot();
            if (repo == null) return ToolResult.Fail("repo not found above " + AppContext.BaseDirectory);
            string dll = Path.Combine(repo, "tools", "ILScan", "bin", "Release", "net8.0", "ilscan.dll");
            if (!File.Exists(dll))
                return ToolResult.Fail("ilscan is not built: dotnet build tools/ILScan -c Release (needs FOREST_ROOT for Cecil)");

            ProcessStartInfo psi = new ProcessStartInfo("dotnet")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            psi.ArgumentList.Add(dll);
            psi.ArgumentList.Add(a.Need("mode"));
            psi.ArgumentList.Add(a.Need("needle"));
            psi.ArgumentList.Add("--max");
            psi.ArgumentList.Add(((int)a.Num("max", 60)).ToString(CultureInfo.InvariantCulture));
            string managed = ForestPaths.Env("FOREST_MANAGED_PATH") ?? Path.Combine(_paths.Root, "TheForest_Data", "Managed");
            psi.Environment["FOREST_MANAGED_PATH"] = managed;

            using Process p = ChildProcess.Start(psi);   // closed stdin (gotcha 95)
            Task<string> stdout = p.StandardOutput.ReadToEndAsync(ct);
            Task<string> stderr = p.StandardError.ReadToEndAsync(ct);
            using (CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                limit.CancelAfter(TimeSpan.FromSeconds(180));
                try { await p.WaitForExitAsync(limit.Token); }
                catch (OperationCanceledException)
                {
                    try { p.Kill(); } catch (InvalidOperationException) { }
                    throw;
                }
            }
            string text = (await stdout) + (await stderr);
            return ToolResult.Text(Cap(text.TrimEnd(), 60000), p.ExitCode != 0);
        }

        // ------------------------------------------------------------------
        // The game process

        private async Task<ToolResult> Game(Args a, CancellationToken ct)
        {
            string action = a.Need("action");
            if (Remote) return ToolResult.Fail(RemoteRefusal("`game " + action + "`"));
            bool exe = StartsFromExe(a);
            StringBuilder sb = new StringBuilder();
            switch (action)
            {
                case "close":
                    sb.Append(await Close(ct));
                    return ToolResult.Text(sb.ToString());
                case "launch":
                    if (GameProcess.Running) return ToolResult.Text("already running - action restart to restart it");
                    return await Launch(exe, sb, ct);
                case "restart":
                    sb.Append(await Close(ct)).Append('\n');
                    return await Launch(exe, sb, ct);
            }
            return ToolResult.Fail("action is close, launch or restart");
        }

        /// Steam starts its own install only, and not while another copy's game
        /// runs: a test copy, and the install beside one, start from the exe (T-0641).
        private bool StartsFromExe(Args a)
        {
            return a.Str("via", "steam") == "exe" || GameInstall.IsCopy(_paths.Root) || GameProcess.OtherRunning();
        }

        private async Task<string> Close(CancellationToken ct)
        {
            using Process p = GameProcess.Find();
            if (p == null) return "the game was not running";
            Stopwatch sw = Stopwatch.StartNew();
            bool asked = false;
            try { asked = p.CloseMainWindow(); } catch (InvalidOperationException) { }
            if (asked)
            {
                using CancellationTokenSource grace = CancellationTokenSource.CreateLinkedTokenSource(ct);
                grace.CancelAfter(TimeSpan.FromSeconds(12));
                try { await p.WaitForExitAsync(grace.Token); }
                catch (OperationCanceledException) { ct.ThrowIfCancellationRequested(); }
            }
            string how = "closed";
            if (!p.HasExited)
            {
                p.Kill();
                how = asked ? "did not close in 12 s - killed" : "killed";
                using CancellationTokenSource grace = CancellationTokenSource.CreateLinkedTokenSource(ct);
                grace.CancelAfter(TimeSpan.FromSeconds(20));
                await p.WaitForExitAsync(grace.Token);
            }
            // The next launch must not run a batch nobody is waiting for.
            TryDelete(Path.Combine(_paths.Bridge, "in.txt"));
            await Task.Delay(1500, ct);   // Steam notices the exit before a relaunch
            return "game " + how + " (" + sw.Elapsed.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture) + " s)";
        }

        private async Task<ToolResult> Launch(bool exe, StringBuilder sb, CancellationToken ct)
        {
            Stopwatch sw = Stopwatch.StartNew();
            if (exe)
            {
                string path = Path.Combine(_paths.Root, "TheForest.exe");
                if (!File.Exists(path)) return ToolResult.Fail(sb + "no " + path);
                Process.Start(new ProcessStartInfo(path) { WorkingDirectory = _paths.Root, UseShellExecute = true })?.Dispose();
            }
            else Process.Start(new ProcessStartInfo("steam://rungameid/" + ForestPaths.SteamAppId) { UseShellExecute = true })?.Dispose();

            while (!GameProcess.Running)
            {
                if (sw.Elapsed > TimeSpan.FromSeconds(90))
                    return ToolResult.Fail(sb + "TheForest.exe did not start within 90 s" +
                                           (exe ? "" : " - Steam may be showing a dialog (launch options, update, sign-in); try via exe"));
                await Task.Delay(500, ct);
            }
            sb.Append("process up after ").Append(sw.Elapsed.TotalSeconds.ToString("0", CultureInfo.InvariantCulture)).Append(" s\n");

            // Unity's launcher dialog holds the start until Play is pressed;
            // press it while waiting for the bridge (it starts with the
            // plugin, title screen included).
            using CancellationTokenSource stopClicker = CancellationTokenSource.CreateLinkedTokenSource(ct);
            Task<string> clicker = PressPlay(stopClicker.Token);
            BridgeReply r = await _local.Send(new[] { "echo ready" }, TimeSpan.FromSeconds(300), ct, TimeSpan.FromSeconds(280));
            stopClicker.Cancel();
            string clicked = await clicker;
            sb.Append(clicked != null ? "pressed " + clicked + " in the launcher\n" : "no launcher dialog seen\n");
            if (!r.Complete) return ToolResult.Fail(sb + "the bridge did not answer: " + r.Problem);
            sb.Append("bridge answering after ").Append(sw.Elapsed.TotalSeconds.ToString("0", CultureInfo.InvariantCulture))
              .Append(" s, ForestOverlay v").Append(Bridge.PluginVersionFromBanner() ?? "?");
            _modules = null;
            return ToolResult.Text(sb.ToString());
        }

        /// Polls for the launcher's Play button (up to 2 min) and presses it
        /// once; what it pressed, or null.
        private static async Task<string> PressPlay(CancellationToken ct)
        {
            Stopwatch sw = Stopwatch.StartNew();
            while (sw.Elapsed < TimeSpan.FromMinutes(2) && !ct.IsCancellationRequested)
            {
                using (Process p = GameProcess.Find())
                {
                    if (p != null)
                    {
                        string clicked = Launcher.ClickPlay(p.Id);
                        if (clicked != null) return clicked;
                    }
                }
                try { await Task.Delay(400, ct); }
                catch (OperationCanceledException) { break; }
            }
            return null;
        }

        // ------------------------------------------------------------------
        // Updates, through the plugin's own checker (Core/UpdateChecker)

        private async Task<ToolResult> UpdateGame(Args a, CancellationToken ct)
        {
            if (Remote) return ToolResult.Fail(RemoteRefusal("update_game") + " The runner updates from the Updates tab.");
            var (mods, problem) = await Modules(ct);
            if (mods == null) return ToolResult.Fail(problem);
            ModuleInfo up = mods.FirstOrDefault(m => m.Id == "update");
            if (up == null) return ToolResult.Fail("no update module in the plugin");
            string checker = ModulePath(up, "_checker");
            string[] read =
            {
                BridgeText.Command("get", Plugin, checker + ".State"),
                BridgeText.Command("get", Plugin, checker + ".Message"),
                BridgeText.Command("get", Plugin, checker + ".LatestVersion"),
            };

            StringBuilder sb = new StringBuilder();
            string before = Bridge.PluginVersionFromBanner();
            sb.Append("running v").Append(before ?? "?").Append('\n');

            var (v, err) = await GetValues(read, ct);
            if (v == null) return ToolResult.Fail(err);

            // The channel for this check (T-0475): the plugin's own setting is
            // read only by its Updates module, so the tool sets the checker's.
            string newest = a.Str("channel", "newest") == "stable" ? "false" : "true";
            var (_, eCh) = await Lines(BridgeText.Command("set", Plugin, checker + ".Newest", newest), ct);
            if (eCh != null) return ToolResult.Fail(sb + "channel: " + eCh);

            // Checked again unless staged: an earlier check may be the other channel's.
            if (v[0] != "Staged")
            {
                var (_, e) = await Lines(BridgeText.Command("call", Plugin, checker + ".Check"), ct);
                if (e != null) return ToolResult.Fail(sb + "Check: " + e);
                v = await PollState(read, s => s != "Checking", TimeSpan.FromSeconds(40), ct);
                if (v == null) return ToolResult.Fail(sb + "the check did not finish");
            }
            sb.Append("check: ").Append(v[1]).Append('\n');

            if (v[0] == "UpToDate" || v[0] == "Publishing" || v[0] == "Failed")
                return ToolResult.Text(sb.ToString().TrimEnd(), v[0] == "Failed");

            if (v[0] != "Staged")
            {
                var (pathVal, e1) = await GetValues(new[] { BridgeText.Command("get", Plugin, ModulePath(up, "Ctx.PluginPath")) }, ct);
                if (pathVal == null || pathVal[0] == null) return ToolResult.Fail(sb + "plugin path: " + (e1 ?? "unreadable"));
                var (_, e2) = await Lines(BridgeText.Command("call", Plugin, checker + ".Download", pathVal[0]), ct);
                if (e2 != null) return ToolResult.Fail(sb + "Download: " + e2);
                // A fresh release can 404 for a while; the Updates module
                // retries every 30 s by itself (up to 10 times).
                v = await PollState(read, s => s == "Staged" || s == "Failed", TimeSpan.FromMinutes(6), ct);
                if (v == null) return ToolResult.Fail(sb + "the download did not finish in 6 min");
                sb.Append("download: ").Append(v[1]).Append('\n');
                if (v[0] != "Staged") return ToolResult.Fail(sb.ToString().TrimEnd());
            }
            else sb.Append("already downloaded: ").Append(v[1]).Append('\n');

            if (!a.Bool("restart", true))
                return ToolResult.Text(sb.Append("staged - restart the game to install").ToString());

            sb.Append(await Close(ct)).Append('\n');
            ToolResult launched = await Launch(StartsFromExe(a), sb, ct);
            if (launched.IsError) return launched;

            string after = Bridge.PluginVersionFromBanner();
            string want = v[2];
            bool ok = want != null && after == want;
            string files = string.Join(", ", PluginFiles());
            return ToolResult.Text(sb.ToString().TrimEnd() + "\n" +
                                   (ok ? "installed: v" + after : "expected v" + want + ", running v" + after) +
                                   "\nplugins folder: " + files, !ok);
        }

        private async Task<List<string>> PollState(string[] read, Func<string, bool> done, TimeSpan within, CancellationToken ct)
        {
            Stopwatch sw = Stopwatch.StartNew();
            while (sw.Elapsed < within)
            {
                await Task.Delay(1000, ct);
                var (v, _) = await GetValues(read, ct);
                if (v != null && v[0] != null && done(v[0])) return v;
            }
            return null;
        }

        // ------------------------------------------------------------------
        // Live sessions: a runner's game through the site (T-0491)

        private LiveSite SiteFromEnvironment()
        {
            return new LiveSite(ForestPaths.Env(LiveSite.BaseVariable), ForestPaths.Env(LiveSite.TokenVariable), _http);
        }

        /// live_connect, also FOREST_LIVE_CODE at startup (Program).
        internal async Task<ToolResult> ConnectLive(string code, CancellationToken ct)
        {
            code = (code ?? "").Trim();
            if (code.Length == 0) return ToolResult.Fail("give the live session code");
            LiveSite site = SiteFromEnvironment();
            var (list, problem) = await site.List(ct);
            if (list == null) return ToolResult.Fail(problem);
            LiveEntry entry = list.FirstOrDefault(e => string.Equals(e.Code, code, StringComparison.OrdinalIgnoreCase));
            List<LiveEntry> open = list.Where(e => e.IsOpen).ToList();
            if (entry == null)
                return ToolResult.Fail("no live session " + code + " on " + site.Base + " - open: " +
                                       (open.Count == 0 ? "none" : string.Join(", ", open.Select(e => e.Code))));
            if (!entry.IsOpen)
                return ToolResult.Fail("live session " + entry.Code + " is " + entry.State + " - not connected. Open: " +
                                       (open.Count == 0 ? "none" : string.Join(", ", open.Select(e => e.Code))));

            RemoteBridge remote = new RemoteBridge(site, entry.Code);
            string primed = await remote.Prime(ct);
            if (primed != null) return ToolResult.Fail("live session " + entry.Code + ": " + primed);
            string was = _remote != null ? " (left live " + _remote.Code + " open)" : "";
            _remote = remote;
            _modules = null;

            StringBuilder sb = new StringBuilder();
            sb.Append("connected to live ").Append(entry).Append(was).Append('\n');
            BridgeReply r = await Send(new[] { "echo live" }, ct, 25, TimeSpan.FromSeconds(20));
            sb.Append(r.Complete ? "the runner's game answers" : "the game has not answered yet: " + r.Problem).Append('\n');
            sb.Append("plugin (newest bridge banner): v").Append(remote.PluginVersionFromBanner() ?? "?").Append('\n');
            sb.Append("every bridge tool now drives this game; game / update_game refuse; live_disconnect to go back");
            return ToolResult.Text(sb.ToString());
        }

        private Task<ToolResult> LiveConnect(Args a, CancellationToken ct)
        {
            return ConnectLive(a.Need("code"), ct);
        }

        private async Task<ToolResult> LiveStatus(Args a, CancellationToken ct)
        {
            StringBuilder sb = new StringBuilder();
            LiveSite site = _remote != null ? _remote.Site : SiteFromEnvironment();
            if (_remote == null) sb.Append("driving: the local game (").Append(_paths.Bridge).Append(")\n");
            else
                sb.Append("driving: live ").Append(_remote.Code).Append(" on ").Append(site.Base)
                  .Append(_remote.Closed ? ", closed" : ", open")
                  .Append(", plugin v").Append(_remote.PluginVersionFromBanner() ?? "?")
                  .Append(", ").Append(_remote.Offset.ToString(CultureInfo.InvariantCulture)).Append(" output bytes read")
                  .Append(_remote.Trimmed ? " (the site dropped older output)" : "").Append('\n');

            var (list, problem) = await site.List(ct);
            if (list == null) sb.Append("live sessions: ? (").Append(problem).Append(')');
            else if (list.Count == 0) sb.Append("live sessions: none");
            else
            {
                sb.Append("live sessions:");
                foreach (LiveEntry e in list) sb.Append("\n  ").Append(e);
            }
            return ToolResult.Text(sb.ToString());
        }

        private async Task<ToolResult> LiveDisconnect(Args a, CancellationToken ct)
        {
            if (_remote == null) return ToolResult.Text("not connected - the tools already drive the local game");
            RemoteBridge was = _remote;
            _remote = null;
            _modules = null;
            if (a.Bool("keep_open")) return ToolResult.Text("back on the local game; live " + was.Code + " left open on the site");
            string problem = await was.Close(ct);
            return ToolResult.Text("back on the local game; live " + was.Code +
                                   (problem == null ? " closed on the site" : " not closed: " + problem), problem != null);
        }
    }
}
