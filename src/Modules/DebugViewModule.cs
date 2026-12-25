using System.Collections.Generic;
using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // Debug views for theory testing: freecam, collider and trigger
    // volumes, global wireframe.
    //
    // None of these are provided by the game. TheForest.DebugConsole has
    // 256 commands but nothing for wireframe, triggers or a detached
    // camera (_follow follows a target, it does not detach), so these are
    // drawn and driven by the plugin - see Game/DebugDraw.cs.
    //
    // Freecam moves the VIEW, not the player, so it does not write game
    // state. It still holds the player still while active, which does, so
    // it is reported as practice.
    //
    // HOLDING THE PLAYER. Freecam used to lock the player itself, and the
    // host released that lock the moment the window closed - so the body
    // walked off with the freecam's WASD. It now declares HoldsPlayer and
    // the host keeps the lock (and blocks game input) for as long as
    // freecam is on, window or no window.
    //
    // Noclip and fullbright (T-0451) are drawn here and done in Game/Noclip
    // and Game/Fullbright. Noclip flies the PLAYER with freecam's keys and
    // key row; the two end each other, and both share one flying speed.
    //
    // Volume drawing centres on the freecam camera while it is on: the
    // point of flying the camera somewhere is to look at what is there.
    //
    // The game profiler (Game/GameProfiler) lives here too: a debug switch,
    // off at every launch; `Diagnostics.GameProfilerExtra` adds methods.
    // So does the allocation tracker (Game/AllocationTracker): exact
    // allocation by type, and by method while the profiler runs;
    // `Diagnostics.AllocationTrackerAtStartup` installs it at launch so
    // plain objects are seen too. Those, the frame test, the load timing
    // and the aerial capture are dev tooling: Dev build only (T-0472).
    // ------------------------------------------------------------------
    public sealed class DebugViewModule : OverlayModule
    {
        public override ModuleKind Kind { get { return ModuleKind.Practice; } }

        private const float Row = 24f;
        private const float MinSizeLimit = 1f;
        private const float MaxSizeLimit = 200f;
        private const float SaveDelay = 1f;

        public override string Id { get { return "debugview"; } }
        public override string DisplayName { get { return "Views"; } }
        public override bool HasTab { get { return true; } }
        public override ForestOverlay.Data.Feature Feature { get { return ForestOverlay.Data.Feature.Views; } }
        public override string TabTitle { get { return "Views"; } }
        public override int TabOrder { get { return TabOrders.Views; } }

        // Noclip too: the lock stops the game's own walking and look, Game/Noclip moves the player.
        public override bool HoldsPlayer { get { return _freeCamOn || NoclipOn; } }
        public override bool ShieldsGameMenus { get { return _freeCamOn && PlayerRef.AtTitleScreen; } }
        public override bool ModeOn { get { return _freeCamOn || NoclipOn; } }

        private GameObject _host;
        private DebugDrawBehaviour _draw;
        private WireframeBehaviour _wireframe;
        private FreeCamBehaviour _freeCam;
#if DEV
        private AerialCapture _aerial;
#endif
        private TrajectoryView _trajectory;
        private bool _trajectoryOn;          // the switch; never kept between launches
        private bool _trajectoryLocked;      // run mode locks it
        private string _trajectoryStatus = "";

        private bool _freeCamOn;
        private Noclip _noclip;
        private DeathModule _deaths;
        private Fullbright _bright;
        private bool _brightOn;              // the switch; never kept between launches
        private ConfigEntry<float> _brightCfg;
        private float _brightLevel, _brightSaveAt = -1f;
        private bool _wireOn;
        private float _radius = 30f;
        private string _status = "";
        private const int OnFreecam = 0, OnNoclip = 1, OnBright = 2, OnFilter = 3;
        private int _statusOn;   // the row `_status` is about: its hover note there (I-0343)

        // Filters, persisted. Written on a short delay rather than on every
        // slider step - a ConfigEntry write saves the whole file.
        private ConfigEntry<bool> _limitSizeCfg;
        private ConfigEntry<float> _maxSizeCfg;
        private ConfigEntry<string> _excludeCfg;
        private ConfigEntry<bool> _occludeCfg;
        private static readonly GUIContent FilterHelp = new GUIContent(
            "Hide names containing (comma-separated). Also: a path part with / (Caves/Cave6), layer:Prop for a layer, " +
            "+name to show ONLY what matches (e.g. +layer:PickUp).");
        private bool _limitSize;
        private float _maxSize;
        private string _excludeText;
        private float _saveAt = -1f;

        // Labels are built in Tick; OnGUI runs several times a frame.
        private string _hiddenFor;
        private GUIContent[] _hiddenRows = new GUIContent[0];
        private string _hiddenLabel = "";
        private string _meshBoxLabel = "";
        private int _builtMeshLarge = -1, _builtMeshUndrawable = -1;
        private readonly GUIContent[] _largestLabels = { new GUIContent(""), new GUIContent(""), new GUIContent(""), new GUIContent(""), new GUIContent("") };
        private readonly string[] _largestSizes = new string[5];
        private readonly string[] _largestNames = new string[5];
        private int _largestCount;
        private readonly GUIContent _largestReason = new GUIContent("");
        private readonly GUIContent _hiddenReason = new GUIContent("");
        private float _nextLabelBuild;

#if DEV
        private GameProfiler _profiler;
        private ConfigEntry<string> _profilerExtraCfg;
        private ConfigEntry<bool> _allocAtStartupCfg;
#endif
        private GameFixesModule _fixes;
        // The performance switches live in GameFixesModule (T-0458).
        private PerfPatches _perf
        {
            get
            {
                if (_fixes == null && Host != null) _fixes = Host.Find<GameFixesModule>();
                return _fixes != null ? _fixes.Perf : null;
            }
        }
#if DEV
        private LoadTiming _loadTiming;
        private const float AllocInterval = 30f;
        private float _allocWindowStart;
        private string _allocReport = "";
#endif

        private static readonly GUIContent TrajectoryHeading = new GUIContent(
            "Experimental - off by default, a practice view (it only reads the game):");
        private static readonly GUIContent TrajectoryLockedText = new GUIContent(
            "Locked during a run.");
        private static readonly GUIContent TrajectoryHelp = new GUIContent(
            "Draws where the player comes down on letting go now (blue; orange during an explosion knockback) and marks the landing " +
            "(green, red = fall damage). From the live speed with the game's gravity (16 + the controller's 10), its 55 m/s cap and drag, " +
            "swept with the body's capsule; steering in the air is not simulated - it assumes the keys held now stay held. " +
            "In the pause menu during a knockback it shows the bomb boost the menu is piling up and what each more second adds. " +
            "The HUD's Flight / Boost lines show the numbers with the window closed.");
        // Under a ticked Flight / Boost HUD value that shows nothing (T-0322).
        private static readonly GUIContent TrajectoryOffHud = new GUIContent(
            "Blank while the trajectory preview is off: turn it on in the Developer tab, Experimental.");
        private static readonly GUIContent TrajectoryLockedHud = new GUIContent(
            "Blank during a run: run mode locks the trajectory preview.");
        private PracticeModule _practice;      // Views > WORLD's Zones row (T-0782)
        private SettingsModule _settings;      // the freecam key's cap (Views); DEV: the trajectory key's row
        private readonly ModeKeys _fly = FlyKeys.Make();

        // T-1066 stage 1: aim at a drawn shape in freecam / noclip, hide it, bring the last one back.
        // "view." binds (Data/KeyModes.View): read here while flying, never dispatched, never on foot.
        // Stage 2 (mock rev 4): NEXT steps to the shape behind the lit one, PANEL opens the filter's
        // panel over the view (the mouse is free while it is open, the view stands still).
        private const int ViewHide = 0, ViewUndo = 1, ViewNext = 2, ViewPanel = 3;
        private readonly ModeKeys _view = new ModeKeys(
            new[] { "view.hide", "view.undo", "view.next", "view.panel" }, new KeyCode[4],
            new[] { KeyCode.Mouse0, KeyCode.Mouse1, KeyCode.Mouse2, KeyCode.Tab },
            new[] { "Hide the shape aimed at", "Bring back the last hidden shape", "Aim at the shape behind", "Open or close the filter panel" });
        private int _aimStep;                 // how deep NEXT has stepped on this crosshair line
        private bool _aimNext;                // NEXT pressed since the last pick
        private bool _filterMode;             // the title reads FILTER: entered from Views' Filter row or by PANEL
        private bool _panel, _panelShown;     // the panel is open; and drawn this frame (no window or pause menu over it)
        private bool _filterStartedCam;       // the Filter row began the freecam: ESC in the panel ends it too
        private ConfigEntry<float> _shadeCfg;
        private ConfigEntry<bool> _shadeOnCfg;
        private float _shade = 30f;
        private bool _shadeOn;
        public override bool WantsMouse { get { return _panelShown; } }
        private const float AimInterval = 0.1f;
        private bool _aimOn;
        private float _nextAim;
        private int _aimedId;
        private readonly GUIContent _aimLabel = new GUIContent("");
        private int _shapesHidden = -1;
        private readonly GUIContent _shapesHiddenText = new GUIContent("");
        private float _shapesHiddenW;

#if DEV
        private AreaKeeper _areas;   // the aerial capture's moves
#endif
        // The tab scrolls by whole rows, the flat bar at its right (Core/BlockFrame, T-0775).
        private readonly BlockFrame _frame = new BlockFrame();
        private const int BarId = 0x5e82;

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            ctx.SettingsParts.Register("settings.perf", DrawPerformance);   // T-0470
            DeclareCommands(ctx.Commands);

            // One hidden host object carries the behaviours. DontDestroyOnLoad
            // so a level change does not silently drop them.
            _host = new GameObject("ForestOverlay_Debug");
            _host.hideFlags = HideFlags.HideAndDontSave;
            Object.DontDestroyOnLoad(_host);

            _draw = _host.AddComponent<DebugDrawBehaviour>();
            _freeCam = _host.AddComponent<FreeCamBehaviour>();
            _freeCam.KeyHeld = _fly.HeldFn;
            _noclip = new Noclip(Ctx.Bridge, Ctx.Log);
            _bright = _host.AddComponent<Fullbright>();
#if DEV
            _aerial = _host.AddComponent<AerialCapture>();
#endif
            _trajectory = _host.AddComponent<TrajectoryView>();
            TrajectoryView.Log = Ctx.Log;
            PreviewScene.SetLog(delegate(string m)
            {
                Ctx.Log.LogInfo(m);   // log: Preview
            });
#if DEV
            AerialCapture.Log = Ctx.Log;
            _aerial.SetOverlayUi = on => { if (Host != null) Host.UiVisible = on; };
            _aerial.PlayerPosition = () => Ctx.Player.Found ? Ctx.Player.Transform.position : Vector3.zero;
            _aerial.MovePlayer = to =>
            {
                CaveDoorWalk.End(Ctx.Bridge);
                Ctx.Bridge.SyncCaveState(to);
                // As Go and the bridge's tp: the endgame's area and flags (and a ride)
                // outlive a plain move (gotcha 34).
                if (_areas == null) _areas = new AreaKeeper(Ctx.Log);
                string area = _areas.ForTeleport(to);
                if (area.Length > 0) Ctx.Log.LogInfo("Aerial capture: " + area);
                bool moved = Ctx.Player.MoveTo(to, Ctx.Player.Transform.rotation);
                Ctx.Bridge.EndFall();
                return moved;
            };
            RenderProbe.Log = Ctx.Log;
            TerrainDump.Log = Ctx.Log;
            WorldDump.Log = Ctx.Log;
#endif
            // FrameTimer is installed by the plugin (Plugin.Awake), run file included, without the
            // per-camera marks: the practice file turns them on (the Frame lines' camera breakdown).
            FrameTimer.CameraHooks = true;

            _limitSizeCfg = Ctx.Config.Bind("DebugViews", "LimitVolumeSize", true,
                "Hide collider/trigger volumes whose largest side exceeds MaxVolumeSize.");
            _maxSizeCfg = Ctx.Config.Bind("DebugViews", "MaxVolumeSize", 40f,
                "Largest volume drawn, in metres, when LimitVolumeSize is on.");
            _excludeCfg = Ctx.Config.Bind("DebugViews", "ExcludeNames", "",
                "Comma-separated name fragments; volumes whose GameObject name contains one are not drawn.");

            _occludeCfg = Ctx.Config.Bind("DebugViews", "HideBehindWalls", false,
                "Collider/trigger outlines are hidden where scenery is in front of them.");
            _draw.Occlude = _occludeCfg.Value;

            _brightCfg = Ctx.Config.Bind("DebugViews", "FullbrightLevel", BrightLevel.Default,
                "Fullbright's slider, 0 to 100 (Views > WORLD). Fullbright itself is off at every launch.");
            _brightLevel = Mathf.Clamp(_brightCfg.Value, BrightLevel.Min, BrightLevel.Max);

            _shadeCfg = Ctx.Config.Bind("DebugViews", "Shading", 30f,
                "How strongly colliders and triggers are filled in their colour (5 to 100) when ShadingOn is on; the fill ends where scenery is in front.");
            _shadeOnCfg = Ctx.Config.Bind("DebugViews", "ShadingOn", false,
                "Fill the drawn colliders and triggers, see-through, so the line where a shape meets the ground shows.");
            _shade = Mathf.Clamp(_shadeCfg.Value, 5f, 100f);
            _shadeOn = _shadeOnCfg.Value;
            _limitSize = _limitSizeCfg.Value;
            _maxSize = Mathf.Clamp(_maxSizeCfg.Value, MinSizeLimit, MaxSizeLimit);
            _excludeText = _excludeCfg.Value ?? "";
            ApplyFilters();

#if DEV
            _profilerExtraCfg = Ctx.Config.Bind("Diagnostics", "GameProfilerExtra", "",
                "Extra game methods the game profiler (Developer tab) times: \"Type::Method\" or \"Type::*\", comma-separated. " +
                "Read when the profiler is switched on.");
            _profiler = new GameProfiler(Ctx.Log, OverlayPlugin.PluginGuid);

            _allocAtStartupCfg = Ctx.Config.Bind("Diagnostics", "AllocationTrackerAtStartup", false,
                "Install the allocation tracker (Developer tab) when the game starts, so every allocation is seen - " +
                "a small cost on each allocation for the whole session. Off: it installs when first switched on and " +
                "misses plain objects from code the game already ran.");
            if (_allocAtStartupCfg.Value) AllocationTracker.Install(Ctx.Log, true);

            _loadTiming = new LoadTiming(Ctx.Log, OverlayPlugin.PluginGuid);
            _loadTiming.Install();
#endif
        }

        /// A performance patch on / off (Debug views; the bridge calls this).
        public void TogglePerfPatch(int i)
        {
            if (_perf != null && i >= 0 && i < _perf.Count) _perf.Toggle(i);
        }

