using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using System.Collections.Generic;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // Surfaces the update check.
    //
    // Runners are not expected to visit GitHub, so this checks on startup
    // and says so on the HUD when something newer exists. The download is
    // one click, and applying it happens on the next launch - see
    // UpdateChecker for why it cannot overwrite itself in place.
    //
    // The check is opt-out via the config file rather than opt-in: a
    // silent stale install is the exact problem this is meant to solve.
    // ------------------------------------------------------------------
    public sealed class UpdateModule : OverlayModule
    {
        public override ModuleKind Kind { get { return ModuleKind.Core; } }

        public const string TabId = "update";
        public override string Id { get { return TabId; } }
        public override float MenuBodyTop { get { return MenuFrame.BodyPlain; } }
        public override string DisplayName { get { return "Updates"; } }
        public override bool HasTab { get { return true; } }
        public override string TabTitle { get { return "Updates"; } }
        public override int TabOrder { get { return TabOrders.Updates; } }

        private UpdateChecker _checker;
        // The practice file's own fetches: at startup one runs beside the update check, and
        // on the same checker each wrote over the other's state (the tab stood at CHECKING).
        private UpdateChecker _packFetch;
        private bool _autoOpened;

        // The tab's view (T-0760, docs/mocks/T-0712-updates.html rev 5): built
        // in Tick when the checker changes, never in DrawTab.
        private string _messageShown, _latestShown, _notesShown;
        private UpdateChecker.Status _stateShown = (UpdateChecker.Status)(-1);
        private bool _gaveUpShown, _retriesShown, _lastDownloadShown;
        private UpdateLine _line;
        private readonly GUIContent _headline = new GUIContent("");
        private readonly GUIContent _tagText = new GUIContent("");
        private readonly GUIContent _actionText = new GUIContent("");
        private readonly GUIContent _reasonText = new GUIContent("");
        // The changelog as short tagged lines (Data/ChangeLines).
        private GUIContent[] _lineTag = new GUIContent[0];
        private GUIContent[] _lineText = new GUIContent[0];
        private float[] _lineH = new float[0];
        private float _linesForW = -1f, _linesForK = -1f, _linesH;
        // The changelog scrolls by whole lines (Data/BlockScroll, T-0775).
        private readonly BlockScroll _notes = new BlockScroll();
        private const int NotesBarId = 0x5e78;
        // T-0326: Settings > Network's startup switch was off.
        private bool _startupSkipped;
        // The download's retries ran out (GiveUpRetrying): its message is the reason.
        private bool _gaveUp;
        // The last request was the download (a failure is NOT INSTALLED), not a re-check (NOT CHECKED).
        private bool _lastDownload;
        // A release was read and has no line for this version: one grey line says so (T-0811).
        private bool _noNotes;
        private static readonly GUIContent NoNotesText = new GUIContent(UpdateView.NoNotes);

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            DeclareCommands(ctx.Commands);

            _checker = new UpdateChecker(ctx.Log, OverlayPlugin.PluginVersion);
            _packFetch = new UpdateChecker(ctx.Log, OverlayPlugin.PluginVersion);
#if DEV
            // The T-0612 rig's arm U (T-0864): every update request to a
            // local server laid out like GitHub's (Data/UpdateUrls,
            // tools/GcHammer/fake-release.py). Dev build only; empty = GitHub.
            ConfigEntry<string> devBase = ctx.Config.Bind(NetworkSwitches.Section, "DevUpdateBaseUrl", "",
                "Dev build only: send every update request (release, hash list, practice file) to this base " +
                "instead of GitHub, laid out like GitHub's (<base>/releases/latest). Empty = GitHub. For the T-0612 rig.");
            string devWhy;
            string devUrl = UpdateUrls.Normalize(devBase.Value, out devWhy);
            if (devWhy != null)
                ctx.Log.LogWarning("Update check: Network.DevUpdateBaseUrl ignored (" + devWhy + ") - GitHub used.");
            else if (devUrl != null)
            {
                _checker.BaseOverride = _packFetch.BaseOverride = devUrl;
                ctx.Log.LogInfo("Update check: Dev override - update requests go to " + devUrl + " (Network.DevUpdateBaseUrl).");
            }
#endif

            if (!ctx.Network.AtStartup.Value)
            {
                _startupSkipped = true;
                ctx.Log.LogInfo("Update check: skipped at startup (Network.CheckAtStartup is off).");
            }
            else if (ctx.Runner != null)
                ctx.Runner.StartCoroutine(StartCheck());
            else
                ctx.Log.LogWarning("No coroutine runner - update check skipped.");

            FetchPracticeFileIfDue(ctx);
        }

        // The practice file of this version (T-0474; author, 2026-12-08:
        // an install updating from a one-file version keeps its practice
        // tools): fetched once on the first two-file launch of an install
        // that ran before, and whenever the one beside the run file is
        // another version. Never in the Race profile
        // (Data/PracticePackRules.ShouldFetch).
        private void FetchPracticeFileIfDue(ModuleContext ctx)
        {
            ConfigEntry<bool> checkedCfg = ctx.Config.Bind("Updates", "PracticeFileChecked", false,
                "Set by the overlay once an install that ran before as one file has its practice file " +
                "(ForestOverlay.Practice.dll): downloaded once, or already there (T-0474). Not a setting.");
            bool firstSplitLaunch = !checkedCfg.Value && PracticePack.InstallExisted;
            // Set only when settled: here when nothing is missing, else once
            // the download succeeded (a skipped or failed one is due again).
            if (!checkedCfg.Value && PracticePackRules.CatchUpSettled(PracticePack.State, PracticePack.InstallExisted))
                checkedCfg.Value = true;
            if (!PracticePackRules.ShouldFetch(PracticePack.State, Host.Profile == ModuleProfile.Race, firstSplitLaunch)) return;
            if (!ctx.Network.AtStartup.Value || ctx.Runner == null)
            {
                ctx.Log.LogInfo("Update: " + UpdateStaging.PracticeFile + " v" + OverlayPlugin.PluginVersion + " not fetched - " +
                                (ctx.Runner == null ? "no coroutine runner" : "startup network checks are off") + "; tried again at the next launch.");
                return;
            }
            ctx.Runner.StartCoroutine(_packFetch.FetchPracticeFile(ctx.PluginPath, delegate(string error)
            {
                if (error != null) return;   // FetchPracticeFile logged why; due again at the next launch
                checkedCfg.Value = true;
                if (Ctx.Notice != null) Ctx.Notice.Show(NoticeKind.Waits, PracticePackRules.DownloadedWhat, PracticePackRules.DownloadedWhy);
            }));
        }

        // The channel is read at each check (Settings > Network > Test versions, T-0475).
        private System.Collections.IEnumerator StartCheck()
        {
            _checker.Newest = Ctx.Network.TestVersions.Value;
            return _checker.Check();
        }

        public override void RegisterHotkeys(HotkeyMap map)
        {
            map.Add("tab.update", KeyCode.None, "Open Updates tab", OpenMyTab);
        }

        private const float PublishRetrySeconds = 60f;
        private const int PublishRetryLimit = 15;
        private float _nextPublishRetry;
        private int _publishRetries;

        // The DLL is listed but still 404s for a short while after a
        // release; the download retries itself rather than dead-ending.
        private const float DownloadRetrySeconds = 30f;
        private const int DownloadRetryLimit = 10;
        private float _nextDownloadRetry;
        private int _downloadRetries;

        public override void Tick()
        {
            RefreshView();
            TickEnter();
            LookAtRelaunch();

            // A release caught mid-publish has no DLL yet; ask again rather
            // than leaving the runner to guess that a check will work.
            if (_checker.State == UpdateChecker.Status.Publishing && Ctx.Runner != null &&
                _publishRetries < PublishRetryLimit)
            {
                if (_nextPublishRetry == 0f) _nextPublishRetry = Time.unscaledTime + PublishRetrySeconds;
                else if (Time.unscaledTime >= _nextPublishRetry)
                {
                    _nextPublishRetry = 0f;
                    _publishRetries++;
                    Ctx.Runner.StartCoroutine(StartCheck());
                }
            }

            if (_checker.State == UpdateChecker.Status.DownloadRetry && Ctx.Runner != null)
            {
                if (_downloadRetries >= DownloadRetryLimit)
                {
                    // Left to try again by hand: TRY AGAIN stays.
                    _gaveUp = true;
                    _checker.GiveUpRetrying("GitHub still is not serving the file - try again later");
                }
                else if (_nextDownloadRetry == 0f) _nextDownloadRetry = Time.unscaledTime + DownloadRetrySeconds;
                else if (Time.unscaledTime >= _nextDownloadRetry)
                {
                    _nextDownloadRetry = 0f;
                    _downloadRetries++;
                    Ctx.Runner.StartCoroutine(_checker.Download(Ctx.PluginPath));
                }
            }

            // Open the panel once, unprompted, when an update exists. This
            // is the whole point: a runner who never opens a menu should
            // still find out.
            if (_autoOpened) return;
            if (_checker.State != UpdateChecker.Status.UpdateAvailable) return;

            _autoOpened = true;
            // Not over a run: a release caught mid-publish is found minutes
            // after the start, and the window takes the game's input.
            if (!RunGoing) OpenMyTab();
            // A toast as well: the update line is one HUD value and can be off.
            if (Ctx.Notice != null) Ctx.Notice.ShowGo(NoticeKind.Waits, "v" + _checker.LatestVersion + " AVAILABLE", "", TabId, "Updates");
        }

        private static UpdatePhase PhaseOf(UpdateChecker.Status s)
        {
            switch (s)
            {
                case UpdateChecker.Status.Checking: return UpdatePhase.Checking;
                case UpdateChecker.Status.UpToDate: return UpdatePhase.UpToDate;
                case UpdateChecker.Status.UpdateAvailable: return UpdatePhase.Available;
                case UpdateChecker.Status.Publishing: return UpdatePhase.Publishing;
                case UpdateChecker.Status.Downloading: return UpdatePhase.Downloading;
                case UpdateChecker.Status.DownloadRetry: return UpdatePhase.Retry;
                case UpdateChecker.Status.Staged: return UpdatePhase.Staged;
                case UpdateChecker.Status.Failed: return UpdatePhase.Failed;
                default: return UpdatePhase.Idle;
            }
        }

        private static readonly GUIContent NewTag = new GUIContent(ChangeLines.New);
        private static readonly GUIContent ChangedTag = new GUIContent(ChangeLines.Changed);
        private static readonly GUIContent FixedTag = new GUIContent(ChangeLines.Fixed);
        private static readonly GUIContent NoTag = new GUIContent("");

        // The view follows the checker: rebuilt only when something it shows changed.
        private void RefreshView()
        {
            bool retries = _publishRetries < PublishRetryLimit;
            if (_checker.State == _stateShown && ReferenceEquals(_checker.Message, _messageShown) &&
                ReferenceEquals(_checker.LatestVersion, _latestShown) && ReferenceEquals(_checker.ReleaseNotes, _notesShown) &&
                _gaveUp == _gaveUpShown && retries == _retriesShown && _lastDownload == _lastDownloadShown) return;

            bool notesChanged = !ReferenceEquals(_checker.ReleaseNotes, _notesShown) || !ReferenceEquals(_checker.LatestVersion, _latestShown);
            _stateShown = _checker.State;
            _messageShown = _checker.Message;
            _latestShown = _checker.LatestVersion;
            _notesShown = _checker.ReleaseNotes;
            _gaveUpShown = _gaveUp;
            _retriesShown = retries;
            _lastDownloadShown = _lastDownload;

            string installed = OverlayPlugin.PluginVersion;
            bool newer = _latestShown != null && ReleaseJson.CompareVersions(_latestShown, installed) > 0 &&
                         (_stateShown != UpdateChecker.Status.Failed || _lastDownload);
            _line = UpdateView.Of(PhaseOf(_stateShown), newer, UpdaterInstaller.Installed,
                                  _startupSkipped && _stateShown == UpdateChecker.Status.Idle,
                                  _gaveUp && _stateShown == UpdateChecker.Status.UpdateAvailable, retries);
            _headline.text = "V" + (_line.ShowLatest && _latestShown != null ? _latestShown : installed);
            _tagText.text = _line.Tag ?? "";
            _actionText.text = UpdateView.ActionText(_line.Action);
            _reasonText.text = _line.Reason ?? (_line.ReasonFromMessage ? UpdateView.Reason(_messageShown, _latestShown) : "");
            _headK = -1f;
            _reasonForW = -1f;

            if (!notesChanged) return;
            // What the update brings, or what the installed version changed.
            bool apply = UpdateView.NotesApply(_latestShown, installed);
            List<ChangeLine> lines = ChangeLines.Parse(apply ? _notesShown : null);
            _noNotes = UpdateView.SaysNoNotes(_latestShown, lines.Count);
            _lineTag = new GUIContent[lines.Count];
            _lineText = new GUIContent[lines.Count];
            _lineH = new float[lines.Count];
            for (int i = 0; i < lines.Count; i++)
            {
                string t = lines[i].Tag;
                _lineTag[i] = t == ChangeLines.New ? NewTag : t == ChangeLines.Changed ? ChangedTag : t == ChangeLines.Fixed ? FixedTag : NoTag;
                _lineText[i] = new GUIContent(lines[i].Text);
            }
            _linesForW = -1f;
            _notes.First = 0;
        }

        public override void ContributeHud(HudBuilder hud)
        {
            // Always shown, including "up to date". The check is the only
            // evidence that the network call worked at all - Unity 5.6's
            // Mono predates TLS 1.2, so a silent absence here is
            // indistinguishable from a handshake failure. Seeing
            // "up to date (v0.7.0)" is what confirms it.
            // (The old "[End]" after it named a key nothing is bound to.)
            hud.Pair("Update", Data.HudLines.Update(_checker.Message, hud.Compact));
        }

        // ---- The one action (ENTER or a click) ----

        // The command line's `update` and `tool` (T-2198): the tab with its question open; the runner answers it there.
        private void DeclareCommands(CommandSet set)
        {
            set.Add(this, 170, new CommandDef
            {
                Name = "update", Does = "Look for an update, or install it", Keywords = "version download restart check new",
                Run = delegate
                {
                    if (_switching) return CommandOutcome.Not("UPDATES NOT OPENED", "it is switching");
                    ToTab();
                    if (_line.Action == UpdateAction.Check) DoAction("typed");   // it asks nothing
                    else if (_line.Action == UpdateAction.Restart) OpenRestartBox();
                    return CommandOutcome.Quiet;
                },
            });
            set.Add(this, 171, new CommandDef
            {
                Name = "tool", Does = "Switch to the run or the practice tool", Keywords = "profile race official switch",
                Args = delegate { return new List<CommandArg> { CommandArg.Words("run | practice", new[] { "run", "practice" }, RunToolLoaded ? "run" : "practice") }; },
                Run = delegate(IList<string> a)
                {
                    const string not = "NOT SWITCHED";
                    bool toRun = a[0] == "run";
                    if (toRun == RunToolLoaded) return CommandOutcome.Not(not, "the " + a[0] + " tool is on");
                    if (_switching) return CommandOutcome.Not(not, "it is switching");
                    ToTab();
                    if (toRun || !PackNotLoaded()) OpenSwitch();   // else the tab says why it is not offered
                    return CommandOutcome.Quiet;
                },
            });
        }

        private void ToTab()
        {
            Ctx.Commands.CloseLine();
            _enterDown = true;
            if (_confirmSwitch && !_switching) CloseSwitch("typed");   // another question may be open there
            OpenMyTab();
        }

        // The Enter that ran the line may still be held: Windows repeats it, and it is no answer here.
        private bool _enterDown;
        private void TickEnter()
        {
            if (!TabShowing) _enterDown = true;
            else if (!Input.GetKey(KeyCode.Return) && !Input.GetKey(KeyCode.KeypadEnter)) _enterDown = false;
        }

        private void DoAction(string by)
        {
            switch (_line.Action)
            {
                case UpdateAction.Check:
                    if (Ctx.Runner == null) return;
                    Ctx.Log.LogInfo("Update: check for updates (" + by + ").");
                    _gaveUp = false;
                    _lastDownload = false;
                    _publishRetries = 0;
                    _nextPublishRetry = 0f;
                    Ctx.Runner.StartCoroutine(StartCheck());
                    break;
                case UpdateAction.Update:
                case UpdateAction.TryAgain:
                    if (Ctx.Runner == null) return;
                    Ctx.Log.LogInfo("Update: download v" + _checker.LatestVersion + " (" + by + (_line.Action == UpdateAction.TryAgain ? ", again" : "") + ").");
                    _gaveUp = false;
                    _lastDownload = true;
                    _downloadRetries = 0;
                    _nextDownloadRetry = 0f;
                    Ctx.Runner.StartCoroutine(_checker.Download(Ctx.PluginPath));
                    break;
                case UpdateAction.Restart:
                    if (RunGoing && !_confirmSwitch) { OpenRestartBox(); return; }
                    _confirmSwitch = false;
                    Ctx.Log.LogInfo("Update: restarting the game to install v" + _checker.LatestVersion + " (" + by + ").");
                    try { Relaunch(); }
                    catch (System.Exception ex)
                    {
                        _reasonText.text = "Not restarted: " + ex.Message + ". Restart the game by hand";
                        _reasonForW = -1f;
                        Ctx.Log.LogWarning("Update: restart failed - " + ex.Message);
                    }
                    break;
            }
        }

        // This game was started by the relaunch script itself, not by Steam (T-1750): once at the
        // title, logged with whether the game has Steam, and without it a notice says what to do.
        private void LookAtRelaunch()
        {
            if (_relaunchLooked) return;
            if (_relaunchBy == null)
            {
                _relaunchBy = System.Environment.GetEnvironmentVariable(ProfileSwitch.RelaunchVariable) ?? "";
                if (_relaunchBy != ProfileSwitch.RelaunchByExe) { _relaunchLooked = true; return; }
            }
            if (!Game.PlayerRef.AtTitleScreen) return;
            // The game asks Steam while the title loads: its answer is read a few seconds later.
            if (_relaunchLookAt == 0f) { _relaunchLookAt = Time.unscaledTime + 5f; return; }
            if (Time.unscaledTime < _relaunchLookAt) return;
            _relaunchLooked = true;
            bool? steam = Game.SteamState.Initialized();
            Ctx.Log.LogInfo(ProfileSwitch.RelaunchedLine(steam));   // log: Update
            if (ProfileSwitch.StartedWithoutSteam(_relaunchBy, steam))
                Ctx.Notice.Show(NoticeKind.Waits, ProfileSwitch.WithoutSteamWhat, ProfileSwitch.WithoutSteamWhy, 20f);
        }

        private bool _relaunchLooked;
        private string _relaunchBy;
        private float _relaunchLookAt;

        // Waits for this game to exit, starts it through Steam, and starts
        // the exe itself if Steam refuses or did not bring it up. Handed to explorer so
        // it is not this game's child: Steam drops a launch while a child of
        // the game lives, and the game's environment turns BepInEx off in a
        // child (ProfileSwitch.RelaunchScript). The patcher installs a staged
        // update on that start.
        private void Relaunch()
        {
            System.Diagnostics.Process self = System.Diagnostics.Process.GetCurrentProcess();
            string tmp = System.IO.Path.GetTempPath();
            string script = System.IO.Path.Combine(tmp, "ForestOverlay-relaunch.cmd");
            string vbs = System.IO.Path.Combine(tmp, "ForestOverlay-relaunch.vbs");
            string handed = script;
            bool hidden = false;
            string skip = VbsSkipReason();
            if (skip == null)
            {
                try
                {
                    System.IO.File.WriteAllBytes(vbs, ProfileSwitch.VbsBytes(ProfileSwitch.RelaunchVbs(script)));
                    hidden = true;
                    handed = vbs;
                }
                catch (System.Exception ex) { skip = "the .vbs could not be written (" + ex.Message + ")"; }
            }
            System.IO.File.WriteAllText(script, ProfileSwitch.RelaunchScript(self.Id, self.MainModule.FileName, hidden), new System.Text.UTF8Encoding(false));
            Ctx.Log.LogInfo("Update: relaunch route - " + ProfileSwitch.RelaunchRouteLine(hidden, skip));
            System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo("explorer.exe", "\"" + handed + "\"");
            psi.UseShellExecute = false;
            System.Diagnostics.Process.Start(psi);
            Application.Quit();
        }

        // Reads what decides whether a .vbs will run (Windows only); any failure means the .cmd route.
        private static string VbsSkipReason()
        {
            try
            {
                string sys = System.Environment.GetFolderPath(System.Environment.SpecialFolder.System);
                bool exists = sys.Length > 0 && System.IO.File.Exists(System.IO.Path.Combine(sys, "wscript.exe"));
                const string wsh = @"Software\Microsoft\Windows Script Host\Settings";
                int? user = RegInt(Microsoft.Win32.Registry.CurrentUser, wsh, "Enabled");
                int? machine = RegInt(Microsoft.Win32.Registry.LocalMachine, wsh, "Enabled");
                string progId = null;
                using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\.vbs\UserChoice"))
                    if (k != null) progId = k.GetValue("ProgId") as string;
                if (string.IsNullOrEmpty(progId))
                    using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.ClassesRoot.OpenSubKey(".vbs"))
                        if (k != null) progId = k.GetValue(null) as string;
                string cmd = null;
                if (!string.IsNullOrEmpty(progId))
                    using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.ClassesRoot.OpenSubKey(progId + @"\shell\open\command"))
                        if (k != null) cmd = k.GetValue(null) as string;
                bool engine = sys.Length > 0 && System.IO.File.Exists(System.IO.Path.Combine(sys, "vbscript.dll"));
                if (engine)
                    using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.ClassesRoot.OpenSubKey(@"CLSID\{B54F3741-5B07-11cf-A4B0-00AA004A55E8}\InprocServer32"))
                        engine = k != null;
                return ProfileSwitch.VbsRouteSkipReason(exists, engine, user, machine, cmd);
            }
            catch (System.Exception ex) { return "the system settings could not be read (" + ex.Message + ")"; }
        }

        private static int? RegInt(Microsoft.Win32.RegistryKey root, string path, string name)
        {
            using (Microsoft.Win32.RegistryKey k = root.OpenSubKey(path))
            {
                if (k == null) return null;
                object v = k.GetValue(name);
                if (v == null) return null;
                try { return System.Convert.ToInt32(v); } catch (System.Exception) { return null; }
            }
        }

        // ---- The run tool / practice tool switch (T-0562) ----
        private bool _confirmSwitch;
        private bool _switching;
        private bool _boxToRace, _boxDownload;
        private readonly GUIContent _boxTitle = new GUIContent("");
        private readonly GUIContent _boxLines = new GUIContent("");
        private readonly GUIContent _boxGo = new GUIContent("");
        private readonly GUIContent _switchErrorText = new GUIContent("");
        private bool _switchDownloaded;
        private bool _downloading;

        private bool RunToolLoaded { get { return Host == null || ProfileSwitch.RunToolRunning(Host.Profile == ModuleProfile.Race, PracticePack.Loaded); } }

        // A run or the timer is going: the box adds "Your run ends" in red.
        private bool RunGoing { get { return (Ctx.Run != null && Ctx.Run.Active) || (Ctx.Timer != null && Ctx.Timer.TimerMs() >= 0); } }

        // Worked out once from the practice file read at startup; 0 after a
        // download put this version's file in place.
        private int _needsDownload = -1;
        private bool _packSameVersion;
        private int _percentShown = -1;
        private readonly GUIContent _progressText = new GUIContent("");

        private bool PackNeedsDownload()
        {
            if (_needsDownload < 0)
            {
                System.Version own = typeof(PracticePack).Assembly.GetName().Version;
                _packSameVersion = PracticePack.FileVersion != null && PracticePack.FileVersion == own;
                _needsDownload = ProfileSwitch.NeedsDownload(PracticePack.State, _packSameVersion) ? 1 : 0;
            }
            return _needsDownload == 1;
        }

        // The practice file is there but did not load (failed, another build): no switch is offered, a restart
        // comes back the same (T-0637); PRACTICE is dim and the reason is shown. Fixed for the launch.
        private GUIContent _notLoadedText;
        private bool PackNotLoaded()
        {
            if (_notLoadedText == null)
            {
                PackNeedsDownload();   // sets _packSameVersion
                bool notLoaded = ProfileSwitch.Offer(Host == null || Host.Profile == ModuleProfile.Race, PracticePack.State, _packSameVersion) == SwitchOffer.None;
                _notLoadedText = new GUIContent(notLoaded ? ProfileSwitch.NotLoadedText(PracticePack.Error) : "");
            }
            return _notLoadedText.text.Length > 0;
        }

        // RESTART TO INSTALL in a run or with the timer going asks first, in the switch's box (T-0760 review).
        private static readonly GUIContent RestartGo = new GUIContent("RESTART");
        private bool _boxRestart;

        private void OpenRestartBox()
        {
            _boxRestart = true;
            _boxTitle.text = "Restart to install " + _headline.text;
            _boxLines.text = "The game restarts";
            _boxGo.text = RestartGo.text;
            _boxLinesForW = -1f;
            _confirmSwitch = true;
            Ctx.Log.LogInfo("Update: restart box opened" + (RunGoing ? ", a run or the timer is going." : "."));
        }

        // The box's ENTER / click.
        private void BoxGoes(string by)
        {
            if (_boxRestart)
            {
                // the state left DOWNLOADED while the box was open: the box goes, nothing else happens
                if (_line.Action != UpdateAction.Restart) { CloseSwitch(by); return; }
                DoAction(by);
            }
            else StartSwitch();
        }

        private void OpenSwitch()
        {
            _boxRestart = false;
            _switchErrorText.text = "";
            _boxToRace = !RunToolLoaded;
            _boxDownload = !_boxToRace && PackNeedsDownload();
            _boxTitle.text = ProfileSwitch.BoxTitle(_boxToRace);
            _boxLines.text = ProfileSwitch.BoxLines(_boxToRace);
            _boxGo.text = ProfileSwitch.BoxGo(_boxToRace, _boxDownload);
            _boxLinesForW = -1f;
            _confirmSwitch = true;
            Ctx.Log.LogInfo("Profile switch: box opened (to " + (_boxToRace ? "Race" : "Practice") + ").");
        }

        private void CloseSwitch(string by)
        {
            _confirmSwitch = false;
            if (_boxRestart) Ctx.Log.LogInfo("Update: restart box closed (" + by + "), nothing changed.");
            else Ctx.Log.LogInfo("Profile switch: box closed (" + by + "), nothing changed.");
        }

        private void StartSwitch()
        {
            bool toPractice = !_boxToRace, download = _boxDownload;
            _switchErrorText.text = "";
            _switchDownloaded = false;
            if (toPractice && download)
            {
                if (Ctx.Runner == null) { SwitchFailed("Not switched: no coroutine runner"); return; }
                _switching = true;
                _downloading = true;
                _percentShown = -1;
                Ctx.Runner.StartCoroutine(_packFetch.FetchPracticeFile(Ctx.PluginPath, delegate(string error)
                {
                    _downloading = false;
                    _percentShown = -1;
                    if (error != null)
                    {
                        _switching = false;
                        SwitchFailed("Not switched: " + error);
                        return;
                    }
                    // This version's file is in place now: a restart that
                    // fails after this does not download it again (T-0606).
                    _needsDownload = 0;
                    _switchDownloaded = true;
                    ApplySwitch(true);
                }));
                return;
            }
            ApplySwitch(toPractice);
        }

        // An error closes the box; its line stands under the Tool row.
        private void SwitchFailed(string why)
        {
            _confirmSwitch = false;
            _switchErrorText.text = why;
            _switchErrForW = -1f;
        }

        private void ApplySwitch(bool toPractice)
        {
            _switching = true;
            try
            {
                bool run = RunGoing;
                Host.ProfileEntry.Value = toPractice ? ModuleProfile.Practice : ModuleProfile.Race;
                Ctx.Config.Save();
                // log: Profile switch
                Ctx.Log.LogInfo(ProfileSwitch.LogLine(!toPractice, _switchDownloaded, run));
                Relaunch();
            }
            catch (System.Exception ex)
            {
                _switching = false;
                SwitchFailed("Not restarted: " + ex.Message + ". Restart the game by hand");
                Ctx.Log.LogWarning("Profile switch: " + ex.Message);
            }
        }

        // ---- Keys: ENTER is the one action, or the box's answer; ESC closes the box (MenuLevelOpen) ----

        public override bool MenuLevelOpen { get { return _confirmSwitch && !_switching; } }

        public override void LeaveMenuLevel() { if (_confirmSwitch && !_switching) CloseSwitch("Esc"); }

        public override void MenuKeysOutsideWindow() { TabKeys(); }

        private void TabKeys()
        {
            Event e = Event.current;
            if (e == null || e.type != EventType.KeyDown || Dropdown.AnyOpen) return;
            if (e.keyCode != KeyCode.Return && e.keyCode != KeyCode.KeypadEnter) return;
            // a text box elsewhere keeps its keys
            if (GUIUtility.keyboardControl != 0 && GUI.GetNameOfFocusedControl().Length > 0) return;
            e.Use();
            if (_enterDown) return;
            if (_confirmSwitch) { if (!_switching) BoxGoes("Enter"); return; }
            DoAction("Enter");
        }

        // ---- Drawing (docs/mocks/T-0712-updates.html rev 5, at the menu's 0.6 of the mock's pixels) ----

        // the Tool row is the kit's (T-0773): a 44 px row, the label in sentence case, the answer as underlined words
        private const float HeadH = 34f, RowH = MenuRows.RowH, TagW = 58f, LineGap = 8f;
        private const int HeadSize = 20, TagSize = 10, ActSize = 15, RowSize = MenuRows.LabelSize, SegSize = MenuRows.ValueSize, NoteSize = 12, ReasonSize = 12;
        private static readonly GUIContent EnterText = new GUIContent("ENTER");
        private static readonly GUIContent EscText = new GUIContent("ESC");
        private static readonly GUIContent BackText = new GUIContent("BACK");
        private static readonly GUIContent ToolText = new GUIContent("Tool");
        private static readonly GUIContent RunText = new GUIContent("RUN");
        private static readonly GUIContent PracticeText = new GUIContent("PRACTICE");
        private static readonly GUIContent RunEndsText = new GUIContent("The run ends");

        // Widths and heights, measured when the text or the window's scale changes.
        private float _headK = -1f, _headW, _tagW, _actW, _capW, _runW, _pracW;
        private float _reasonForW = -1f, _reasonH, _notLoadedForW = -1f, _notLoadedH, _switchErrForW = -1f, _switchErrH;
        private float _boxLinesForW = -1f, _boxLinesH;

        // No MenuInset: the tab draws from x 0, so it starts on the title's edge (T-0811).

        public override void DrawTab(Rect area)
        {
            TabKeys();
            float w = area.width, h = area.height;
            if (_headK != WinPx.K)
            {
                _headK = WinPx.K;
                _headW = MenuRows.Width(_headline, HeadSize, false);
                _tagW = MenuRows.Width(_tagText, TagSize, true);
                _actW = MenuRows.Width(_actionText, ActSize, false);
                _capW = MenuRows.CapWidth(EnterText, 10);
                _runW = MenuRows.Width(RunText, SegSize, true);
                _pracW = MenuRows.Width(PracticeText, SegSize, true);
                _reasonForW = _notLoadedForW = _switchErrForW = _boxLinesForW = _linesForW = -1f;
            }

            bool box = _confirmSwitch;
            bool was = GUI.enabled;
            if (box) GUI.enabled = false;

            // left: the version line and the Tool row; a vertical rule; right: the changelog
            float colW = Mathf.Min(MenuRows.RowsW, Mathf.Floor(w * 0.385f));   // a column's rows are 640 px at most (T-0773)
            float vx = Mathf.Floor(w * 0.407f);
            float rx = Mathf.Floor(w * 0.432f);
            DrawLeft(0f, colW);
            MenuRows.Fill(new Rect(vx, 0f, MenuRows.Px, Mathf.Max(0f, h - 8f)), MenuRows.Line);
            DrawNotes(rx, w - rx - 14f, h - 8f);

            GUI.enabled = was;
            if (box) DrawSwitchBox(w, h);
        }

        private void DrawLeft(float x, float colW)
        {
            float y = 0f;
            MenuRows.Text(new Rect(x, y, _headW + 4f, HeadH), _headline, HeadSize, TextAnchor.MiddleLeft, MenuRows.White, false);
            float tagX = x + _headW + 14f;
            if (_tagText.text.Length > 0)
                MenuRows.Text(new Rect(tagX, y + 3f, _tagW + 4f, HeadH), _tagText, TagSize, TextAnchor.MiddleLeft,
                              _line.TagRed ? MenuRows.Red : MenuRows.Grey, true);
            float tagEnd = tagX + _tagW;

            float cy = y + HeadH * 0.5f;
            float aw = _capW + 12f + _actW + 2f;
            float need = _line.Action == UpdateAction.Bar ? 120f : aw;
            // a narrow column (4:3): the action goes under the version line, at the left
            bool under = _line.Action != UpdateAction.None && tagEnd + 28f + need > x + colW;
            float ax = x + colW - aw;
            if (under) { y += HeadH; cy = y + HeadH * 0.5f; tagEnd = x - 28f; ax = x; }
            if (_line.Action == UpdateAction.Bar)
            {
                float bx = tagEnd + 28f, bw = Mathf.Max(0f, x + colW - bx);
                MenuRows.Fill(new Rect(bx, cy - 1f, bw, 3f), MenuRows.Faint);
                MenuRows.Fill(new Rect(bx, cy - 1f, bw * Mathf.Clamp01(_checker.Progress), 3f), MenuRows.Yellow);
            }
            else if (_line.Action != UpdateAction.None)
            {
                Rect r = new Rect(ax, y + 4f, aw, HeadH - 8f);
                bool hot = MenuRows.Hot(r);
                Color tint = MenuRows.Hint(true, hot);
                MenuRows.KeyCap(r.x, cy, EnterText, tint);
                MenuRows.Text(new Rect(r.x + _capW + 12f, y, _actW + 2f, HeadH), _actionText, ActSize, TextAnchor.MiddleLeft, tint, false);
                if (MenuRows.Click(r)) DoAction("click");
            }
            y += HeadH;

            if (_reasonText.text.Length > 0)
            {
                if (_reasonForW != colW) { _reasonForW = colW; _reasonH = WinPx.CalcHeight(MenuRows.Wrap(ReasonSize), _reasonText, colW); }
                y += UpdateView.ReasonTop;
                // the by-hand install steps must be read to finish: dim, not grey
                Tinted(new Rect(x, y, colW, _reasonH), _reasonText, ReasonSize,
                       _stateShown == UpdateChecker.Status.Staged ? MenuRows.Dim : MenuRows.Grey);
                y += _reasonH + UpdateView.ReasonBelow;
            }
            y += 14f;

            // the Tool row, between two rules - drawn straight, not by RowLine: RowLine left out a rule
            // where another page's last band happened to end (cleared per tab since T-1049), and the
            // author found these two missing (QA #38, card 2026-12-20, T-0990)
            MenuRows.Fill(new Rect(x, y, colW, MenuRows.Px), MenuRows.Line);
            MenuRows.Text(new Rect(x, y, colW * 0.5f, RowH), ToolText, RowSize, TextAnchor.MiddleLeft, MenuRows.White, false);
            bool run = RunToolLoaded;
            bool pracOff = PackNotLoaded() || _switching;
            float px = x + colW - MenuRows.Inset - _pracW, rxs = px - Mathf.Round(SegSize * 1.2f) - _runW;
            Seg(new Rect(rxs, y, _runW + 2f, RowH), RunText, run, _switching);
            Seg(new Rect(px, y, _pracW + 2f, RowH), PracticeText, !run, pracOff && run);
            y += RowH;
            MenuRows.Fill(new Rect(x, y, colW, MenuRows.Px), MenuRows.Line);
            y += 8f;

            if (PackNotLoaded())
            {
                if (_notLoadedForW != colW) { _notLoadedForW = colW; _notLoadedH = WinPx.CalcHeight(MenuRows.Wrap(ReasonSize), _notLoadedText, colW); }
                Tinted(new Rect(x, y, colW, _notLoadedH), _notLoadedText, ReasonSize, MenuRows.Grey);
                y += _notLoadedH + 4f;
            }
            if (_switchErrorText.text.Length > 0)
            {
                if (_switchErrForW != colW) { _switchErrForW = colW; _switchErrH = WinPx.CalcHeight(MenuRows.Wrap(ReasonSize), _switchErrorText, colW); }
                Tinted(new Rect(x, y, colW, _switchErrH), _switchErrorText, ReasonSize, MenuRows.Red);
            }
        }

        // One answer of the Tool row: the current one white and underlined
        // in yellow; the other grey, yellow under the mouse, a click asks in
        // the box; `off` = not offered (dim).
        private void Seg(Rect r, GUIContent c, bool on, bool off)
        {
            if (on)
            {
                MenuRows.Text(r, c, SegSize, TextAnchor.MiddleLeft, MenuRows.White, true);
                MenuRows.Fill(new Rect(r.x, r.y + r.height * 0.5f + SegSize * 0.75f, r.width - 2f, 2f), MenuRows.Yellow);
                return;
            }
            if (off) { MenuRows.Text(r, c, SegSize, TextAnchor.MiddleLeft, MenuRows.Faint, true); return; }
            bool hot = MenuRows.Hot(r);
            MenuRows.Text(r, c, SegSize, TextAnchor.MiddleLeft, hot ? MenuRows.Hover : MenuRows.Grey, true);
            if (MenuRows.Click(r)) OpenSwitch();
        }

        private static void Tinted(Rect r, GUIContent c, int size, Color g)
        {
            Color was = GUI.color;
            GUI.color = new Color(g.r, g.g, g.b, g.a * was.a);
            WinPx.Label(r, c, MenuRows.Wrap(size));
            GUI.color = was;
        }

        // The changelog: a grey tag, then the line; it scrolls (the wheel) with a thin bar when long; a release read with no line for this version, the grey NoNotes line.
        private void DrawNotes(float x, float w, float h)
        {
            int n = _lineText.Length;
            if (_noNotes) { MenuRows.Text(new Rect(x, 0f, w, 20f), NoNotesText, NoteSize, TextAnchor.MiddleLeft, MenuRows.Grey, false); return; }
            if (n == 0 || w <= TagW + 20f || h <= 0f) return;
            float tw = w - TagW;
            if (_linesForW != w || _linesForK != WinPx.K)
            {
                _linesForW = w;
                _linesForK = WinPx.K;
                _linesH = 0f;
                GUIStyle st = MenuRows.Wrap(NoteSize);
                for (int i = 0; i < n; i++)
                {
                    _lineH[i] = Mathf.Max(18f, WinPx.CalcHeight(st, _lineText[i], tw)) + LineGap;
                    _linesH += _lineH[i];
                }
            }
            // whole lines: one per wheel step, none cut at the top or the bottom; the flat bar at the frame's right
            _notes.SetRows(_lineH, n, h);
            Rect view = new Rect(x, 0f, w + 14f, h);
            float clip = _notes.ClipH;
            FlatBar.DrawBlocks(NotesBarId, new Rect(x + w + 14f - FlatBar.Width, 0f, FlatBar.Width, h), view, _notes);

            WinPx.BeginGroup(new Rect(x, 0f, w, clip));
            float y = -_notes.Offset;
            GUIStyle wrap = MenuRows.Wrap(NoteSize);
            for (int i = 0; i < n && y < clip; i++)
            {
                float lh = _lineH[i];
                if (_notes.Shows(y, lh))
                {
                    if (i > 0) MenuRows.RowLine(0f, y, w);
                    MenuRows.Text(new Rect(0f, y + LineGap * 0.5f + 1f, TagW, 16f), _lineTag[i], 9, TextAnchor.MiddleLeft, MenuRows.Grey, true);
                    WinPx.Label(new Rect(TagW, y + LineGap * 0.5f, tw, lh - LineGap), _lineText[i], wrap);
                }
                y += lh;
            }
            WinPx.EndGroup();
        }

        // The switch box: the shade, the title, its dim lines, "Your run ends"
        // in red while a run or the timer is going, ESC BACK and ENTER RESTART.
        private void DrawSwitchBox(float w, float h)
        {
            MenuRows.Fill(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, 0.6f));
            float bw = Mathf.Min(SwitchBox.WidthUnits, w - 20f), pad = 22f, iw = bw - pad * 2f;   // the mock's 640 px (T-0907)
            if (_boxLinesForW != iw) { _boxLinesForW = iw; _boxLinesH = WinPx.CalcHeight(MenuRows.Wrap(NoteSize), _boxLines, iw); }
            bool runEnds = RunGoing;
            float bh = pad + 28f + 12f + _boxLinesH + (runEnds ? 18f : 0f) + 18f + 26f + pad;
            Rect box = new Rect(Mathf.Floor((w - bw) * 0.5f), Mathf.Floor(SwitchBox.Top(h, bh, MenuBodyTop)), bw, bh);
            MenuRows.Fill(box, MenuRows.BoxBg);
            MenuRows.Frame(box, MenuRows.BoxEdge);
            float x = box.x + pad, y = box.y + pad;
            MenuRows.Text(new Rect(x, y, iw, 28f), _boxTitle, 17, TextAnchor.MiddleLeft, MenuRows.White, false);
            y += 40f;
            Color dim = MenuRows.Dim, was = GUI.color;
            GUI.color = new Color(dim.r, dim.g, dim.b, dim.a * was.a);
            WinPx.Label(new Rect(x, y, iw, _boxLinesH), _boxLines, MenuRows.Wrap(NoteSize));
            GUI.color = was;
            y += _boxLinesH;
            if (runEnds)
            {
                MenuRows.Text(new Rect(x, y, iw, 18f), RunEndsText, NoteSize, TextAnchor.MiddleLeft, MenuRows.Red, false);
                y += 18f;
            }
            y += 18f;

            if (_switching)
            {
                // the box stays while the practice file downloads, then the game restarts
                int pct = (int)(_packFetch.Progress * 100f);
                if (pct != _percentShown)
                {
                    _percentShown = pct;
                    _progressText.text = _switchDownloaded || !_downloading ? "Restarting the game" : "Downloading the practice file " + pct + "%";
                }
                MenuRows.Text(new Rect(x, y, iw, 26f), _progressText, NoteSize, TextAnchor.MiddleLeft, MenuRows.Grey, false);
                return;
            }

            float kw = MenuRows.CapWidth(EscText, 10), bkw = MenuRows.Width(BackText, ActSize, false);
            Rect back = new Rect(x, y, kw + 12f + bkw + 2f, 26f);
            Color bt = MenuRows.Hint(true, MenuRows.Hot(back));
            MenuRows.KeyCap(x, y + 13f, EscText, bt);
            MenuRows.Text(new Rect(x + kw + 12f, y, bkw + 2f, 26f), BackText, ActSize, TextAnchor.MiddleLeft, bt, false);
            if (MenuRows.Click(back)) { CloseSwitch("BACK"); return; }

            float gw = MenuRows.Width(_boxGo, ActSize, false);
            Rect go = new Rect(x + iw - _capW - 12f - gw - 2f, y, _capW + 12f + gw + 2f, 26f);
            Color gt = MenuRows.Hint(true, MenuRows.Hot(go));
            MenuRows.KeyCap(go.x, y + 13f, EnterText, gt);
            MenuRows.Text(new Rect(go.x + _capW + 12f, y, gw + 2f, 26f), _boxGo, ActSize, TextAnchor.MiddleLeft, gt, false);
            if (MenuRows.Click(go)) { BoxGoes("click"); return; }
            // a click in the box that hits nothing is the box's
            Event e = Event.current;
            if (e != null && e.type == EventType.MouseDown && box.Contains(WinPx.Mouse)) e.Use();
        }
    }
}
