using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using ForestOverlay.Modules;
using UnityEngine;

namespace ForestOverlay
{
    // ------------------------------------------------------------------
    // v0.5.0
    //
    //   * Restructured into modules. Plugin now only does lifecycle and
    //     composition; every feature is a self-contained OverlayModule
    //     and adding one is a class plus a line in BuildModules().
    //   * Cursor unlock actually works. v0.4.0 fought Cursor.lockState and
    //     lost, because TheForest.UI.VirtualCursor.LateUpdate re-locks it
    //     (which warps the pointer to screen centre) whenever
    //     TheForest.Utils.Input.IsMouseLocked is true. We now flip that
    //     flag instead, which is what the ESC menu does. See
    //     Core/CursorController.
    //   * Per-item inventory breakdown, with pinnable HUD counters.
    //   * Teleport library loaded from text files, so spots can be
    //     contributed without touching code.
    //   * PRACTICE in the HUD's title line whenever the practice file is loaded.
    // ------------------------------------------------------------------

    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public class OverlayPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.deter.forestoverlay";
        public const string PluginName = "ForestOverlay";
        public const string PluginVersion = "0.24.552";

        private const KeyCode ToggleHudKeyDefault = KeyCode.F5;

        // The ModAPI notices (T-0246; the notice form, T-0761). No window then:
        // the overlay is off, so no key goes anywhere.
        private const string ModApiWhat = "MODAPI FOUND", ModApiWhy = "restart the game once to turn Forest Overlay on";
        private const string ModApiFailedWhat = "FOREST OVERLAY NOT STARTED", ModApiFailedWhy = "ModAPI's game files could not be fixed, please send the log";

        private ModuleHost _host;
        private PlayerRef _player;
        private GameBridge _bridge;
        private InventoryReader _inventory;
        private PlayerStateReader _playerState;
        private PracticeState _practice;
        private ExternalModWatch _modWatch;
        private readonly Notice _notice = new Notice();
        private const float NoticeHoldMax = 90f;
        private NoticeView _noticeView;
        private GameEvents _events;
        private WorldEvents _worldEvents;
        private RunStartLoad _runStart;   // a run spot's start through the game's own load (T-0469)
        private TitleLineView _titleLine; // the version line beside the title's build number (T-0604)
        private LogKeeper _logs;

        private GUIStyle _hudLabelStyle;
        private int _hudStyleVersion = -1;

        // Dragging the HUD column: only in Edit HUD, by its grip (T-0317;
        // the cursor is free then). Kept here while dragging, clamped
        // live, written once on release (gotchas 60-61).
        private MainWindowModule _mainWindow;
        private bool _hudDragging;
        private Vector2 _hudDragOffset;
        private float _hudDragX, _hudDragY;