#if DEV
        /// The frame test on / off (Debug views; the bridge calls this).
        public void ToggleFrameTest()
        {
            FrameTimer.TestLoadMs = FrameTimer.TestLoadMs > 0.0 ? 0.0 : 1.0;
            Ctx.Log.LogInfo("Frame test: " + (FrameTimer.TestLoadMs > 0.0 ? "on - 1 ms of work added every frame" : "off") + ".");
        }

        /// The allocation tracker on / off (Debug views; the bridge calls
        /// this). Off logs a last report.
        public void ToggleAllocations()
        {
            if (AllocationTracker.Counting)
            {
                LogAllocations();
                AllocationTracker.Stop();
                return;
            }
            AllocationTracker.Start(Ctx.Log);
            _allocWindowStart = Time.unscaledTime;
        }

        private void LogAllocations()
        {
            List<string> lines = AllocationTracker.Report();
            string ours = Host != null ? Host.TakeAllocReport(Time.unscaledTime - _allocWindowStart) : "";
            if (ours.Length > 0) lines.Add(ours);
            for (int i = 0; i < lines.Count; i++) Ctx.Log.LogInfo(i == 0 ? lines[i] : "  " + lines[i]);   // log: Allocations
            _allocReport = string.Join("\n", lines.ToArray());
        }

        /// The game profiler on / off (Debug views; the bridge calls this).
        public void ToggleProfiler()
        {
            if (_profiler.Active) _profiler.Stop();
            else _profiler.Start(_profilerExtraCfg.Value);
        }
#endif

        public override void RegisterHotkeys(HotkeyMap map)
        {
            // F1 is deliberately left unbound - it opens the game's own
            // developer console when that is enabled, and a runner who has
            // not rebound yet would get both.
            map.Add("tab.debugview", KeyCode.None, "Open Views tab", OpenMyTab);
            map.Add("debug.freecam", KeyCode.KeypadMultiply, "Toggle freecam", ToggleFreeCam);
            map.Add("debug.noclip", KeyCode.KeypadMinus, "Toggle noclip", ToggleNoclip);
            map.Add("debug.fullbright", KeyCode.None, "Toggle fullbright", ToggleFullbright);
            _fly.Register(map);   // FLY on Settings > KEYS (T-0776)
            _view.Register(map);  // with them: hide / undo a shape while flying (T-1066)
#if DEV
            // The trajectory preview: Developer tab, Dev build only until rebuilt (author, 2026-12-04).
            map.Add("debug.trajectory", KeyCode.None, "Toggle trajectory preview", ToggleTrajectory);
#endif
        }

        public override void Tick()
        {
            // Freecam ends itself when the game tears its camera down (a
            // level load); stop holding the player when it does.
            if (_freeCamOn && !_freeCam.Active)
            {
                _freeCam.End();
                _freeCamOn = false;
                _statusOn = OnFreecam;
                _status = "freecam ended (camera changed)";
            }

            // With the window open the mouse is on buttons and the keys are
            // typing into fields; the view should not fly around meanwhile.
            // The aerial capture flies it alone: the game reads the mouse even
            // unfocused, and a turned camera ruins a tile (author, 2026-09-27).
            bool aerial = false;
#if DEV
            aerial = _aerial.Running;
#endif
            _freeCam.InputEnabled = (Host == null || !Host.AnyPanelOpen()) && !aerial && !_panel;
            // Flying owns its keys meanwhile (Data/KeyModes).
            if (_freeCamOn && _freeCam.InputEnabled && Host != null) Host.Hotkeys.HoldMode(KeyModes.Fly);
            // Esc leaves it, as every mode (T-0783, mock fc: ESC DONE); its own key still does.
            if (_freeCamOn && _freeCam.InputEnabled && !aerial && Host.ModeEscDown())
            {
                ToggleFreeCam();
                Ctx.Log.LogInfo("Freecam: off (Esc).");
            }
            if (_freeCamOn && _freeCam.InputEnabled && !aerial) ScrollSpeed();
            TickNoclip();
            // Nothing hurts the runner in flight (PC check 2026-12-22: died in deep sea, most likely a shark), and nothing heals them.
            if (NoclipOn)
            {
                if (_deaths == null) _deaths = Host.Find<DeathModule>();
                if (_deaths != null) _deaths.HoldUnharmed();
            }
            TickBright();
            TickAim(aerial);

            // Views off (T-1252): nothing of it is drawn, as nothing is left to switch it off with; the
            // switches stay as left and draw again with the tick.
            bool shown = Host.FeatureShown(Feature);
            if (_draw != null && _draw.enabled != shown) _draw.enabled = shown;
            if (_draw != null)
            {
                // Gathered around the view, not the player: the freecam and
                // the replay camera (a second FreeCamBehaviour, Runs) both
                // set DrawTarget.FreeCam. On the player, a replay flown down
                // a route drew only what was near the held player (T-0389).
                Camera flown = DrawTarget.FreeCam;
                _draw.Origin = flown != null ? flown.transform : Ctx.Player.Transform;
                _draw.Self = Ctx.Player.Transform;   // his own shapes: drawn, never aimed at, listed or filled
                _draw.Radius = _radius;
            }

            // The wireframe hook has to live on whichever camera is
            // actually rendering, and that changes when freecam starts.
            if (_wireOn && shown) AttachWireframe();

            if (_saveAt >= 0f && Time.unscaledTime >= _saveAt) SaveFilters();

            // The trajectory preview: off in run mode (unless the category
            // allows it), whatever the switch says.
            _trajectoryLocked = _trajectoryOn && Ctx.Run.Locks("trajectory");
            bool show = _trajectoryOn && shown && !_trajectoryLocked;
            if (_trajectory.Show != show) { _trajectory.Show = show; if (!show) _trajectory.Clear(); }
            if (show && Ctx.Run.Active) Ctx.Run.Use("trajectory");   // a category that allows it: recorded, not a flag
            if (show) _trajectory.Tick(Ctx.Player.Transform, Ctx.Player.Rigidbody);

#if DEV
            _profiler.Tick();
            _loadTiming.Tick();
            if (AllocationTracker.Counting && Time.unscaledTime - _allocWindowStart >= AllocInterval)
            {
                LogAllocations();
                AllocationTracker.Start(Ctx.Log);
                _allocWindowStart = Time.unscaledTime;
            }
#endif

            BuildLabels();
        }

        // ------------------------------------------------------------------
        /// The trajectory preview on / off (Debug views, its hotkey; the
        /// bridge calls this). Read-only, but a practice view: marked.
        public void ToggleTrajectory()
        {
            if (_trajectoryOn)
            {
                _trajectoryOn = false;
                _trajectoryStatus = "Trajectory preview off.";
                Ctx.Log.LogInfo("Trajectory preview: off.");
                return;
            }
            if (Ctx.Run.Refuse("trajectory", "the trajectory preview")) { _trajectoryStatus = Ctx.Run.RefusedText("The trajectory preview"); return; }
            _trajectoryOn = true;
            _trajectoryStatus = "";
            Ctx.Practice.Mark("trajectory preview");
            Ctx.Log.LogInfo("Trajectory preview: on.");
        }

        private void ToggleFreeCam()
        {
            if (_freeCam == null) return;

            if (_freeCamOn)
            {
                _freeCam.End();
                _freeCamOn = false;
                _statusOn = OnFreecam;
                _status = "";
            }
            else
            {
                _statusOn = OnFreecam;
                if (Ctx.Run.Refuse("freecam", "freecam")) { _status = Ctx.Run.RefusedText("Freecam"); return; }
                Camera cam = Camera.main;
                if (cam == null) { _status = "no main camera"; return; }

                if (NoclipOn && SavingNow()) return;
                EndNoclip("freecam");
                if (!_freeCam.Begin(cam)) { _status = "freecam: " + _freeCam.LastReport; return; }
                _freeCamOn = true;
                Ctx.Log.LogInfo(_freeCam.LastReport);   // log: Freecam

                // The host holds the player (HoldsPlayer), which writes
                // game state.
                Ctx.Practice.Mark("freecam");
                _status = "freecam on - close the window to fly";
            }
        }

        // --- the command line's words for this page (T-1441) ----------------------------------
        private void DeclareCommands(CommandSet set)
        {
            SwitchCommand(set, 160, "noclip", "Fly through walls", "fly clip", () => NoclipOn, ToggleNoclip);
            SwitchCommand(set, 170, "freecam", "Fly the camera, the player stays", "camera fly spectate", () => _freeCamOn, ToggleFreeCam);
            SwitchCommand(set, 180, "fullbright", "Light dark places", "light cave dark brightness", () => _brightOn, ToggleFullbright);
            set.Add(this, 190, new CommandDef
            {
                Name = "show", Does = "Draw colliders or triggers", Keywords = "views debug hitbox collision", Examples = new[] { "show colliders on" },
                Args = words => new List<CommandArg>
                {
                    CommandArg.Words("what", ShownShapes, null),
                    CommandArg.Switch(ShapesOn(words.Count > 1 ? words[1] : ""), true),
                },
                Run = a =>
                {
                    bool on = CommandArg.Wanted(a, 1, ShapesOn(a[0]));
                    if (a[0] == ShownShapes[0]) _draw.ShowColliders = on; else _draw.ShowTriggers = on;
                    _draw.RefreshSoon();
                    return CommandOutcome.Done(a[0].ToUpperInvariant() + (on ? " ON" : " OFF"));
                },
            });
        }

        private static readonly string[] ShownShapes = { "colliders", "triggers" };

        private bool ShapesOn(string which)
        {
            return string.Equals(which, ShownShapes[0], System.StringComparison.OrdinalIgnoreCase) ? _draw.ShowColliders : _draw.ShowTriggers;
        }

        private void SwitchCommand(CommandSet set, int order, string name, string does, string keywords, System.Func<bool> on, System.Action toggle)
        {
            set.Add(this, order, new CommandDef
            {
                Name = name, Does = does, Keywords = keywords, Examples = new[] { name, name + " off" },
                Args = words => new List<CommandArg> { CommandArg.Switch(on(), true) },
                Run = a =>
                {
                    bool want = CommandArg.Wanted(a, 0, on());
                    if (on() != want) toggle();
                    if (on() == want) return CommandOutcome.Done(name.ToUpperInvariant() + (want ? " ON" : " OFF"));
                    // noclip and a run's refusal have said it themselves
                    if (_statusOn != OnFreecam || Ctx.Run.Active) return CommandOutcome.Refused;
                    return CommandOutcome.Not(name.ToUpperInvariant() + (want ? " NOT ON" : " NOT OFF"), _status);
                },
            });
        }

        // --- noclip (T-0451, mock docs/mocks/T-0451.html NOCLIP) ------------------------------
        private bool NoclipOn { get { return _noclip != null && _noclip.On; } }
        private bool _noclipFlew;            // in flight last tick: no window or pause menu over it

        /// Noclip on / off (Views > WORLD, its hotkey; the bridge calls this).
        public void ToggleNoclip()
        {
            if (_noclip == null) return;
            if (SavingNow()) return;
            if (_noclip.On) { EndNoclip("off"); return; }
            _statusOn = OnNoclip;
            if (Ctx.Run.Refuse("noclip", "noclip")) { _status = Ctx.Run.RefusedText("Noclip"); return; }
            if (_practice == null) _practice = Host.Find<PracticeModule>();
            if (_practice == null || !_practice.CanGoTo) { NoNoclip(PlayerRef.AtTitleScreen || !Ctx.Player.Found ? NoticeRules.LoadGameFirst : NoticeRules.LoadRunning); return; }
            if (_practice.BackFirst != null && !FlownByAnother() && _practice.BackFirst(ToggleNoclip, false)) return;
            if (_freeCamOn) { ToggleFreeCam(); Ctx.Log.LogInfo("Freecam: off (noclip)."); }
            if (FlownByAnother()) { NoNoclip("the view is flown by " + FreeCamBehaviour.InUse.Owner); return; }
            string why = DeathSequence.InProgress() ? "dead" : _noclip.Begin(Ctx.Player.Transform, Ctx.Player.Rigidbody);
            if (why.Length > 0) { NoNoclip(why); return; }
            _practice.OnMoving -= DropNoclip;
            _practice.OnMoving += DropNoclip;
            _practice.OnKeepingPlace -= LandNoclip;
            _practice.OnKeepingPlace += LandNoclip;
            _practice.LeaveSpot("the player took off with noclip");
            Ctx.Practice.Mark("noclip");
            _noclipFlew = false;
            _status = "";
            Ctx.Log.LogInfo("Noclip: on.");
        }

        // A spot or the game is being saved: he is read where he is, so noclip neither starts nor lands now.
        private bool SavingNow()
        {
            if (_practice == null) _practice = Host.Find<PracticeModule>();
            if (_practice == null || !_practice.Capturing) return false;
            if (NoclipOn) Ctx.Notice.Show(NoticeKind.NotDone, NoticeRules.NoclipStillOn, NoticeRules.SaveRunning);
            else NoNoclip(NoticeRules.SaveRunning);
            return true;
        }

        private void NoNoclip(string why)
        {
            _statusOn = OnNoclip;
            _status = "noclip: " + why;
            Ctx.Notice.Show(NoticeKind.NotDone, NoticeRules.NoclipNotStarted, why);
            Ctx.Log.LogInfo("Noclip: not started, " + why + ".");
        }

        private static bool FlownByAnother()
        {
            FreeCamBehaviour f = FreeCamBehaviour.InUse;
            return f != null && f.Active;
        }

        private void TickNoclip()
        {
            if (!_noclip.On) return;
            // Save spot here in flight, a game save: he hangs still where it reads him.
            if (_practice.Capturing) { _noclip.Fly(0f, 0f, Vector3.zero); return; }
            string lost = _practice.CanGoTo ? _noclip.Lost() : "a load or a restore began";
            if (lost.Length > 0) { LetGo(lost); return; }
            if (Ctx.Run.Locks("noclip")) { EndNoclip("a run began"); return; }
            if (FlownByAnother()) { EndNoclip("the view is flown by " + FreeCamBehaviour.InUse.Owner); return; }

            bool fly = !Host.AnyPanelOpen() && !MenuClose.PauseMenuOpen() && !_panel;
            if (!fly)
            {
                if (_noclipFlew) _noclip.SettleLook();
                _noclipFlew = false;
                _noclip.Fly(0f, 0f, Vector3.zero);
                return;
            }
            Host.Hotkeys.HoldMode(KeyModes.Fly);
            if (Host.ModeEscDown()) { EndNoclip("Esc"); return; }
            ScrollSpeed();
            _noclipFlew = true;
            const float look = FreeCamBehaviour.LookSensitivity;
            _noclip.Fly(Input.GetAxis("Mouse X") * look, Input.GetAxis("Mouse Y") * look,
                        FlyKeys.Move(_fly.HeldFn, _noclip.Pitch, _noclip.Yaw, _freeCam.Speed));
        }

        /// The player lands where he is: out of anything solid, on ground that is near, no fall behind him.
        private void EndNoclip(string why) { EndNoclip(why, false); }
        private void LandNoclip(string why) { EndNoclip(why, true); }   // PracticeModule.OnKeepingPlace

        private void EndNoclip(string why, bool standing)
        {
            if (!NoclipOn) return;
            string found, did;
            Vector3 at = _noclip.Land(standing, out found);
            float yaw = _noclip.Yaw, pitch = _noclip.Pitch;
            _noclip.Release();
            _practice.LandAt(at, yaw, pitch, out did);
            Ctx.Log.LogInfo("Noclip: off (" + why + "): " + found + (did.Length > 0 ? ", " + did : "") + ".");
        }

        // Something else has the player (a teleport, a restore, a cutscene): he is left to it.
        private void LetGo(string why)
        {
            if (!NoclipOn) return;
            _noclip.Release();
            Ctx.Log.LogInfo("Noclip: off (" + why + ").");
        }

        private void DropNoclip() { LetGo("a teleport"); }

        // --- the flying speed: SCROLL, freecam and noclip alike ------------------------------
        private string _speedText = FlySpeed.Text(FlySpeed.Default);

        private void ScrollSpeed()
        {
            float s = FlySpeed.Scrolled(_freeCam.Speed, Input.mouseScrollDelta.y);
            if (s == _freeCam.Speed) return;
            _freeCam.Speed = s;
            _speedText = FlySpeed.Text(s);
        }

        // --- fullbright (T-0451) --------------------------------------------------------------
        /// Fullbright on / off (Views > WORLD, its hotkey; the bridge calls this).
        public void ToggleFullbright()
        {
            if (!_brightOn && Ctx.Run.Refuse("fullbright", "fullbright")) { _statusOn = OnBright; _status = Ctx.Run.RefusedText("Fullbright"); return; }
            _brightOn = !_brightOn;
            if (_brightOn) Ctx.Practice.Mark("fullbright");
            Ctx.Log.LogInfo(_brightOn ? "Fullbright: on." : "Fullbright: off.");   // log: Fullbright
        }

        private void TickBright()
        {
            bool show = _brightOn && Ctx.Player.Found && !Ctx.Run.Locks("fullbright");
            if (show && Ctx.Run.Active) Ctx.Run.Use("fullbright");   // a category that allows it: recorded, not a flag
            if (show || _bright.On) _bright.Set(show, BrightLevel.Strength(_brightLevel));
            if (_brightSaveAt >= 0f && Time.unscaledTime >= _brightSaveAt) SaveBright();
        }

        private void SaveBright()
        {
            _brightSaveAt = -1f;
            _brightCfg.Value = _brightLevel;
        }

