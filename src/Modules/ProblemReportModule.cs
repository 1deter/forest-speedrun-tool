using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // Automatic problem reports (T-0549; author, 2026-12-03 / 12-04).
    //
    // A problem is an ERROR line in our log (Module disabled after
    // throwing, Awake threw, ...), a Unity error line, or a native crash
    // folder found at the next launch. Each is told apart by a fingerprint
    // (Data/ProblemReports): the first ProblemRules.UploadsPerProblem times
    // a problem happens on an install a report zip is made (this session's
    // logs, the config without the site token, a problem.txt with the
    // state), later ones are only counted.
    //
    // With the runner's yes (a second question beside the send-runs one,
    // off until answered) the zip goes to forest.deter.cloud
    // (POST /api/problems; the site holds the Discord webhook), through a
    // pending folder and a coroutine like RunUploadModule's: 200 sent, 400 /
    // 413 refused for good (problems/refused with the reason), anything else
    // retried with a growing delay. Without it the zip is held on this PC
    // (problems/held: up to 20 from the last 30 days) and offered once when
    // the runner turns reports on.
    //
    // Writes no game state - not practice-only.
    // ------------------------------------------------------------------
    public sealed class ProblemReportModule : OverlayModule
    {
        public override ModuleKind Kind { get { return ModuleKind.Core; } }

        public override string Id { get { return "problems"; } }
        public override string DisplayName { get { return "Problem reports"; } }

        private const float RequestTimeout = 30f;
        private const float BuildGap = 5f;           // one report built every 5 s at most
        private const float EmptyQueueRecheck = 60f;
        private const int MaxQueued = 200;
        private const int MaxToBuild = 20;
        private const long MaxTail = ProblemRules.ZipCapBytes;

        private ConfigEntry<bool> _send, _asked, _offered;
        private ConfigEntry<string> _installId;
        private string _root, _pendingDir, _heldDir, _refusedDir, _ledgerPath, _crashesPath;
        private ProblemLedger _ledger = new ProblemLedger();
        private bool _ledgerDirty;
        private float _nextLedgerSave;
        private RunUploadModule _upload;
        private bool _uploadLooked;

        private Listener _listener;
        private readonly List<string[]> _drained = new List<string[]>();

        private sealed class Item
        {
            public string Fingerprint, Summary, Text, Level, CrashDir;
            public int Count;
        }

        private readonly List<Item> _toBuild = new List<Item>();
        private float _nextBuild;
        private float _crashCheckAt;
        private bool _crashChecked;
        private int _seq;

        private bool _busy;
        private float _nextTry;
        private int _failures;
        private string _state = "";

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            // Off until the runner answers (T-0549: a second question beside the send-runs one).
            _send = ctx.Config.Bind("Site", "SendProblems", false,
                "Send a report (your logs and settings, no save files) to the developer when the tool hits a problem.");
            _asked = ctx.Config.Bind("Site", "AskedToSendProblems", false,
                "The one-time question in the F2 window (send problem reports?) has been answered.");
            _offered = ctx.Config.Bind("Site", "HeldProblemsOffered", false,
                "The offer to send the problems held on this PC while reports were off has been answered.");
            _installId = ctx.Config.Bind("Site", "InstallId", "",
                "Made once per install and sent with problem reports so repeats from one PC are told apart. Not your runner token.");
            if (string.IsNullOrEmpty(_installId.Value)) _installId.Value = "i-" + Guid.NewGuid().ToString("N").Substring(0, 20);

            _root = Path.Combine(ctx.ConfigDirectory, "problems");
            _pendingDir = Path.Combine(_root, "pending");
            _heldDir = Path.Combine(_root, "held");
            _refusedDir = Path.Combine(_root, "refused");
            _ledgerPath = Path.Combine(_root, "ledger.txt");
            _crashesPath = Path.Combine(_root, "crashes.txt");
            try
            {
                if (File.Exists(_ledgerPath)) _ledger = ProblemLedger.Parse(File.ReadAllText(_ledgerPath, Encoding.UTF8));
            }
            catch (Exception ex) { Ctx.Log.LogWarning("Problems: could not read the problem counts: " + ex.Message); }

            _state = SendOn ? "on" : "off";
            _nextTry = Time.unscaledTime + 15f;
            _crashCheckAt = Time.unscaledTime + 12f;   // not in the startup rush
            _listener = new Listener();
            BepInEx.Logging.Logger.Listeners.Add(_listener);
            Ctx.Log.LogInfo("Problems: reports " + (SendOn ? "on" : "off") + ", " + _ledger.Rows + " known problem(s), install " + _installId.Value + ".");
        }

        public override void Shutdown()
        {
            if (_listener != null) BepInEx.Logging.Logger.Listeners.Remove(_listener);
            SaveLedger();
        }

        // --- consent (the F2 window's second question, the Runs tab's switch) --------

        public bool SendOn { get { return _send != null && _send.Value; } }
        public bool NeedsAnswer { get { return _asked != null && !_asked.Value; } }

        public void Answer(bool yes)
        {
            _asked.Value = true;
            _send.Value = yes;
            _nextTry = 0f;
            _state = yes ? "on" : "off";
            _heldChecked = 0f;
            Ctx.Log.LogInfo("Problems: one-time question answered - " +
                            (yes ? "problem reports are sent." : "problem reports are not sent."));
            if (yes) NoteHeld();
        }

        // --- reading the log ---------------------------------------------------------

        public override void Tick()
        {
            float now = Time.unscaledTime;
            if (!_crashChecked && now >= _crashCheckAt) { _crashChecked = true; CheckCrashes(); }

            _drained.Clear();
            _listener.Drain(_drained);
            for (int i = 0; i < _drained.Count; i++) OnProblem(_drained[i][0], _drained[i][1]);

            TakeDone();
            if (_toBuild.Count > 0 && !_building && now >= _nextBuild)
            {
                _nextBuild = now + BuildGap;
                Item it = _toBuild[0];
                _toBuild.RemoveAt(0);
                StartBuild(it);
            }

            if (_ledgerDirty && now >= _nextLedgerSave) SaveLedger();
            TickHeld(now);
            TickSend(now);
        }

        /// A problem line: counted, and a report made while the cap allows
        /// and somebody can use it (sent, or held for the offer).
        private void OnProblem(string level, string text)
        {
            string fp = ProblemRules.Fingerprint(text);
            string summary = ProblemRules.Summary(level.ToUpperInvariant(), text);
            Add(fp, summary, text, level.ToUpperInvariant(), null);
        }

        private void Add(string fp, string summary, string text, string level, string crashDir)
        {
            int count = _ledger.Seen(fp, summary, DateTime.UtcNow);
            _ledgerDirty = true;
            if (!_ledger.CanMake(fp) || !Wanted()) return;
            for (int i = 0; i < _toBuild.Count; i++) if (_toBuild[i].Fingerprint == fp) return;
            if (_toBuild.Count >= MaxToBuild) return;
            Item it = new Item();
            it.Fingerprint = fp; it.Summary = summary; it.Text = text; it.Level = level; it.CrashDir = crashDir; it.Count = count;
            _toBuild.Add(it);
        }

        /// A report is worth making when it can go (on), or be offered later
        /// (off, and the offer not answered yet).
        private bool Wanted()
        {
            return SendOn || !_offered.Value;
        }

        // --- a native crash found at the next launch ----------------------------------

        private void CheckCrashes()
        {
            try
            {
                string gameRoot = Paths.GameRootPath;
                if (string.IsNullOrEmpty(gameRoot) || !Directory.Exists(gameRoot)) return;
                List<string> seen = new List<string>();
                if (File.Exists(_crashesPath)) seen.AddRange(File.ReadAllLines(_crashesPath, Encoding.UTF8));

                List<string> fresh = new List<string>();
                string[] dirs = Directory.GetDirectories(gameRoot);
                for (int i = 0; i < dirs.Length; i++)
                {
                    string name = Path.GetFileName(dirs[i]);
                    DateTime start;
                    if (!CrashFolders.TryParse(name, out start) || seen.Contains(name)) continue;
                    if (!File.Exists(Path.Combine(dirs[i], "crash.dmp")) && !File.Exists(Path.Combine(dirs[i], "error.log"))) continue;
                    fresh.Add(name);
                }
                if (fresh.Count == 0) return;
                fresh.Sort(StringComparer.Ordinal);   // the stamp sorts as text: oldest first

                // Every folder is remembered; the newest few (and only the last
                // HeldDays) are reported.
                DateTime limit = DateTime.Now.AddDays(-ProblemRules.HeldDays);
                int first = Math.Max(0, fresh.Count - 3);
                for (int i = first; i < fresh.Count; i++)
                {
                    DateTime start;
                    CrashFolders.TryParse(fresh[i], out start);
                    if (start < limit) continue;
                    string dir = Path.Combine(gameRoot, fresh[i]);
                    string line = CrashLine(dir);
                    Ctx.Log.LogInfo("Problems: native crash folder " + fresh[i] + " found" + (line.Length > 0 ? " (" + line + ")" : "") + ".");
                    string text = "native crash" + (line.Length > 0 ? " " + line : "");
                    Add(ProblemRules.Fingerprint("CRASH " + text), ProblemRules.Summary("CRASH", text), text, "CRASH", dir);
                }
                seen.AddRange(fresh);
                Directory.CreateDirectory(_root);
                File.WriteAllLines(_crashesPath, seen.ToArray(), new UTF8Encoding(false));
            }
            catch (Exception ex) { Ctx.Log.LogWarning("Problems: crash folders not looked at: " + ex.Message); }
        }

        /// The line of Unity's error.log that names the exception, if any.
        private static string CrashLine(string dir)
        {
            try
            {
                string path = Path.Combine(dir, "error.log");
                if (!File.Exists(path)) return "";
                string[] lines = File.ReadAllLines(path);
                for (int i = 0; i < lines.Length && i < 200; i++)
                {
                    string l = lines[i];
                    if (l.IndexOf("EXCEPTION", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        l.IndexOf("Exception code", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        l.IndexOf("ACCESS_VIOLATION", StringComparison.OrdinalIgnoreCase) >= 0)
                        return ProblemRules.OneLine(l.Trim(), 120);
                }
            }
            catch (Exception) { }
            return "";
        }

        // --- making a report -----------------------------------------------------------

        // A report is built in two halves (T-0549 checker): this thread gathers
        // what needs Unity (the report text, the file names) and reserves the
        // count; a plain worker thread then reads the files, cuts the logs to
        // the cap and writes the zip - no Unity API there, the main thread
        // only sees the result in Tick.
        private sealed class Job
        {
            public Item It;
            public bool ToSend;
            public string Dir, Stem;
            public DateTime NowUtc;
            public byte[] Report;
            public readonly List<string[]> Files = new List<string[]>();   // path, name in the zip
            public string ConfigPath;
            public string Error;
            public int FileCount;
            public long Bytes, WorkerMs, MainMs;
            public bool Fits = true;
            public readonly List<string> Skipped = new List<string>();
        }

        private readonly object _doneLock = new object();
        private readonly List<Job> _done = new List<Job>();
        private volatile bool _building;
        private bool _pendingDropTold;

        private void StartBuild(Item it)
        {
            Stopwatch clock = Stopwatch.StartNew();
            try
            {
                if (!_ledger.CanMake(it.Fingerprint) || !Wanted()) return;
                Job j = new Job();
                j.It = it;
                j.ToSend = SendOn;
                j.Dir = j.ToSend ? _pendingDir : _heldDir;
                Directory.CreateDirectory(j.Dir);
                if (Ctx.Logs != null) Ctx.Logs.CopyNew();

                j.NowUtc = DateTime.UtcNow;
                j.Report = new UTF8Encoding(false).GetBytes(ReportText(it, j.NowUtc));
                j.Stem = j.NowUtc.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) + "_" +
                         (_seq++).ToString("000", CultureInfo.InvariantCulture) + "_" + it.Fingerprint;
                if (Ctx.Logs != null && Directory.Exists(Ctx.Logs.Folder))
                {
                    string[] logs = Directory.GetFiles(Ctx.Logs.Folder, "*.log");
                    Array.Sort(logs, StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < logs.Length; i++) j.Files.Add(new string[] { logs[i], "logs/" + Path.GetFileName(logs[i]) });
                }
                if (it.CrashDir != null)
                {
                    j.Files.Add(new string[] { Path.Combine(it.CrashDir, "error.log"), "crash/error.log" });
                    j.Files.Add(new string[] { Path.Combine(it.CrashDir, CrashFolders.KeptLogName), "crash/" + CrashFolders.KeptLogName });
                    j.Files.Add(new string[] { Path.Combine(it.CrashDir, CrashFolders.KeptUnityLogName), "crash/" + CrashFolders.KeptUnityLogName });
                }
                j.Files.Add(new string[] { Path.Combine(Application.dataPath, "output_log.txt"), "unity/output_log.txt" });
                j.ConfigPath = Path.Combine(Paths.ConfigPath, OverlayPlugin.PluginGuid + ".cfg");

                // The count is taken and saved now, so a crash a moment later
                // (or a second line of the same problem while the worker runs)
                // cannot make a fourth report; a failed build gives it back.
                _ledger.Made(it.Fingerprint);
                SaveLedger();
                j.MainMs = clock.ElapsedMilliseconds;
                _building = true;
                Thread worker = new Thread(delegate() { RunJob(j); });
                worker.IsBackground = true;
                worker.Name = "ForestOverlay problem report";
                worker.Start();
            }
            catch (Exception ex)
            {
                _building = false;
                Ctx.Log.LogWarning("Problems: could not make a report of '" + it.Summary + "': " + ex.Message);
            }
        }

        /// The worker thread: files in, zip out. Touches no Unity API and no log.
        private void RunJob(Job j)
        {
            Stopwatch clock = Stopwatch.StartNew();
            try
            {
                List<ZipItem> items = new List<ZipItem>();
                items.Add(new ZipItem("problem.txt", j.Report, false));
                ReportSink sink = delegate(string name, byte[] data, DateTime modified) { items.Add(new ZipItem(name, data, true)); };
                for (int i = 0; i < j.Files.Count; i++) ReportFiles.AddFile(sink, j.Files[i][0], j.Files[i][1], MaxTail, 0, j.Skipped);
                try
                {
                    if (File.Exists(j.ConfigPath))
                    {
                        string text = Encoding.UTF8.GetString(ReportFiles.ReadTail(j.ConfigPath, 1024 * 1024));
                        items.Add(new ZipItem("config/" + OverlayPlugin.PluginGuid + ".cfg", new UTF8Encoding(false).GetBytes(ProblemRules.RedactConfig(text)), false));
                    }
                }
                catch (Exception ex) { j.Skipped.Add("config (" + ex.Message + ")"); }

                j.Fits = ProblemRules.Fit(items, ProblemRules.ZipCapBytes);

                string zip = Path.Combine(j.Dir, j.Stem + ".zip");
                string tmp = zip + ".tmp";
                using (FileStream fs = new FileStream(tmp, FileMode.Create, FileAccess.Write))
                using (ZipWriter w = new ZipWriter(fs))
                {
                    DateTime stamp = DateTime.Now;
                    for (int i = 0; i < items.Count; i++) w.Add(items[i].Name, items[i].Data, stamp);
                    w.Finish();
                }

                ProblemMeta m = new ProblemMeta();
                m.Fingerprint = j.It.Fingerprint; m.Summary = j.It.Summary; m.Count = j.It.Count;
                m.Version = OverlayPlugin.PluginVersion; m.CreatedUtc = j.NowUtc;
                File.WriteAllText(zip + ".meta", m.Write(), new UTF8Encoding(false));
                if (File.Exists(zip)) File.Delete(zip);
                File.Move(tmp, zip);
                j.FileCount = items.Count;
                j.Bytes = new FileInfo(zip).Length;
            }
            catch (Exception ex) { j.Error = ex.Message; }
            j.WorkerMs = clock.ElapsedMilliseconds;
            lock (_doneLock) { _done.Add(j); }
        }

        /// Main thread, every Tick: what the worker finished.
        private void TakeDone()
        {
            Job j = null;
            lock (_doneLock)
            {
                if (_done.Count > 0) { j = _done[0]; _done.RemoveAt(0); }
            }
            if (j == null) return;
            _building = false;
            _nextBuild = Time.unscaledTime + BuildGap;
            if (j.Error != null)
            {
                _ledger.Unmake(j.It.Fingerprint);
                SaveLedger();
                Ctx.Log.LogWarning("Problems: could not make a report of '" + j.It.Summary + "': " + j.Error);
                return;
            }
            _nextTry = 0f;
            if (!j.Fits) Ctx.Log.LogWarning("Problems: the report of " + j.It.Fingerprint + " is over " + (ProblemRules.ZipCapBytes >> 20) + " MB even with the logs cut.");
            if (j.Skipped.Count > 0) Ctx.Log.LogWarning("Problems: left out of " + j.Stem + ".zip: " + string.Join(", ", j.Skipped.ToArray()));
            Ctx.Log.LogInfo("Problems: report " + j.Stem + ".zip (" + j.FileCount + " files, " + (j.Bytes / 1024) + " KB) " +
                            (j.ToSend ? "queued to send" : "held on this PC (reports are off)") + " - " + j.It.Summary +
                            " [built in " + (j.MainMs + j.WorkerMs) + " ms: " + j.MainMs + " ms on the game thread, " + j.WorkerMs + " ms on the worker]");
            if (j.ToSend) PrunePending(); else PruneHeld();
        }

        /// A site that stays down must not fill the disk: the oldest pending
        /// reports go beyond the count and size caps (told once a session).
        private void PrunePending()
        {
            try
            {
                if (!Directory.Exists(_pendingDir)) return;
                string[] zips = Directory.GetFiles(_pendingDir, "*.zip");
                Array.Sort(zips, StringComparer.Ordinal);
                List<ProblemRules.PendingFile> files = new List<ProblemRules.PendingFile>(zips.Length);
                for (int i = 0; i < zips.Length; i++) files.Add(new ProblemRules.PendingFile(zips[i], new FileInfo(zips[i]).Length));
                List<string> drop = ProblemRules.PendingToDrop(files, ProblemRules.PendingMaxFiles, ProblemRules.PendingMaxBytes);
                for (int i = 0; i < drop.Count; i++) DeleteReport(drop[i]);
                if (drop.Count > 0 && !_pendingDropTold)
                {
                    _pendingDropTold = true;
                    Ctx.Log.LogWarning("Problems: " + drop.Count + " oldest unsent report(s) dropped - at most " + ProblemRules.PendingMaxFiles +
                                       " files / " + (ProblemRules.PendingMaxBytes >> 20) + " MB wait to send (told once; later drops are silent).");
                }
            }
            catch (Exception ex) { Ctx.Log.LogWarning("Problems: could not trim the unsent reports: " + ex.Message); }
        }

        private string ReportText(Item it, DateTime nowUtc)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("Problem report (automatic)\n");
            sb.Append("Summary: ").Append(it.Summary).Append('\n');
            sb.Append("Fingerprint: ").Append(it.Fingerprint).Append('\n');
            sb.Append("Times on this install so far: ").Append(it.Count).Append('\n');
            sb.Append("Reports made of it (this one included): ").Append(_ledger.MadeCount(it.Fingerprint) + 1)
              .Append(" of ").Append(ProblemRules.UploadsPerProblem).Append('\n');
            sb.Append("Plugin: v").Append(OverlayPlugin.PluginVersion).Append('\n');
            sb.Append("Practice file: ").Append(PracticePack.ReportWords)
              .Append(PracticePack.FileVersion != null ? " (v" + PracticePack.FileVersion + ")" : "").Append('\n');
            sb.Append("Made (UTC): ").Append(nowUtc.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("Install: ").Append(_installId.Value).Append('\n');
            sb.Append("Reports on when made: ").Append(SendOn ? "yes" : "no (held on the PC, offered later)").Append('\n');
            try
            {
                sb.Append("Profile: ").Append(Host != null ? Host.Profile.ToString() : "?").Append('\n');
                sb.Append("Modules: ").Append(Host != null ? string.Join(", ", Host.ModuleNames()) : "?").Append('\n');
                sb.Append("Unity: ").Append(Application.unityVersion).Append('\n');
                sb.Append("OS: ").Append(SystemInfo.operatingSystem).Append('\n');
                sb.Append("GPU: ").Append(SystemInfo.graphicsDeviceName).Append(" (").Append(SystemInfo.graphicsDeviceVersion).Append(")\n");
                sb.Append("CPU: ").Append(SystemInfo.processorType).Append(", RAM ").Append(SystemInfo.systemMemorySize).Append(" MB\n");
                sb.Append("Screen: ").Append(Screen.width).Append("x").Append(Screen.height).Append('\n');
                sb.Append("Time since game start: ").Append(Time.realtimeSinceStartup.ToString("F0", CultureInfo.InvariantCulture)).Append(" s\n");
                sb.Append("Scene: ").Append(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name).Append('\n');
                if (Ctx.Player != null && Ctx.Player.Found)
                {
                    Vector3 p = Ctx.Player.Transform.position;
                    sb.Append("Player: (").Append(p.x.ToString("F1", CultureInfo.InvariantCulture)).Append(", ")
                      .Append(p.y.ToString("F1", CultureInfo.InvariantCulture)).Append(", ")
                      .Append(p.z.ToString("F1", CultureInfo.InvariantCulture)).Append(')');
                    if (Ctx.Bridge != null) sb.Append(Ctx.Bridge.IsInCaves() ? ", in a cave" : ", outside");
                    sb.Append('\n');
                }
                else sb.Append("Player: not found (menu or loading)\n");
                if (Ctx.Practice != null)
                    sb.Append("Practice marker: ").Append(Ctx.Practice.AnyOn ? Ctx.Practice.OnLabel.text : "none").Append('\n');
            }
            catch (Exception ex) { sb.Append("(state not read: ").Append(ex.Message).Append(")\n"); }
            if (it.CrashDir != null)
            {
                sb.Append("Crash folder: ").Append(Path.GetFileName(it.CrashDir)).Append('\n');
                try
                {
                    string dmp = Path.Combine(it.CrashDir, "crash.dmp");
                    if (File.Exists(dmp)) sb.Append("crash.dmp: ").Append(new FileInfo(dmp).Length / 1024).Append(" KB (not in this report; it is on the runner's PC)\n");
                }
                catch (Exception) { }
            }
            sb.Append("Not included: save files, savestates, spots and runs.\n");
            sb.Append("\nThe line:\n").Append(it.Text).Append('\n');
            return sb.ToString();
        }

        // --- held reports and the offer -------------------------------------------------

        private readonly List<ProblemMeta> _held = new List<ProblemMeta>();
        private float _heldChecked;
        private int _heldShown = -1;
        private readonly GUIContent _offerText = new GUIContent("");
        private bool _heldNoticed;

        public int HeldCount { get { return _held.Count; } }

        /// A held report waits and the offer has not been answered.
        public bool OfferOpen { get { return SendOn && !_offered.Value && _held.Count > 0; } }

        private void TickHeld(float now)
        {
            if (now < _heldChecked) return;
            _heldChecked = now + 5f;
            ReadHeld();
            if (_held.Count != _heldShown)
            {
                _heldShown = _held.Count;
                List<string> lines = ProblemRules.OfferLines(_held, 4);
                _offerText.text = _held.Count == 0 ? "" :
                    ProblemRules.Plural(_held.Count, "problem report") + " from before you turned reports on " + (_held.Count == 1 ? "is" : "are") +
                    " held on this PC. Send " + (_held.Count == 1 ? "it" : "them") + " now?\n" + string.Join("\n", lines.ToArray());
            }
            if (OfferOpen && !_heldNoticed) NoteHeld();
        }

        private void NoteHeld()
        {
            ReadHeld();
            if (_held.Count == 0 || _offered.Value || _heldNoticed || Ctx.Notice == null) return;
            _heldNoticed = true;
            Ctx.Notice.Show(ProblemRules.Plural(_held.Count, "earlier problem report") + (_held.Count == 1 ? " is" : " are") + " held - open the Runs tab (F2) to send " + (_held.Count == 1 ? "it" : "them") + " or not.", 8f);
        }

        private void ReadHeld()
        {
            _held.Clear();
            try
            {
                if (!Directory.Exists(_heldDir)) return;
                string[] zips = Directory.GetFiles(_heldDir, "*.zip");
                Array.Sort(zips, StringComparer.Ordinal);
                for (int i = 0; i < zips.Length; i++) _held.Add(ReadMeta(zips[i]));
            }
            catch (Exception ex) { Ctx.Log.LogWarning("Problems: could not list the held reports: " + ex.Message); }
        }

        private static ProblemMeta ReadMeta(string zipPath)
        {
            string text = null;
            try { if (File.Exists(zipPath + ".meta")) text = File.ReadAllText(zipPath + ".meta", Encoding.UTF8); }
            catch (Exception) { }
            ProblemMeta m = ProblemMeta.Parse(text, zipPath);
            string name = Path.GetFileNameWithoutExtension(zipPath);
            int us = name.LastIndexOf('_');
            if (m.Fingerprint.Length == 0) m.Fingerprint = us >= 0 ? name.Substring(us + 1) : name;
            if (m.Summary.Length == 0) m.Summary = "(report " + name + ")";
            if (m.CreatedUtc == DateTime.MinValue)
            {
                try { m.CreatedUtc = File.GetLastWriteTimeUtc(zipPath); } catch (Exception) { m.CreatedUtc = DateTime.UtcNow; }
            }
            return m;
        }

        private void PruneHeld()
        {
            ReadHeld();
            List<string> gone = ProblemRules.HeldToDelete(_held, DateTime.UtcNow);
            for (int i = 0; i < gone.Count; i++) DeleteReport(gone[i]);
            if (gone.Count > 0) { _heldChecked = 0f; Ctx.Log.LogInfo("Problems: " + gone.Count + " old held report(s) dropped."); }
        }

        private static void DeleteReport(string zipPath)
        {
            try { File.Delete(zipPath); } catch (Exception) { }
            try { File.Delete(zipPath + ".meta"); } catch (Exception) { }
        }

        /// The offer's Yes: every held report goes to the pending folder.
        private void AcceptOffer()
        {
            ReadHeld();
            int moved = 0;
            try
            {
                Directory.CreateDirectory(_pendingDir);
                for (int i = 0; i < _held.Count; i++)
                {
                    string zip = _held[i].File;
                    string to = Path.Combine(_pendingDir, Path.GetFileName(zip));
                    try
                    {
                        if (File.Exists(zip + ".meta")) File.Move(zip + ".meta", to + ".meta");
                        File.Move(zip, to);
                        moved++;
                    }
                    catch (Exception ex) { Ctx.Log.LogWarning("Problems: could not queue " + Path.GetFileName(zip) + ": " + ex.Message); }
                }
            }
            catch (Exception ex) { Ctx.Log.LogWarning("Problems: could not queue the held reports: " + ex.Message); }
            PrunePending();
            _offered.Value = true;
            _held.Clear();
            _heldShown = -1;
            _nextTry = 0f;
            Ctx.Log.LogInfo("Problems: the offer of the held reports was answered yes - " + moved + " queued to send.");
        }

        private void DeclineOffer()
        {
            ReadHeld();
            for (int i = 0; i < _held.Count; i++) DeleteReport(_held[i].File);
            _offered.Value = true;
            int n = _held.Count;
            _held.Clear();
            _heldShown = -1;
            Ctx.Log.LogInfo("Problems: the offer of the held reports was answered no - " + n + " deleted.");
        }

        // --- sending -------------------------------------------------------------------

        private void TickSend(float now)
        {
            if (_busy || !SendOn || now < _nextTry) return;
            _nextTry = now + 5f;
            string next = OldestPending();
            if (next == null) { _nextTry = now + EmptyQueueRecheck; return; }
            _busy = true;
            Ctx.Runner.StartCoroutine(Pump(next));
        }

        private string OldestPending()
        {
            try
            {
                if (!Directory.Exists(_pendingDir)) return null;
                string[] files = Directory.GetFiles(_pendingDir, "*.zip");
                if (files.Length == 0) return null;
                Array.Sort(files, StringComparer.Ordinal);
                return files[0];
            }
            catch (Exception) { return null; }
        }

        public int PendingCount
        {
            get
            {
                try { return Directory.Exists(_pendingDir) ? Directory.GetFiles(_pendingDir, "*.zip").Length : 0; }
                catch (Exception) { return 0; }
            }
        }

        private IEnumerator Pump(string path)
        {
            if (!_uploadLooked) { _upload = Host.Find<RunUploadModule>(); _uploadLooked = true; }
            string baseUrl = _upload != null ? SiteProtocol.TrimUrl(_upload.SiteUrl) : SiteProtocol.DefaultUrl;
            string name = Path.GetFileName(path);

            byte[] data;
            try { data = File.ReadAllBytes(path); }
            catch (Exception ex) { Ctx.Log.LogWarning("Problems: cannot read " + name + ": " + ex.Message); _busy = false; yield break; }

            ProblemMeta meta = ReadMeta(path);
            int count = Math.Max(meta.Count, _ledger.SeenCount(meta.Fingerprint));
            string[] headers = ProblemRules.UploadHeaders(_installId.Value, _upload != null ? _upload.SiteToken : "",
                                                          meta.Fingerprint, count, meta.Summary,
                                                          string.IsNullOrEmpty(meta.Version) ? OverlayPlugin.PluginVersion : meta.Version);

            long code = 0; string body = null, error = null;
            yield return Ctx.Runner.StartCoroutine(WebRequest.Send("POST", baseUrl + "/api/problems", data, "application/zip", null,
                RequestTimeout + data.Length / 125000f, headers, null,
                delegate(long c, string b, string e, string h) { code = c; body = b; error = e; }));

            switch (ProblemRules.Classify(code))
            {
                case ProblemOutcome.Sent:
                    DeleteReport(path);
                    _failures = 0;
                    _nextTry = 0f;
                    _state = "last report sent at " + DateTime.Now.ToString("HH:mm");
                    Ctx.Log.LogInfo("Problems: " + name + " sent (" + meta.Summary + ").");
                    break;
                case ProblemOutcome.Refused:
                    Refuse(path, "HTTP " + code + ": " + (SiteProtocol.Field(body, "error") ?? body));
                    _nextTry = 0f;
                    break;
                default:
                    _failures++;
                    float wait = SiteProtocol.RetryDelay(_failures);
                    _nextTry = Time.unscaledTime + wait;
                    _state = "could not send, will try again";
                    Ctx.Log.LogWarning("Problems: " + name + " not sent: " + (error ?? "HTTP " + code) + "; retry in " + Mathf.RoundToInt(wait) + " s.");
                    break;
            }
            _busy = false;
        }

        private void Refuse(string path, string why)
        {
            string name = Path.GetFileName(path);
            try
            {
                Directory.CreateDirectory(_refusedDir);
                string to = Path.Combine(_refusedDir, name);
                if (File.Exists(to)) File.Delete(to);
                File.Move(path, to);
                File.WriteAllText(to + ".txt", why + "\n");
                try { File.Delete(path + ".meta"); } catch (Exception) { }
            }
            catch (Exception) { DeleteReport(path); }
            _state = "the site did not take a report";
            Ctx.Log.LogWarning("Problems: " + name + " refused - " + why + " (moved to problems/refused).");
        }

        private void SaveLedger()
        {
            _ledgerDirty = false;
            _nextLedgerSave = Time.unscaledTime + 15f;
            try
            {
                Directory.CreateDirectory(_root);
                File.WriteAllText(_ledgerPath, _ledger.Write(), new UTF8Encoding(false));
            }
            catch (Exception ex) { Ctx.Log.LogWarning("Problems: could not save the problem counts: " + ex.Message); }
        }

        // --- the Runs tab's section ---------------------------------------------------

        private static readonly GUIContent ToggleText = new GUIContent(" Send a report when the tool hits a problem");
        private static readonly GUIContent OfferYes = new GUIContent("Send them");
        private static readonly GUIContent OfferNo = new GUIContent("No, delete them");
        private static readonly GUIContent OfferSure = new GUIContent("Sure? Delete them");
        private static readonly GUIContent OfferKeep = new GUIContent("Keep them");
        private readonly GUIContent _stateText = new GUIContent("");
        private float _nextText;

        public void RefreshText()
        {
            if (Time.unscaledTime < _nextText) return;
            _nextText = Time.unscaledTime + 0.5f;
            int pending = PendingCount;
            string s;
            if (!SendOn)
            {
                s = "Problem reports are off.";
                if (_held.Count > 0)
                    s += " " + ProblemRules.Plural(_held.Count, "problem report") + (_held.Count == 1 ? " is" : " are") +
                         " held on this PC (kept " + ProblemRules.HeldDays + " days) - turn reports on to be offered to send " + (_held.Count == 1 ? "it" : "them") + ".";
            }
            else
            {
                s = "Problem reports: " + _state;
                if (pending > 0) s += " - " + ProblemRules.Plural(pending, "report") + " to send";
            }
            if (_stateText.text != s) _stateText.text = s;
        }

        private bool _confirmDelete;

        /// The fold's body: the switch and the state.
        public float DrawSection(float y, float w)
        {
            RefreshText();
            bool on = UiKit.Toggle(new Rect(0, y, w, 20), SendOn, ToggleText);
            if (on != SendOn)
            {
                _send.Value = on;
                if (!_asked.Value) _asked.Value = true;
                _nextTry = 0f;
                _nextText = 0f;
                _heldChecked = 0f;
                _state = on ? "on" : "off";
                Ctx.Log.LogInfo("Problems: sending problem reports " + (on ? "on" : "off") + ".");
                if (on) NoteHeld();
            }
            y += 22f;
            y += UiText.Draw(0, y, w, _stateText);
            return y + 4f;
        }

        /// The offer of the reports held while reports were off, drawn above
        /// the fold so nobody has to open it; returns the new y.
        public float DrawOffer(float y, float w)
        {
            if (!OfferOpen) { _confirmDelete = false; return y; }
            y += UiText.Draw(0, y, w, _offerText) + 2f;
            if (!_confirmDelete)
            {
                if (UiKit.PrimaryButton(new Rect(0, y, 130, 22), OfferYes)) AcceptOffer();
                if (WinPx.Button(new Rect(136, y, 150, 22), OfferNo)) _confirmDelete = true;
            }
            else
            {
                if (WinPx.Button(new Rect(0, y, 200, 22), OfferSure)) { _confirmDelete = false; DeclineOffer(); }
                if (WinPx.Button(new Rect(206, y, 130, 22), OfferKeep)) _confirmDelete = false;
            }
            return y + 30f;
        }

        // --- the bridge (T-0549) -----------------------------------------------------

        private readonly SwitchMemory _bridgeSend = new SwitchMemory();

        /// "asked on, send off": the consent. Bridge `problems`.
        public string BridgeText()
        {
            return "asked " + BridgeSetup.Word(_asked.Value) + ", send " + BridgeSetup.Word(_send.Value) +
                   ", pending " + PendingCount + ", held " + HeldNow() + ", offer " + (_offered.Value ? "answered" : "open") +
                   ", install " + _installId.Value;
        }

        private int HeldNow() { ReadHeld(); return _held.Count; }

        /// `on` / `off`: answered + send; `unasked`: the F2 question comes
        /// back (off, not answered). The first change of the session is kept
        /// for `restore`. Answers "<before> -> <after>".
        public string BridgeSet(string what)
        {
            _bridgeSend.Remember(_asked.Value, _send.Value, _offered.Value);
            bool ask = what == "unasked";
            return Apply(!ask, what == "on", ask ? false : _offered.Value, "set");
        }

        public string BridgeRestore()
        {
            bool[] was;
            if (!_bridgeSend.TryTake(out was)) return "nothing to restore (no problems on|off|unasked in this game session)";
            return Apply(was[0], was[1], was[2], "restored");
        }

        private string Apply(bool asked, bool send, bool offered, string how)
        {
            string before = BridgeText();
            _asked.Value = asked;
            _send.Value = send;
            _offered.Value = offered;
            _nextTry = 0f;
            _nextText = 0f;
            _heldChecked = 0f;
            _heldNoticed = false;
            _state = send ? "on" : "off";
            string answer = before + " -> " + BridgeText();
            Ctx.Log.LogInfo("Problems: bridge " + how + " the problem report consent: " + answer + ".");
            return answer;
        }

        /// Logs an ERROR line the way a real problem would be (the module's
        /// own listener picks it up). `text` is the line after "Problem test: ".
        public void BridgeRaise(string text)
        {
            Ctx.Log.LogError("Problem test: " + text);
        }

        /// The ledger's counts for a text a test raised.
        public string BridgeCounts(string text)
        {
            string fp = ProblemRules.Fingerprint("Problem test: " + text);
            return "fingerprint " + fp + ": seen " + _ledger.SeenCount(fp) + ", reports made " + _ledger.MadeCount(fp) +
                   " of " + ProblemRules.UploadsPerProblem + ", queued to build " + _toBuild.Count + ", pending " + PendingCount;
        }

        // --- the log listener (any thread; read in Tick) ------------------------------
        private sealed class Listener : ILogListener
        {
            private readonly object _lock = new object();
            private readonly Queue<string[]> _queue = new Queue<string[]>();

            public void LogEvent(object sender, LogEventArgs e)
            {
                if (e == null || e.Data == null) return;
                try
                {
                    string source = e.Source != null ? e.Source.SourceName : "";
                    string text = e.Data.ToString();
                    string level = e.Level.ToString();
                    if (!ProblemRules.IsProblem(level, source, OverlayPlugin.PluginName, text)) return;
                    string word = text.StartsWith("Unity: [", StringComparison.Ordinal) ? "UNITY" : level;
                    lock (_lock)
                    {
                        if (_queue.Count >= MaxQueued) _queue.Dequeue();
                        _queue.Enqueue(new string[] { word, text });
                    }
                }
                catch (Exception) { }
            }

            public void Drain(List<string[]> into)
            {
                lock (_lock)
                {
                    while (_queue.Count > 0) into.Add(_queue.Dequeue());
                }
            }

            public void Dispose() { }
        }
    }
}
