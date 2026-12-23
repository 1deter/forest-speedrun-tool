using BepInEx.Configuration;
using BepInEx.Logging;
using ForestOverlay.Game;

namespace ForestOverlay.Core
{
    // Shared services handed to every module. Modules never reach for
    // globals or for each other - anything cross-cutting arrives here,
    // which is what keeps a new module a single self-contained file.
    public sealed class ModuleContext
    {
        public ManualLogSource Log;
        public ConfigFile Config;
        public GameBridge Bridge;
        public InventoryReader Inventory;
        public PlayerStateReader PlayerState;
        public PlayerRef Player;
        public PracticeState Practice;

        /// The run timer, set by the module that times (the Runs module).
        /// Null until then and in tests.
        public IRunTimer Timer;

        /// Run mode: on during an attempt from a new game. Practice entry
        /// points ask Run.Refuse(...) first.
        public RunMode Run;

        /// A run spot's start through the game's own load (T-0469). Null in
        /// tests.
        public IRunStart RunStart;

        /// Reload save on death (the Core DeathReloadModule). Null in tests.
        public IDeathReload DeathReload;

        /// Run mode's restart of the open run on a death (RunModeModule,
        /// T-0617). Null in tests.
        public IRunRestart RunRestart;

        /// Set by the Practice / Dev module that provides each (T-0470,
        /// Core/ModuleServices); null when it is not built in, and in tests.
        public IDeathTools DeathTools;
        public IInventoryTools InventoryTools;
        public IStartStates StartStates;
        public ITestBridge TestBridge;

        /// The practice file's Runs tab when it is loaded: it draws the run
        /// mode and upload sections itself (through RunsTabModule), so the
        /// run file's own Runs tab stays out of the tab strip (T-0482). The
        /// host clears it when that module is disabled after throwing, so the
        /// run file's tab comes back.
        public OverlayModule RunsTabOwner;

        public bool RunsTabInPractice { get { return RunsTabOwner != null; } }

        /// Every setting, declared once by its module (T-0954): the Settings pages and the
        /// first-open boxes draw from it.
        public SettingsRegistry Settings;

        /// Every command of the typed command line, declared once by its module (T-1441).
        public CommandSet Commands;

        public ModuleContext() { Settings = new SettingsRegistry(this); Commands = new CommandSet(this); }

        /// Settings folds owned by other modules, by fold id.
        public SettingsParts SettingsParts = new SettingsParts();

        /// A few seconds of text on screen, for when no panel is open.
        public Notice Notice;

        /// The performance summary samplers (T-0953): the run timer and run mode each take one; ModuleHost feeds them.
        public PerfFeed Perf = new PerfFeed();

        /// The menu's lit row (T-0784): a notice's key or a key cap lights the row it opens on.
        public ForestOverlay.Data.RowLight Lit = new ForestOverlay.Data.RowLight();

        /// Named game events (endgame cutscenes etc.) seen by Harmony
        /// postfixes. Read-only log; consumers keep their own position.
        public GameEvents Events;

        /// The first-input reader (the restart hold, T-0497). Null in tests.
        public WorldEvents WorldEvents;
        /// Whether the plugin asks the internet by itself: at startup, and
        /// to refresh its online lists (T-0326).
        public NetworkSwitches Network;
        /// KEY HINTS (Settings > GENERAL, T-0783): each in-world mode's keys on screen or not.
        public KeyHints KeyHints;
        /// OVERLAY FEATURES (T-0786): the ticks that show or hide a feature's tab, page, keys and HUD piece (practice file only).
        public OverlayFeatures Features;
        /// A replay's SPLITS / INPUTS / ACTIONS (T-0783): set by the replay, read by the timer and the input overlay.
        public ReplayShow Replay = new ReplayShow();
        public string ConfigDirectory;

        /// This session's log copy and the kept previous ones.
        public LogKeeper Logs;

        /// The plugin behaviour, for modules that need to start a
        /// coroutine (the update check is the only one so far).
        public UnityEngine.MonoBehaviour Runner;

        /// Absolute path of the loaded ForestOverlay.dll, used to stage an
        /// update beside it.
        public string PluginPath;
    }
}