#if DEV
        /// Bridge: top-down photographs of an area for the website's map
        /// (Game/AerialCapture): tiles of `tile` m from (x0, z0) to (x1, z1),
        /// `settle` s per tile, LOD ranges x `rangeScale`, the sun held at
        /// `sunTime`. Turns the freecam on; read `_aerial.Status`.
        public string AerialStart(float x0, float z0, float x1, float z1, float tile, float settle, float rangeScale, float sunTime)
        {
            if (Ctx.Run.Refuse("aerial", "aerial capture")) return "run mode is on";
            if (!_freeCamOn) ToggleFreeCam();
            if (!_freeCamOn) return "freecam could not start: " + _status;
            _freeCam.InputEnabled = false;
            Ctx.Practice.Mark("aerial capture");
            return _aerial.Begin(_freeCam, x0, z0, x1, z1, tile, settle, rangeScale, sunTime);
        }

        public string AerialStop() { return _aerial.Stop(); }
#endif

        private Camera RenderingCamera()
        {
            return _freeCam.Active ? _freeCam.Camera : Camera.main;
        }

        private void AttachWireframe()
        {
            Camera cam = RenderingCamera();
            if (cam == null) return;

            if (_wireframe != null && _wireframe.gameObject == cam.gameObject)
            {
                _wireframe.Enabled = _wireOn;
                return;
            }

            if (_wireframe != null) _wireframe.Enabled = false;

            _wireframe = cam.gameObject.GetComponent<WireframeBehaviour>();
            if (_wireframe == null) _wireframe = cam.gameObject.AddComponent<WireframeBehaviour>();
            _wireframe.Enabled = _wireOn;
        }

        private void SetWireframe(bool on)
        {
            _wireOn = on;
            if (on) AttachWireframe();
            else if (_wireframe != null) _wireframe.Enabled = false;
        }

        // --- aim, hide, undo (T-1066 stage 1; mock docs/mocks/T-1066.html, FREECAM screens) ---
        private void TickAim(bool aerial)
        {
            // Not over a replay (I-0496): a WATCH that neither moves nor restores the player leaves
            // noclip on, and its bar owns the mouse there; a click must not hide a shape and save it.
            bool watching = Ctx.Replay != null && Ctx.Replay.On;
            bool cam = ((_freeCamOn && !aerial) || NoclipOn) && !watching;
            if (!cam && _panel) Ctx.Log.LogInfo("Views filter: panel closed (" + (watching ? "a replay is watched" : "the flight ended") + ").");
            if (!cam) { _filterMode = false; _panel = false; _filterStartedCam = false; }
            // all UI hidden: no panel to draw, so none open (the view would stand still with nothing to see)
            if (_panel && Host != null && !Host.UiVisible) { _panel = false; Ctx.Log.LogInfo("Views filter: panel closed (the UI is hidden)."); }
            bool free = cam && _draw != null && Host != null && !Host.AnyPanelOpen() && !MenuClose.PauseMenuOpen();
            _panelShown = free && _panel;
            if (_draw != null) _draw.Shade = _shadeOn ? _shade / 100f : 0f;
            if (!free)
            {
                if (_aimOn) { _aimOn = false; SetAimed(null); }
                if (_draw != null) _draw.Lit = null;
                return;
            }
            Host.Hotkeys.HoldMode(KeyModes.View);
            if (_shapesHidden < 0) CountHiddenShapes();
            if (_view.Pressed(ViewPanel) && Host.UiVisible && !MenuRows.KitTyping)
            {
                _panel = !_panel;
                if (_panel) ShowShapes("the panel");
                _panelShown = _panel;
                _filterMode = true;
                _nextLabelBuild = 0f;
                Ctx.Log.LogInfo(_panel ? "Views filter: panel opened." : "Views filter: panel closed.");   // log: Views filter
            }
            if (_panel)
            {
                // the mouse is on the panel: nothing is aimed at, the row under it lights its shape (DrawFilterPanel)
                if (_aimOn) { _aimOn = false; SetAimed(null); }
                // a number typed in the panel: its letters fire no hotkey, and its Esc ends the typing alone
                if (MenuRows.KitTyping || MenuRows.TypingNow) Host.Hotkeys.HoldTyping();
                else if (Host.ModeEscDown() && !MenuRows.EscEndedTyping) LeaveFilterMode("Esc");
                return;
            }
            _draw.Lit = null;
            if (!_draw.ShowColliders && !_draw.ShowTriggers)
            {
                if (_aimOn) { _aimOn = false; SetAimed(null); }
                return;
            }
            _aimOn = true;
            if (_view.Pressed(ViewNext)) { _aimNext = true; _nextAim = 0f; }
            if (Time.unscaledTime >= _nextAim)
            {
                _nextAim = Time.unscaledTime + AimInterval;
                Camera view = DrawTarget.View();
                SetAimed(view == null ? null : _draw.Pick(view.transform.position, view.transform.forward, _radius, _aimedId, _aimNext, ref _aimStep));
                _aimNext = false;
            }
            if (_view.Pressed(ViewHide)) HideAimed();
            else if (_view.Pressed(ViewUndo)) UndoHide();
        }

        /// Views > WORLD's Filter row (the bridge calls this): the filter as its own mode, the way a
        /// timed spot's zones open the zone editor. Begins the freecam when nothing is flown,
        /// closes the window, opens the panel. "" when it opened, else why not.
        public string OpenFilter()
        {
            bool started = false;
            if (!_freeCamOn && !NoclipOn)
            {
                ToggleFreeCam();
                _statusOn = OnFilter;
                if (!_freeCamOn) return _status;
                _status = "";
                started = true;
            }
            _filterMode = true;
            _panel = true;
            ShowShapes("the Filter row");
            _filterStartedCam = started;
            _nextLabelBuild = 0f;
            Host.CloseAllToGame();
            Ctx.Log.LogInfo("Views filter: opened from Views" + (started ? ", freecam with it." : "."));
            return "";
        }

        // The filter opened with neither Colliders nor Triggers on (both are off at every launch):
        // Colliders goes on, or the panel would open on nothing to filter (the thread's call,
        // forest-ux 2026-12-22; decisions.md *Answers 2026-12-22 ... the Views filter*).
        private void ShowShapes(string by)
        {
            if (_draw == null || _draw.ShowColliders || _draw.ShowTriggers) return;
            _draw.ShowColliders = true;
            _draw.RefreshSoon();
            Ctx.Log.LogInfo("Views filter: Colliders switched on by " + by + " (nothing was drawn).");
        }

        // ESC DONE in the panel: the filter is left; a freecam its row began ends with it.
        private void LeaveFilterMode(string why)
        {
            _panel = false;
            _panelShown = false;
            _filterMode = false;
            _draw.Lit = null;
            bool end = _filterStartedCam && _freeCamOn;
            _filterStartedCam = false;
            if (end) ToggleFreeCam();
            Ctx.Log.LogInfo("Views filter: left (" + why + ")" + (end ? ", freecam off." : "."));
        }

        // The label is built when the aimed shape changes, not per frame.
        private void SetAimed(Collider c)
        {
            int id = c == null ? 0 : c.GetInstanceID();
            _draw.Aimed = c;
            if (id == _aimedId) return;
            _aimedId = id;
            _aimLabel.text = c == null ? "" : VolumeFilter.ShapeLabel(DebugDrawBehaviour.FullPathOf(c.transform));
        }

        private void CountHiddenShapes()
        {
            int n = VolumeFilter.ShapeKeyCount(_excludeText) + _objHides.Count;
            if (n == _shapesHidden) return;
            _shapesHidden = n;
            _shapesHiddenText.text = n > 0 ? n + " HIDDEN" : "";   // shapes alone (what UNDO walks back); Views' Filter row counts names too
            _shapesHiddenW = -1f;
        }

        /// Hides the shape under the crosshair alone (the view.hide key; the bridge calls this).
        public string HideAimed()
        {
            Collider c = _draw == null ? null : _draw.Aimed;
            if (c == null) return "nothing aimed at";
            return HideShape(c, _aimLabel.text);
        }

        // One shape hidden by its own fragment: the crosshair's, or a LARGEST DRAWN row's.
        private string HideShape(Collider c, string label)
        {
            string key = DebugDrawBehaviour.ShapeKeyOf(c);
            // A shape that moves (on a rigidbody: a creature's, the player's, a carried thing's) is
            // back at its next step if it is remembered by its place: by its object, this session
            // (PC check 2026-12-22: a creepy's pushCollider took 7 clicks and left 7 dead rows).
            // The same for a path the saved field cannot hold (a comma or @ in it).
            bool asObject = key == null || Moves(c);
            if (asObject)
            {
                int id = c.GetInstanceID();
                if (_objHides.Hide(id, label))
                {
                    _objCols.Add(c);
                    int cut = label.LastIndexOf(" / ", System.StringComparison.Ordinal);
                    _objOwner.Add(new GUIContent(cut < 0 ? "" : label.Substring(0, cut + 3)));
                    _objName.Add(new GUIContent(cut < 0 ? label : label.Substring(cut + 3)));
                    _draw.HiddenObjects[id] = true;
                }
            }
            else
            {
                _excludeText = VolumeFilter.AddToExclude(_excludeText, key);
                _objHides.HidPlace(key);
            }
            SetAimed(null);
            _aimStep = 0;
            _nextAim = 0f;
            _hiddenFor = null;   // the rows and their counts are built again
            FiltersChanged();
            CountHiddenShapes();
            Ctx.Log.LogInfo("Views filter: hid " + label + (asObject ? " (its object, until the game closes: it moves or its path cannot be saved), " : " (" + key + "), ") + _shapesHidden + " shape(s) hidden.");
            return "hid " + label;
        }

        // Whether a shape is one that moves: on a rigidbody, a character controller (it is its own
        // collider, with no rigidbody), or under an animator (a creature's bones carry colliders
        // that the animation moves). Read on a click, never per frame. From Unity's types, not
        // run: which of these a given creature's shape is, the PC check reads over the bridge.
        private static bool Moves(Collider c)
        {
            return c.attachedRigidbody != null || c is CharacterController || c.GetComponentInParent<Animator>() != null;
        }

        // An object row shown again (its x, UNDO, or its object is gone: `quiet`).
        private void ShowObject(int i, bool quiet)
        {
            if (i < 0 || i >= _objHides.Count) return;
            string label = _objHides.Labels[i];
            _draw.HiddenObjects.Remove(_objHides.Ids[i]);
            _objHides.RemoveAt(i);
            _objCols.RemoveAt(i);
            _objOwner.RemoveAt(i);
            _objName.RemoveAt(i);
            _hiddenFor = null;
            _nextAim = 0f;
            FiltersChanged();
            CountHiddenShapes();
            if (!quiet) Ctx.Log.LogInfo("Views filter: " + label + " shown again, " + _shapesHidden + " shape(s) hidden.");
        }

        /// Brings back the shape hidden last (the view.undo key; the bridge calls this).
        public string UndoHide()
        {
            int at;
            string undoKey;
            int kind = _objHides.Undo(VolumeFilter.ShapeKeyCount(_excludeText), out at, out undoKey);
            if (kind < 0) return "nothing to bring back";
            if (kind == 1)
            {
                string was = _objHides.Labels[at];
                ShowObject(at, false);
                return "shown again " + was;
            }
            // this session's newest place, else (hidden in an earlier session) the newest saved one
            int i = -1;
            if (undoKey != null)
            {
                string[] all = VolumeFilter.ParseExclude(_excludeText);
                for (int j = all.Length - 1; j >= 0 && i < 0; j--) if (string.Equals(all[j], undoKey, System.StringComparison.OrdinalIgnoreCase)) i = j;
            }
            if (i < 0) i = VolumeFilter.LastShapeKey(_excludeText);
            if (i < 0) return "nothing to bring back";
            string label = VolumeFilter.Label(VolumeFilter.ParseExclude(_excludeText)[i]);
            _excludeText = VolumeFilter.RemoveAt(_excludeText, i);
            _nextAim = 0f;
            FiltersChanged();
            CountHiddenShapes();
            Ctx.Log.LogInfo("Views filter: " + label + " shown again, " + _shapesHidden + " shape(s) hidden.");
            return "shown again " + label;
        }

        /// CLEAR ALL: every hidden shape and name is drawn again (the bridge calls this).
        public string ClearHidden()
        {
            int n = VolumeFilter.ParseExclude(_excludeText).Length + _objHides.Count;
            if (n == 0) return "nothing hidden";
            _excludeText = "";
            _objHides.Clear();
            _objCols.Clear();
            _objOwner.Clear();
            _objName.Clear();
            _draw.HiddenObjects.Clear();
            _hiddenFor = null;
            _hidFirst = 0;
            FiltersChanged();
            CountHiddenShapes();
            Ctx.Log.LogInfo("Views filter: cleared, " + n + " hidden row(s) shown again.");
            return "cleared " + n;
        }

        // ------------------------------------------------------------------
        private void ApplyFilters()
        {
            _draw.MaxSize = _limitSize ? _maxSize : 0f;
            _draw.Exclude = VolumeFilter.ParseExclude(_excludeText);
            _draw.RefreshSoon();
        }

        private void FiltersChanged()
        {
            _shapesHidden = -1;   // the page's HIDE / x change the field too
            ApplyFilters();
            _saveAt = Time.unscaledTime + SaveDelay;
            _nextLabelBuild = 0f;
        }

        private void SaveFilters()
        {
            _saveAt = -1f;
            _limitSizeCfg.Value = _limitSize;
            _shadeCfg.Value = _shade;
            _shadeOnCfg.Value = _shadeOn;
            _maxSizeCfg.Value = _maxSize;
            _excludeCfg.Value = _excludeText;
        }


        private void BuildLabels()
        {
            // the hidden names as rows, rebuilt when the field changes (T-0773)
            if (!ReferenceEquals(_hiddenFor, _excludeText))
            {
                _hiddenFor = _excludeText;
                string[] f = VolumeFilter.ParseExclude(_excludeText);
                _hiddenRows = new GUIContent[f.Length];
                _hiddenFrags = f;
                _hiddenCols = new Collider[f.Length];
                for (int i = 0; i < f.Length; i++) _hiddenRows[i] = new GUIContent(VolumeFilter.Label(f[i]));
                _hiddenOwner = new GUIContent[f.Length];
                _hiddenSize = new string[f.Length];
                for (int i = 0; i < f.Length; i++)
                {
                    string label = _hiddenRows[i].text;
                    int cut = label.LastIndexOf(" / ", System.StringComparison.Ordinal);
                    _hiddenOwner[i] = new GUIContent(cut < 0 ? "" : label.Substring(0, cut + 3));
                    if (cut >= 0) _hiddenRows[i].text = label.Substring(cut + 3);
                    _hiddenSize[i] = "";
                }
                int all = f.Length + _objHides.Count;
                _hiddenCountText.text = all > 0 ? all.ToString() : "";
                _hiddenAllText.text = all > 0 ? all + " HIDDEN" : "";
                _nextLabelBuild = 0f;   // the reason line follows the list at once
            }

            if (Time.unscaledTime < _nextLabelBuild) return;
            _nextLabelBuild = Time.unscaledTime + 0.5f;

            // Rebuilt on the draw's own refresh rate (the radius label
            // follows freecam above, not every half second).

            if (!_draw.ShowColliders && !_draw.ShowTriggers)
            {
                _hiddenLabel = "";
                _meshBoxLabel = "";
                _largestCount = 0;
                _shapeCount = 0;
                SetReasons();
                return;
            }

            _hiddenLabel = "Hidden: " + _draw.HiddenBySize + " by size, " +
                           _draw.HiddenByName + " by name";

            int ml = _draw.MeshBoxesLarge, mu = _draw.MeshBoxesUndrawable;
            if (ml != _builtMeshLarge || mu != _builtMeshUndrawable)
            {
                _builtMeshLarge = ml;
                _builtMeshUndrawable = mu;
                _meshBoxLabel = ml + mu == 0 ? "" :
                    (ml + mu) + " mesh colliders shown as boxes (" + mu + " mesh not drawable, " + ml + " too much mesh this frame)";
            }

            LargestList l = _draw.Largest;
            _largestCount = Mathf.Min(l.Count, _largestLabels.Length);
            for (int i = 0; i < _largestCount; i++)
            {
                _largestNames[i] = l.Names[i];
                _largestLabels[i].text = l.Names[i];
                _largestSizes[i] = l.Sizes[i].ToString("F0") + " m";
            }
            SetReasons();
            // An object that is gone takes its row with it, panel or not (the count beside the title
            // and UNDO follow): destroyed, or switched off - the game pools its creatures, and a
            // reused one must not start hidden.
            for (int i = _objCols.Count - 1; i >= 0; i--)
                if (_objCols[i] == null || !_objCols[i].gameObject.activeInHierarchy) ShowObject(i, true);
            if (_panelShown) BuildPanelRows();
        }

        // The panel's rows (T-1066): LARGEST DRAWN a row per shape as "owner / name" (two shapes at
        // one place under one path, the lab's doubled box, fold into one row: one fragment hides
        // both), and which collider each HIDDEN row stands for. Built on the label throttle,
        // while the panel shows: a path read allocates.
        private const int ShapeRows = 12;
        private readonly GUIContent[] _shapeOwner = NewContents(ShapeRows), _shapeName = NewContents(ShapeRows);
        private readonly string[] _shapeSize = new string[ShapeRows], _shapeKey = new string[ShapeRows];
        private readonly Collider[] _shapeCol = new Collider[ShapeRows];
        private int _shapeCount;
        private string[] _hiddenFrags = new string[0];
        private Collider[] _hiddenCols = new Collider[0];
        private GUIContent[] _hiddenOwner = new GUIContent[0];
        private string[] _hiddenSize = new string[0];
        private readonly GUIContent _hiddenAllText = new GUIContent("");   // Views' Filter row: a filter left on says so there
        private readonly GUIContent _hiddenCountText = new GUIContent("");
        private int _largeFirst, _hidFirst;   // the first row shown of each list
        // Shapes hidden as objects (one that moves): this session's, on top of HIDDEN, parallel lists.
        private readonly ObjectHides _objHides = new ObjectHides();
        private readonly List<Collider> _objCols = new List<Collider>();
        private readonly List<GUIContent> _objOwner = new List<GUIContent>(), _objName = new List<GUIContent>();

        private static GUIContent[] NewContents(int n)
        {
            GUIContent[] c = new GUIContent[n];
            for (int i = 0; i < n; i++) c[i] = new GUIContent("");
            return c;
        }

        private void BuildPanelRows()
        {
            int n = 0;
            LargestShapes ls = _draw.Shapes;
            for (int i = 0; i < ls.Count && n < ShapeRows; i++)
            {
                Collider c = _draw.ShapeAt(i);
                if (c == null) continue;
                string path = DebugDrawBehaviour.FullPathOf(c.transform);
                string key = DebugDrawBehaviour.ShapeKeyOf(c) ?? path;
                bool twin = false;
                for (int j = 0; j < n && !twin; j++) twin = _shapeKey[j] == key;
                if (twin) continue;
                string label = VolumeFilter.ShapeLabel(path);
                int cut = label.LastIndexOf(" / ", System.StringComparison.Ordinal);
                _shapeOwner[n].text = cut < 0 ? "" : label.Substring(0, cut + 3);
                _shapeName[n].text = cut < 0 ? label : label.Substring(cut + 3);
                _shapeSize[n] = ls.Sizes[i].ToString("F0") + " m";
                _shapeKey[n] = key;
                _shapeCol[n++] = c;
            }
            for (int i = n; i < ShapeRows; i++) { _shapeCol[i] = null; _shapeKey[i] = null; }
            _shapeCount = n;

            for (int i = 0; i < _hiddenCols.Length; i++) _hiddenCols[i] = null;
            List<Collider> hid = _draw.HiddenShapes;
            for (int h = 0; h < hid.Count; h++)
            {
                if (hid[h] == null) continue;
                string key = DebugDrawBehaviour.ShapeKeyOf(hid[h]);
                if (key == null) continue;
                for (int i = 0; i < _hiddenFrags.Length; i++)
                    if (_hiddenCols[i] == null && string.Equals(_hiddenFrags[i], key, System.StringComparison.OrdinalIgnoreCase))
                    {
                        _hiddenCols[i] = hid[h];
                        if (_hiddenSize[i].Length == 0)
                        {
                            Vector3 size = hid[h].bounds.size;
                            _hiddenSize[i] = Mathf.Max(size.x, Mathf.Max(size.y, size.z)).ToString("F0") + " m";
                        }
                        break;
                    }
            }
        }

        // What an empty band says (Data/ViewsPages), set with the labels, not drawn per frame.
        private void SetReasons()
        {
            string a = ViewsPages.LargestReason(_draw.ShowColliders, _draw.ShowTriggers, _largestCount, _draw.HiddenBySize, _draw.HiddenByName);
            if (_largestReason.text != a) _largestReason.text = a;
            string b = ViewsPages.HiddenReason(_draw.ShowColliders, _draw.ShowTriggers, _hiddenRows.Length + _objHides.Count);
            if (_hiddenReason.text != b) _hiddenReason.text = b;
        }

        // ------------------------------------------------------------------
        public override GUIContent HudLineIdle(string label)
        {
            if (_trajectory == null || _trajectory.Show) return null;
            if (label != "Flight" && label != "Boost") return null;
#if DEV
            return _trajectoryLocked ? TrajectoryLockedHud : TrajectoryOffHud;
#else
            return null;   // no trajectory preview in a release build (author, 2026-12-04)
#endif
        }

        public override void ContributeHud(HudBuilder hud)
        {
            if (_freeCamOn) hud.Pair("Cam", "FREECAM");
            else if (NoclipOn) hud.Pair("Cam", "NOCLIP");
            if (_trajectory != null && _trajectory.Show)
            {
                if (_trajectory.HudFlight.Length > 0) hud.Pair("Flight", _trajectory.HudFlight);
                if (_trajectory.HudBoost.Length > 0) hud.Pair("Boost", _trajectory.HudBoost);
            }
        }

        // The performance switches, each with what it changes under it.
        private float DrawPerf(float y, float w)
        {
            if (_perf == null) return y;
            // the kit's tick rows (T-0773): the label left, the tick right; a status under its row
            if (_perfLabels == null || _perfLabels.Length != _perf.Count)
            {
                _perfLabels = new GUIContent[_perf.Count];
                for (int i = 0; i < _perfLabels.Length; i++) _perfLabels[i] = new GUIContent(_perf.Label(i), _perf.Note(i));
            }
            for (int i = 0; i < _perf.Count; i++)
            {
                if (!_perf.HasSwitch(i)) continue;
                float ry = y;
                if (MenuRows.TickRow(0f, ref y, w, MenuRows.DenseRow, _perfLabels[i], _perf.IsOn(i))) _perf.Toggle(i);
                if (_perf.Note(i).Length > 0) UiKit.Hint(new Rect(0f, ry, w, MenuRows.DenseH), _perfTip(i));
                if (_perf.Status(i) != (_perf.IsOn(i) ? "on" : "off"))
                    y += UiText.Draw(0f, y, w, _perf.Status(i));
            }
            return y;
        }

        // --- freecam on screen (T-0783, mock docs/mocks/T-0712-modes.html fc) ---------------
        // FREECAM (or NOCLIP, T-0451: the same row) centred on the tool title's line and the key row (ESC DONE, the fly keys);
        // KEY HINTS > Freecam off hides the row, the hide key all of it.
        private static readonly GUIContent FreecamTitle = new GUIContent("FREECAM");
        private static readonly GUIContent NoclipTitle = new GUIContent("NOCLIP");
        private float _fcTitleW, _ncTitleW, _fcTitleFor = -1f;
        private readonly KeyRow _fcRow = new KeyRow(10);
        private string _fcF, _fcL, _fcB, _fcR;

        private static readonly GUIContent FilterTitle = new GUIContent("FILTER");
        private float _flTitleW;
        private readonly KeyRow _panelRow = new KeyRow(2);

        public override void DrawScreenAlways()
        {
            bool noclip = NoclipOn;
            if ((!_freeCamOn && !noclip) || Host == null || !Host.UiVisible || Host.AnyPanelOpen()) return;
            if (noclip && !_noclipFlew && !_panelShown) return;
            Event e = Event.current;
            if (e == null) return;
            if (_panelShown) DrawFilterPanel();   // every event: its rows take clicks and the wheel
            if (e.type != EventType.Repaint) return;
            ModeHud.Sync();
            if (_fcTitleFor != Screen.height)
            {
                _fcTitleFor = Screen.height;
                _fcTitleW = ModeHud.Width(ModeHud.Title, FreecamTitle);
                _ncTitleW = ModeHud.Width(ModeHud.Title, NoclipTitle);
                _flTitleW = ModeHud.Width(ModeHud.Title, FilterTitle);
            }
            // the count of shapes hidden one by one, beside the mode's name (T-1066)
            bool count = _shapesHidden > 0 && _draw != null && (_draw.ShowColliders || _draw.ShowTriggers);
            if (count && _shapesHiddenW < 0f) _shapesHiddenW = ModeHud.Width(ModeHud.TitleDetail, _shapesHiddenText);
            ModeHud.DrawTitle(_filterMode ? FilterTitle : noclip ? NoclipTitle : FreecamTitle, _filterMode ? _flTitleW : noclip ? _ncTitleW : _fcTitleW,
                              count ? _shapesHiddenText : null, count ? _shapesHiddenW : 0f);
            if (_aimOn)
            {
                ModeHud.Dot(Color.white, 8f);
                if (_aimLabel.text.Length > 0) ModeHud.CrossLabel(_aimLabel);
            }
            if (!KeyHints.Fly(Ctx.KeyHints)) return;
            if (_panelShown)
            {
                _panelRow.Fixed(0, ModeKeyText.EscCap, ModeKeyText.DoneWord);
                _panelRow.Bind(1, _view.Name(ViewPanel));
                _panelRow.Word(1, "FLY AND AIM");
                _panelRow.Draw(KeyRow.BottomPx);
                return;
            }
            _fcRow.Fixed(0, ModeKeyText.EscCap, ModeKeyText.DoneWord);
            string f = _fly.Name(FlyKeys.Forward), l = _fly.Name(FlyKeys.Left), b = _fly.Name(FlyKeys.Back), r = _fly.Name(FlyKeys.Right);
            if (!ReferenceEquals(f, _fcF) || !ReferenceEquals(l, _fcL) || !ReferenceEquals(b, _fcB) || !ReferenceEquals(r, _fcR))
            {
                _fcF = f; _fcL = l; _fcB = b; _fcR = r;
                _fcRow.Cap(1, ModeKeyText.Fly(f, l, b, r));
            }
            _fcRow.Word(1, "FLY");
            _fcRow.Pair(2, _fly.Name(FlyKeys.Down), _fly.Name(FlyKeys.Up));
            _fcRow.Word(2, "DOWN / UP");
            _fcRow.Bind(3, _fly.Name(FlyKeys.Fast));
            _fcRow.Word(3, "FAST");
            _fcRow.Bind(4, _fly.Name(FlyKeys.Slow));
            _fcRow.Word(4, "SLOW");
            _fcRow.Fixed(5, "SCROLL", "SPEED");
            _fcRow.Detail(5, _speedText);
            _fcRow.Bind(6, _view.Name(ViewHide));
            _fcRow.Word(6, "HIDE");
            _fcRow.Bind(7, _view.Name(ViewUndo));
            _fcRow.Word(7, "UNDO");
            _fcRow.Bind(8, _view.Name(ViewNext));
            _fcRow.Word(8, "NEXT");
            _fcRow.Bind(9, _view.Name(ViewPanel));
            _fcRow.Word(9, "PANEL");
            _fcRow.Show(6, _aimOn);
            _fcRow.Show(7, _aimOn);
            _fcRow.Show(8, _aimOn);
            _fcRow.Dim(7, _shapesHidden <= 0);
            _fcRow.Draw(KeyRow.BottomPx);
        }

        // --- the filter's panel (T-1066, mock docs/mocks/T-1066.html FILTER: OPENED) ---------------
        // Over the flown view, in the menu's units and rows: the filter's settings, LARGEST DRAWN
        // (a row per shape, HIDE), HIDDEN (newest first, its x, CLEAR ALL on the band). A list
        // past its rows (LargeRows, HiddenRows) scrolls in place. The row under the pointer lights its shape.
        private const float PanelX = 26f, PanelTop = 118f, PanelW = 370f, PanelPad = 12f;   // the mock's 520 px at 1080 p
        // Rows shown before a list scrolls: with both full the panel ends above the key row on the
        // menu's 800-unit screen, at every resolution (118 + about 250 of bands and settings + 10 rows).
        private const int LargeRows = 4, HiddenRows = 6;
        private static readonly Color HoverFill = new Color(1f, 1f, 1f, 0.06f);
        private const int LargeBarId = 0x5e83, HiddenBarId = 0x5e84;
        private static readonly Color PanelFill = new Color(0f, 0f, 0f, 0.82f);
        private static readonly GUIContent FilterHead = new GUIContent("FILTER"), ShadeText = new GUIContent("Shading");
        private static readonly GUIContent ClearWord = new GUIContent("CLEAR ALL");
        private static readonly GUIContent NothingNear = new GUIContent("Nothing drawn near here.");
        private float _panelH = 300f;

        private void DrawFilterPanel()
        {
            float f = MenuFrame.Scale(Screen.height);
            WinPx.K = f;
            try { DrawFilterRows(); }
            finally { WinPx.K = 1f; }
        }

        // A row's "owner / name  size" in `room` units: the owner grey and the first to be cut
        // short (clipped, the kit's text overflows its rect), the name white, the size grey.
        private static void ShapeName(float x, float y, float room, RowLook k, GUIContent owner, GUIContent name, string size)
        {
            float sw = size.Length > 0 ? 46f : 0f;
            float nw = Mathf.Min(MenuRows.Width(name, k.Label, false), room - sw);
            float ow = Mathf.Min(MenuRows.Width(owner, k.Label, false), room - sw - nw);
            if (ow > 4f)
            {
                WinPx.BeginGroup(new Rect(x, y, ow, k.H));
                MenuRows.Text(new Rect(0f, 0f, ow, k.H), owner, k.Label, TextAnchor.MiddleLeft, MenuRows.Grey, false);
                WinPx.EndGroup();
            }
            else ow = 0f;
            WinPx.BeginGroup(new Rect(x + ow, y, nw, k.H));
            MenuRows.Text(new Rect(0f, 0f, nw, k.H), name, k.Label, TextAnchor.MiddleLeft, MenuRows.White, false);
            WinPx.EndGroup();
            if (sw > 0f) MenuRows.Text(new Rect(x + ow + nw + 8f, y, sw - 8f, k.H), size, k.Value, TextAnchor.MiddleLeft, MenuRows.Grey, false);
        }

        private void DrawFilterRows()
        {
            Event e = Event.current;
            bool paint = e.type == EventType.Repaint;
            Collider lit = null;
            float cw = PanelW - PanelPad * 2f;
            RowLook k = MenuRows.PageRow.WithSlider(96f);
            float pad = k.Pad, rw = cw - pad * 2f;
            if (paint) MenuRows.Fill(new Rect(PanelX, PanelTop, PanelW, _panelH), PanelFill);
            WinPx.BeginGroup(new Rect(PanelX + PanelPad, PanelTop + PanelPad, cw + FlatBar.Width, 4000f));
            MenuRows.NewPage();
            float y = MenuRows.Band(0f, 0f, cw, FilterHead, 0f);
            int behind = MenuRows.Choice(0f, ref y, cw, k, BehindText, BehindWords, _draw.Occlude ? 0 : 1, false);
            if (behind >= 0 && (behind == 0) != _draw.Occlude)
            {
                bool occ = behind == 0;
                _draw.Occlude = occ;
                _occludeCfg.Value = occ;
                Ctx.Log.LogInfo(occ ? "Hide behind walls: on." : "Hide behind walls: off.");   // log: Hide behind walls
            }
            float set;
            bool ticked;
            if (SliderTick(ref y, cw, k, ShadeText, _shade, 5f, 100f, null, _shadeOn, false, out set, out ticked))   // white while off, as the mock draws it
            {
                _shade = set;
                _saveAt = Time.unscaledTime + SaveDelay;
            }
            if (ticked)
            {
                _shadeOn = !_shadeOn;
                _saveAt = Time.unscaledTime + SaveDelay;
                Ctx.Log.LogInfo("Views filter: shading " + (_shadeOn ? "on." : "off."));
            }
            if (MenuRows.SliderRow(0f, ref y, cw, k, DistanceText, _radius, 5f, 120f, 120f, 1f, 0, MetersUnit, false, out set)) _radius = set;
            if (SliderTick(ref y, cw, k, SkipText, _maxSize, MinSizeLimit, MaxSizeLimit, MetersUnit, _limitSize, out set, out ticked))
            {
                _maxSize = set;
                FiltersChanged();
            }
            if (ticked) { _limitSize = !_limitSize; FiltersChanged(); }

            // --- LARGEST DRAWN: a row per shape ---------------------------------------------
            y = MenuRows.Band(0f, y, cw, LargestHead, MenuRows.BandGap);
            // the list is empty though something is drawn: only the player's own shapes, which it leaves out
            if (_shapeCount == 0) y += UiText.DrawDim(pad, y + 6f, rw, _largestReason.text.Length > 0 ? _largestReason : NothingNear) + 10f;
            else
            {
                int shown = Mathf.Min(_shapeCount, LargeRows);
                _largeFirst = RowScroll.Clamp(_largeFirst, _shapeCount, shown);
                float top = y, aw = MenuRows.ActionWidth(HideWord, k.Value);
                for (int slot = 0; slot < shown; slot++)
                {
                    int i = _largeFirst + slot;
                    Collider c = _shapeCol[i];
                    Rect row = new Rect(0f, y, cw, k.H);
                    if (c != null && MenuRows.Hot(row)) { lit = c; if (paint) MenuRows.Fill(row, HoverFill); }
                    MenuRows.RowLine(pad, y, rw);
                    if (c != null) MenuRows.Fill(new Rect(pad, y + (k.H - MenuRows.SwatchSq) * 0.5f, MenuRows.SwatchSq, MenuRows.SwatchSq), c.isTrigger ? TriggerSwatch : SolidSwatch);
                    float x = pad + MenuRows.SwatchSq + MenuRows.SwatchGap;
                    ShapeName(x, y, rw - (x - pad) - aw - 8f, k, _shapeOwner[i], _shapeName[i], _shapeSize[i]);
                    if (MenuRows.Action(new Rect(pad + rw - aw, y, aw, k.H), HideWord, k.Value, c != null, TextAnchor.MiddleRight) && c != null)
                    {
                        HideShape(c, _shapeOwner[i].text + _shapeName[i].text);
                        _shapeCol[i] = null;   // gone with the next gather; no second click on it meanwhile
                    }
                    y += k.H;
                }
                if (_shapeCount > shown)
                    _largeFirst = FlatBar.Draw(LargeBarId, new Rect(cw, top, FlatBar.Width, y - top), new Rect(0f, top, cw + FlatBar.Width, y - top), _shapeCount, shown, _largeFirst);
            }

            // --- HIDDEN: newest first, CLEAR ALL on the band ---------------------------------
            y += MenuRows.BandGap;
            Rect band = new Rect(0f, y, cw, MenuRows.BandH);
            y = MenuRows.Band(0f, y, cw, HiddenHead, 0f);
            int on = _objHides.Count, hn = _hiddenRows.Length + on;
            if (hn > 0)
            {
                float hw = MenuRows.Width(HiddenHead, MenuRows.BandSize, true);
                MenuRows.Text(new Rect(MenuRows.BandPad + hw + 10f, band.y, 60f, band.height), _hiddenCountText, MenuRows.BandSize, TextAnchor.MiddleLeft, MenuRows.Grey, false);
                float aw = MenuRows.ActionWidth(ClearWord, MenuRows.BandSize);
                if (MenuRows.Action(new Rect(cw - MenuRows.BandPad - aw, band.y, aw, band.height), ClearWord, MenuRows.BandSize, true, TextAnchor.MiddleRight)) { ClearHidden(); hn = 0; on = 0; }
            }
            if (hn == 0) y += UiText.DrawDim(pad, y + 6f, rw, _hiddenReason) + 10f;
            else
            {
                int shown = Mathf.Min(hn, HiddenRows);
                _hidFirst = RowScroll.Clamp(_hidFirst, hn, shown);
                float top = y;
                for (int slot = 0; slot < shown; slot++)
                {
                    // the newest on top: this session's objects (they move), then the saved rows
                    int r = _hidFirst + slot;
                    bool obj = r < on;
                    int i = obj ? on - 1 - r : _hiddenRows.Length - 1 - (r - on);
                    Collider c = obj ? _objCols[i] : i < _hiddenCols.Length ? _hiddenCols[i] : null;
                    Rect row = new Rect(0f, y, cw, k.H);
                    if (MenuRows.Hot(row)) { if (c != null) lit = c; if (paint) MenuRows.Fill(row, HoverFill); }
                    MenuRows.RowLine(pad, y, rw);
                    if (c != null) MenuRows.Fill(new Rect(pad, y + (k.H - MenuRows.SwatchSq) * 0.5f, MenuRows.SwatchSq, MenuRows.SwatchSq), c.isTrigger ? TriggerSwatch : SolidSwatch);
                    float x = pad + MenuRows.SwatchSq + MenuRows.SwatchGap;
                    if (obj) ShapeName(x, y, rw - (x - pad) - 28f, k, _objOwner[i], _objName[i], "");
                    else ShapeName(x, y, rw - (x - pad) - 28f, k, _hiddenOwner[i], _hiddenRows[i], _hiddenSize[i]);
                    if (MenuRows.Action(new Rect(pad + rw - 20f, y, 20f, k.H), RemoveMark, k.Label, true, TextAnchor.MiddleRight))
                    {
                        if (obj) ShowObject(i, false);
                        else
                        {
                            string label = _hiddenOwner[i].text + _hiddenRows[i].text;
                            if (i < _hiddenFrags.Length) _objHides.PlaceShown(_hiddenFrags[i]);
                            _excludeText = VolumeFilter.RemoveAt(_excludeText, i);
                            FiltersChanged();
                            CountHiddenShapes();
                            Ctx.Log.LogInfo("Views filter: " + label + " shown again, " + _shapesHidden + " shape(s) hidden.");
                        }
                        y += k.H;
                        break;   // the list changed under the loop
                    }
                    y += k.H;
                }
                if (hn > shown)
                    _hidFirst = FlatBar.Draw(HiddenBarId, new Rect(cw, top, FlatBar.Width, y - top), new Rect(0f, top, cw + FlatBar.Width, y - top), hn, shown, _hidFirst);
            }
            WinPx.EndGroup();
            if (paint)
            {
                _panelH = y + PanelPad * 2f;
                _draw.Lit = lit;
            }
        }

        // The freecam's key list names FLY's bound keys (T-0776, Data/ZoneEditorLegend.FlyList): rebuilt
        // when one changes, not per frame.
        private readonly GUIContent _flyHelp = new GUIContent("");
        private readonly string[] _flyHelpFrom = new string[FlyKeys.Count];

        private void SyncFlyHelp()
        {
            bool changed = _flyHelp.text.Length == 0;
            for (int i = 0; i < _flyHelpFrom.Length; i++)
            {
                string n = _fly.Name(i);
                if (!ReferenceEquals(n, _flyHelpFrom[i])) { _flyHelpFrom[i] = n; changed = true; }
            }
            if (!changed) return;
            string[] k = _flyHelpFrom;
            _flyHelp.text = ZoneEditorLegend.FlyList(k[FlyKeys.Forward], k[FlyKeys.Left], k[FlyKeys.Back], k[FlyKeys.Right],
                                             k[FlyKeys.Down], k[FlyKeys.Up], k[FlyKeys.Fast], k[FlyKeys.Slow]);
        }

        // Views on the kit (T-0773; mock docs/mocks/T-0712-views.html WORLD): plain ticks at the
        // right, a colour square before a view drawn in that colour, BEHIND SCENERY as underlined
        // words, the distances as slider numbers typed in place; LARGEST DRAWN (each with HIDE)
        // and HIDDEN (each with its x, + types a name) in the second column, under the first on
        // a narrow screen. The notes grey at the foot of the first column.
        private static readonly GUIContent FreecamText = new GUIContent("Freecam"), NoclipText = new GUIContent("Noclip");
        private static readonly GUIContent BrightText = new GUIContent("Fullbright");
        private static readonly GUIContent MoveHead = new GUIContent("MOVE"), ShowHead = new GUIContent("SHOW");
        private static readonly GUIContent GoToLabel = new GUIContent("Go to"), GoToHint = new GUIContent("X Y Z");
        private static readonly GUIContent EnterCap = new GUIContent("ENTER"), GoWord = new GUIContent("GO");
        private static readonly GUIContent CollidersText = new GUIContent("Colliders");
        private static readonly GUIContent TriggersText = new GUIContent("Triggers");
        private static readonly GUIContent WireText = new GUIContent("Wireframe");
        private static readonly GUIContent BehindText = new GUIContent("Behind scenery");
        private static readonly GUIContent[] BehindWords = { new GUIContent("HIDDEN"), new GUIContent("SHOWN") };
        private static readonly GUIContent DistanceText = new GUIContent("Draw distance");
        private static readonly GUIContent SkipText = new GUIContent("Skip bigger than");
        private const string MetersUnit = " m";   // the value carries the unit, not the label (T-0930)
        private static readonly GUIContent BlackBoxesText = new GUIContent("Hide black boxes");
        private static readonly GUIContent ShapesHead = new GUIContent("SHAPES"), FilterText = new GUIContent("Filter"), EditWord = new GUIContent("EDIT");
        private CaveBlockersModule _blockers;
        private static readonly GUIContent LargestHead = new GUIContent("LARGEST DRAWN");
        private static readonly GUIContent HiddenHead = new GUIContent("HIDDEN");
        private static readonly GUIContent HideWord = new GUIContent("HIDE");
        private static readonly GUIContent RemoveMark = new GUIContent("\u00d7");
        private static readonly GUIContent ZonesNote = new GUIContent("NEXT ONLY: during a run, only the next zone; outside a run, all of them.");
        private static readonly GUIContent ShapesNote = new GUIContent("Boxes, spheres, capsules and meshes show their real shape (a convex mesh collides as its hull); a mesh that cannot be drawn, or past the draw budget, shows its bounds.");
        private static readonly Color SolidSwatch = new Color(0.25f, 0.9f, 0.35f, 1f);    // Game/DebugViews' colours
        private static readonly Color TriggerSwatch = new Color(0.9f, 0.55f, 0.2f, 1f);   // the mock's orange (rgb 230,140,50); Game/DebugViews draws it
