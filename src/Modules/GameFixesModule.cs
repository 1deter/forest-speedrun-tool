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
    // or a restore feature off meant losing a fix. Registered last, so the
    // bridge's module indexes stay.
    // ------------------------------------------------------------------
    public sealed class GameFixesModule : OverlayModule
    {
        public override string Id { get { return "gamefixes"; } }
        public override string DisplayName { get { return "Game fixes"; } }

        private LeakedThreads _threads;
        private ConfigEntry<bool> _threadsFix;
        private StaleSubscribers _subscribers;
        private ConfigEntry<bool> _subscribersFix;
        private PathPoolCleanup _pathPool;
        private ConfigEntry<bool> _pathPoolFix;
        private PerfPatches _perf;
        private string[] _perfNames;   // the HUD's ON NOW names, built once

        /// The performance switches (the Developer tab draws them; the bridge toggles them).
        public PerfPatches Perf { get { return _perf; } }

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);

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
        }

        /// Called by SavestateModule's load watcher the moment a load finishes,
        /// before its census, so the census sees the result (the module stays
        /// registered last; the fix and its switch live here).
        public void PruneAfterLoad()
        {
            if (_subscribers != null) _subscribers.Prune();
        }

        public override void Tick()
        {
            // The experimental performance switches change the game: say
            // which are on (the HUD's ON NOW line).
            _perf.SuspendExperimental(Ctx.Run.Locks("perf"));
            if (_perfNames == null)
            {
                _perfNames = new string[_perf.Count];
                for (int i = 0; i < _perfNames.Length; i++) _perfNames[i] = _perf.FlagName(i);
            }
            for (int i = 0; i < _perf.Count && i < _perfNames.Length; i++)
                if (_perf.IsExperimental(i)) Ctx.Practice.SetOn(_perfNames[i], _perf.IsOn(i) && !_perf.ExperimentalSuspended);

            _perf.Tick(Ctx.Player, Ctx.Events);
        }

        // Drawn by the Settings tab's Loads and savestates fold, after
        // Savestate's own toggle (T-0226).
        public float DrawOptions(float x, float y, float w)
        {
            // The load leak: what each load leaves behind.
            bool fix = UiKit.Toggle(new Rect(x, y, w, 22), _threadsFix.Value,
                                  " Fix: stop the worker threads the game leaves running after a load");
            if (fix != _threadsFix.Value) { _threadsFix.Value = fix; LeakedThreads.Enabled = fix; }
            y += 26f;
            bool subs = UiKit.Toggle(new Rect(x, y, w, 22), _subscribersFix.Value,
                                   " Fix: drop the old world's event subscriptions after a load (the game keeps them)");
            if (subs != _subscribersFix.Value) { _subscribersFix.Value = subs; StaleSubscribers.Enabled = subs; }
            y += 26f;
            bool pool = UiKit.Toggle(new Rect(x, y, w, 22), _pathPoolFix.Value,
                                   " Fix: empty the old pathfinding paths when a world starts (they keep its navmesh)");
            if (pool != _pathPoolFix.Value) { _pathPoolFix.Value = pool; PathPoolCleanup.Enabled = pool; }
            y += 26f;
            return y;
        }

        public override void Shutdown()
        {
            if (_threads != null) _threads.Uninstall();
            if (_pathPool != null) _pathPool.Uninstall();
            if (_perf != null) _perf.Shutdown();
        }
    }
}