        // ------------------------------------------------------------------
        private void Awake()
        {
            // Every lifecycle method is individually guarded. A throwing
            // Awake kills the plugin silently while BepInEx still reports
            // it as loaded - that has already cost this project a debugging
            // session once.
            try
            {
                Logger.LogInfo(PluginName + " v" + PluginVersion + " loading (net35 / Unity 5.6).");
                Lifecycle.Log = Logger;
                // Before the first Bind writes it (T-0474: an update from a one-file version).
                PracticePack.InstallExisted = File.Exists(Config.ConfigFilePath);

                string configDir = Path.Combine(Paths.ConfigPath, PluginName);
                if (!Directory.Exists(configDir)) Directory.CreateDirectory(configDir);

                // First, so even an inert plugin keeps its session's log.
                int keptLogs = Config.Bind("Diagnostics", "KeptLogs", 3,
                    "How many previous sessions' LogOutput.log to keep in config/ForestOverlay/logs " +
                    "(the game replaces LogOutput.log on every launch).").Value;
                _logs = new LogKeeper(Paths.BepInExRootPath, Paths.GameRootPath, configDir, keptLogs, Logger);
                UnityErrorLog.Start(Logger, _logs.Folder, _logs.SessionName + " v" + PluginVersion);

                // Before any module loads, so they read the shipped lists.
                Data.ShippedData.Install(configDir, new Core.BepLog(Logger));

                // Arms the next update: the patcher is what installs it.
                UpdaterInstaller.Install(Logger);
                UpdateChecker.TidyPluginFolder(System.Reflection.Assembly.GetExecutingAssembly().Location, Logger);

                // ModAPI's Assembly-CSharp kills Mono under our patches until
                // the patcher repairs it; the patcher installed just above
                // runs from the next launch (T-0246).
                ModApi.Repair modApi = ModApi.State();
                if (modApi == ModApi.Repair.NeedsRestart)
                {
                    Logger.LogWarning("ModAPI: its Assembly-CSharp is not repaired this launch (the patcher was just installed) - overlay off until the game is restarted.");
                    _notice.Show(NoticeKind.Waits, ModApiWhat, ModApiWhy, 20f);
                    ForgetNewInstall();
                    return;
                }
                if (modApi == ModApi.Repair.Failed)
                {
                    Logger.LogError("ModAPI: the patcher could not repair its Assembly-CSharp (see the 'ModAPI fix:' line above) - overlay off.");
                    _notice.Show(NoticeKind.NotDone, ModApiFailedWhat, ModApiFailedWhy, 20f);
                    ForgetNewInstall();
                    return;
                }

                _bridge = new GameBridge(Logger);
                LatePass.Log = line => Logger.LogInfo(line);   // log: Late pass
                _player = new PlayerRef(Logger);
                _inventory = new InventoryReader(Logger);
                _playerState = new PlayerStateReader(Logger);
                _practice = new PracticeState();
                // ModAPI's rebuilt game code (UltimateCheatmenu...): the
                // session is flagged, nothing refused (T-0295; rule 12).
                if (ModApi.Present())
                {
                    Logger.LogWarning("ModAPI: loaded - this session is flagged (the HUD's ModAPI flag, every run mode attempt).");
                    _practice.SetModApi(true);
                }
                // Other plugins / DLLs / patches (T-0308): looked at on the
                // first Update, when every plugin has loaded.
                _modWatch = new ExternalModWatch(Logger, _practice, PluginGuid, System.Reflection.Assembly.GetExecutingAssembly().Location);

                // Read-only postfixes on the endgame cutscene methods.
                // Installed before modules so none can miss an event.
                _events = new GameEvents(Logger);
                _events.Install(PluginGuid);
                InventoryFrameRate.Install(Logger, PluginGuid);   // T-0517: no 60 fps cap in the inventory
                _worldEvents = new WorldEvents(Logger);
                _runStart = new RunStartLoad(Logger, PluginGuid);
                _titleLine = new TitleLineView(Logger, PluginVersion);

                ModuleContext ctx = new ModuleContext();
                ctx.Log = Logger;
                ctx.Config = Config;
                ctx.Bridge = _bridge;
                ctx.Player = _player;
                ctx.Inventory = _inventory;
                ctx.PlayerState = _playerState;
                ctx.Practice = _practice;
                ctx.Run = new RunMode(Logger, _notice, _practice);
                ctx.Notice = _notice;
                ctx.Events = _events;
                ctx.WorldEvents = _worldEvents;
                ctx.RunStart = _runStart;
                ctx.Network = new NetworkSwitches(Config, Logger);
                ctx.KeyHints = new KeyHints(Config);
                ctx.Features = new OverlayFeatures(Config);
                // each declares its own Settings rows (T-0954)
                ctx.Features.Declare(ctx.Settings, Logger);
                ctx.KeyHints.Declare(ctx.Settings, ctx.Features);
                ctx.Network.Declare(ctx.Settings);
                ctx.ConfigDirectory = configDir;
                ctx.Logs = _logs;
                ctx.Runner = this;
                ctx.PluginPath = System.Reflection.Assembly.GetExecutingAssembly().Location;

                _host = new ModuleHost(ctx);
                // Where the frame's time goes (the Perf line's Frame lines, the summaries' phases):
                // read-only, in the run file too (decisions.md, FrameTimer ships).
                ForestOverlay.Game.FrameTimer.Install(gameObject);
                ForestOverlay.Game.FrameTimer.Log = Logger;
#if DEV
                ForestOverlay.Game.FrameTimer.CameraHooks = true;   // the Dev build keeps the per-camera breakdown
#endif
                // A notice's key cap is the window key as bound (T-0761).
                _notice.WindowKey = WindowKey;
                _notice.Hold();   // what the modules say while the game starts waits for the title screen (T-1053)
                // The practice file beside this one, if its version is ours (T-0474).
                IModulePack pack = PracticePack.Load(ctx.PluginPath, _host.Profile == ModuleProfile.Race, Logger);
                if (PracticePack.State == Data.PackState.OtherVersion)
                    _notice.ShowGo(NoticeKind.NotDone, Data.PracticePackRules.OtherVersionWhat, Data.PracticePackRules.OtherVersionWhy, UpdateModule.TabId, "Updates", 12f);
                BuildModules(_host, pack);
                _host.InitialiseAll();
                StallWatch.Start(Logger, _logs != null ? _logs.Folder : null, _host.ModuleNames());

                // Registered through the same table as every module key so
                // it is rebindable and shows up in the settings panel.
                // Two separate switches. "Hide HUD" meaning "hide one box"
                // was surprising: a runner clearing the screen for a
                // recording means all of it.
                _host.Hotkeys.Add("ui.toggleAll", ToggleHudKeyDefault,
                                  "Show / hide ALL overlay UI", ToggleAllUi);
                _host.Hotkeys.Add("ui.toggleInfo", KeyCode.None,
                                  "Show / hide the HUD values", ToggleInfoBox);

                Logger.LogInfo("Modules: " + _host.Count + " registered.");
                Logger.LogInfo(PracticePack.LogLine(_host.PackModules));   // log: Practice pack
                // log: Profile
                Logger.LogInfo(ModuleProfiles.StartupLine(_host.Profile, _host.Count, _host.Skipped, RunIntegrity.PatchedCount()));
                Logger.LogInfo("Keys: " + _host.Hotkeys.Describe());
            }
            catch (Exception ex)
            {
                Logger.LogError("Awake() threw - overlay will be inert: " + ex);
            }
        }

        // A new install that stopped before its modules (ModAPI) wrote only a
        // default config: gone again, so the restart is still its first launch
        // and not an update (no "NEW LOOK", no practice file fetched unasked).
        private void ForgetNewInstall()
        {
            if (PracticePack.InstallExisted) return;
            try { File.Delete(Config.ConfigFilePath); }
            catch (Exception ex) { Logger.LogWarning("Could not put the new config file off to the next launch: " + ex.Message); }
        }