#if DEV
        private static readonly GUIContent AddHint = new GUIContent("+  Name");
        private readonly object _addField = new object();
        private bool _adding;
        private string _addTyped = "";   // the + field's text as typed (kept on a click elsewhere)

        private void AddTypedName(string typed)
        {
            if (typed == null || typed.Trim().Length == 0) return;
            _excludeText = VolumeFilter.AddToExclude(_excludeText, typed.Trim());
            FiltersChanged();
        }

        /// The Developer tab's Esc ladder (T-0782): the + field open is a level of its own.
        public bool FilterTyping { get { return _adding; } }
        public void LeaveFilter() { _adding = false; MenuRows.CancelTyping(); }
#endif


        // --- the pages (T-0763; mock T-0712-views.html): WORLD here, RUN LINES and REPLAY are
        // the practice file's parts, registered by PracticeRunModule (moved from its Runs tab).
        // Each page's PREVIEW frame sits in the right-hand column (Data/ViewsLayout: the columns
        // and the frame by the width); the sample scenes are Modules/ViewsPreview.
        private const float PageRowH = 30f, PageSize = 16f;
        private static readonly float BodyTop = MenuFrame.BodyPaged;   // the mocks' 250 px (T-0881)
        private int _page = ViewsPages.World;
        private readonly GUIContent[] _pageTitles = new GUIContent[ViewsPages.Titles.Length];
        private readonly float[] _pageW = new float[ViewsPages.Titles.Length];
        private float _pageWK = -1f;

        /// The page shown (the bridge and tests read it).
        public int Page { get { return _page; } }

        // RUN LINES and REPLAY are the practice file's declarations (PracticeRunModule.ViewsPages,
        // T-0956): the registry draws each column, this tab places them.
        private static readonly GUIContent PreviewHead = new GUIContent("PREVIEW");

        // the pages that are there now: run lines and the ghost need Timing / the replays (T-1253)
        private bool RunLinesOn() { return Ctx.Settings.HasRows(SettingsPages.ViewsRunLines) && Host.FeatureShown(ForestOverlay.Data.Feature.Timing); }
        private bool ReplayOn() { return Ctx.Settings.HasRows(SettingsPages.ViewsReplay) && Host.FeaturesShown(FeatureSet.Replays); }

        /// The command line's `open views world` and so on (the tester's 2026-12-25 round 53, 5a).
        public override string[] PageNames()
        {
            bool rl = RunLinesOn(), rp = ReplayOn();
            string[] names = new string[ViewsPages.Titles.Length];
            for (int i = 0; i < names.Length; i++)
                if (ViewsPages.PageOn(i, rl, rp)) names[i] = ViewsPages.Titles[i].ToLowerInvariant();
            return names;
        }

        public override void ShowPage(int page) { _page = ViewsPages.Resolve(page, RunLinesOn(), ReplayOn()); }

        /// Draws the page row and says whether there is one.
        private bool DrawPageRow()
        {
            if (_pageWK != WinPx.K)
            {
                _pageWK = WinPx.K;
                for (int i = 0; i < _pageTitles.Length; i++)
                {
                    if (_pageTitles[i] == null) _pageTitles[i] = new GUIContent(ViewsPages.Titles[i]);
                    _pageW[i] = MenuRows.Width(_pageTitles[i], (int)PageSize, false) + 2f;
                }
            }
            // run lines and the ghost are a timed run's, a replay Timing's or Online's: with those off the
            // pages would set up something that never shows (T-1253)
            bool rl = RunLinesOn(), rp = ReplayOn();
            _page = ViewsPages.Resolve(_page, rl, rp);
            if (!ViewsPages.RowShown(rl, rp)) return false;
            float x = 0f;
            for (int i = 0; i < _pageTitles.Length; i++)
            {
                if (!ViewsPages.PageOn(i, rl, rp)) continue;
                Rect r = new Rect(x, 0f, _pageW[i], PageRowH);
                bool on = i == _page, hot = MenuRows.Hot(r);
                MenuRows.Text(r, _pageTitles[i], (int)PageSize, TextAnchor.MiddleLeft, hot ? MenuRows.Hover : on ? MenuRows.White : MenuRows.Grey, false);
                if (on) MenuRows.Fill(new Rect(x, PageRowH - 1f, _pageW[i], 2f), MenuRows.Yellow);
                if (MenuRows.Click(r) && !on) _page = i;
                x += _pageW[i] + MenuFrame.SubGap;
            }
            return true;
        }

        public override void DrawTab(Rect area)
        {
            float top = DrawPageRow() ? BodyTop : 0f;
            Rect body = new Rect(area.x, area.y + top, area.width, Mathf.Max(0f, area.height - top));
            float w = _frame.Begin(BarId, body, MenuRows.Black);
            int wanted = _page == ViewsPages.Replay ? 1 : 2;
            ViewsLayout.Plan plan = ViewsLayout.Make(w, wanted, MenuRows.ColW);
            if (_page == ViewsPages.World) { DrawWorld(plan); return; }
            // the page's parts read the scrolled view: a long list draws only its rows in view
            SettingsParts parts = Ctx.SettingsParts;
            parts.PageViewTop = _frame.ViewTop;
            parts.PageViewH = body.height;
            float y, end;
            SettingsRegistry reg = Ctx.Settings;
            if (_page == ViewsPages.RunLines)
            {
                y = reg.DrawPageAt(SettingsPages.ViewsRunLines, 0f, 0f, plan.Col) + 4f;
                if (reg.HasRows(SettingsPages.ViewsRunLinesB))
                {
                    if (plan.Cols == 2)
                    {
                        end = reg.DrawPageAt(SettingsPages.ViewsRunLinesB, plan.Col + ViewsLayout.Gap, 0f, plan.Col) + 4f;
                        MenuRows.Fill(new Rect(plan.Col + ViewsLayout.Gap * 0.5f, 0f, MenuRows.Px, Mathf.Max(y, end)), MenuRows.Line);
                        y = Mathf.Max(y, end);
                    }
                    else y = reg.DrawPageAt(SettingsPages.ViewsRunLinesB, 0f, y + MenuRows.BandGap, plan.Col) + 4f;
                }
            }
            else y = reg.DrawPageAt(SettingsPages.ViewsReplay, 0f, 0f, plan.Col) + 4f;
            PreviewPart pv = reg.PreviewFor(_page == ViewsPages.RunLines ? SettingsPages.ViewsRunLines : SettingsPages.ViewsReplay);
            end = y;
            Rect fr;
            if (PreviewFrame(plan, out fr, ref end) && pv != null) pv(fr);
            _frame.End(end + 4f);
        }

        /// The PREVIEW band and the frame under it in the right-hand column (nothing when the
        /// width has no room, Data/ViewsLayout). True when the frame is wholly in view: the GL
        /// scene does not clip to a scrolled view, so it is drawn only then. `end` grows to its bottom.
        private bool PreviewFrame(ViewsLayout.Plan p, out Rect r, ref float end)
        {
            r = new Rect(0f, 0f, 0f, 0f);
            if (p.Preview <= 0f) return false;
            // It stays at the top of the view while the page's columns scroll (T-0763
            // checker): a scrolled page would otherwise blank it.
            float y = _frame.ViewTop;
            MenuRows.Band(p.PreviewX, y, p.Preview, PreviewHead, 0f);
            float fw = ViewsLayout.FrameWidth(p.Preview);   // the frame is as wide as its band (mock .pvb 492 px)
            float h = ViewsLayout.PictureWidth(p.Preview) * ViewsLayout.PreviewH / ViewsLayout.PreviewW;
            r = new Rect(p.PreviewX, y + MenuRows.BandH + 6f, fw, h);
            if (MenuRows.BandH + 6f + h > end) end = MenuRows.BandH + 6f + h;
            MenuRows.Fill(new Rect(ViewsLayout.PreviewRuleX(p), 0f, MenuRows.Px, end), MenuRows.Line);   // the rule before the column, every page (T-0931)
            return r.y >= _frame.ViewTop && r.yMax <= _frame.ViewBottom;
        }

        // --- Go to (T-0451): typed or pasted coordinates, ENTER (the bottom line's GO) goes there -----
        private string _goText = "", _goSeen;   // kept (a click elsewhere); the text last read
        private bool _goTyped;              // it was read while typing
        private bool _goReady, _goBad;      // of the text now: a place; red
        private Vector3 _goTo;
        private bool _goFooter;             // GO shows this event: the row types, or this press ended its typing

        private void DrawGoToRow(ref float y, float w, RowLook k)
        {
            bool typing;
            MenuRows.LineEnd end = MenuRows.CoordsRow(0f, ref y, w, k, GoToLabel, GoToHint, ref _goText, _goBad, !_practice.CanGoTo, out typing);
            string now = MenuRows.TypingText(GoToLabel) ?? _goText;
            if (!ReferenceEquals(now, _goSeen) || typing != _goTyped)
            {
                _goSeen = now;
                _goTyped = typing;
                _goReady = GoToText.TryRead(now, out _goTo);
                _goBad = typing ? GoToText.Broken(now) : now.Length > 0 && !_goReady;   // half typed is no fault yet
            }
            _goFooter = typing || end == MenuRows.LineEnd.Away;
            if (end == MenuRows.LineEnd.Enter) GoToTyped();
        }

        /// ENTER or GO: there with the overlay closed; text that is no place turns red and nothing moves.
        private void GoToTyped()
        {
            if (!_goReady) { _goBad = _goSeen.Length > 0; return; }
            if (!_practice.CanGoTo || Ctx.Run.Refuse("go", "Go to")) return;
            MenuRows.KeepTyping(GoToLabel);
            _goText = "";
            _goFooter = false;
            if (_freeCamOn) { ToggleFreeCam(); Ctx.Log.LogInfo("Freecam: off (Go to)."); }   // the view goes with the player
            _practice.GoTo(_goTo);
        }

        public override void DrawMenuFooter(Rect area)
        {
            if (!_goFooter || _page != ViewsPages.World || _practice == null) return;
            float right = area.xMax;
            // on the press: it has ended the row's typing already, and the line goes with it
            if (_practice.FooterAction(ref right, area.y + 13f, EnterCap, null, GoWord, _goReady, true)) GoToTyped();
        }

        // A slider with a tick after it (Skip bigger than, Fullbright): grey in place while the tick
        // is off. True when the slider moved; `ticked` = the tick was clicked.
        private static bool SliderTick(ref float y, float cw, RowLook k, GUIContent label, float value, float min, float max,
                                       string unit, bool on, out float set, out bool ticked)
        {
            return SliderTick(ref y, cw, k, label, value, min, max, unit, on, true, out set, out ticked);
        }

        // `greyOff` false: the row stays white while its tick is off (the filter panel's Shading, mock rev 4).
        private static bool SliderTick(ref float y, float cw, RowLook k, GUIContent label, float value, float min, float max,
                                       string unit, bool on, bool greyOff, out float set, out bool ticked)
        {
            float ry = y, slot = MenuRows.TickSide + 12f;   // the tick, and the gap before the number
            bool moved = MenuRows.SliderRow(0f, ref y, cw - slot, k, label, value, min, max, max, 1f, 0, unit, greyOff && !on, out set);
            Rect tr = new Rect(cw - k.Pad - slot, ry, slot, k.H);
            MenuRows.RowLine(tr.x, ry, slot);
            MenuRows.Tick(cw - k.Pad, ry + k.H * 0.5f, on, MenuRows.Hot(tr));
            ticked = MenuRows.Click(tr);
            return moved;
        }

        // The status as a hover note of the row just drawn, when it is about that row.
        private bool StatusNote(int row, float y, float pad, float rw)
        {
            if (_statusOn != row || _status.Length == 0) return false;
            UiText.Note(pad, y, rw, _status);
            return true;
        }

        private void DrawWorld(ViewsLayout.Plan plan)
        {
            bool two = plan.Cols == 2;
            float cw = plan.Col;   // the column's band extent; its rows sit `pad` in from both sides (T-0882)
            RowLook k = MenuRows.PageRow.WithSlider(MenuRows.SliderMockW);
            float pad = k.Pad, rw = cw - pad * 2f;

            float y = 0f;
            if (_settings == null) _settings = Host.Find<SettingsModule>();
            if (_practice == null) _practice = Host.Find<PracticeModule>();

            // --- moving: the freecam, noclip, typed coordinates (mock T-0451) ----------
            y = MenuRows.Band(0f, y, cw, MoveHead, 0f);
            // the freecam key as a cap that follows the bind; a click opens Settings > KEYS at it (T-0776)
            if (_settings != null) _settings.DrawKeyCap(cw - pad - MenuRows.TickSide - 14f, y + k.H * 0.5f, "debug.freecam");
            if (MenuRows.TickRow(0f, ref y, cw, k, FreecamText, _freeCamOn)) ToggleFreeCam();
            // a hover note belongs to the row it is about, right under it: two on one row and only the last shows (I-0343)
            SyncFlyHelp();
            if (!StatusNote(OnFreecam, y, pad, rw)) UiText.Note(pad, y, rw, _flyHelp);
            if (_settings != null) _settings.DrawKeyCap(cw - pad - MenuRows.TickSide - 14f, y + k.H * 0.5f, "debug.noclip");
            if (MenuRows.TickRow(0f, ref y, cw, k, NoclipText, NoclipOn, !NoclipOn && (_practice == null || !_practice.CanGoTo), false)) ToggleNoclip();
            StatusNote(OnNoclip, y, pad, rw);
            if (_practice != null) DrawGoToRow(ref y, cw, k);

            // --- the views ---------------------------------------------------
            y = MenuRows.Band(0f, y, cw, ShowHead, MenuRows.BandGap);
            if (SwatchTick(ref y, cw, k, SolidSwatch, CollidersText, _draw.ShowColliders)) { _draw.ShowColliders = !_draw.ShowColliders; _draw.RefreshSoon(); }
            UiText.Note(pad, y, rw, ShapesNote);
            if (SwatchTick(ref y, cw, k, TriggerSwatch, TriggersText, _draw.ShowTriggers)) { _draw.ShowTriggers = !_draw.ShowTriggers; _draw.RefreshSoon(); }
            if (MenuRows.TickRow(0f, ref y, cw, k, WireText, _wireOn)) SetWireframe(!_wireOn);
            float set;
            bool ticked;
            if (_meshBoxLabel.Length > 0) UiText.Note(pad, y, rw, _meshBoxLabel);
            if (SliderTick(ref y, cw, k, BrightText, _brightLevel, BrightLevel.Min, BrightLevel.Max, null, _brightOn, out set, out ticked))
            {
                _brightLevel = set;
                _brightSaveAt = Time.unscaledTime + SaveDelay;
            }
            if (ticked) ToggleFullbright();
            StatusNote(OnBright, y, pad, rw);
            // the cave's black boxes (Modules/CaveBlockersModule, T-1072): its row is here, with the views
            if (_blockers == null) _blockers = Host.Find<CaveBlockersModule>();
            if (_blockers != null && MenuRows.TickRow(0f, ref y, cw, k, BlackBoxesText, _blockers.HiddenOn)) _blockers.SetHidden(!_blockers.HiddenOn);
            // which practice zones are drawn (T-0782: moved here from the Practice tab), apart from
            // the collider rows and their mesh line, its own note under it
            // The mock has no Zones row: off under "match the mock for now" (ViewsMock.ShowZonesRow, held T-0916)
            if (_practice != null && ViewsMock.ShowZonesRow)
            {
                y += 10f;
                y = _practice.DrawZoneDisplayRow(0f, y, cw, k);
                y += UiText.Note(pad, y + 4f, rw, ZonesNote);
            }

            // --- the filter (T-1066, mock rev 4): its own mode over the flown view, opened here the
            // way a timed spot's zones open the zone editor. The distances, the two lists and the
            // PREVIEW left this page with it (author, 2026-12-22).
            y = MenuRows.Band(0f, y, cw, ShapesHead, MenuRows.BandGap);
            float fy = y;
            if (MenuRows.ActionRow(0f, ref y, cw, k, FilterText, EditWord, true)) OpenFilter();
            // a filter left on hides shapes on foot too: the row says how many
            if (_hiddenAllText.text.Length > 0)
            {
                float ew = MenuRows.ActionWidth(EditWord, k.Value) + 14f, hw = MenuRows.Width(_hiddenAllText, k.Value, false);
                MenuRows.Text(new Rect(cw - pad - ew - hw, fy, hw, k.H), _hiddenAllText, k.Value, TextAnchor.MiddleRight, MenuRows.Grey, false);
            }
            StatusNote(OnFilter, y, pad, rw);
            float end = y;
            _frame.End(end + 4f);
        }

