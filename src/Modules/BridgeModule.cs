using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The live test bridge. PRACTICE ONLY, off by default (dev tool).
    //
    // Everything before this was static - IL and logs. The bridge lets a
    // session outside the game ask the running game questions: it polls
    // config/ForestOverlay/bridge/in.txt, runs each line on the main
    // thread, one command at a time, and appends the replies to out.txt:
    //
    //   > #12 find _Dummy 100
    //   #-51234  mutant_male_Dummy(Clone)  (10.2, 30, 55.1)  4.3 m
    //   1 object(s), nearest first
    //   < #12 ok (3 ms)
    //
    // A command that waits (capture, restore, restart, wait) holds the
    // queue until it is done, so a batch reads as a script. Write in.txt
    // whole (write in.tmp, then rename); the bridge deletes it once read.
    // Every command logs one "Bridge #n" line. scripts/bridge.sh is the
    // other end.
    //
    // A live session (Modules/LiveLinkModule, T-0490) is a second input:
    // RemoteEnqueue queues the lines the site relayed, TakeRemoteOutput
    // hands back what was appended since (out.txt is still written), and
    // the probe is Guarded while it is on (Data/LiveGuard). The bridge
    // runs while either is on; the file is read only with the setting on.
    // ------------------------------------------------------------------
    public class BridgeModule : OverlayModule, ITestBridge
    {
        public override ModuleKind Kind { get { return ModuleKind.Dev; } }

        public override string Id { get { return "bridge"; } }
        public override string DisplayName { get { return "Test bridge"; } }
        public override bool IsPracticeOnly { get { return true; } }

        private const float PollInterval = 0.2f;
        private const long MaxOutBytes = 4 * 1024 * 1024;
        protected const float DefaultWaitTimeout = 120f;

        private ConfigEntry<bool> _enabled;
        private string _dir;
        private string _inPath;
        private string _outPath;
        private float _nextPoll;
        private int _count;
        private bool _announced;

        protected readonly ObjectProbe _probe = new ObjectProbe();
        private readonly Queue<string> _queue = new Queue<string>();          // from in.txt
        private readonly Queue<string> _remoteQueue = new Queue<string>();    // from a live session
        private bool _pendingRemote;       // the waiting command came from the live session

        // The command in progress, when it waits.
        private int _pendingId;
        private string _pendingLine;
        private float _pendingStart;
        private float _waitUntil;          // wait / waitidle deadline (realtime)
        private bool _waitIdle;            // waitidle / restart: until savestates are idle
        private int _idleFrames;
        private bool _waitCallback;        // capture / restore: until their callback
        private string _waitInput;         // press: until that action is released
        private string _callbackResult;
        private bool _callbackDone;

        private readonly GUIContent _statusText = new GUIContent("");
        private string _lastError = "";

        // The live session's side (T-0490).
        private const int MaxRemoteOut = 1024 * 1024;
        private bool _remote;
        private readonly StringBuilder _remoteOut = new StringBuilder();
        private string _shotPending;       // the shot the command in progress writes
        private int _shotPendingId;
        private string _shotReady;         // written, not yet taken by the live module

        /// On while a live session drives the bridge: the bridge runs even
        /// with its setting off, and the probe refuses what LiveGuard does.
        public bool RemoteActive
        {
            get { return _remote; }
            set
            {
                if (_remote == value) return;
                _remote = value;
                _probe.Guarded = value;
                _remoteOut.Length = 0;
                _shotReady = null;
                // A session that ends leaves nothing of its own queued; the
                // file bridge's commands stay.
                if (!value) _remoteQueue.Clear();
                RebuildStatus();
            }
        }

        /// Queues the lines a live session relayed (one command a line).
        /// Returns how many were queued.
        public int RemoteEnqueue(string text)
        {
            if (!_remote || string.IsNullOrEmpty(text)) return 0;
            string[] lines = text.Replace("\r", "").Split('\n');
            int n = 0;
            for (int i = 0; i < lines.Length; i++)
                if (lines[i].Trim().Length > 0) { _remoteQueue.Enqueue(lines[i]); n++; }
            return n;
        }

        /// The bridge output since the last call, or null when there is none.
        public string TakeRemoteOutput()
        {
            if (_remoteOut.Length == 0) return null;
            string text = _remoteOut.ToString();
            _remoteOut.Length = 0;
            return text;
        }

        /// A line the runner sent back (a steps-panel answer or reply); it
        /// goes out with the bridge output. False when no session is open.
        public bool RemoteSay(string line)
        {
            if (!_remote || string.IsNullOrEmpty(line)) return false;
            Append(line + "\n", true);
            return true;
        }

        /// The path of a `shot` that has been written since the last call,
        /// or null (`<bridge dir>/<name>.png`).
        public string TakeReadyShot()
        {
            string p = _shotReady;
            _shotReady = null;
            return p;
        }

        /// True while a command waits (capture, restore, wait...) or more are queued.
        public bool RemoteBusy { get { return (_pendingId != 0 && _pendingRemote) || _remoteQueue.Count > 0; } }

        public bool Enabled
        {
            get { return _enabled != null && _enabled.Value; }
            set { if (_enabled != null) _enabled.Value = value; }
        }

        /// One line for the Settings tab, rebuilt in Tick.
        public GUIContent StatusText { get { return _statusText; } }

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            ctx.TestBridge = this;   // T-0470: run mode flags an attempt with the bridge on
            _dir = Path.Combine(ctx.ConfigDirectory, "bridge");
            _inPath = Path.Combine(_dir, "in.txt");
            _outPath = Path.Combine(_dir, "out.txt");
            _enabled = ctx.Config.Bind("Diagnostics", "TestBridge", false,
                "Developer tool: run commands written to config/ForestOverlay/bridge/in.txt (inspect objects, " +
                "read and write fields, capture / restore / teleport) and write the replies to out.txt. " +
                "Can change anything in the game - marks the session as practice when it does.");
            RebuildStatus();
        }

        public override void Shutdown()
        {
            InputInject.Uninstall();
        }

        public override void Tick()
        {
            if (!Enabled && !_remote)
            {
                if (_announced)
                {
                    _announced = false;
                    int let = InputInject.State.ReleaseAll(Time.frameCount);
                    Ctx.Log.LogInfo("Bridge: off." + (let > 0 ? " Released " + let + " held input(s)." : ""));
                    RebuildStatus();
                }
                InputInject.Tick();
                return;
            }

            if (!_announced)
            {
                _announced = true;
                try { Directory.CreateDirectory(_dir); } catch (Exception ex) { _lastError = ex.Message; }
                Append("== bridge on, ForestOverlay v" + OverlayPlugin.PluginVersion + ", " +
                       DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ==\n", false);
                Ctx.Log.LogInfo("Bridge: on, " + (Enabled ? "watching " + _inPath : "") + (Enabled && _remote ? " and " : "") +
                                (_remote ? "a live session (guarded)" : ""));
                RebuildStatus();
            }

            InputInject.Tick();
            TickMore();

            if (_pendingId != 0) { TickPending(); return; }

            // The live session's lines first, one a frame like the file's.
            if (_remoteQueue.Count > 0 && _remote) { Run(_remoteQueue.Dequeue(), true); return; }

            if (_queue.Count == 0)
            {
                if (!Enabled || Time.unscaledTime < _nextPoll) return;
                _nextPoll = Time.unscaledTime + PollInterval;
                ReadInput();
                if (_queue.Count == 0) return;
            }

            // One command a frame: a heavy find is one hitch, not a stall.
            Run(_queue.Dequeue(), false);
        }

        private void ReadInput()
        {
            try
            {
                if (!File.Exists(_inPath)) return;
                string text = File.ReadAllText(_inPath, Encoding.UTF8);
                File.Delete(_inPath);
                string[] lines = text.Replace("\r", "").Split('\n');
                for (int i = 0; i < lines.Length; i++)
                    if (lines[i].Trim().Length > 0) _queue.Enqueue(lines[i]);
                _lastError = "";
            }
            catch (Exception ex)
            {
                // Still being written, most likely; the next poll retries.
                _lastError = "could not read in.txt: " + ex.Message;
            }
            RebuildStatus();
        }

        private void RebuildStatus()
        {
            _statusText.text = !Enabled && !_remote
                ? "Test bridge off (developer tool)."
                : "Test bridge: " + (Enabled ? "watching " + _inPath : "") + (Enabled && _remote ? ", " : "") +
                  (_remote ? "driven by a live session (guarded)" : "") + " - " + _count + " command(s) run" +
                  (_lastError.Length > 0 ? " - " + _lastError : "") + ".";
        }

        // ------------------------------------------------------------------
        // Running a command

        private void Run(string line, bool remote)
        {
            int id = ++_count;
            List<string> tokens = BridgeCommand.Tokenize(line);
            if (tokens.Count == 0) return;
            // Guarded for the live session's commands only (Data/LiveGuard);
            // the file bridge's are the author's own machine's.
            _probe.Guarded = remote;
            _running = remote;

            List<string> output = new List<string>();
            long start = System.Diagnostics.Stopwatch.GetTimestamp();
            string cmd = tokens[0].ToLowerInvariant();
            tokens.RemoveAt(0);

            _probe.Player = Ctx.Player.Found ? Ctx.Player.Transform.root : null;

            string error;
            bool waits = false;
            try { error = Dispatch(cmd, tokens, output, out waits); }
            catch (Exception ex) { error = "threw " + ex.GetType().Name + ": " + ex.Message; }

            StringBuilder sb = new StringBuilder();
            if (cmd != "echo") sb.Append("> #").Append(id).Append(' ').Append(line.Trim()).Append('\n');
            for (int i = 0; i < output.Count; i++) sb.Append(output[i]).Append('\n');

            if (waits && error == null)
            {
                _pendingId = id;
                _pendingRemote = remote;
                _pendingLine = line.Trim();
                _pendingStart = Time.realtimeSinceStartup;
            }
            else if (cmd != "echo")
            {
                double ms = (System.Diagnostics.Stopwatch.GetTimestamp() - start) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
                sb.Append(Close(id, error, ms.ToString("0", CultureInfo.InvariantCulture) + " ms")).Append('\n');
                Ctx.Log.LogInfo("Bridge #" + id + ": " + BridgeCommand.OneLine(line.Trim(), 120) + " -> " +
                                (error == null ? "ok, " + output.Count + " line(s)" : "error: " + BridgeCommand.OneLine(error, 200)));
            }
            Append(sb.ToString(), remote);
            RebuildStatus();
        }

        private static string Close(int id, string error, string took)
        {
            return error == null
                ? "< #" + id + " ok (" + took + ")"
                : "< #" + id + " error: " + error + " (" + took + ")";
        }

        private void TickPending()
        {
            float now = Time.realtimeSinceStartup;
            string error = null;
            bool done;

            if (_waitCallback)
            {
                done = _callbackDone;
                error = _callbackResult;
            }
            else if (_waitInput != null)
                done = InputInject.State.Ended(_waitInput, Time.frameCount, now);
            else if (_waitIdle)
            {
                bool idle = !PracticeBusy() && (Ctx.RunStart == null || !Ctx.RunStart.Busy) && Ctx.Player.Found;
                _idleFrames = idle ? _idleFrames + 1 : 0;
                done = _idleFrames >= 3;
            }
            else done = now >= _waitUntil;

            if (!done && (_waitCallback || _waitIdle || _waitInput != null) && now >= _waitUntil)
            {
                done = true;
                error = "timed out after " + (now - _pendingStart).ToString("0", CultureInfo.InvariantCulture) + " s";
            }
            if (!done) return;

            int id = _pendingId;
            _pendingId = 0;
            if (_shotPending != null && _shotPendingId == id)
            {
                if (error == null && File.Exists(_shotPending)) _shotReady = _shotPending;
                _shotPending = null;
            }
            _waitCallback = _waitIdle = _callbackDone = false;
            _waitInput = null;
            _callbackResult = null;

            string took = (now - _pendingStart).ToString("0.00", CultureInfo.InvariantCulture) + " s";
            Append(Close(id, error, took) + "\n", _pendingRemote);
            Ctx.Log.LogInfo("Bridge #" + id + ": " + BridgeCommand.OneLine(_pendingLine, 120) + " -> " +
                            (error == null ? "done in " + took : "error: " + error));
        }

        // The practice file's side (Modules/PracticeBridgeModule, the Dev
        // practice file): the run file's Dev build carries this bridge
        // alone, so an official run is driven without the practice file
        // (T-0693). Every practice tool's command, status and help line
        // comes through these; here they say nothing.
        protected virtual void TickMore() { }
        protected virtual bool PracticeBusy() { return false; }
        protected virtual void StatusMore(List<string> o) { }
        protected virtual void HelpMore(List<string> o) { }
        /// True when it is a command of the practice file's; waits and the
        /// reply (null = ok) come back like Dispatch's.
        protected virtual bool DispatchMore(string cmd, List<string> a, List<string> o, out bool waits, out string error)
        {
            waits = false;
            error = null;
            return false;
        }

        protected void WaitFor(float seconds)
        {
            _waitUntil = Time.realtimeSinceStartup + seconds;
        }

        protected void WaitIdle(float timeout)
        {
            _waitIdle = true;
            _idleFrames = 0;
            WaitFor(timeout);
        }

        protected Action<string> WaitCallback(float timeout)
        {
            _waitCallback = true;
            _callbackDone = false;
            _callbackResult = null;
            WaitFor(timeout);
            return delegate(string error)
            {
                _callbackResult = error;
                _callbackDone = true;
            };
        }

        // The command being run came from the live session (its output and
        // its shot go there).
        protected bool _running;

        protected void Append(string text, bool remote)
        {
            if (remote && _remote)
            {
                // Taken by the live module every 0.5 s; this cap is only for
                // a stalled module (chars - it caps bytes itself, LiveLink).
                if (_remoteOut.Length + text.Length > MaxRemoteOut)
                {
                    _remoteOut.Length = 0;
                    _remoteOut.Append(LiveLink.DroppedNote);
                }
                _remoteOut.Append(text);
            }
            try
            {
                if (File.Exists(_outPath) && new FileInfo(_outPath).Length > MaxOutBytes)
                {
                    string old = Path.Combine(_dir, "out.old.txt");
                    if (File.Exists(old)) File.Delete(old);
                    File.Move(_outPath, old);
                }
                File.AppendAllText(_outPath, text, new UTF8Encoding(false));
            }
            catch (Exception ex) { _lastError = "could not write out.txt: " + ex.Message; }
        }

        // ------------------------------------------------------------------
        // Commands

        private string Dispatch(string cmd, List<string> a, List<string> o, out bool waits)
        {
            waits = false;
            switch (cmd)
            {
                case "help": Help(o); return null;
                case "echo": o.Add(string.Join(" ", a.ToArray())); return null;
                case "status": return Status(o);
                case "player": return PlayerInfo(o);

                case "wait":
                {
                    float s;
                    if (a.Count < 1 || !BridgeCommand.TryParseFloat(a[0], out s)) return "wait <seconds>";
                    WaitFor(s);
                    waits = true;
                    return null;
                }
                case "waitidle":
                {
                    float s = DefaultWaitTimeout;
                    if (a.Count > 0 && !BridgeCommand.TryParseFloat(a[0], out s)) return "waitidle [timeout seconds]";
                    WaitIdle(s);
                    waits = true;
                    return null;
                }

                case "find":
                {
                    bool all = BridgeCommand.TakeFlag(a, "all");
                    int max = MaxOption(a, 100);
                    if (a.Count < 1) return "find <name part|*> [radius] [all] [max=N]";
                    float radius = 0f;
                    if (a.Count > 1 && !BridgeCommand.TryParseFloat(a[1], out radius)) return "radius must be a number";
                    return _probe.Find(a[0], radius, all, max, o);
                }
                case "type":
                {
                    bool all = BridgeCommand.TakeFlag(a, "all");
                    int max = MaxOption(a, 100);
                    if (a.Count < 1) return "type <Type> [radius] [all] [max=N]";
                    string note;
                    Type t = _probe.FindType(a[0], out note);
                    if (t == null) return note;
                    if (note != null) o.Add(note);
                    float radius = 0f;
                    if (a.Count > 1 && !BridgeCommand.TryParseFloat(a[1], out radius)) return "radius must be a number";
                    return _probe.FindByType(t, radius, all, max, o);
                }
                case "roots":
                {
                    int max = MaxOption(a, 60);
                    return _probe.Roots(a.Count > 0 ? a[0] : null, max, o);
                }
                case "types":
                {
                    int max = MaxOption(a, 50);
                    if (a.Count < 1) return "types <text> [max=N]";
                    return _probe.Types(a[0], max, o);
                }
                case "members":
                {
                    if (a.Count < 1) return "members <Type> [filter]";
                    string note;
                    Type t = _probe.FindType(a[0], out note);
                    if (t == null) return note;
                    if (note != null) o.Add(note);
                    return _probe.Members(t, a.Count > 1 ? a[1] : null, o);
                }

                case "inspect":
                {
                    if (a.Count < 1) return "inspect <target> [depth]";
                    object target; Type st;
                    string err = _probe.ResolveTarget(a[0], out target, out st);
                    if (err != null) return err;
                    if (st != null) return _probe.Fields(null, st, null, o);
                    int depth = 1;
                    if (a.Count > 1 && !int.TryParse(a[1], out depth)) return "depth must be a number";
                    return _probe.Inspect(target, depth, o);
                }
                case "fields":
                {
                    if (a.Count < 1) return "fields <target> [path]";
                    object target; Type st;
                    string err = _probe.ResolveTarget(a[0], out target, out st);
                    if (err != null) return err;
                    return _probe.Fields(target, st, a.Count > 1 ? a[1] : null, o);
                }
                case "get":
                {
                    if (a.Count < 2) return "get <target> <path>";
                    object target; Type st;
                    string err = _probe.ResolveTarget(a[0], out target, out st);
                    if (err != null) return err;
                    return _probe.Get(target, st, a[1], o);
                }
                case "set":
                {
                    if (a.Count < 3) return "set <target> <path> <value>";
                    object target; Type st;
                    string err = _probe.ResolveTarget(a[0], out target, out st);
                    if (err != null) return err;
                    Mark("set " + a[1]);
                    return _probe.Set(target, st, a[1], a[2], o);
                }
                case "call":
                {
                    if (a.Count < 2) return "call <target> <path.Method> [args...]";
                    object target; Type st;
                    string err = _probe.ResolveTarget(a[0], out target, out st);
                    if (err != null) return err;
                    Mark("call " + a[1]);
                    return _probe.Call(target, st, a[1], a.GetRange(2, a.Count - 2), Ctx.Runner, o);
                }
                case "destroy":
                {
                    if (a.Count < 1) return "destroy <target>";
                    object target; Type st;
                    string err = _probe.ResolveTarget(a[0], out target, out st);
                    if (err != null) return err;
                    Mark("destroy");
                    return _probe.Destroy(target, o);
                }

                case "fsm": return FsmCommand(a, o);
                case "press": case "hold": case "release": case "axis": case "input":
                    return InputCommand(cmd, a, o, out waits);
                case "notice": return NoticeCommand(a, o);
                case "uploads": return UploadsCommand(a, o);
                case "srcbox": return SrcBoxCommand(a, o);
                case "asked": return AskedCommand(a, o);
                case "setting": return SettingCommand(a, o);
                case "problems": case "problemtest": case "problemcounts": case "problemsend": return ProblemsCommand(cmd, a, o);
                case "tab": return TabCommand(a, o);
                case "shot":
                {
                    // Written at the end of the frame by Unity; the wait
                    // lets it land before the reply names it.
                    string name = a.Count > 0 ? a[0] : "shot-" + DateTime.Now.ToString("HHmmss");
                    foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
                    string path = Path.Combine(_dir, name + ".png");
                    try { Directory.CreateDirectory(_dir); } catch (Exception) { }
                    Application.CaptureScreenshot(path);
                    Mark("screenshot");
                    if (_running) { _shotPending = path; _shotPendingId = _count; }
                    WaitFor(1f);
                    waits = true;
                    o.Add("screenshot -> " + path + " (" + Screen.width + "x" + Screen.height + ")");
                    return null;
                }
                case "log": return LogCommand(a, o);
                case "newrun":
                {
                    RunModeModule rm = Host.Find<RunModeModule>();
                    if (rm == null) return "no run mode module";
                    string err = rm.StartNewGameFromBridge(string.Join(" ", a.ToArray()));
                    if (err != null) return err;
                    o.Add("run requested (the attempt-started line follows in the log)");
                    return null;
                }
                case "dump":
                {
                    DumpModule d = Host.Find<DumpModule>();
                    if (d == null) return "no dump module";
                    d.WriteDumps();
                    o.Add("dumps -> " + GameDumper.DumpDirectory);
                    return null;
                }
            }
            string more;
            if (DispatchMore(cmd, a, o, out waits, out more)) return more;
            return "unknown command '" + cmd + "' (help lists them)";
        }

        private static int MaxOption(List<string> a, int fallback)
        {
            string v = BridgeCommand.TakeOption(a, "max");
            int n;
            return v != null && int.TryParse(v, out n) && n > 0 ? n : fallback;
        }

        protected void Mark(string what)
        {
            Ctx.Practice.Mark("test bridge: " + what);
        }

        private static readonly string[] HelpLines =
        {
            "targets: #<handle> (from any listing) | player | camera | static:<Type> | a GameObject name or path",
            "paths: Component.field.sub[2].x - on a GameObject the first step is a component (GameObject = itself, Comp[1] = the 2nd); name[n] or name[<id>] picks a list item (a module by Id: OverlayPlugin._host._modules[upload])",
            "help | echo <text> | status | player",
            "wait <s> | waitidle [timeout]  - hold the queue (the game keeps running)",
            "find <name part|*> [radius] [all] [max=N]  - GameObjects, nearest first; all = inactive too",
            "type <Type> [radius] [all] [max=N]  - objects carrying that component",
            "roots [filter] [max=N] | types <text> | members <Type> [filter]",
            "inspect <target> [depth] | fields <target> [path] | get <target> <path>",
            "set <target> <path> <value> | call <target> <path.Method> [args] | destroy <target>   (practice)",
            "  values: numbers, true/false, enum names, x,y,z, null, #handle, @<target>::<path> (the object that stands there); an IEnumerator method starts as a coroutine",
            "notice [seconds] <text>   - text on the game screen for the player (1-30 s, 8 by default)",
            "uploads [on|off|restore]   - website uploads: read, set both sends, or put back what the first on|off of this session replaced; the answer names both switches before -> after",
            "setting [prefix.] | setting <id> [value|restore] | setting restore   - any declared setting (T-0958): list them (id = value, what it takes; a prefix such as game. lists those), read one, set it as a click would (on|off, a choice's word or its place, a number, up|down, click), or put back the value before this session's first change of it (restore: one, or every one changed)",
            "asked [on|off|restore]   - the one-time send question (Site.AskedToSend): read, set (off shows the dialog again; answers the old value), or restore the value before the session changed it",
            "problems [on|off|unasked|restore]   - automatic problem reports (T-0549): read the consent (asked, send, pending, held, offer, install id), set it (unasked shows the F2 question again), or restore the values before the session changed them",
            "problemtest <text>   - logs an ERROR line \"Problem test: <text>\" so the problem pipeline picks it up (a report is made after a few seconds, then sent when reports are on); problemcounts <text> answers how often it was seen and how many reports were made",
            "problemsend   - sends the open problem bundle now (closes it: the zip is built and uploaded within seconds; the bundle otherwise goes 10 min after its first problem or at game close)",
            "tab <name|close>   - open the F2 window on a tab (Practice, Runs, ...), or close the window",
            "shot [name]   - a screenshot into the bridge folder (a live session uploads it)",
            "log [n] [filter]   - the last n (40, at most 500) lines of BepInEx's LogOutput.log, only those containing filter",
            "press <action> [frames]   - the game's own input (Jump, Run, Crouch, Take, Fire1, Esc, ...): down next frame, held N frames (1), waits until released",
            "hold <action> [seconds] | release <action|all> | axis <name> <value> [seconds] | axis <name> off   - held until released / timed, no wait",
            "fsm <target> [path] [children]   - PlayMaker FSMs as text (states, transitions, actions' fields) into bridge/fsm/; target a PlayMakerFSM, a Fsm or a GameObject",
            "dump   - write the game dumps (the dump module) into the dumps folder",
            "newrun [category] [difficulty] [spawn]   - start an official new-game run of that category (id or name; none = the picked one) as the Runs tab's START RUN does; difficulty Peaceful / Normal / Hard / HardSurvival, spawn a marker or site name; what is not named is the category's remembered or suggested pick (no spawn at all: the first site); refused with the practice file loaded or an attempt open",
            "srcbox <src source> [seconds] [difficulty]   - open the speedrun.com send box over the game with a made-up finished run (source = category id/variable value id, as a category's src line; 600 s by default); needs the key and the Finished runs tick; ENTER in the box sends to speedrun.com for real",
            "input | input seen [clear]   - what is held; the action / axis names the game has read since the first input command",
        };

        private void Help(List<string> o)
        {
            o.AddRange(HelpLines);
            HelpMore(o);
        }

        private string Status(List<string> o)
        {
            o.Add("scene '" + SceneManager.GetActiveScene().name + "', frame " + Time.frameCount +
                  ", time " + Time.time.ToString("0.0", CultureInfo.InvariantCulture) +
                  ", timeScale " + Time.timeScale.ToString("0.##", CultureInfo.InvariantCulture));
            o.Add("player " + (Ctx.Player.Found ? ObjectProbe.Vec(Ctx.Player.Transform.position) : "not found"));
            o.Add("practice: " + (Ctx.Practice.Used ? Ctx.Practice.Reason + " (x" + Ctx.Practice.UseCount + ")" : "clean"));
            StatusMore(o);
            return null;
        }

        private string PlayerInfo(List<string> o)
        {
            if (!Ctx.Player.Found) return "no player";
            Transform t = Ctx.Player.Transform;
            o.Add(_probe.Format(t.root.gameObject) + " at " + ObjectProbe.Vec(t.position) +
                  ", yaw " + t.eulerAngles.y.ToString("0.#", CultureInfo.InvariantCulture) +
                  ", pitch " + Ctx.Bridge.GetLookPitch().ToString("0.#", CultureInfo.InvariantCulture));
            o.Add("in caves " + Ctx.Bridge.IsInCaves() + ", speed " + Ctx.Player.Speed.ToString("0.00", CultureInfo.InvariantCulture) +
                  " m/s, velocity " + ObjectProbe.Vec(Ctx.Player.Velocity));
            return null;
        }

        // The plugin's own log, as the MCP's log tool reads it on the
        // author's disk - a live session cannot (T-0490).
        private const int LogTailBytes = 512 * 1024;

        private string LogCommand(List<string> a, List<string> o)
        {
            int n = 40;
            if (a.Count > 0 && int.TryParse(a[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) a.RemoveAt(0);
            else n = 40;
            if (n < 1) n = 1;
            if (n > 500) n = 500;
            string filter = a.Count > 0 ? string.Join(" ", a.ToArray()) : null;

            string path = Path.Combine(BepInEx.Paths.BepInExRootPath, "LogOutput.log");
            string text;
            try
            {
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    long start = Math.Max(0L, fs.Length - LogTailBytes);
                    fs.Seek(start, SeekOrigin.Begin);
                    byte[] buf = new byte[fs.Length - start];
                    int read = 0;
                    while (read < buf.Length)
                    {
                        int k = fs.Read(buf, read, buf.Length - read);
                        if (k <= 0) break;
                        read += k;
                    }
                    text = Encoding.UTF8.GetString(buf, 0, read);
                }
            }
            catch (Exception ex) { return "could not read " + path + ": " + ex.Message; }

            string[] lines = text.Replace("\r", "").Split('\n');
            List<string> hits = new List<string>();
            for (int i = lines.Length - 1; i >= 0 && hits.Count < n; i--)
            {
                if (lines[i].Length == 0) continue;
                if (filter != null && lines[i].IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0) continue;
                hits.Add(lines[i]);
            }
            hits.Reverse();
            o.AddRange(hits);
            o.Add(hits.Count + " line(s)" + (filter != null ? " containing '" + filter + "'" : "") + " from the last " +
                  (LogTailBytes / 1024) + " KB of LogOutput.log");
            return null;
        }


        /// notice [seconds] <text>: on-screen text for the player (the MCP's
        /// notice tool). A command of its own, not a call on the overlay's
        /// object, so a live session may use it (the guard refuses that object).
        private string NoticeCommand(List<string> a, List<string> o)
        {
            float seconds; string text;
            if (!BridgeCommand.TryParseNotice(a, out seconds, out text)) return "notice [seconds] <text>";
            Ctx.Notice.Show(text, seconds);
            o.Add("notice shown for " + seconds.ToString("0.#", CultureInfo.InvariantCulture) + " s");
            return null;
        }


        protected bool SetupRefused(string what, out string text)
        {
            text = null;
            if (!Ctx.Run.Refuse("bridge", what)) return false;
            text = Ctx.Run.RefusedText(what);
            return true;
        }

        private string UploadsCommand(List<string> a, List<string> o)
        {
            RunUploadModule u = Host.Find<RunUploadModule>();
            if (u == null) return "no upload module";
            if (a.Count == 0) { o.Add("uploads: " + u.BridgeUploadsText()); return null; }
            bool restore = string.Equals(a[0], "restore", StringComparison.OrdinalIgnoreCase);
            bool on = false;
            if (!restore && !BridgeSetup.TryParseSwitch(a[0], out on)) return "uploads [on|off|restore]";
            string why;
            if (SetupRefused("the bridge's uploads switch", out why)) return why;
            Mark(restore ? "uploads restore" : "uploads " + BridgeSetup.Word(on));
            o.Add("uploads: " + (restore ? u.BridgeRestoreUploads() : u.BridgeSetUploads(on)));
            return null;
        }

        // Opens the speedrun.com send box over the game with a made-up finished run (T-1010): an official
        // finished run cannot be made over the bridge, and the box is the only way to the send. The box
        // still needs the key and the Finished runs tick; ENTER in it sends for real (no drafts on
        // speedrun.com), so a test send needs the author's OK and the runner deletes it after.
        private string SrcBoxCommand(List<string> a, List<string> o)
        {
            SrcSendModule src = Host.Find<SrcSendModule>();
            if (src == null) return "no speedrun.com send module";
            if (a.Count == 0) return "srcbox <src source category/variable-value> [seconds] [difficulty]";
            double sec = 600;
            if (a.Count > 1 && (!double.TryParse(a[1], NumberStyles.Float, CultureInfo.InvariantCulture, out sec) || sec <= 0 || sec > 360000))
                return "seconds: a number above 0";
            if (src.BoxOpen) return "the box is open already";
            long ms = (long)Math.Round(sec * 1000.0);
            TimeSpan t = TimeSpan.FromMilliseconds(ms);
            SrcSendModule.RunToSend run = new SrcSendModule.RunToSend
            {
                AttemptId = "bridge-" + DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture),
                Source = a[0],
                Category = "BRIDGE TEST",
                Difficulty = a.Count > 2 ? a[2] : "",
                TimerMs = ms,
                Time = ((int)t.TotalHours > 0 ? ((int)t.TotalHours).ToString(CultureInfo.InvariantCulture) + ":" : "") + t.Minutes.ToString("00", CultureInfo.InvariantCulture) + ":" + t.Seconds.ToString("00", CultureInfo.InvariantCulture) + "." + t.Milliseconds.ToString("000", CultureInfo.InvariantCulture),
                Day = SrcSend.Day((long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds),
            };
            Mark("speedrun.com send box with a made-up run");
            src.Open(run, true);
            o.Add(src.BoxOpen ? "send box open: " + run.Source + " " + run.Time + " (ENTER sends to " + (SrcSend.Api == SrcSend.RealApi ? "speedrun.com for real" : "the stand-in " + SrcSend.Api) + ")"
                              : "the box did not open (key, Finished runs tick or source; see the SrcSend log line)");
            return null;
        }

        private string AskedCommand(List<string> a, List<string> o)
        {
            RunUploadModule u = Host.Find<RunUploadModule>();
            if (u == null) return "no upload module";
            if (a.Count == 0) { o.Add("asked " + BridgeSetup.Word(u.BridgeAsked)); return null; }
            bool restore = string.Equals(a[0], "restore", StringComparison.OrdinalIgnoreCase);
            bool on = false;
            if (!restore && !BridgeSetup.TryParseSwitch(a[0], out on)) return "asked [on|off|restore]  (off shows the send question again)";
            string why;
            if (SetupRefused("the bridge's send-question switch", out why)) return why;
            Mark(restore ? "send question restore" : "send question " + BridgeSetup.Word(on));
            o.Add(restore ? u.BridgeRestoreAsked() : u.BridgeSetAsked(on));
            return null;
        }

        // The first value of each setting this session changed through `setting`, for restore.
        private readonly Dictionary<string, float> _settingBefore = new Dictionary<string, float>(StringComparer.Ordinal);
        private readonly List<string> _settingOrder = new List<string>();

        private string SettingCommand(List<string> a, List<string> o)
        {
            SettingsRegistry reg = Ctx.Settings;
            string id, value;
            int what = SettingText.Parse(a, out id, out value);
            switch (what)
            {
                case SettingText.List:
                {
                    int n = 0;
                    for (int i = 0; i < reg.SettingCount; i++)
                    {
                        Setting s = reg.SettingAt(i);
                        if (!reg.IsLive(s) || !SettingText.Listed(s.Def.Id, id)) continue;
                        o.Add(s.Def.Id + " = " + reg.ValueText(s) + "   (" + s.Def.Kind + ", " + reg.TakesText(s) + (s.Def.Label != null && s.Def.Label.Length > 0 ? ", \"" + s.Def.Label + "\"" : "") + (reg.IsShown(s) ? "" : ", not shown now") + ")");
                        n++;
                    }
                    o.Add(n + " setting(s)");
                    return null;
                }
                case SettingText.Read:
                {
                    Setting s = reg.Find(id);
                    if (!reg.IsLive(s)) return "no setting '" + id + "' (setting lists them)";
                    o.Add(id + " = " + reg.ValueText(s) + "   (takes " + reg.TakesText(s) + ")");
                    return null;
                }
                case SettingText.Set:
                case SettingText.Restore:
                {
                    Setting s = reg.Find(id);
                    if (!reg.IsLive(s)) return "no setting '" + id + "' (setting lists them)";
                    string why;
                    if (SetupRefused("the bridge's setting command", out why)) return why;
                    // as a click: a row its page does not show now (no picked value, the practice file not
                    // loaded, its feature off) takes no value
                    if (what == SettingText.Set && !reg.IsShown(s)) return id + ": not shown now (its page, scope or feature hides it)";
                    string before = reg.ValueText(s);
                    float raw = what == SettingText.Set && reg.HoldsValue(s) ? reg.RawValue(s) : 0f;   // the stored value, not the shown words
                    string err;
                    if (what == SettingText.Restore)
                    {
                        float first;
                        if (!_settingBefore.TryGetValue(id, out first)) return "nothing to restore for " + id + " (not changed through setting in this game session)";
                        err = reg.SetRaw(s, first);
                    }
                    else err = reg.SetText(s, value);
                    if (err != null)
                    {
                        // a held row keeps its first value for a retry; one that can never take it is forgotten
                        if (what == SettingText.Restore && !reg.IsHeld(s)) { _settingBefore.Remove(id); _settingOrder.Remove(id); }
                        return id + ": " + err;
                    }
                    if (what == SettingText.Restore) { _settingBefore.Remove(id); _settingOrder.Remove(id); }
                    else if (!_settingBefore.ContainsKey(id) && reg.HoldsValue(s))
                    {
                        _settingBefore[id] = raw;
                        _settingOrder.Add(id);
                    }
                    Mark("setting " + id);
                    Ctx.Log.LogInfo("Bridge: setting " + id + " " + before + " -> " + reg.ValueText(s) + (what == SettingText.Restore ? " (restored)." : "."));
                    o.Add(id + " " + before + " -> " + reg.ValueText(s));
                    return null;
                }
                case SettingText.RestoreAll:
                {
                    if (_settingOrder.Count == 0) { o.Add("nothing to restore (no setting changed through setting in this game session)"); return null; }
                    string why;
                    if (SetupRefused("the bridge's setting command", out why)) return why;
                    for (int i = _settingOrder.Count - 1; i >= 0; i--)
                    {
                        string sid = _settingOrder[i];
                        Setting s = reg.Find(sid);
                        string before = s != null ? reg.ValueText(s) : "?";
                        string err = reg.IsLive(s) ? reg.SetRaw(s, _settingBefore[sid]) : "dropped";
                        // only a held (greyed) row can take its value later; anything else never will
                        bool retry = err != null && reg.IsLive(s) && reg.IsHeld(s);
                        o.Add(sid + " " + (err == null ? before + " -> " + reg.ValueText(s) : (retry ? "not restored (kept for a retry): " : "not restored: ") + err));
                        if (retry) continue;   // its first value stays: `setting restore` again once the row is free
                        if (err == null) Ctx.Log.LogInfo("Bridge: setting " + sid + " " + before + " -> " + reg.ValueText(s) + " (restored).");
                        _settingBefore.Remove(sid);
                        _settingOrder.RemoveAt(i);
                    }
                    Mark("setting restore");
                    return null;
                }
            }
            return SettingText.Usage;
        }

        private string ProblemsCommand(string cmd, List<string> a, List<string> o)
        {
            ProblemReportModule p = Host.Find<ProblemReportModule>();
            if (p == null) return "no problem report module";
            if (cmd == "problemsend") { o.Add(p.BridgeSendBundle()); return null; }
            if (cmd == "problemtest" || cmd == "problemcounts")
            {
                if (a.Count == 0) return cmd + " <text>";
                string text = string.Join(" ", a.ToArray());
                if (cmd == "problemcounts") { o.Add(p.BridgeCounts(text)); return null; }
                p.BridgeRaise(text);
                o.Add("raised an ERROR line: Problem test: " + text);
                return null;
            }
            if (a.Count == 0) { o.Add("problems: " + p.BridgeText()); return null; }
            string word = a[0].ToLowerInvariant();
            bool restore = word == "restore";
            if (!restore && word != "on" && word != "off" && word != "unasked") return "problems [on|off|unasked|restore]";
            string why;
            if (SetupRefused("the bridge's problem reports switch", out why)) return why;
            Mark("problems " + word);
            o.Add("problems: " + (restore ? p.BridgeRestore() : p.BridgeSet(word)));
            return null;
        }

        private string TabCommand(List<string> a, List<string> o)
        {
            MainWindowModule main = Host.Find<MainWindowModule>();
            if (main == null) return "no main window";
            if (a.Count < 1) return "tab <name|close>";
            string want = string.Join(" ", a.ToArray());
            if (string.Equals(want, "close", StringComparison.OrdinalIgnoreCase))
            {
                bool was = main.PanelOpen;
                Host.CloseAllPanels();
                Ctx.Log.LogInfo("Bridge setup: closed the window.");
                o.Add(was ? "window closed" : "window was not open");
                return null;
            }
            List<OverlayModule> tabs = Host.Tabs();
            List<string> ids = new List<string>(), titles = new List<string>();
            for (int i = 0; i < tabs.Count; i++) { ids.Add(tabs[i].Id); titles.Add(tabs[i].TabTitle); }
            int at = BridgeSetup.MatchName(ids, titles, want);
            if (at < 0)
                return "no single tab '" + want + "'. Tabs: " + string.Join(", ", titles.ToArray()) + "; or close";
            main.OpenAt(tabs[at]);
            Ctx.Log.LogInfo("Bridge setup: opened the " + tabs[at].TabTitle + " tab.");
            o.Add("opened the " + tabs[at].TabTitle + " tab");
            return null;
        }


        private string FsmCommand(List<string> a, List<string> o)
        {
            bool children = a.Remove("children");
            if (a.Count < 1) return "fsm <target> [path] [children]";
            object target; Type st;
            string err = _probe.ResolveTarget(a[0], out target, out st);
            if (err != null) return err;
            if (a.Count > 1)
            {
                object v; Type vt;
                err = _probe.Walk(target, st, a[1], out v, out vt);
                if (err != null) return err;
                target = v;
            }
            List<Component> fsms = FsmExport.Collect(target, children);
            if (fsms.Count == 0) return "no PlayMakerFSM there (children looks below a GameObject)";
            string dir = Path.Combine(_dir, "fsm");
            Directory.CreateDirectory(dir);
            foreach (Component pm in fsms)
            {
                int states, actions;
                string text = FsmExport.Write(pm, out states, out actions);
                string name = pm.gameObject.name + "-" + FsmExport.FsmName(pm);
                foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
                string path = Path.Combine(dir, name + ".txt");
                File.WriteAllText(path, text, new UTF8Encoding(false));
                o.Add(states + " state(s), " + actions + " action(s) -> " + path);
            }
            return null;
        }

        // The game's own input (Game/InputInject): the reads every script
        // and PlayMaker action makes see the press, from the next frame.
        private string InputCommand(string cmd, List<string> a, List<string> o, out bool waits)
        {
            waits = false;
            string err = InputInject.Install(Ctx.Log, OverlayPlugin.PluginGuid);
            if (err != null) return "input injection unavailable: " + err;
            int frame = Time.frameCount;
            float now = Time.realtimeSinceStartup;
            InjectedInputs s = InputInject.State;

            if (cmd == "input")
            {
                if (a.Count > 0 && a[0] == "seen")
                {
                    InputInject.DescribeSeen(o);
                    if (a.Count > 1 && a[1] == "clear") { InputInject.ClearSeen(); o.Add("(cleared)"); }
                    return null;
                }
                s.Describe(frame, now, o);
                return null;
            }
            if (a.Count == 0) return cmd + " needs a name (help)";
            string name = a[0];
            float sec;

            switch (cmd)
            {
                case "press":
                {
                    int frames = 1;
                    if (a.Count > 1 && (!int.TryParse(a[1], out frames) || frames < 1)) return "press <action> [frames >= 1]";
                    s.Press(name, frame, frames);
                    _waitInput = name;
                    WaitFor(30f);
                    waits = true;
                    Mark("input " + name);
                    o.Add("pressing " + name + " from frame " + (frame + 1) + " for " + frames + " frame(s)");
                    return null;
                }
                case "hold":
                    sec = 0f;
                    if (a.Count > 1 && !BridgeCommand.TryParseFloat(a[1], out sec)) return "hold <action> [seconds]";
                    s.Hold(name, frame, sec, now);
                    Mark("input " + name);
                    o.Add("holding " + name + " from frame " + (frame + 1) + (sec > 0f ? " for " + sec + " s" : " until released"));
                    return null;
                case "release":
                    if (name == "all") { o.Add("released " + s.ReleaseAll(frame) + " input(s)"); return null; }
                    if (!s.Release(name, frame)) return "nothing held as '" + name + "' (input lists what is)";
                    o.Add("released " + name + " (up on frame " + (frame + 1) + ")");
                    return null;
                default: // axis
                {
                    if (a.Count > 1 && a[1] == "off")
                    {
                        if (!s.Release(name, frame)) return "no axis '" + name + "' set";
                        o.Add("axis " + name + " back to the real input");
                        return null;
                    }
                    float v;
                    if (a.Count < 2 || !BridgeCommand.TryParseFloat(a[1], out v)) return "axis <name> <value> [seconds] | axis <name> off";
                    sec = 0f;
                    if (a.Count > 2 && !BridgeCommand.TryParseFloat(a[2], out sec)) return "axis <name> <value> [seconds]";
                    s.SetAxis(name, v, frame, sec, now);
                    Mark("input " + name);
                    o.Add("axis " + name + " = " + v + " from frame " + (frame + 1) + (sec > 0f ? " for " + sec + " s" : " until off"));
                    return null;
                }
            }
        }

    }
}