        // ------------------------------------------------------------------
        // The whole registration surface. Adding a feature is one line.
        // ------------------------------------------------------------------
        // Each line names the module's kind, so a profile that leaves the
        // kind out never constructs it (T-0471; ModuleHost.Register checks
        // the kind matches). The practice file's modules (and in the Dev
        // build the dev tools) come from `pack` at its slots, null when it
        // is not loaded (T-0474; src/Practice/PracticePack.cs).
        private static void BuildModules(ModuleHost host, IModulePack pack)
        {
            host.Register(ModuleKind.Core, () => new CommandLineModule());  // the typed command line (T-1441)
            host.Register(ModuleKind.Core, () => new MainWindowModule());   // the shell every tab lives in
            host.Register(ModuleKind.Core, () => new UpdateModule());       // info-only
            host.Register(ModuleKind.Core, () => new SettingsModule());     // info-only
            host.Register(ModuleKind.Core, () => new RunInfoModule());      // info-only
            // The free (manual) timer is part of RunTimerModule (T-0749), its keys unbound.
            host.Register(ModuleKind.Core, () => new InventoryModule());    // info-only
            host.Register(ModuleKind.Core, () => new CollectiblesModule()); // info-only (100% tracking)
#if DEV
            // The dev tooling is in the Dev build only (T-0472; ForestOverlay.csproj DevSources).
            host.Register(ModuleKind.Dev, () => new DumpModule());         // info-only
            host.Register(ModuleKind.Dev, () => new ExplorerModule());     // info-only
#endif
            host.RegisterPack(pack, PackSlot.AfterCollectibles);            // debug views, practice, savestates
            host.Register(ModuleKind.Core, () => new RunTimerModule());     // the timer of record: attempts, splits panel, HUD run values (before PracticeRunModule, its listener)
            host.Register(ModuleKind.Core, () => new RunResultsModule());   // the results panel after a run (Core, T-0526; its RESTART and WATCH keys are practice's)
            host.RegisterPack(pack, PackSlot.AfterRunResults);              // practice runs
            host.Register(ModuleKind.Core, () => new DeathReloadModule());  // Settings > DEATHS: Reload save on death (Race: Automatically restart attempt on death)
#if DEV
            // The test bridge: this file's own alone, or the practice file's with its commands (T-0693; Data/BridgeChoice).
            if (BridgeChoice.RunFileRegistersBridge(pack != null && pack.BringsBridge)) host.Register(ModuleKind.Dev, () => new BridgeModule()); // dev tool, off by default
#endif
            host.RegisterPack(pack, PackSlot.AfterDeathReload);             // Settings > DEATHS's practice half, QA and bridge (Dev), community
            host.Register(ModuleKind.Core, () => new RunUploadModule());    // finished runs to forest.deter.cloud (drawn in the Runs tab)
            host.Register(ModuleKind.Core, () => new SrcSendModule());      // a finished run sent to speedrun.com with the runner's key (T-1010; drawn by the main window, Settings, the finish panel, the Runs tab)
            host.Register(ModuleKind.Core, () => new ProblemReportModule()); // automatic problem reports to forest.deter.cloud (T-0549; drawn in the Runs tab's upload section)
            host.Register(ModuleKind.Core, () => new RunModeModule());      // run mode: a new game = a run, practice locked (drawn in the Runs tab)
            host.Register(ModuleKind.Core, () => new RunsTabModule());      // the Runs tab's run mode + upload sections: its own tab in the run file, the practice Runs tab's two sections with it (T-0482)
            host.RegisterPack(pack, PackSlot.AfterRunMode);                 // TAS (Dev), map, paint, the Developer tab (Dev)
            host.Register(ModuleKind.Core, () => new InputOverlayModule());  // info-only: the keys and mouse buttons pressed, drawn in Edit HUD style (T-0302)
            host.Register(ModuleKind.Core, () => new GameControlsModule());  // extra game bindings in the game's Rewired maps, drawn in Settings (T-0343); allowed in runs
            host.RegisterPack(pack, PackSlot.AfterGameControls);            // the zone editor, the live link (Dev)
            host.Register(ModuleKind.Core, () => new GameFixesModule());     // always on: the load-leak fixes and performance patches, moved out of Savestate / Debug views (T-0458)
            host.Register(ModuleKind.Core, () => new DisplayModeModule());   // borderless windowed in the game's Options display row (T-0587); display only, both files
            host.Register(ModuleKind.Core, () => new OptionMenusModule());   // the game's option menus' < > settings as dropdowns (T-0588); sets what the arrows set, both files
        }

        // ------------------------------------------------------------------
        private void Update()
        {
            try
            {
#if DEV
                FinishFrame.UpdateBegins(Logger);
#endif
                StallWatch.Beat(Time.frameCount);
                StallWatch.At(StallWatch.Hook.Update, -1);
                UnityErrorLog.Flush();
                if (_logs != null) _logs.Tick(Time.realtimeSinceStartup);
                if (_modWatch != null) _modWatch.Tick(Time.realtimeSinceStartup);
                if (_host == null) return;

                _player.Tick();
                // the title screen is up, or (a scene the tool does not know) it is long past
                if (_notice.Held && (PlayerRef.AtTitleScreen || Time.realtimeSinceStartup > NoticeHoldMax)) _notice.Release();

                // Before modules, so a split fires in the frame its
                // cutscene flag rose.
                if (_events != null) _events.Tick();
                if (_runStart != null) _runStart.Tick();
                if (_worldEvents != null) _worldEvents.Tick(_player);
                if (_player.Found)
                {
                    _bridge.ResolvePlayerController(_player.Transform);
                    _bridge.ResolveRotators(_player.Transform);
                }

                _host.Tick();
                // The title screen keeps one line of ours: the version,
                // beside the game's build number, drawn by the game's
                // menu (author, 2026-12-12). Hidden with the overlay
                // and while the HUD editor shows the HUD's own.
                if (_titleLine != null) _titleLine.Tick(HudGate.TitleLine(_host.WorldHidden, _host.UiVisible), WindowKey());
                _practice.Compact = _host.Hud.Compact;

                // Unity's GUI layout pass allocates every frame; only our
                // windows need it (Game/PerfPatches, fix 1) - and the start's
                // cover: without the pass our OnGUI draws under the game's
                // IMGUI, and the opening's black fade (PlayMakerGUI's
                // CameraFadeOut) hid the cover for ~5 s (T-0949, gotcha 134).
                // Set here, before this frame's OnGUI.
                useGUILayout = HudGate.NeedsLayout(PerfPatches.OverlayLayout,
                    _host.UiVisible && (_host.AnyPanelOpen() || _notice.Active),
                    _coverWasUp || (_runStart != null && (_runStart.CoverNow || _runStart.GameLoadingShown)));
            }
            catch (Exception ex) { Lifecycle.Fail("OverlayPlugin.Update", ex); }
            finally
            {
                StallWatch.Leave();
#if DEV
                FinishFrame.UpdateEnds();
#endif
            }
        }