#if DEV
        // --- drawn by the Developer tab (T-0782): the typed filter of Views > WORLD ---------------
        // The kit's typed line: + a name, a path part with /, layer:Name, +name to show only what
        // matches; it lands in Views > WORLD's HIDDEN list.
        public float DrawTypedFilter(float x, float y, float w)
        {
            float ry2 = y;
            // + types a name (a path part with /, layer:Name, +name to show only what matches)
            float fy = ry2, rx = x, cw = w;
            RowLook k = MenuRows.PageRow.WithPad(0f);   // the Developer tab's list: flush, as laid out here
            if (!_adding)
            {
                MenuRows.RowLine(rx, ry2, cw);
                Rect add = new Rect(rx, ry2, cw, k.H);
                MenuRows.Text(add, AddHint, k.Label, TextAnchor.MiddleLeft, MenuRows.Hot(add) ? MenuRows.Hover : MenuRows.Grey, false);
                UiKit.Hint(add, FilterHelp);
                if (MenuRows.Click(add)) { _adding = true; _addTyped = ""; }
                ry2 += k.H;
            }
            else
            {
                if (MenuRows.Pressed && !new Rect(rx, fy, cw, k.H).Contains(WinPx.Mouse))
                {
                    // a click elsewhere keeps the name (the kit's rule); an edit that click began
                    // on another row (a slider's number) is left alone
                    _adding = false;
                    MenuRows.KeepTyping(_addField);
                    AddTypedName(_addTyped);
                    ry2 += k.H;
                }
                else
                {
                    string typed;
                    CaretEdit.Result r = MenuRows.FieldRow(rx, ref ry2, cw, k, _addField, AddHint, true, out typed);
                    _addTyped = typed;
                    if (r == CaretEdit.Result.Cancel) _adding = false;
                    else if (r == CaretEdit.Result.Commit) { _adding = false; AddTypedName(typed); }
                }
                ry2 += UiText.Note(rx, ry2 + 4f, cw, FilterHelp) + 6f;
            }
            return ry2;
        }
