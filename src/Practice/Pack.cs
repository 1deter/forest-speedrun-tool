using ForestOverlay.Core;
using ForestOverlay.Game;
using ForestOverlay.Modules;

namespace ForestOverlay.Practice
{
    // ------------------------------------------------------------------
    // The practice file's entry (T-0474): ForestOverlay.dll loads
    // ForestOverlay.Practice.dll when its version and build match
    // (Core/PracticePack) and asks this class for the modules at each slot
    // of its own order (Plugin.BuildModules), so every hook runs in the
    // order it did when both were one file. Each line names the module's
    // kind, as there. In the Dev build the dev tools that drive the
    // practice tools (QA, the bridge, TAS, the Developer tab, the live
    // link) are registered here too (practice/Sources.props
    // PracticeDevSources).
    // ------------------------------------------------------------------
    public sealed class Pack : IModulePack
    {
#if DEV
        public bool BringsBridge { get { return true; } }    // PracticeBridgeModule below
#else
        public bool BringsBridge { get { return false; } }
#endif

        public void Register(ModuleHost host, PackSlot slot)
        {
            switch (slot)
            {
                case PackSlot.AfterCollectibles:
                    // Before any module: the death patch (Core) calls into these.
                    DeathTools.Install(host.Context.Log, OverlayPlugin.PluginGuid);
                    host.Register(ModuleKind.Practice, () => new InventoryToolsModule()); // Settings > GAME's gameplay mods: logs in the inventory, item caps, fast building (T-0474, T-0781)
                    host.Register(ModuleKind.Practice, () => new DebugViewModule());     // view-only, but holds the player
                    host.Register(ModuleKind.Practice, () => new CaveBlockersModule());  // view-only: the cave black boxes not drawn (T-1072; no row yet)
                    host.Register(ModuleKind.Practice, () => new PracticeModule());     // PRACTICE ONLY
                    host.Register(ModuleKind.Practice, () => new SavestateModule());    // PRACTICE ONLY, experimental (phase 0)
                    break;

                case PackSlot.AfterRunResults:
                    host.Register(ModuleKind.Practice, () => new PracticeRunModule());  // info-only (times what practice sets up)
                    break;

                case PackSlot.AfterDeathReload:
                    host.Register(ModuleKind.Practice, () => new DeathModule());        // Settings > DEATHS's practice half: revive, in place, god mode (T-0554)
                    host.Register(ModuleKind.Practice, () => new GameConsoleModule());  // PRACTICE ONLY: give, spawn, time and the game's own console commands on the command line (T-1443)
#if DEV
                    host.Register(ModuleKind.Dev, () => new QaModule());           // info-only (QA team: test list, marks, report)
                    host.Register(ModuleKind.Dev, () => new PracticeBridgeModule());       // dev tool, off by default (live test bridge)
#endif
                    host.Register(ModuleKind.Practice, () => new CommunityModule());    // community spots / segments (downloads, never the runner's own file)
                    break;

                case PackSlot.AfterRunMode:
#if DEV
                    // TAS and the Developer tab: Dev build only until rebuilt (author, 2026-12-04).
                    host.Register(ModuleKind.Practice, () => new TasModule());          // PRACTICE ONLY, experimental: input record / replay (drawn in the Developer tab)
#endif
                    host.Register(ModuleKind.Practice, () => new MapModule());          // info-only view (its Go is Practice's)
                    host.Register(ModuleKind.Practice, () => new PaintModule());        // practice mode only: paint where the crosshair hits (T-0219)
#if DEV
                    host.Register(ModuleKind.Dev, () => new DeveloperModule());    // the Developer tab: hosts other modules' developer folds
#endif
                    break;

                case PackSlot.AfterGameControls:
                    host.Register(ModuleKind.Practice, () => new ZoneEditorModule());    // timed segments' zones drawn in the world, opened from the Practice tab (T-0492)
#if DEV
                    host.Register(ModuleKind.Dev, () => new LiveLinkModule());      // dev tool: the live connection - deter drives this game over the guarded bridge, via the site (T-0490); drawn in the Practice tab
#endif
                    break;
            }
        }
    }
}