        private void ToggleAllUi()
        {
            _host.UiVisible = !_host.UiVisible;
            Logger.LogInfo("UI " + (_host.UiVisible ? "shown (show / hide all key)."
                                                  : "hidden (show / hide all key) - press it again to show."));
        }

        private void ToggleInfoBox()
        {
            _host.HudVisible = !_host.HudVisible;
        }

        // Unfocused with runInBackground off, Unity stops the frames: not a stall.
        private void OnApplicationFocus(bool focused)
        {
            try { StallWatch.SetPaused(!focused && !Application.runInBackground); }
            catch (Exception ex) { Lifecycle.Fail("OverlayPlugin.OnApplicationFocus", ex); }
        }

        private void OnApplicationQuit()
        {
            try
            {
                try { if (_logs != null) _logs.CopyNew(); }
                catch (Exception) { }
                // The open problem bundle is written and its upload started (T-0619).
                ProblemReportModule problems = _host != null ? _host.Find<ProblemReportModule>() : null;
                if (problems != null) problems.CloseForQuit();
            }
            catch (Exception ex) { Lifecycle.Fail("OverlayPlugin.OnApplicationQuit", ex); }
        }

        private void OnDestroy()
        {
            try
            {
                try { if (_host != null) _host.Shutdown(); }
                catch (Exception ex) { Logger.LogWarning("OnDestroy: " + ex.Message); }

                if (_events != null) _events.Uninstall();
                if (_runStart != null) _runStart.Uninstall();
                UnityErrorLog.Stop();
            }
            catch (Exception ex) { Lifecycle.Fail("OverlayPlugin.OnDestroy", ex); }
        }

        // ------------------------------------------------------------------
        private void OnGUI()
        {
            if (_host == null && !_notice.Active) return;

            try
            {
#if DEV
                FinishFrame.GuiBegins();
#endif
                // Inert: only a notice set before the modules (ModAPI).
                if (_host == null) { EnsureStyles(); DrawNotice(); return; }

                StallWatch.At(StallWatch.Hook.OnGui, -1);
                // A new-game run start runs under a cover (T-0595,
                // Game/NewGameStart): first, so the F2 window and notices stay
                // on top - with the overlay hidden too. The cover is our own
                // copy of the game's loading screen (T-0949: the logo sweeping
                // in with the start, LOADING pulsing); with the game's logo found it stays
                // up over the game's own title loading screen too, so a start
                // is one steady screen from the click to control.
                bool cover = false;
                if (_runStart != null)
                {
                    bool loading = _runStart.GameLoadingShown;
                    if ((_runStart.CoverNow || loading) && !_lookTried) { _lookTried = true; LoadingLook.Resolve(Logger); }
                    if (!_runStart.CoverNow && !loading) _lookTried = false;   // looked up again at the next start if missing
                    cover = _runStart.CoverNow || (loading && LoadingLook.Logo != null);
                    if (cover && Event.current.type == EventType.Repaint)
                    {
                        float now = Time.realtimeSinceStartup;
                        if (!_coverWasUp) { _sweep = 0f; _sweepAt = now; }   // a new start: the bar from empty
                        _sweep = LoadingSweep.Step(_sweep, _runStart.SweepTarget(), now - _sweepAt);
                        _sweepAt = now;
                    }
                    if (Event.current.type == EventType.Repaint) _coverWasUp = cover;
                }
                if (cover) DrawStartCover();
                // While the world is not on screen (T-0604): a loading
                // screen, the cover, the whole title screen (GameLoading.Now
                // is true there) only the pieces HudGate keeps draw - with an
                // attempt open the title, the code and the timer over a load,
                // the code and the timer on the title screen (T-0779); between
                // attempts nothing, as outside run mode (I-0185). The F2 window and
                // notices still draw; the HUD editor shows the HUD it edits.
                HudWidgets hudWidgets = _host.Hud.Widgets;
                RunMode run = _host.Context.Run;
                bool inAttempt = run != null && HudGate.InAttempt(run.Active, run.AttemptOpen);
                _host.SetHudGate(HudGate.ScreenOf(GameLoading.Now, PlayerRef.AtTitleScreen, cover), inAttempt,
                                 hudWidgets != null && hudWidgets.Editing,
                                 _host.AnyModeHidesHud() && !_host.AnyPanelOpen());   // T-0810
                bool titleShown = _host.Shows(HudPiece.Title);
                // Run mode's code stays on screen with the overlay hidden:
                // a recording needs it (docs/run-mode.md phase 2).
                // So does the practice file's PRACTICE title (T-0739).
                if (!_host.UiVisible)
                {
                    _host.DrawScreensAlways();
                    if (TitlePractice && titleShown) DrawTitleAlone();
                    _host.DrawHoldRing();
                    return;
                }

                _host.InputTaken();   // the open command line first; the windows are still declared for this event

                long allocStart = _host.Perf.BeginAlloc();
                bool exact = AllocSeam.Counting;
                long bytes0 = exact ? AllocSeam.MainBytes : 0;
                EnsureStyles();
                // An in-world mode (T-0783): the column hides, its title line stays.
                bool mode = _host.AnyModeOn() && !_host.AnyPanelOpen();
                bool column = _host.HudVisible && !_host.WorldHidden && !mode;
                if (column)
                {
                    StallWatch.At(StallWatch.Hook.DrawHud, -1);
                    DrawHud();
                }
                // The title line on its own: the practice file's PRACTICE
                // whenever the HUD column is not drawn with it, the HUD's
                // title over a loading screen in an attempt (T-0779), where the
                // column's other values hide, and in an in-world mode (T-0783).
                if (titleShown && !(column && HudHasTitle())
                    && (TitlePractice || mode || (_host.HudVisible && HudHasTitle())))
                    DrawTitleAlone();
                _host.DrawScreens();   // each piece gated by its ScreenPiece (HudGate)
                _host.DrawScreensAlways();
                _host.DrawPanels();
                _host.DrawHoldRing();
                if (_notice.Active)
                {
                    StallWatch.At(StallWatch.Hook.Notice, -1);
                    DrawNotice();
                }
                _host.Perf.EndAlloc(allocStart);
                if (exact && AllocSeam.Counting) _host.CountGuiAlloc(AllocSeam.MainBytes - bytes0);
            }
            catch (Exception ex)
            {
                // Disable rather than throw every frame; an exception here
                // repeats several times per frame and floods the log.
                if (_host != null) _host.HudVisible = false;
                Logger.LogError("OnGUI() threw, HUD disabled: " + ex);
            }
            finally
            {
                StallWatch.Leave();
#if DEV
                FinishFrame.GuiEnds();
#endif
            }
        }