#endif

        // A tick row with the colour its view is drawn in, a square before the label.
        private static bool SwatchTick(ref float y, float w, RowLook k, Color c, GUIContent label, bool on)
        {
            const float Sq = MenuRows.SwatchSq, SqGap = MenuRows.SwatchGap;
            float ry = y;
            MenuRows.RowLine(k.Pad, y, Sq + SqGap);
            bool hit = MenuRows.TickRow(Sq + SqGap, ref y, w - Sq - SqGap, k, label, on);   // the row pads itself (T-0882)
            MenuRows.Fill(new Rect(k.Pad, ry + (k.H - Sq) * 0.5f, Sq, Sq), c);
            return hit;
        }

        // --- drawn by the Developer tab's Performance fixes fold (Dev build) ---
        // No Settings page since T-0807 (decisions.md *No Performance page*): a
        // runner's install keeps each fix's default. Draws from x 0, width w.
        public float DrawPerformance(float y, float w)
        {
            y += UiText.Note(0f, y, w, PerformanceNote) + 8f;
            return DrawPerf(y, w);
        }

        private GUIContent[] _perfLabels;
        private GUIContent[] _perfTips;

        // A fix's note as its row's hover tip (made once).
        private GUIContent _perfTip(int i)
        {
            if (_perfTips == null || _perfTips.Length != _perf.Count) _perfTips = new GUIContent[_perf.Count];
            if (_perfTips[i] == null) _perfTips[i] = new GUIContent(_perf.Note(i));
            return _perfTips[i];
        }

