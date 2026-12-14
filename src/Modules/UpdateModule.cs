using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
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
        public override string DisplayName { get { return "Updates"; } }
        public override bool HasTab { get { return true; } }
        public override string TabTitle { get { return "Updates"; } }
        public override int TabOrder { get { return 70; } }

        private UpdateChecker _checker;
        private bool _autoOpened;

        // Built in Tick when the checker's text changes, never in DrawTab.
        private readonly GUIContent _statusText = new GUIContent("");
        private readonly GUIContent _downloadText = new GUIContent("Download");
        private string _messageShown, _latestShown;
        // The latest release is this build or older (a Dev build ahead of
        // stable): no greyed "Download <older>" button (I-0050).
        private bool _nothingNewer;

        // The latest release's changelog: what an update brings, or - once
        // installed - what this version changed (author's request).
        private readonly GUIContent _notesHeading = new GUIContent("");
        private readonly GUIContent _notesText = new GUIContent("");
        private string _notesShown;
        private Vector2 _notesScroll;
        private float _notesHeight;
        private string _autoInstallLabel = "";
        // T-0326: Settings > Network's startup switch was off.
        private bool _startupSkipped;
        private static readonly GUIContent StartupOffText = new GUIContent(
            "Not checked at startup (Settings > Network). Check again asks now.");

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);

            _checker = new UpdateChecker(ctx.Log, OverlayPlugin.PluginVersion);

            // Fixed for the session: the installer ran before any module.
            _autoInstallLabel = "Auto-install: " + UpdaterInstaller.Status;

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
            ctx.Runner.StartCoroutine(_checker.FetchPracticeFile(ctx.PluginPath, delegate(string error)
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
            if (!ReferenceEquals(_checker.Message, _messageShown))
            {
                _messageShown = _checker.Message;
                _statusText.text = "Status: " + _messageShown;
            }
            if (!ReferenceEquals(_checker.LatestVersion, _latestShown) || !ReferenceEquals(_checker.ReleaseNotes, _notesShown))
            {
                _latestShown = _checker.LatestVersion;
                _notesShown = _checker.ReleaseNotes;
                _downloadText.text = "Download v" + (_latestShown ?? "?");

                bool installed = _latestShown != null &&
                                 Data.ReleaseJson.CompareVersions(_latestShown, OverlayPlugin.PluginVersion) <= 0;
                _nothingNewer = installed;
                _notesHeading.text = _latestShown == null ? ""
                    : installed ? "What's new in v" + _latestShown + " (installed)"
                                : "What's new in v" + _latestShown;
                _notesText.text = _notesShown ?? (_latestShown != null ? "No changelog for this version." : "");
            }

            // A release caught mid-publish has no DLL yet; ask again rather
            // than leaving the runner to guess that "Check again" will work.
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
                    // Leave it clickable: Download again is always allowed.
                    _checker.GiveUpRetrying("GitHub still is not serving the file - try Download again later");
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
            OpenMyTab();
            // A toast as well: the update line is one HUD value and can be off.
            if (Ctx.Notice != null) Ctx.Notice.ShowGo(NoticeKind.Waits, "v" + _checker.LatestVersion + " AVAILABLE", "", TabId, "Updates");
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

        // ---- The run tool / practice tool switch (T-0562) ----
        private bool _confirmSwitch;
        private bool _switching;
        private readonly GUIContent _confirmText = new GUIContent("");
        private readonly GUIContent _currentText = new GUIContent("");
        private string _switchError;
        private bool _switchDownloaded;
        private bool _downloading;

        private bool RunToolLoaded { get { return Host == null || ProfileSwitch.RunToolRunning(Host.Profile == ModuleProfile.Race, PracticePack.Loaded); } }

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
        // comes back the same (T-0637); the reason is shown instead. Fixed for the launch.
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

        private float DrawProfileSwitch(float w, float y)
        {
            float y0 = y;
            y += 8f;
            if (_currentText.text.Length == 0) _currentText.text = "Tool: " + ProfileSwitch.Current(RunToolLoaded);
            y += UiText.Draw(12, y, w - 24, _currentText) + 4f;
            bool toPractice = RunToolLoaded;
            bool download = toPractice && PackNeedsDownload();
            if (_switching)
            {
                int pct = (int)(_checker.Progress * 100f);
                if (pct != _percentShown)
                {
                    _percentShown = pct;
                    _progressText.text = _switchDownloaded || !_downloading ? "Restarting the game..." : "Downloading the practice file... " + pct + "%";
                }
                y += UiText.Draw(12, y, w - 24, _progressText) + 4f;
            }
            else if (_confirmSwitch)
            {
                y += UiText.Draw(12, y, w - 24, _confirmText) + 4f;
                if (WinPx.Button(new Rect(12, y, 130, 26), "Restart now")) StartSwitch(toPractice, download);
                if (WinPx.Button(new Rect(150, y, 100, 26), "Cancel")) _confirmSwitch = false;
                y += 34f;
            }
            else if (PackNotLoaded())
            {
                y += UiText.Draw(12, y, w - 24, _notLoadedText) + 4f;
            }
            else
            {
                if (WinPx.Button(new Rect(12, y, 230, 26), ProfileSwitch.ButtonText(RunToolLoaded, download)))
                {
                    _switchError = null;
                    _confirmText.text = ProfileSwitch.ConfirmText(!toPractice, download, Ctx.Run != null && Ctx.Run.Active);
                    _confirmSwitch = true;
                }
                y += 34f;
            }
            if (_switchError != null) y += UiText.Draw(12, y, w - 24, _switchError) + 4f;
            return y - y0;
        }

        private void StartSwitch(bool toPractice, bool download)
        {
            _confirmSwitch = false;
            _switchError = null;
            _switchDownloaded = false;
            if (toPractice && download)
            {
                if (Ctx.Runner == null) { _switchError = "Could not download the practice file: no coroutine runner."; return; }
                _switching = true;
                _downloading = true;
                _percentShown = -1;
                Ctx.Runner.StartCoroutine(_checker.FetchPracticeFile(Ctx.PluginPath, delegate(string error)
                {
                    _downloading = false;
                    _percentShown = -1;
                    if (error != null)
                    {
                        _switching = false;
                        _switchError = "Could not download the practice file (" + error + "). Nothing changed.";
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

        private void ApplySwitch(bool toPractice)
        {
            _switching = true;
            try
            {
                bool run = Ctx.Run != null && Ctx.Run.Active;
                Host.ProfileEntry.Value = toPractice ? ModuleProfile.Practice : ModuleProfile.Race;
                Ctx.Config.Save();
                // log: Profile switch
                Ctx.Log.LogInfo(ProfileSwitch.LogLine(!toPractice, _switchDownloaded, run));
                // Waits for this game to exit, starts it through Steam, and
                // starts the exe itself if Steam did not bring it up. Handed
                // to explorer so it is not this game's child: Steam drops a
                // launch while a child of the game lives, and the game's
                // environment turns BepInEx off in a child (ProfileSwitch.RelaunchScript).
                System.Diagnostics.Process self = System.Diagnostics.Process.GetCurrentProcess();
                string script = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ForestOverlay-relaunch.cmd");
                System.IO.File.WriteAllText(script, ProfileSwitch.RelaunchScript(self.Id, self.MainModule.FileName), new System.Text.UTF8Encoding(false));
                System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo("explorer.exe", "\"" + script + "\"");
                psi.UseShellExecute = false;
                System.Diagnostics.Process.Start(psi);
                Application.Quit();
            }
            catch (System.Exception ex)
            {
                _switching = false;
                _switchError = "Could not restart the game (" + ex.Message + "). Restart it yourself to apply.";
                Ctx.Log.LogWarning("Profile switch: " + ex.Message);
            }
        }

        private float _tabW;
        private float _tabH;

        public override float MenuInset { get { return 12; } }

        public override void DrawTab(Rect area)
        {
            _tabW = area.width;
            _tabH = area.height;
            float w = _tabW;

            float y = 28f;
            y += UiText.Draw(12, y, w - 24, "Installed: v" + OverlayPlugin.PluginVersion);
            y += UiText.Draw(12, y, w - 24, _statusText);
            y += UiText.Draw(12, y, w - 24, _autoInstallLabel) + 6f;
            if (_startupSkipped && _checker.State == UpdateChecker.Status.Idle)
                y += UiText.Draw(12, y, w - 24, StartupOffText) + 6f;

            bool canDownload = _checker.State == UpdateChecker.Status.UpdateAvailable ||
                               _checker.State == UpdateChecker.Status.DownloadRetry;

            float checkX = 12f;
            if (canDownload || !_nothingNewer)
            {
                GUI.enabled = canDownload;
                if (WinPx.Button(new Rect(12, y, 190, 26), _downloadText))
                {
                    if (Ctx.Runner != null)
                    {
                        _downloadRetries = 0;
                        _nextDownloadRetry = 0f;
                        Ctx.Runner.StartCoroutine(_checker.Download(Ctx.PluginPath));
                    }
                }
                GUI.enabled = true;
                checkX = 210f;
            }

            // Kept (T-0254, unlike the other lists' buttons): the check reads
            // api.github.com's latest release - 60 calls an hour per IP - so
            // nothing re-asks it by itself beyond the startup check and the
            // mid-publish retries; a re-check is the runner's click.
            if (WinPx.Button(new Rect(checkX, y, 130, 26), "Check again"))
            {
                if (Ctx.Runner != null) Ctx.Runner.StartCoroutine(StartCheck());
            }
            y += 34f;

            if (_checker.State == UpdateChecker.Status.Staged)
                y += UiText.Draw(12, y, w - 24, _checker.Message);
            else
                y += UiText.Draw(12, y, w - 24,
                                 UpdaterInstaller.Installed ? "Downloaded updates install on the next game start."
                                                            : "Auto-install is unavailable - downloads must be swapped in by hand.");

            y += DrawProfileSwitch(w, y);

            // The changelog, scrolled: it can be longer than the tab.
            if (_notesHeading.text.Length == 0) return;
            y += 8f;
            WinPx.Label(new Rect(12, y, w - 24, 20), _notesHeading);
            y += 22f;

            Rect view = new Rect(12, y, w - 24, Mathf.Max(60f, _tabH - y - 8f));
            float inner = view.width - 20f;
            _notesScroll = WinPx.BeginScrollView(view, _notesScroll, new Rect(0, 0, inner, Mathf.Max(_notesHeight, 20f)));
            _notesHeight = UiText.DrawDim(0, 0, inner, _notesText);
            WinPx.EndScrollView();

        }
    }
}