        private void EnsureStyles()
        {
            if (_hudLabelStyle != null) return;

            // Wraps: a long line (an update message, a spot name in the
            // practice marker) was cut off at the box edge.
            _hudLabelStyle = UiKit.StylePlain(GUI.skin.label);
            _hudLabelStyle.padding = new RectOffset(0, 0, 0, 0);
            _hudLabelStyle.wordWrap = true;
        }

        // The notices (T-0761): Core/NoticeView draws them, top centre.
        private void DrawNotice()
        {
            if (_noticeView == null) _noticeView = new NoticeView(_notice);
            _noticeView.Draw();
        }

        // The window key as bound now (F2 by default): a notice's key cap.
        private HotkeyMap.Binding _windowKey;
        private string WindowKey()
        {
            if (_windowKey == null && _host != null) _windowKey = _host.Hotkeys.Find("panel.main");
            return _windowKey != null ? _windowKey.Name : "";
        }

        // Text size from Settings -> HUD; 0 = the skin's own (the old look).
        private void ApplyHudStyle(HudSettings s)
        {
            _hudStyleVersion = s.Version;
            int px = s.TextSize;
            _hudLabelStyle.fontSize = px;
        }

        // The column's title line (T-0602; T-0709, author 2026-12-13): FOREST
        // OVERLAY white and the version grey, the fullscreen menu's title pair
        // at the menu's pixel size. A fixed look: its own styles (not
        // UiKit's, so no palette re-colours them), not the HUD text size.
        // Drawn at identity in whole screen pixels, the black ring a whole
        // pixel step and opaque: under the HUD's scale the glyphs and the
        // ring's fractional offsets blended into a broken stroke, and a
        // see-through grey over a see-through ring was hard to read.
        private static readonly int TitleLineIndex = HudLines.IndexOfKey("ShowTitle");
        private static readonly GUIContent TitleWordText = new GUIContent(Watermark.Word);
        private static readonly GUIContent TitleVersionText = new GUIContent(Watermark.Version(PluginVersion));
        private static readonly GUIContent TitlePracticeText = new GUIContent(Watermark.Practice);
        // PRACTICE is the menu's one yellow, as in the menu (T-0779; ui-pass.md *The closing review* round 8).
        private static readonly Color TitlePracticeColour = MenuRows.Yellow;
        private static readonly Color TitleVersionColour = new Color(Watermark.VersionGrey, Watermark.VersionGrey, Watermark.VersionGrey, 1f);
        private GUIStyle _hudTitleStyle, _hudVersionStyle;
        private Font _hudTitleFont;
        // Sizes in screen pixels, for the screen height they were measured at.
        private int _titleForH = -1, _titleWordPx, _titleVerPx, _titleGapPx, _titleRingPx;
        private float _titleWordW, _titleVerW, _titleWordH, _titleVerH, _titlePracW;
        // PRACTICE after the version (T-0739): the practice file loads once, at start.
        private static bool TitlePractice { get { return PracticePack.Loaded; } }
        // The same in the HUD's units (pixels / scale), for the column's layout.
        private float _hudTitleW = -1f, _hudTitleH, _titleForF = -1f;

        private static GUIStyle TitleStyle(Font font, int px)
        {
            GUIStyle st = new GUIStyle();
            st.font = font;
            st.fontSize = px;
            st.fontStyle = FontStyle.Normal;
            st.alignment = TextAnchor.UpperLeft;
            st.wordWrap = false;
            st.richText = false;
            st.clipping = TextClipping.Overflow;
            st.padding = new RectOffset(0, 0, 0, 0);
            st.normal.textColor = Color.white;
            return st;
        }