#if DEV
        // --- drawn by the Developer tab ------------------------------------------
        // Benchmarks: the game profiler, the frame test, the allocation tracker.
        public float DrawBenchmarks(float y, float w)
        {
            bool prof = UiKit.Toggle(new Rect(12, y, w - 24, 22), _profiler.Active,
                                   " Game profiler (the game's slowest scripts, in the log every 30 s)");
            if (prof != _profiler.Active) ToggleProfiler();
            y += Row;
            y += UiText.Draw(12, y, w - 24, _profiler.Status);
            y += UiText.Draw(12, y, w - 24, _profiler.LastReport) + 8f;

            bool load = UiKit.Toggle(new Rect(12, y, w - 24, 22), FrameTimer.TestLoadMs > 0.0,
                                   " Frame test: add 1 ms of work every frame (for a minute - it lowers the fps)");
            if (load != (FrameTimer.TestLoadMs > 0.0)) ToggleFrameTest();
            y += Row;
            y += UiText.Note(12, y, w - 24, FrameTestNote) + 8f;

            bool alloc = UiKit.Toggle(new Rect(12, y, w - 24, 22), AllocationTracker.Counting,
                                    " Allocation tracker (what the game allocates, by type; by method with the profiler)");
            if (alloc != AllocationTracker.Counting) ToggleAllocations();
            y += Row;
            y += UiText.Draw(12, y, w - 24, AllocationTracker.Status);
            y += UiText.Draw(12, y, w - 24, _allocReport) + 8f;

            bool measure = UiKit.Toggle(new Rect(12, y, w - 24, 22), Host.MeasureModules,
                                      " Measure each module (the Perf line's 'most:', Slow tick lines; a little extra work per frame)");
            if (measure != Host.MeasureModules) Host.MeasureModules = measure;
            y += Row;
            return y;
        }
