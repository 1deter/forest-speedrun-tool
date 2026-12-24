using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The game's own leaks and slow spots, fixed whatever else is open
    // (T-0458, the author's refactor: decisions.md "Refactor and race
    // build"). Always on, no tab, not practice-only: they change memory
    // and speed, never what the game does.
    //
    //   * LeakedThreads, StaleSubscribers, PathPoolCleanup - the load leak
    //     (game-notes "The load leak"); the three [Fixes] switches.
    //   * PerfPatches (with GarbagePatches and CameraTrim under it) - the
    //     [Performance] switches, drawn in Settings and the Developer tab.
    //
    // They lived in SavestateModule and DebugViewModule, so turning a view
    // or a restore feature off meant losing a fix.
    // ------------------------------------------------------------------
    public sealed class GameFixesModule : OverlayModule
    {
        public override ModuleKind Kind { get { return ModuleKind.Core; } }

        public override string Id { get { return "gamefixes"; } }
        public override string DisplayName { get { return "Game fixes"; } }

        private LeakedThreads _threads;
        private ConfigEntry<bool> _threadsFix;
        private StaleSubscribers _subscribers;
        private ConfigEntry<bool> _subscribersFix;
        private PathPoolCleanup _pathPool;
        private ConfigEntry<bool> _pathPoolFix;
        private PerfPatches _perf;
        private ConfigEntry<bool> _limitCores;
        private ConfigEntry<bool> _holdCam;
        private string _coresNote = "";
        private string _coresOffNote = "Can raise the frame rate on processors with many cores.";
        // Its own watcher, so the prune runs in a profile without
        // SavestateModule (T-0471: Race); once per load, whoever asks first.
        private readonly LoadWatcher _loads = new LoadWatcher();
        private readonly Data.OncePerLoad _prune = new Data.OncePerLoad();

        /// The performance switches (the Developer tab draws them; the bridge toggles them).
        public PerfPatches Perf { get { return _perf; } }

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            // The entry first: the declared row below takes it (T-1020).
            _holdCam = ctx.Config.Bind("Performance", "KeepCameraOnInInventory", false,
                "Keep the world camera drawing the ground (hidden behind the inventory) while the inventory is open, so " +
                "closing it does not make the game rebuild the grass (a ~130 ms freeze on a close after a short wait). " +
                "Only which camera draws changes; nothing in the game's state.");
            DeclareSettings(ctx.Settings);

            // Two worker threads the game leaves running every load
            // (game-notes "The load leak"). Memory only - no gameplay
            // effect, so not practice-only.
            _threadsFix = ctx.Config.Bind("Fixes", "StopLeakedThreadsOnLoad", true,
                "Stop the two worker threads the game leaves running on every load (the old WorkScheduler's, " +
                "and an extra FocusLostAudio copy's) - each keeps memory from the previous load.");
            LeakedThreads.Enabled = _threadsFix.Value;
            _threads = new LeakedThreads(ctx.Log);
            _threads.Install(OverlayPlugin.PluginGuid);

            // The leak's root: the game's event registries keep every
            // destroyed world's subscribers until the title screen clears them.
            _subscribersFix = ctx.Config.Bind("Fixes", "PruneDeadSubscribersOnLoad", true,
                "After every load, remove the game's event subscriptions left by the previous world's destroyed objects " +
                "(the game only clears them at the title screen) - they keep the old world in memory, ~120 MB a load.");
            StaleSubscribers.Enabled = _subscribersFix.Value;
            _subscribers = new StaleSubscribers(ctx.Log);

            // The A* path pool keeps the old world's navmesh (T-0034).
            _pathPoolFix = ctx.Config.Bind("Fixes", "ClearPathPoolOnLoad", true,
                "When a new world starts, empty the game's pool of old pathfinding paths - it keeps the previous world's " +
                "navigation mesh in memory (~100 MB) for a minute or more after a load.");
            PathPoolCleanup.Enabled = _pathPoolFix.Value;
            _pathPool = new PathPoolCleanup(ctx.Log);
            _pathPool.Install(OverlayPlugin.PluginGuid);

            _perf = new PerfPatches(ctx.Log, ctx.Config, OverlayPlugin.PluginGuid);

            // The runner's own core limit (T-0797; decisions.md *Answers
            // 2026-12-17*): off by default - measured on one high-end CPU only.
            _limitCores = ctx.Config.Bind("Performance", "LimitCores", false,
                "Hold the game to " + Data.CoreMask.Cores + " processor cores, one thread each. Unity starts a worker per " +
                "thread and waking them all costs frame time; on an 8-core processor this gave 30-40% more frames. Only " +
                "Windows' scheduling changes, nothing in the game. Does nothing on a processor with " + Data.CoreMask.Cores +
                " cores or fewer.");
            // T-1020: opt-in, off (moves frame timing: for the speedrun.com moderators to rule on).
            InventoryCamHold.Enabled = _holdCam.Value;
            InventoryCamHold.Install(ctx.Log, OverlayPlugin.PluginGuid);
            ProcessCores.Read();
            if (ProcessCores.Usable > 0 && ProcessCores.Usable <= Data.CoreMask.Cores)
                _coresOffNote = "Nothing to limit: only " + ProcessCores.Usable + " cores.";
            ApplyCores();
        }

        // T-0797: the runner's opt-in core limit (author 2026-12-17), the one performance
        // switch runners see (decisions.md *No Performance page*); declared once (T-0954).
        private void DeclareSettings(SettingsRegistry settings)
        {
            settings.Tick(this, Data.SettingGroups.Performance, 10, "perf.cores", "Use " + Data.CoreMask.Cores + " processor cores", CoresNow, CoresSet)   // logs itself
                    .NoteWhen(CoresNoteNow);   // off: what it is for; on: what it did
            settings.Tick(this, Data.SettingGroups.Performance, 20, "perf.invcam", "No freeze when closing the inventory", _holdCam)
                    .Tip(HoldCamTip);
            // T-2210 (the author, 2026-12-24: "in case people want to practice with the real load"). Not there
            // with the run file alone: official runs always have the game's own.
            settings.Tick(this, Data.SettingGroups.Performance, 30, "perf.gameloads", "Load times as in official runs", GameLoadsNow, GameLoadsSet)   // logs itself
                    .Shown(GameLoadsShown).Tip(GameLoadsTip);
        }

        private static readonly GUIContent GameLoadsTip = new GUIContent(
            "On: the freeze at the vault door and the long wait in save loads are the game's own. Off: the practice tool " +
            "shortens both. Official runs always have the game's own.");

        private static bool GameLoadsShown() { return PracticePack.Loaded; }
        private bool GameLoadsNow() { return _perf != null && _perf.GameLoads; }
        private void GameLoadsSet(bool on) { if (_perf != null) _perf.GameLoads = on; }

        private static readonly GUIContent HoldCamTip = new GUIContent(
            "Closing the inventory can freeze the game for about an eighth of a second. On: the world camera keeps " +
            "drawing the ground, hidden behind the inventory, so the grass is not rebuilt.");

        private bool CoresNow() { return CoresOn; }
        private void CoresSet(bool on) { if (CoresOn != on) ToggleCores(); }
        private string CoresNoteNow() { return CoresNote; }

        /// The core limit's switch (Settings > GENERAL) and its note under it.
        public bool CoresOn { get { return _limitCores != null && _limitCores.Value; } }
        public string CoresNote { get { return CoresOn ? _coresNote : _coresOffNote; } }

        public void ToggleCores()
        {
            if (_limitCores == null) return;
            _limitCores.Value = !_limitCores.Value;
            ApplyCores();
        }

        private void ApplyCores()
        {
            string line = _limitCores.Value ? ProcessCores.Limit() : ProcessCores.Unlimit();
            if (line.Length > 0) Ctx.Log.LogInfo("Performance: " + line);
            if (!_limitCores.Value) _coresNote = "";
            else if (ProcessCores.Limited) _coresNote = Data.CoreMask.Cores + " of " + ProcessCores.Usable + " cores.";
            else _coresNote = ProcessCores.Note;
        }

        /// Once per load, the moment it finishes: from this module's own
        /// watcher, or earlier from SavestateModule's (before its census, so
        /// the census sees the result) - whichever polls first.
        public void PruneAfterLoad()
        {
            if (!_prune.TryTake()) return;
            if (_subscribers != null) _subscribers.Prune();
        }

        public override void Tick()
        {
            bool finished = _loads.Tick();
            _prune.Observe(_loads.InLoad);
            if (finished) PruneAfterLoad();
            if (_holdCam != null) InventoryCamHold.Enabled = _holdCam.Value;
            InventoryCamHold.Tick();
            _perf.Tick(Ctx.Player, Ctx.Events);
        }

        private static readonly GUIContent LoadFixesHead = new GUIContent("AFTER A LOAD");
        private static readonly GUIContent ThreadsText = new GUIContent("Stop the worker threads the game leaves running");
        private static readonly GUIContent SubscribersText = new GUIContent("Drop the old world's event subscriptions");
        private static readonly GUIContent PathsText = new GUIContent("Empty the old pathfinding paths");

        // Drawn by the Settings tab's Loads and savestates fold, after
        // Savestate's own toggle (T-0226).
        public float DrawOptions(float x, float y, float w) { return DrawOptions(x, y, w, false); }

        /// `first`: the page's first heading (no ground above it).
        public float DrawOptions(float x, float y, float w, bool first)
        {
            // The load leak: what each load leaves behind (the kit's band and tick rows, T-0773).
            y = MenuRows.Band(x, y, w, LoadFixesHead, first ? 0f : MenuRows.BandGap);
            if (MenuRows.TickRow(x, ref y, w, MenuRows.PageRow, ThreadsText, _threadsFix.Value))
            {
                bool fix = !_threadsFix.Value;
                _threadsFix.Value = fix; LeakedThreads.Enabled = fix;
            }
            if (MenuRows.TickRow(x, ref y, w, MenuRows.PageRow, SubscribersText, _subscribersFix.Value))
            {
                bool subs = !_subscribersFix.Value;
                _subscribersFix.Value = subs; StaleSubscribers.Enabled = subs;
            }
            if (MenuRows.TickRow(x, ref y, w, MenuRows.PageRow, PathsText, _pathPoolFix.Value))
            {
                bool pool = !_pathPoolFix.Value;
                _pathPoolFix.Value = pool; PathPoolCleanup.Enabled = pool;
            }
            return y;
        }

        public override void Shutdown()
        {
            if (_threads != null) _threads.Uninstall();
            if (_pathPool != null) _pathPool.Uninstall();
            if (_perf != null) _perf.Shutdown();
            string line = ProcessCores.Unlimit();
            if (line.Length > 0) Ctx.Log.LogInfo("Performance: " + line);
        }
    }
}