        private void MeasureTitle()
        {
            int h = Screen.height;
            float f = GUI.matrix.m00 > 0.01f ? GUI.matrix.m00 : 1f;
            Font font = UiFont.Font != null ? UiFont.Font : GUI.skin.font;
            if (h != _titleForH || !ReferenceEquals(font, _hudTitleFont) || _hudTitleStyle == null)
            {
                _titleForH = h;
                _hudTitleFont = font;
                _titleWordPx = Watermark.WordPx(h);
                _titleVerPx = Watermark.VersionPx(h);
                _titleGapPx = Watermark.GapPx(h);
                _titleRingPx = Watermark.OutlinePx(h);
                _hudTitleStyle = TitleStyle(font, _titleWordPx);
                _hudVersionStyle = TitleStyle(font, _titleVerPx);
                Vector2 word = _hudTitleStyle.CalcSize(TitleWordText);
                Vector2 ver = _hudVersionStyle.CalcSize(TitleVersionText);
                _titleWordW = Mathf.Ceil(word.x); _titleWordH = Mathf.Ceil(word.y);
                _titlePracW = Mathf.Ceil(_hudTitleStyle.CalcSize(TitlePracticeText).x);
                _titleVerW = Mathf.Ceil(ver.x); _titleVerH = Mathf.Ceil(ver.y);
                _titleForF = -1f;
            }
            if (f == _titleForF) return;
            _titleForF = f;
            float ring = 2f * _titleRingPx;
            _hudTitleW = (_titleWordW + _titleGapPx + _titleVerW + (TitlePractice ? _titleGapPx + _titlePracW : 0f) + ring) / f;
            _hudTitleH = (Mathf.Max(_titleWordH, _titleVerH) + ring + 2f) / f;
        }

        private void DrawTitleLine(float x, float y, float h)
        {
            Event e = Event.current;
            if (e == null || e.type != EventType.Repaint || _hudTitleStyle == null) return;
            // the game's option menu draws the title where the overlay menu has it (T-0801); the line's room stays
            if (OptionMenusModule.OwnsTitle) return;
            // The line's corner in screen pixels, on a whole pixel.
            Matrix4x4 m = GUI.matrix;
            Vector3 at = m.MultiplyPoint3x4(new Vector3(x, y, 0f));
            float px = Watermark.Snap(at.x) + _titleRingPx, py = Watermark.Snap(at.y) + _titleRingPx;
            float lineH = Mathf.Max(_titleWordH, _titleVerH);
            // One baseline: each piece sits at the line's bottom.
            Rect word = new Rect(px, py + lineH - _titleWordH, _titleWordW + 2f, _titleWordH);
            Rect ver = new Rect(px + _titleWordW + _titleGapPx, py + lineH - _titleVerH, _titleVerW + 2f, _titleVerH);
            // where it is, so an in-world mode's title keeps clear of it (Core/ModeHud.TitleRoom, T-0783)
            ModeHud.ToolTitleAt(new Rect(px - _titleRingPx, py - _titleRingPx, ver.xMax - px + (TitlePractice ? _titleGapPx + _titlePracW : 0f) + 2f * _titleRingPx, lineH + 2f * _titleRingPx));
            GUI.matrix = Matrix4x4.identity;
            try
            {
                TitlePiece(word, TitleWordText, _hudTitleStyle, Color.white);
                TitlePiece(ver, TitleVersionText, _hudVersionStyle, TitleVersionColour);
                if (TitlePractice)
                    TitlePiece(new Rect(ver.x + _titleVerW + _titleGapPx, word.y, _titlePracW + 2f, _titleWordH),
                               TitlePracticeText, _hudTitleStyle, TitlePracticeColour);
            }
            finally { GUI.matrix = m; }
        }