#endif

#if DEV
        // Experimental: the trajectory preview - off by default, never needed for a run.
        // In the Developer tab, Dev build only until rebuilt (author, 2026-12-04).
        public float DrawExperimental(float y, float w)
        {
            y += UiText.Draw(12, y, w - 24, TrajectoryHeading);
            bool traj = UiKit.Toggle(new Rect(12, y, w - 24, 22), _trajectoryOn, " Trajectory preview (practice)");
            if (traj != _trajectoryOn) ToggleTrajectory();
            y += Row;
            // Its key, rebound here beside the switch (T-0322).
            if (_settings == null) _settings = Host.Find<SettingsModule>();
            if (_settings != null) y = _settings.DrawKeyRow(y, w, "debug.trajectory");
            if (_trajectoryLocked) y += UiText.Draw(30, y, w - 42, TrajectoryLockedText);
            y += UiText.Draw(30, y, w - 42, _trajectoryStatus);
            if (_trajectory.Show)
            {
                y += UiText.Draw(30, y, w - 42, _trajectory.Summary);
                y += UiText.Draw(30, y, w - 42, _trajectory.BoostText);
            }
            UiText.Note(30, y, w - 42, TrajectoryHelp);
            y += 10f;
            return y + 4f;
        }
#endif

        private static readonly GUIContent PerformanceNote = new GUIContent(
            "Less work for the game each frame, and less garbage to collect (fewer hitches); " +
            "each one keeps what the game does. Untick one to get the game's own code back.");
#if DEV
        private static readonly GUIContent FrameTestNote = new GUIContent(
            "Tells whether the processor's main game thread or its drawing thread limits the frame " +
            "rate: the log's Frame lines with and without it. Never kept on between launches.");
#endif

        /// Views ticked off: its keys and title go, so nothing it holds stays on.
        public override void FeatureTurnedOff(ForestOverlay.Data.Feature f)
        {
            if (f != Feature) return;
            if (_freeCamOn) ToggleFreeCam();
            EndNoclip("Views ticked off");
            if (_brightOn) ToggleFullbright();
            if (_wireframe != null) _wireframe.Enabled = false;   // Tick puts it back with the tick (T-1252)
        }

        public override void Shutdown()
        {
            if (_saveAt >= 0f) SaveFilters();
            if (_freeCam != null) _freeCam.End();
            _freeCamOn = false;
            EndNoclip("shut down");
            if (_practice != null) { _practice.OnMoving -= DropNoclip; _practice.OnKeepingPlace -= LandNoclip; }
            if (_brightSaveAt >= 0f) SaveBright();
            if (_wireframe != null) _wireframe.Enabled = false;
            if (_host != null) Object.Destroy(_host);
            PreviewScene.Shutdown();   // the live PREVIEW's camera, texture and sample (T-0763 stage 3)
#if DEV
            if (_profiler != null) _profiler.Uninstall();
            if (_loadTiming != null) _loadTiming.Uninstall();
#endif
        }
    }
}
