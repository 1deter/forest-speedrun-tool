using ForestOverlay.Core;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The Developer tab: what a runner never needs - the test bridge,
    // benchmarks, experimental features they would not risk a run on, the
    // memory census, the dumps (T-0226; author, 2026-10-08) and the
    // developer-only keys (T-0263; author, 2026-10-09). Last in the
    // tab strip, so the runner's tabs show only runner features.
    //
    // It owns no feature: each fold is drawn by the module that owns it
    // (same config keys as before the move), so nobody's settings change.
    //
    // In the Dev build only (T-0472, ForestOverlay.csproj DevSources), with
    // everything it draws: the trajectory preview and TAS live here until
    // they are rebuilt (author, 2026-12-04), so a release has neither.
    // ------------------------------------------------------------------
    public sealed class DeveloperModule : OverlayModule
    {
        public override ModuleKind Kind { get { return ModuleKind.Dev; } }

        public override string Id { get { return "developer"; } }
        public override string DisplayName { get { return "Developer"; } }
        public override bool HasTab { get { return true; } }
        public override string TabTitle { get { return "Developer"; } }
        public override int TabOrder { get { return 90; } }

        private static readonly GUIContent Intro = new GUIContent(
            "Developer and experimental tools. A run never needs anything here.");
        private static readonly GUIContent TextBridge = new GUIContent("Test bridge");
        private static readonly GUIContent TipBridge = new GUIContent(
            "Runs commands from bridge/in.txt - how the tool is tested. Off by default.");
        private static readonly GUIContent TextFilter = new GUIContent("Views filter");
        private static readonly GUIContent TipFilter = new GUIContent(
            "Views > WORLD's typed filter: hide a name, a path part (Caves/Cave6), layer:Prop, or +name to show only what matches. Each rule shows in its HIDDEN list.");
        private static readonly GUIContent TextBench = new GUIContent("Benchmarks");
        private static readonly GUIContent TipBench = new GUIContent(
            "The game profiler, the frame test and the allocation tracker: numbers in the log for a performance report.");
        private static readonly GUIContent TextExperimental = new GUIContent("Experimental");
        private static readonly GUIContent TipExperimental = new GUIContent(
            "Off by default; each one changes what the game does. The trajectory preview and the gameplay-altering performance switches.");
        private static readonly GUIContent TextPerf = new GUIContent("Performance fixes");
        private static readonly GUIContent TipPerf = new GUIContent(
            "The performance fixes' switches, off Settings since T-0807 (decisions.md *No Performance page*).");
        private static readonly GUIContent TextLoads = new GUIContent("Load fixes");
        private static readonly GUIContent TipLoads = new GUIContent(
            "What each load leaves behind: the leaked threads, stale subscribers and path pool switches (T-0807).");
        private static readonly GUIContent TextTas = new GUIContent("TAS (experimental)");
        private static readonly GUIContent TextRuns = new GUIContent("Practice runs: graph and recordings");
        private static readonly GUIContent TipRuns = new GUIContent(
            "The game-events line, the speed graph of a run and the recordings (free, no spot needed): the old Runs tab's developer pages.");
        private static readonly GUIContent TextCensus = new GUIContent("Memory census");
        private static readonly GUIContent TipCensus = new GUIContent(
            "What the game keeps in memory, in the log - after every load or now.");
        private static readonly GUIContent TextDumps = new GUIContent("Dumps");
        private static readonly GUIContent TipDumps = new GUIContent(
            "Every item id and name the game knows (and the nature guide in a loaded save), written to files for checklists.");

        private static readonly GUIContent TextLive = new GUIContent("Live session");
        private static readonly GUIContent TipLive = new GUIContent(
            "Let deter see this game: a code to give deter, whose tools then drive this game through forest.deter.cloud (T-0490).");
        private static readonly GUIContent TextKeys = new GUIContent("Keys");
        private static readonly GUIContent TipKeys = new GUIContent(
            "The developer tools' keys: dumps, type explorer, TAS and QA (the trajectory preview's is under its switch). " +
            "Click a key to rebind it (Esc cancels, Backspace unbinds); def puts the default back.");

        private BridgeModule _bridge;
        private DeathReloadModule _deaths;
        private SettingsModule _settings;
        private DebugViewModule _views;
        private TasModule _tas;
        private SavestateModule _savestates;
        private CollectiblesModule _collectibles;
        private GameFixesModule _fixes;
        private PracticeRunModule _practiceRuns;
        private LiveLinkModule _live;
        private bool _found;

        private Vector2 _scroll;
        private float _pageH = 600f;

        // Esc with the Views filter's + field open closes the field first (T-0782; it was
        // Views > WORLD's level before the filter moved here)
        public override bool MenuLevelOpen { get { return _views != null && _views.FilterTyping; } }
        public override void LeaveMenuLevel() { if (_views != null) _views.LeaveFilter(); }

        public override void RegisterHotkeys(HotkeyMap map)
        {
            map.Add("tab.developer", KeyCode.None, "Open Developer tab", OpenMyTab);
        }

        public override void DrawTab(Rect area)
        {
            if (!_found)
            {
                _bridge = Host.Find<BridgeModule>();
                _views = Host.Find<DebugViewModule>();
                _tas = Host.Find<TasModule>();
                _savestates = Host.Find<SavestateModule>();
                _collectibles = Host.Find<CollectiblesModule>();
                _settings = Host.Find<SettingsModule>();
                _deaths = Host.Find<DeathReloadModule>();
                _fixes = Host.Find<GameFixesModule>();
                _practiceRuns = Host.Find<PracticeRunModule>();
                _live = Host.Find<LiveLinkModule>();
                _found = true;
            }

            bool scrolls = _pageH > area.height;
            float w = scrolls ? area.width - 20f : area.width;
            _scroll = WinPx.BeginScrollView(area, _scroll, new Rect(0, 0, w, Mathf.Max(_pageH, area.height)));

            float y = 4f;
            y += UiText.DrawDim(0, y, w, Intro) + 6f;
            // The death hooks' state, off the DEATHS page (T-0759).
            if (_deaths != null) y += UiText.DrawDim(0, y, w, _deaths.HooksText) + 6f;

            if (_bridge != null && UiKit.Section(0f, ref y, w, "dev.bridge", TextBridge, null, TipBridge, false))
            {
                bool on = UiKit.Toggle(new Rect(12, y, w - 24, 22), _bridge.Enabled,
                                     " Test bridge: run commands from bridge/in.txt");
                if (on != _bridge.Enabled) _bridge.Enabled = on;
                y += 24f;
                y += UiText.DrawDim(12, y, w - 24, _bridge.StatusText) + 6f;
            }

            // the live session with deter (T-0490): its button, or its code and Stop (T-0885: off the Practice tab)
            if (_live != null && UiKit.Section(0f, ref y, w, "dev.live", TextLive, null, TipLive, false))
                y = _live.DrawRow(12f, y, w - 24f);   // the folds' 12-unit indent

            if (_views != null && UiKit.Section(0f, ref y, w, "dev.bench", TextBench, null, TipBench, false))
                y = _views.DrawBenchmarks(y, w);

            // Views > WORLD's typed filter (T-0782: off the runner's page)
            if (_views != null && UiKit.Section(0f, ref y, w, "dev.viewsfilter", TextFilter, null, TipFilter, false))
                y = _views.DrawTypedFilter(12f, y, w - 24f) + 6f;

            if (_views != null && UiKit.Section(0f, ref y, w, "dev.experimental", TextExperimental, null, TipExperimental, false))
                y = _views.DrawExperimental(y, w);

            // The Performance and Loads pages' switches (T-0807: no such pages for runners)
            SettingsPart perf = Ctx.SettingsParts.Get("settings.perf");
            if (perf != null && UiKit.Section(0f, ref y, w, "dev.perf", TextPerf, null, TipPerf, false))
                y = perf(y, w) + 6f;
            if (_fixes != null && UiKit.Section(0f, ref y, w, "dev.loads", TextLoads, null, TipLoads, false))
                y = _fixes.DrawOptions(0f, y, w, true) + 6f;

            if (_tas != null && UiKit.Section(0f, ref y, w, "dev.tas", TextTas, false))
                y = _tas.DrawSection(y, w) + 4f;

            // The old Runs tab's Dev-only pages: the speed graph and the recordings (T-0762 stage 3)
            if (_practiceRuns != null && UiKit.Section(0f, ref y, w, "dev.runs", TextRuns, null, TipRuns, false))
                y = _practiceRuns.DrawDevSections(y, w, _scroll.y, area.height) + 6f;

            if (_savestates != null && UiKit.Section(0f, ref y, w, "dev.census", TextCensus, null, TipCensus, false))
                y = _savestates.DrawCensus(12f, y, w - 24f) + 6f;

            if (_collectibles != null && UiKit.Section(0f, ref y, w, "dev.dumps", TextDumps, null, TipDumps, false))
                y = _collectibles.DrawDumps(12f, y, w - 24f) + 6f;

            // The developer-only keys, out of Settings' runner list (T-0263;
            // drawn and rebound by Settings).
            if (_settings != null && UiKit.Section(0f, ref y, w, "dev.keys", TextKeys, null, TipKeys, false))
                y = _settings.DrawDeveloperKeys(y, w);

            _pageH = y + 4f;
            WinPx.EndScrollView();
        }
    }
}