        // The game's Outline8 in opaque black at whole-pixel steps, then the text.
        private void TitlePiece(Rect r, GUIContent c, GUIStyle st, Color colour)
        {
            Color was = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, was.a);   // no tint; a HUD fade still applies
            st.normal.textColor = Color.black;
            for (int i = 0; i < 8; i++)
                GUI.Label(new Rect(r.x + TextOutline.Dx[i] * _titleRingPx, r.y + TextOutline.Dy[i] * _titleRingPx, r.width, r.height), c, st);
            st.normal.textColor = colour;
            GUI.Label(r, c, st);
            GUI.color = was;
        }

        // The HUD (T-0018): every ticked value, in the COLUMN at the HUD
        // position - the pre-overhaul info box's order, title first, value
        // only with the runner's own text around it, no backing (author,
        // 2026-10-10) - then what changes the game (ON NOW) and the practice
        // marker, always (honest labelling). A value placed on its own
        // (HudWidgets) leaves the column; a value not showing leaves no gap.
        private readonly List<float> _colH = new List<float>();
        private readonly List<float> _colW = new List<float>();
        private const float GripW = 10f;

        private bool _lookTried;            // LoadingLook.Resolve ran for this start
        private bool _coverWasUp;           // the cover drew on the last repaint
        private float _sweep, _sweepAt;     // the logo bar shown (0..1) and when it last moved (T-0949)
        private GUIStyle _coverLabel;

        private void DrawStartCover()
        {
            Color was = GUI.color;
            GUI.color = Color.black;
            WinPx.DrawTexturePx(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            Texture2D logo = LoadingLook.Logo;
            if (logo == null) { GUI.color = was; return; }   // black: the game's logo was not found
            float x, y, w, h;
            LoadingLayout.Logo(Screen.width, Screen.height, out x, out y, out w, out h);
            // The game's look: the unlit logo grey, the lit part from the left
            // in the bar's yellow, following the start (Data/LoadingSweep).
            GUI.color = new Color(LoadingLayout.Unlit, LoadingLayout.Unlit, LoadingLayout.Unlit, 1f);
            GUI.DrawTexture(new Rect(x, y, w, h), logo, ScaleMode.StretchToFill, true);
            float lit = LoadingSweep.Lit(_sweep);
            GUI.color = new Color(LoadingLayout.LogoR, LoadingLayout.LogoG, LoadingLayout.LogoB, 1f);
            GUI.DrawTextureWithTexCoords(new Rect(x, y, w * lit, h), logo, new Rect(0f, 0f, lit, 1f), true);
            if (_coverLabel == null)
            {
                _coverLabel = new GUIStyle();
                _coverLabel.alignment = TextAnchor.UpperCenter;
                _coverLabel.normal.textColor = Color.white;
                _coverLabel.clipping = TextClipping.Overflow;
            }
            if (LoadingLook.Font != null) _coverLabel.font = LoadingLook.Font;
            _coverLabel.fontSize = LoadingLayout.LabelFontSize(Screen.height);
            LoadingLayout.Label(Screen.width, Screen.height, out x, out y, out w, out h);
            GUI.color = new Color(1f, 1f, 1f, LoadingLayout.LabelAlpha(Time.realtimeSinceStartup));
            GUI.Label(new Rect(x, y, w, h), "LOADING", _coverLabel);
            GUI.color = was;
        }

        private void DrawHud()
        {
            // Drawn in the scaled screen (T-0318): same look at every resolution.
            Matrix4x4 outer = _host.Hud.Settings.BeginScaled();
            try { DrawHudScaled(); }
            finally { GUI.matrix = outer; }
        }

        private void DrawHudScaled()
        {
            HudSettings s = _host.Hud.Settings;
            UiScale ui = s.Ui;
            if (_hudStyleVersion != s.Version) ApplyHudStyle(s);

            int px = s.TextSize;
            float wrapW = HudLines.Width(px, ui.VW) - 24f;
            float lineHeight = HudLines.LineHeight(px);
            HudBuilder hud = _host.Hud;
            HudWidgets widgets = hud.Widgets;
            bool editing = widgets != null && widgets.Editing;

            // Measured every pass (CalcSize / CalcHeight do not allocate) so
            // a long line wraps instead of being cut off.
            int lines = hud.Count;
            while (_colH.Count < lines) { _colH.Add(0f); _colW.Add(0f); }
            float colW = 0f, colH = 0f;
            for (int i = 0; i < lines; i++)
            {
                if (widgets != null && widgets.LeavesColumn(hud.LineIndex(i))) continue;
                if (hud.LineIndex(i) == TitleLineIndex)
                {
                    MeasureTitle();
                    _colW[i] = _hudTitleW;   // a fixed size, not the text size's wrap width: the box fits it
                    _colH[i] = Mathf.Max(lineHeight, _hudTitleH);
                    colW = Mathf.Max(colW, _colW[i]);
                    colH += _colH[i];
                    continue;
                }
                GUIContent c = hud.ValueAt(i);
                float cw = Mathf.Min(wrapW, CrispText.CalcSize(_hudLabelStyle, c).x);
                float ch = Mathf.Max(lineHeight, CrispText.CalcHeight(_hudLabelStyle, c, wrapW));
                _colW[i] = cw;
                _colH[i] = ch;
                colW = Mathf.Max(colW, cw);
                colH += ch;
            }
            // Nothing to show: still a spot to see and move while editing.
            if (editing)
            {
                colW = Mathf.Max(colW, 60f);
                colH = Mathf.Max(colH, lineHeight);
            }

            // The quick snaps (T-0482): the top-left / top-right corner.
            if (s.CornerRequest != 0)
            {
                bool right = s.CornerRequest == 2;
                s.CornerRequest = 0;
                s.SetPosition(Mathf.Round(ui.ToRefX(HudSnap.CornerX(right, colW, ui.VW, 8f))), Mathf.Round(ui.ToRefY(8f)));
                Logger.LogInfo("HUD column moved to (" + Mathf.RoundToInt(s.X) + ", " + Mathf.RoundToInt(s.Y) + ") - the top " + (right ? "right" : "left") + " snap.");
            }
            float x = HudLines.Clamp(_hudDragging ? _hudDragX : ui.PosX(s.X), colW, ui.VW);
            float y = HudLines.Clamp(_hudDragging ? _hudDragY : ui.PosY(s.Y), colH, ui.VH);
            Rect col = new Rect(x, y, colW, colH);
            s.CornerNow = HudSnap.CornerAt(x, y, _hudDragging ? float.NaN : s.X, _hudDragging ? float.NaN : s.Y, colW, ui.VW, 8f);

            if (_mainWindow == null) _mainWindow = _host.Find<MainWindowModule>();
            Rect blocked = _mainWindow != null ? s.Virtual(_mainWindow.ScreenRect) : new Rect();

            // Edit mode: a press on a value places it on its own (HudWidgets);
            // the column moves by its grip only. Not editing, nothing moves:
            // the F2 window alone is not a drag mode (author, 2026-10-11, T-0317).
            Rect grip = new Rect(col.xMax + 6f, y, GripW, colH);
            if (grip.xMax > ui.VW) grip.x = col.x - 6f - GripW;
            if (editing)
            {
                float ly = y;
                for (int i = 0; i < lines; i++)
                {
                    int li = hud.LineIndex(i);
                    if (widgets.LeavesColumn(li)) continue;
                    widgets.ColumnLineEvent(new Rect(x, ly, _colW[i], _colH[i]), li, blocked);
                    ly += _colH[i];
                }
                // The grip is the values' page's (T-0743: an element not picked has no frame or handle).
                if (widgets.ValuesPicked || _hudDragging) HandleHudDrag(grip, col, s);
            }
            else if (_hudDragging) EndHudDrag(col, s);

            // A placed value dragged over the column: dropping it puts it back.
            if (editing && widgets.DropOnColumn) GUI.Box(new Rect(col.x - 4f, col.y - 2f, col.width + 8f, col.height + 4f), GUIContent.none, UiKit.WidgetCard);
            // T-0743 (mock rev 3b): the column's dashed frame and its grip while the values' page is open.
            bool valuesPicked = editing && widgets.ValuesPicked;
            if (_hudDragging || valuesPicked) EditRows.DashedFrame(new Rect(col.x - 4f, col.y - 2f, col.width + 8f, col.height + 4f));
            if (valuesPicked) GUI.Box(grip, GUIContent.none, UiKit.Handle);

            float yy = y;
            for (int i = 0; i < lines; i++)
            {
                if (widgets != null && widgets.LeavesColumn(hud.LineIndex(i))) continue;
                if (hud.LineIndex(i) == TitleLineIndex) { DrawTitleLine(x, yy, _colH[i]); yy += _colH[i]; continue; }
                int trend = hud.TrendAt(i);
                RollingNumber roll = hud.RollAt(i);
                if (roll != null) RollDraw.DrawLine(new Rect(x, yy, wrapW, _colH[i]), hud.PrefixAt(i), roll, hud.SuffixAt(i), _hudLabelStyle, Time.unscaledTime, false);
                else if (trend >= 0)
                {
                    // A value with Trend on (T-0023): its colour only, for this draw.
                    Color normal = _hudLabelStyle.normal.textColor;
                    _hudLabelStyle.normal.textColor = s.TrendColour((TrendState)trend);
                    CrispText.Label(new Rect(x, yy, wrapW, _colH[i]), hud.ValueAt(i), _hudLabelStyle);
                    _hudLabelStyle.normal.textColor = normal;
                }
                else CrispText.Label(new Rect(x, yy, wrapW, _colH[i]), hud.ValueAt(i), _hudLabelStyle);
                yy += _colH[i];
            }

            // The values placed on their own (and, in edit mode, their handles);
            // a placed value dropped on the column goes back into it.
            if (widgets != null)
            {
                widgets.ColumnRect = col;
                widgets.ColumnDrawnFrame = Time.frameCount;
                widgets.Draw(hud, blocked);
            }
        }

        // The bottom-left lines are gone (author, 2026-12-13, T-0739: ON NOW,
        // the practice marker and run mode's NOT VALID line "just add more to
        // the screen"; the orange line also sat over the game's BACK button).
        // The practice file's label is PRACTICE in the title (rule 12), drawn
        // here at the column's corner whenever the HUD is not drawn (the HUD
        // or all UI hidden); with the HUD up it is always in it
        // (ModuleHost: PairAlways, whatever the Title switch).
        private bool HudHasTitle()
        {
            HudBuilder hud = _host.Hud;
            for (int i = 0; i < hud.Count; i++) if (hud.LineIndex(i) == TitleLineIndex) return true;
            return false;
        }

        private void DrawTitleAlone()
        {
            Event e = Event.current;
            if (e == null || e.type != EventType.Repaint) return;
            HudSettings s = _host.Hud.Settings;
            Matrix4x4 outer = s.BeginScaled();
            try
            {
                MeasureTitle();
                UiScale ui = s.Ui;
                float x = HudLines.Clamp(ui.PosX(s.X), _hudTitleW, ui.VW);
                float y = HudLines.Clamp(ui.PosY(s.Y), _hudTitleH, ui.VH);
                DrawTitleLine(x, y, _hudTitleH);
            }
            finally { GUI.matrix = outer; }
        }

        // `hit`: where a press starts the drag; `col`: the column, whose
        // size keeps it on screen.
        private void HandleHudDrag(Rect hit, Rect col, HudSettings s)
        {
            Event e = Event.current;
            if (e == null) return;
            // Called only while editing, and Edit HUD needs the F2 window open
            // (closing it ends the edit), so no window check here (T-0317).
            if (_mainWindow == null) _mainWindow = _host.Find<MainWindowModule>();
            if (_mainWindow == null) return;

            switch (e.type)
            {
                case EventType.MouseDown:
                    if (e.button != 0 || !hit.Contains(e.mousePosition) || s.Virtual(_mainWindow.ScreenRect).Contains(e.mousePosition)) return;
                    _hudDragging = true;
                    _hudDragOffset = e.mousePosition - new Vector2(col.x, col.y);
                    _hudDragX = col.x;
                    _hudDragY = col.y;
                    e.Use();
                    break;
                case EventType.MouseDrag:
                    if (!_hudDragging) return;
                    _hudDragX = HudLines.Clamp(e.mousePosition.x - _hudDragOffset.x, col.width, s.Ui.VW);
                    _hudDragY = HudLines.Clamp(e.mousePosition.y - _hudDragOffset.y, col.height, s.Ui.VH);
                    // Edit HUD mode: snaps to the screen and the other pieces (T-0020).
                    HudWidgets widgets = _host.Hud.Widgets;
                    if (widgets != null)
                    {
                        Vector2 at = widgets.SnapDrag(HudWidgets.ColumnPiece, new Rect(_hudDragX, _hudDragY, col.width, col.height));
                        _hudDragX = at.x;
                        _hudDragY = at.y;
                    }
                    e.Use();
                    break;
                case EventType.MouseUp:
                    if (!_hudDragging) return;
                    EndHudDrag(col, s);
                    e.Use();
                    break;
            }
        }

        private void EndHudDrag(Rect col, HudSettings s)
        {
            _hudDragging = false;
            if (_host.Hud.Widgets != null) _host.Hud.Widgets.EndSnap();
            // Saved in reference pixels (Data/UiScale).
            s.SetPosition(Mathf.Round(s.Ui.ToRefX(HudLines.Clamp(_hudDragX, col.width, s.Ui.VW))),
                          Mathf.Round(s.Ui.ToRefY(HudLines.Clamp(_hudDragY, col.height, s.Ui.VH))));
            Logger.LogInfo("HUD column moved to (" + Mathf.RoundToInt(s.X) + ", " + Mathf.RoundToInt(s.Y) + ").");
        }
    }
}
