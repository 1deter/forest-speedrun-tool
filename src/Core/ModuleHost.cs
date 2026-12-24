using System;
using System.Collections.Generic;
using BepInEx.Logging;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // Owns the module list and fans the Unity lifecycle out to it.
    //
    // Every module is individually try/caught at every hook. That is a
    // hard lesson already recorded in CLAUDE.md: a single throwing
    // lifecycle method takes the whole plugin down silently while still
    // logging "loaded". Here the blast radius is one module - it gets
    // disabled, the failure is logged once, and everything else keeps
    // running.
    // ------------------------------------------------------------------
    public sealed class ModuleHost : IAllocBreakdown
    {
        private const int BaseWindowId = 60_000;
        private const float HudRefreshInterval = 0.1f;

        private readonly List<OverlayModule> _modules = new List<OverlayModule>();
        private readonly List<OverlayModule> _failed = new List<OverlayModule>();
        private readonly ModuleContext _ctx;
        private readonly HotkeyMap _hotkeys;
        private readonly HudBuilder _hud = new HudBuilder();
        private readonly CursorController _cursor;
        private readonly GameInput _input;
        private readonly PerfMonitor _perf;

        private float _nextHudRefresh;
        private static readonly string TitleFull = HudLines.Title(OverlayPlugin.PluginVersion, false);
        private static readonly string TitleCompact = HudLines.Title(OverlayPlugin.PluginVersion, true);
        private static readonly string TitlePractice = HudLines.Title(OverlayPlugin.PluginVersion, false, true);

        // Stutter watch. A module that takes longer than this in one Tick
        // is logged by name, at most once per interval per module, so a
        // "the game hitches every second" report comes with a culprit.
        private const double SlowTickMs = 5.0;
        private bool _measure;   // Diagnostics.MeasureModules, cached
        private readonly BepInEx.Configuration.ConfigEntry<bool> _measureCfg;

        /// Per-module timing and heap counting (Developer tab toggle).
        public bool MeasureModules
        {
            get { return _measure; }
            set { _measureCfg.Value = value; _measure = value; }
        }
        private const float SlowReportInterval = 10f;
        private readonly Dictionary<OverlayModule, float> _nextSlowReport = new Dictionary<OverlayModule, float>();

        public HotkeyMap Hotkeys { get { return _hotkeys; } }
        public PerfMonitor Perf { get { return _perf; } }
        public HudBuilder Hud { get { return _hud; } }
        public ModuleContext Context { get { return _ctx; } }

        /// Whether game input is being blocked, for the Settings tab.
        public string InputStatus { get { return _input.Status; } }
        /// The HUD values (the column and the placed values; its key).
        public bool HudVisible = true;

        /// The game's world is not on screen (a load, the new-game start's
        /// cover, the title screen; Data/HudGate): Plugin.OnGUI sets it
        /// each pass and draws none of the HUD's ordinary pieces (T-0604).
        public bool WorldHidden;

        // What Shows answers from, set with WorldHidden each OnGUI pass.
        private HudScreen _screen = HudScreen.Play;
        private bool _inAttempt, _editingHud;

        /// Plugin.OnGUI, each pass: the screen under the overlay, an attempt open,
        /// the HUD editor open.
        public void SetHudGate(HudScreen screen, bool inAttempt, bool editingHud, bool inMode)
        {
            _inMode = inMode;
            _screen = screen;
            _inAttempt = inAttempt;
            _editingHud = editingHud;
            WorldHidden = HudGate.WorldHidden(screen, editingHud);
        }

        /// Whether a HUD piece draws now (Data/HudGate.Shows, T-0779): with an
        /// attempt open a loading screen keeps the title, the run code and the
        /// timer; the title screen the code and the timer.
        public bool Shows(HudPiece piece)
        {
            return HudGate.Shows(_screen, _inAttempt, _editingHud, _inMode, piece);
        }

        /// Master switch: hides EVERYTHING this plugin draws, including
        /// windows and overlays. "Hide HUD" meaning "hide one box" was
        /// surprising - if a runner wants the screen clean for a recording
        /// they mean all of it.
        public bool UiVisible = true;

        /// The frame a window's opening showed the hidden UI again.
        public int ShownForWindowFrame { get; private set; }

        /// Practice-only. Uses the game's own FirstPersonCharacter.Locked,
        /// because Time.timeScale is re-asserted by the game every frame
        /// and an external write to it does nothing. Also switches the
        /// game's key map to Menu (Game/GameInput), so clicks in the window
        /// stop reaching the game.
        private bool _playerLockApplied;
        private bool _gameHeldLock;   // the game had the player locked when we took over

        public ModuleHost(ModuleContext ctx)
        {
            _ctx = ctx;
            _measureCfg = ctx.Config.Bind("Diagnostics", "MeasureModules", false,
                "Time and count the heap per module in every hook (the Perf line's 'most:' and the Slow tick lines). Off by default; takes effect at once.");
            _measure = _measureCfg.Value;
            _measureCfg.SettingChanged += delegate { _measure = _measureCfg.Value; };
            _cursor = new CursorController(ctx.Log);
            _input = new GameInput(ctx.Log);
            _perf = new PerfMonitor(ctx.Log);
            _perf.Breakdown = this;
            _hotkeys = new HotkeyMap(ctx.Config);
            _hotkeys.FeaturesShown = FeaturesShown;
            if (ctx.Features != null) ctx.Features.TurnedOff = FeatureTurnedOff;
            _hotkeys.Log = ctx.Log;
            _hud.Settings = new HudSettings(ctx.Config);
            _hud.Settings.Log = ctx.Log;
            _hud.Widgets = new HudWidgets(ctx.Config, _hud.Settings, ctx.ConfigDirectory, ctx.Log);
            _hud.Widgets.ModuleShown = ModuleShown;
            _hud.Widgets.Declare(ctx.Settings);
            ProfileEntry = ctx.Config.Bind("General", "Profile", ModuleProfile.Practice,
                "Which modules load. Practice: every tool (the default). Race: only the run file's modules " +
                "(run mode, the timer, uploads, the game fixes) - no practice or developer tools and none of their patches. " +
                "A restart applies it. The Updates tab switches it in one click.");
            Profile = ProfileEntry.Value;
        }

        /// Which modules this session constructs (T-0471); read once at startup.
        public readonly ModuleProfile Profile;
        /// The config entry behind Profile (the Updates tab's switch writes it, T-0562).
        public BepInEx.Configuration.ConfigEntry<ModuleProfile> ProfileEntry;
        /// Modules the profile left unconstructed.
        public int Skipped { get; private set; }

        /// Registers a module of `kind` built by `make`, or skips it - never
        /// constructed, so none of its patches install - when the profile
        /// leaves its kind out (T-0471). `kind` must be the module's Kind.
        public void Register(ModuleKind kind, Func<OverlayModule> make)
        {
            if (!ModuleProfiles.Constructs(Profile, kind)) { Skipped++; return; }
            OverlayModule module = make();
            if (module.Kind != kind)
                _ctx.Log.LogWarning("Modules: " + module.Id + " registered as " + kind + " but declares " + module.Kind + " - fix BuildModules.");
            Register(module);
        }

        /// Modules the practice file registered (T-0474).
        public int PackModules { get; private set; }

        /// The practice file's modules at `slot` of the run file's order
        /// (Plugin.BuildModules); nothing when `pack` is null. A pack that
        /// throws loses that slot only: the run file's modules still build.
        public void RegisterPack(IModulePack pack, PackSlot slot)
        {
            if (pack == null) return;
            int before = _modules.Count;
            try { pack.Register(this, slot); }
            catch (Exception ex) { _ctx.Log.LogError("Practice pack: its " + slot + " modules threw while registering - " + ex); }
            PackModules += _modules.Count - before;
        }

        public void Register(OverlayModule module)
        {
            module.Host = this;
            module.Index = _modules.Count;
            _modules.Add(module);
            _drawsScreen.Add(Overrides(module, "DrawScreen"));
            _drawsAlways.Add(Overrides(module, "DrawScreenAlways"));
        }

        // Which modules draw on the screen: only those are sampled around
        // their OnGUI hooks (several passes a frame).
        private readonly List<bool> _drawsScreen = new List<bool>();
        private readonly List<bool> _drawsAlways = new List<bool>();

        private static bool Overrides(OverlayModule m, string method)
        {
            try
            {
                System.Reflection.MethodInfo mi = m.GetType().GetMethod(method, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public,
                                                                       null, Type.EmptyTypes, null);
                return mi == null || mi.DeclaringType != typeof(OverlayModule);
            }
            catch (Exception) { return true; }
        }

        public int Count { get { return _modules.Count; } }

        /// Module ids by index, for the stall watch.
        public string[] ModuleNames()
        {
            string[] names = new string[_modules.Count];
            for (int i = 0; i < names.Length; i++) names[i] = _modules[i].Id;
            return names;
        }

        /// Modules contributing tabs, in display order. Cached: the window
        /// asks on every OnGUI pass, and the list only changes when a
        /// module is disabled. Callers must not modify it.
        public List<OverlayModule> Tabs()
        {
            int fv = _ctx.Features != null ? _ctx.Features.Set.Version : 0;
            if (_tabs != null && _tabsBuiltFailed == _failed.Count && _tabsFeatures == fv) return _tabs;

            _tabs = new List<OverlayModule>();
            for (int i = 0; i < _modules.Count; i++)
                if (_modules[i].HasTab && IsLive(_modules[i]) && OverlayFeatures.ShowsEither(_ctx.Features, _modules[i].TabFeature, _modules[i].TabAlsoFeature)) _tabs.Add(_modules[i]);

            _tabs.Sort(CompareTabs);
            _tabsBuiltFailed = _failed.Count;
            _tabsFeatures = fv;
            return _tabs;
        }

        private int _tabsFeatures = -1;

        /// A tick went off: each live module stops what of that feature it has running (T-0786).
        private void FeatureTurnedOff(ForestOverlay.Data.Feature f)
        {
            if (!PracticePack.Loaded) return;
            for (int i = 0; i < _modules.Count; i++)
            {
                OverlayModule m = _modules[i];
                if (!IsLive(m)) continue;
                try { m.FeatureTurnedOff(f); }
                catch (System.Exception e) { _ctx.Log.LogError("Features: " + m.GetType().Name + " failed to stop for " + f + " off: " + e); }
            }
        }

        /// An overlay feature shows (T-0786): always in the run file and for spots; else its tick.
        public bool FeatureShown(ForestOverlay.Data.Feature f)
        {
            return OverlayFeatures.Shows(_ctx.Features, f);
        }

        /// Any of a set of features shows (FeatureSet.Bit, or-ed; 0 = always).
        public bool FeaturesShown(int features)
        {
            return OverlayFeatures.ShowsAny(_ctx.Features, features);
        }

        /// The module with this id is there with its feature on: what Edit HUD and the command line ask before
        /// they offer something it draws. True for an id that is no module's (the overlay's own lines).
        public bool ModuleShown(string id)
        {
            for (int i = 0; i < _modules.Count; i++)
                if (string.Equals(_modules[i].Id, id, StringComparison.Ordinal)) return FeatureShown(_modules[i].Feature);
            return true;
        }

        private List<OverlayModule> _tabs;
        private int _tabsBuiltFailed = -1;

        private static int CompareTabs(OverlayModule a, OverlayModule b)
        {
            if (a.TabOrder != b.TabOrder) return a.TabOrder.CompareTo(b.TabOrder);
            return string.Compare(a.TabTitle, b.TabTitle, StringComparison.OrdinalIgnoreCase);
        }

        /// Locate a sibling module. Used sparingly - modules are meant to
        /// be independent - but a couple of them genuinely collaborate
        /// (practice runs need to know where the anchor is), and an
        /// explicit lookup beats a static.
        public T Find<T>() where T : OverlayModule
        {
            for (int i = 0; i < _modules.Count; i++)
            {
                T typed = _modules[i] as T;
                if (typed != null) return typed;
            }
            return null;
        }

        public IList<OverlayModule> Modules { get { return _modules; } }

        public void InitialiseAll()
        {
            for (int i = 0; i < _modules.Count; i++)
            {
                OverlayModule m = _modules[i];
                try
                {
                    m.Initialise(_ctx);
                    _hotkeys.Registering = m.Feature;
                    m.RegisterHotkeys(_hotkeys);
                    _hotkeys.Registering = _hotkeys.RegisteringAlso = ForestOverlay.Data.Feature.None;
                    _ctx.Log.LogInfo("  module ready: " + m.Id);
                }
                catch (Exception ex)
                {
                    Disable(m, "Initialise", ex);
                }
            }
            // Every module has registered its HUD profile settings and keys by now.
            try { StartFresh(); }
            catch (Exception ex) { _ctx.Log.LogError("Fresh slate: not done - " + ex); }
            try { _hud.Widgets.LoadProfiles(); }
            catch (Exception ex) { _ctx.Log.LogError("HUD profile: not loaded - " + ex); }
        }

        private const string FreshSlateWhy = "HUD, timer and keys back to defaults";

        /// The fresh slate on upgrade (T-0756, Data/FreshSlate): once, an
        /// install from before gets the default HUD profile (LoadProfiles
        /// then puts every setting of it back) and the default keys; a new
        /// install only gets the stamp.
        private void StartFresh()
        {
            BepInEx.Configuration.ConfigEntry<int> stamp = _ctx.Config.Bind("General", "FreshSlate", 0,
                "The look reset this install has had on an upgrade (set by the overlay; leave it).");
            FreshSlate.Step step = FreshSlate.Decide(PracticePack.InstallExisted, stamp.Value);
            if (step == FreshSlate.Step.Nothing) return;
            if (step == FreshSlate.Step.Reset)
            {
                bool written;
                string kept = _hud.Widgets.StartFresh(out written);
                if (!written)
                {
                    _ctx.Log.LogWarning("Fresh slate: the default HUD profile could not be written - nothing reset; tried again next launch.");
                    return;
                }
                int keys = ClearOrphanedKeys();
                bool saveEach = _ctx.Config.SaveOnConfigSet;
                _ctx.Config.SaveOnConfigSet = false;
                try
                {
                    foreach (BepInEx.Configuration.ConfigEntryBase e in ((IDictionary<BepInEx.Configuration.ConfigDefinition, BepInEx.Configuration.ConfigEntryBase>)_ctx.Config).Values)
                    {
                        if (!FreshSlate.ResetsSection(e.Definition.Section) || Equals(e.BoxedValue, e.DefaultValue)) continue;
                        e.BoxedValue = e.DefaultValue;
                        keys++;
                    }
                }
                finally { _ctx.Config.SaveOnConfigSet = saveEach; }
                _ctx.Log.LogInfo("Fresh slate: the HUD, timer and finish screen back to the default look, " + keys + " key setting(s) back to default" +
                                 (kept != null ? "; the old HUD profiles are in " + kept : "") + ".");
                // Under the practice file's version notice, when that waits too (up to three stack).
                _ctx.Notice.Show(NoticeKind.Happened, "NEW LOOK", FreshSlateWhy, 10f);
            }
            stamp.Value = FreshSlate.Current;   // saves the file (the keys with it)
        }

        /// Keys of the reset sections that nothing bound this launch (the
        /// F5 / info keys bound after InitialiseAll, the practice file's
        /// keys under Race or without it): BepInEx keeps them as orphans,
        /// and dropping them makes their next Bind take the default.
        /// BepInEx 5.4 keeps the list non-public: read by reflection, a
        /// logged warning if it is ever gone. Returns how many were dropped.
        private int ClearOrphanedKeys()
        {
            System.Reflection.PropertyInfo p = typeof(BepInEx.Configuration.ConfigFile).GetProperty("OrphanedEntries",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            Dictionary<BepInEx.Configuration.ConfigDefinition, string> orphans =
                p != null ? p.GetValue(_ctx.Config, null) as Dictionary<BepInEx.Configuration.ConfigDefinition, string> : null;
            if (orphans == null)
            {
                _ctx.Log.LogWarning("Fresh slate: BepInEx's unbound config entries not found - keys bound later keep their value.");
                return 0;
            }
            List<BepInEx.Configuration.ConfigDefinition> drop = new List<BepInEx.Configuration.ConfigDefinition>();
            foreach (BepInEx.Configuration.ConfigDefinition d in orphans.Keys)
                if (FreshSlate.ResetsSection(d.Section)) drop.Add(d);
            for (int i = 0; i < drop.Count; i++) orphans.Remove(drop[i]);
            return drop.Count;
        }

        private void Disable(OverlayModule m, string where, Exception ex)
        {
            if (!_failed.Contains(m)) _failed.Add(m);
            _ctx.Settings.OwnerFailed(m);   // its Settings rows go with it (T-0954)
            _ctx.Commands.OwnerFailed(m);   // and its commands (T-1441)
            if (ReferenceEquals(_ctx.RunsTabOwner, m)) _ctx.RunsTabOwner = null;   // the run file's Runs tab takes over
            _ctx.Log.LogError("Module '" + m.Id + "' disabled after throwing in " + where + ": " + ex);
            try { m.Failed(); }
            catch (Exception ex2) { _ctx.Log.LogWarning("Module '" + m.Id + "': letting go after the failure threw: " + ex2.Message); }
        }

        // A garbage collection runs inside whatever allocates when the heap
        // fills: an ~85 ms tick with one in it is the game's heap, not the
        // module's own work (v0.24.241's idle 'runmode' lines). Said so.
        private void ReportSlowTick(OverlayModule m, double ms, bool gcInside)
        {
            float next;
            if (_nextSlowReport.TryGetValue(m, out next) && Time.unscaledTime < next) return;
            _nextSlowReport[m] = Time.unscaledTime + SlowReportInterval;

            _ctx.Log.LogWarning("Slow tick: '" + m.Id + "' took " + ms.ToString("0.0") + " ms" +
                                (gcInside ? " - a garbage collection ran inside it (the whole heap's, charged to whoever allocated last)."
                                          : " (a visible hitch if it repeats)."));
        }

        private static int GcCount()
        {
            try { return GC.CollectionCount(0); }
            catch (Exception) { return 0; }
        }

        private bool IsLive(OverlayModule m)
        {
            return !_failed.Contains(m);
        }

        // ------------------------------------------------------------------
        // Exact allocation per module (and our OnGUI) while the allocation
        // tracker counts: which part of the overlay makes garbage.
        private long[] _moduleBytes = new long[0];
        private long _guiBytes;

        private void CountAlloc(int i, long d)
        {
            if (d <= 0) return;
            if (_moduleBytes.Length != _modules.Count) Array.Resize(ref _moduleBytes, _modules.Count);
            _moduleBytes[i] += d;
        }

        /// Plugin.OnGUI's allocation (tracker counting only).
        public void CountGuiAlloc(long d)
        {
            if (d > 0) _guiBytes += d;
        }

        // ------------------------------------------------------------------
        // Rough heap growth per module, while Diagnostics.MeasureModules is on (or the allocation tracker counts): the Perf line's "most:"
        // names who makes the overlay's garbage without the tracker. The
        // heap counter moves in blocks, so a module is charged when its
        // allocation takes a new one - right on average over 30 s, not
        // per frame. One cheap counter read before and after each hook.
        private long[] _heapBytes = new long[0];

        private static long Heap()
        {
            try { return GC.GetTotalMemory(false); }
            catch (Exception) { return -1; }
        }

        private void CountHeap(int i, long before)
        {
            if (before < 0) return;
            long d = Heap() - before;
            if (d <= 0) return;   // nothing new, or a collection ran inside
            if (_heapBytes.Length != _modules.Count) Array.Resize(ref _heapBytes, _modules.Count);
            _heapBytes[i] += d;
        }

        private readonly List<KeyValuePair<string, long>> _heapTop = new List<KeyValuePair<string, long>>();

        /// "practicerun 3.2, collectibles 1.1 KB/s" - the top `count` since
        /// the last call, then from zero; "" when nothing grew.
        public string TakeTop(double seconds, int count)
        {
            if (seconds <= 0.01) seconds = 0.01;
            _heapTop.Clear();
            for (int i = 0; i < _heapBytes.Length && i < _modules.Count; i++)
            {
                if (_heapBytes[i] > 0) _heapTop.Add(new KeyValuePair<string, long>(_modules[i].Id, _heapBytes[i]));
                _heapBytes[i] = 0;
            }
            if (_heapTop.Count == 0) return "";
            _heapTop.Sort(ByBytesDescending);
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 0; i < _heapTop.Count && i < count; i++)
                sb.Append(i == 0 ? "" : ", ").Append(_heapTop[i].Key).Append(' ').Append((_heapTop[i].Value / 1024.0 / seconds).ToString("0.0"));
            return sb.Append(" KB/s").ToString();
        }

        public void ResetTop()
        {
            for (int i = 0; i < _heapBytes.Length; i++) _heapBytes[i] = 0;
        }

        private static readonly Comparison<KeyValuePair<string, long>> ByBytesDescending =
            delegate(KeyValuePair<string, long> a, KeyValuePair<string, long> b) { return b.Value.CompareTo(a.Value); };

        /// "overlay: OnGUI 1.2 KB/s, practice 0.8 KB/s, ..." over `seconds`,
        /// then from zero. Empty when nothing was counted.
        public string TakeAllocReport(double seconds)
        {
            if (seconds <= 0.01) seconds = 0.01;
            List<KeyValuePair<string, long>> list = new List<KeyValuePair<string, long>>();
            long total = _guiBytes;
            if (_guiBytes > 0) list.Add(new KeyValuePair<string, long>("OnGUI", _guiBytes));
            for (int i = 0; i < _moduleBytes.Length && i < _modules.Count; i++)
            {
                if (_moduleBytes[i] <= 0) continue;
                total += _moduleBytes[i];
                list.Add(new KeyValuePair<string, long>(_modules[i].Id, _moduleBytes[i]));
                _moduleBytes[i] = 0;
            }
            _guiBytes = 0;
            if (list.Count == 0) return "";
            list.Sort(delegate(KeyValuePair<string, long> a, KeyValuePair<string, long> b) { return b.Value.CompareTo(a.Value); });
            System.Text.StringBuilder sb = new System.Text.StringBuilder("overlay ");
            sb.Append((total / 1024.0 / seconds).ToString("0.0")).Append(" KB/s: ");
            for (int i = 0; i < list.Count && i < 8; i++)
                sb.Append(i == 0 ? "" : ", ").Append(list[i].Key).Append(' ').Append((list[i].Value / 1024.0 / seconds).ToString("0.0")).Append(" KB/s");
            return sb.ToString();
        }

        // ------------------------------------------------------------------
        public void Tick()
        {
            long allocStart = _perf.BeginAlloc();
            // A window open holds every key that acts on the game or the run (author, 2026-12-13).
            // keyboardControl counts only with the window open: a stale id with it closed is no box (T-0576);
            // a box outside the window says it is typing itself (HotkeyMap.HoldTyping).
            bool windowOpen = AnyPanelOpen();
            if (windowOpen || PauseOverMode()) _panelFrame = Time.frameCount;
            _hotkeys.Dispatch(windowOpen, windowOpen && (GUIUtility.keyboardControl != 0 || Dropdown.AnyOpen || MenuRows.TypingNow));   // a boxless value typing (T-0773)

            double tickTotal = 0.0;
            bool reports = MeasurePlan.Reports(_measure);
            bool measure = MeasurePlan.PerModule(_measure, ForestOverlay.Game.AllocSeam.Counting);
            long loopStart = 0;
            if (!measure)
            {
                loopStart = System.Diagnostics.Stopwatch.GetTimestamp();
                StallWatch.At(StallWatch.Hook.ModuleTick, -1);   // hook-level only
            }
            for (int i = 0; i < _modules.Count; i++)
            {
                OverlayModule m = _modules[i];
                if (!IsLive(m)) continue;

                if (!measure)
                {
                    try { m.Tick(); }
                    catch (Exception ex) { Disable(m, "Tick", ex); }
                    continue;
                }

                int gc0 = GcCount();
                long start = System.Diagnostics.Stopwatch.GetTimestamp();
                bool exact = ForestOverlay.Game.AllocSeam.Counting;
                long bytes0 = exact ? ForestOverlay.Game.AllocSeam.MainBytes : 0;
                long heap0 = Heap();
                StallWatch.At(StallWatch.Hook.ModuleTick, i);
                try { m.Tick(); }
                catch (Exception ex) { Disable(m, "Tick", ex); }
                CountHeap(i, heap0);
                StallWatch.At(StallWatch.Hook.Update, -1);
                if (exact && ForestOverlay.Game.AllocSeam.Counting) CountAlloc(i, ForestOverlay.Game.AllocSeam.MainBytes - bytes0);

                double ms = (System.Diagnostics.Stopwatch.GetTimestamp() - start) * 1000.0 /
                            System.Diagnostics.Stopwatch.Frequency;
                tickTotal += ms;
                if (reports && ms >= SlowTickMs) ReportSlowTick(m, ms, GcCount() != gc0);
            }

            if (!measure)
            {
                // One timestamp pair around the whole loop (the Perf line's tick total).
                tickTotal = (System.Diagnostics.Stopwatch.GetTimestamp() - loopStart) * 1000.0 /
                            System.Diagnostics.Stopwatch.Frequency;
                StallWatch.At(StallWatch.Hook.Update, -1);
            }
            _perf.Frame(tickTotal, _ctx.Player.Found);
            try { _ctx.Perf.Frame(_ctx); }
            catch (Exception ex) { Lifecycle.Fail("PerfFeed.Frame", ex); }
            _hud.Widgets.FlushProfile();

            // During a run a window lives over the pause menu: closing the
            // menu closes it, so it never holds the player in play.
            if (!RunWindowAllowed()) CloseAllPanels();

            // What the window (or freecam) needs from the game this frame.
            // Only while a player exists. At the title screen one is found
            // too (the menu's FakeCave) but has no controller to lock: a
            // hold there locks the mouse alone, and HandBack below frees it.
            bool panel = AnyPanelOpen();
            if (panel || PauseOverMode()) _panelFrame = Time.frameCount;
            bool panelHold = panel && AnyPanelWantsPlayerLock();
            bool moduleHold = AnyModuleHoldsPlayer();
            bool keepHold = AnyModuleHoldsPlayerKeepInput();
            bool hold = _ctx.Player.Found && (panelHold || moduleHold || keepHold);
            // A hold that only waits for the runner's input must not
            // switch the game's key map off (its reader would see nothing).
            bool blockInput = hold && (panel || panelHold || moduleHold);

            // Player lock FIRST, cursor second. The game's LockView /
            // UnLockView also call Input.LockMouse/UnLockMouse, so if the
            // cursor were asserted first, changing the player lock in the
            // same tick would undo it behind us.
            if (hold) ApplyPlayerLock();
            else ReleasePlayerLock();

            // Cursor is asserted from Update (not LateUpdate) so that
            // VirtualCursor.LateUpdate is guaranteed to observe it - Unity
            // runs all Updates before any LateUpdate, while the order
            // between two LateUpdates is undefined.
            if (panel || (hold && AnyModuleWantsMouse()))
            {
                _cursor.Acquire();
            }
            else
            {
                _cursor.Release();
                // Freecam with the window closed: LockView freed the mouse,
                // but the view is steered with it. Never under the game's
                // pause menu: it frees the mouse for its own buttons, and
                // relocking it every frame left the menu with no cursor
                // (T-0569, the restart hold; bridge 2026-12-09). The menu's
                // close locks it again and the lock above is re-asserted.
                if (hold && !MenuClose.PauseMenuOpen()) _cursor.EnsureLocked();
                // Not held any more (off, a load, a quit, a module that threw): at the title there
                // is no player whose unlock would settle the mouse, so it stayed locked (T-1293).
                _cursor.HandBack(hold, _ctx.Bridge != null && _ctx.Bridge.Fpc != null);
            }

            // Clicks and keys go to the overlay, not the game - otherwise a
            // click on a button swings whatever the player is holding.
            if (blockInput) _input.Hold();
            else _input.Release();
            // The game's own menus read the mouse by themselves (the title screen, the pause
            // menu): shut out while a window is open, and until the click that closed it is over.
            MenuShield.WindowOpen(panel, AnyModuleShieldsMenus());

            RefreshHudIfDue();
            _perf.EndAlloc(allocStart);
        }

        private bool AnyModuleHoldsPlayer()
        {
            for (int i = 0; i < _modules.Count; i++)
                if (IsLive(_modules[i]) && _modules[i].HoldsPlayer) return true;
            return false;
        }

        private bool AnyModuleHoldsPlayerKeepInput()
        {
            for (int i = 0; i < _modules.Count; i++)
                if (IsLive(_modules[i]) && _modules[i].HoldsPlayerKeepInput) return true;
            return false;
        }

        private bool AnyModuleShieldsMenus()
        {
            for (int i = 0; i < _modules.Count; i++)
                if (IsLive(_modules[i]) && _modules[i].ShieldsGameMenus) return true;
            return false;
        }

        private bool AnyModuleWantsMouse()
        {
            for (int i = 0; i < _modules.Count; i++)
                if (IsLive(_modules[i]) && _modules[i].WantsMouse) return true;
            return false;
        }

        private bool AnyPanelWantsPlayerLock()
        {
            for (int i = 0; i < _modules.Count; i++)
            {
                OverlayModule m = _modules[i];
                if (m.PanelOpen && IsLive(m) && m.WantsPlayerLock) return true;
            }
            return false;
        }

        /// Run mode: windows only at the title screen, while loading, or
        /// over the game's pause menu (which stops time and holds the
        /// player itself). Always true outside run mode.
        public bool RunWindowAllowed()
        {
            if (_ctx.Run == null || !_ctx.Run.Active) return true;
            if (!_ctx.Player.Found || PlayerRef.AtTitleScreen) return true;
            return MenuClose.PauseMenuOpen();
        }

        /// Set by the window: its next close also closes the game's pause menu (T-0809).
        public System.Action ToGameOnClose;

        /// Every open panel closed and, opened over the pause menu, that menu too:
        /// an in-world mode takes the screen (the zone editor, T-0809).
        public void CloseAllToGame()
        {
            if (ToGameOnClose != null) ToGameOnClose();
            CloseAllPanels();
        }

        /// Every open panel closed (the zone editor takes the screen, T-0492).
        public void CloseAllPanels()
        {
            for (int i = 0; i < _modules.Count; i++)
                if (_modules[i].PanelOpen) TogglePanel(_modules[i]);
        }

        private bool _inMode;

        /// A mode that hides the HUD's pieces is on (OverlayModule.ModeHidesHud, T-0810).
        public bool AnyModeHidesHud()
        {
            for (int i = 0; i < _modules.Count; i++)
                if (IsLive(_modules[i]) && _modules[i].ModeOn && _modules[i].ModeHidesHud) return true;
            return false;
        }

        /// An in-world mode is on (OverlayModule.ModeOn, T-0783).
        public bool AnyModeOn()
        {
            for (int i = 0; i < _modules.Count; i++)
                if (IsLive(_modules[i]) && _modules[i].ModeOn) return true;
            return false;
        }

        public bool AnyPanelOpen()
        {
            for (int i = 0; i < _modules.Count; i++)
                if (_modules[i].PanelOpen && IsLive(_modules[i])) return true;
            return false;
        }

        public void TogglePanel(OverlayModule m)
        {
            if (!m.PanelOpen && !RunWindowAllowed())
            {
                // During a run the window opens over the pause menu (T-0761 form).
                _ctx.Notice.ShowKey(Data.NoticeKind.NotDone, "WINDOW NOT OPENED", "pause first", "ESC", "Pause");
                return;
            }
            m.PanelOpen = !m.PanelOpen;

            // Opening a window while "hide all UI" is on freed the mouse
            // and drew nothing - the window looked like it vanished (maks,
            // v0.24.68: his open key F4 sits next to hide-all F5).
            if (m.PanelOpen && !UiVisible)
            {
                UiVisible = true;
                ShownForWindowFrame = Time.frameCount;
                _ctx.Log.LogInfo("UI shown again: a window was opened while all UI was hidden.");
            }

            try { m.OnPanelToggled(m.PanelOpen); }
            catch (Exception ex) { Disable(m, "OnPanelToggled", ex); }
        }

        private void RefreshHudIfDue()
        {
            if (Time.unscaledTime < _nextHudRefresh) return;
            _nextHudRefresh = Time.unscaledTime + HudRefreshInterval;

            _hud.Begin();
            // The title, first in the column as in the pre-overhaul box (T-0018).
            _hud.Source = HudLines.PluginModule;
            // A fixed element in both files (T-0782): no tick hides it; with the practice file it is its label (T-0739).
            if (PracticePack.Loaded) _hud.PairAlways(HudLines.TitleLabel, TitlePractice);
            else _hud.PairAlways(HudLines.TitleLabel, _hud.Compact ? TitleCompact : TitleFull);
            bool measure = MeasurePlan.PerModule(_measure, ForestOverlay.Game.AllocSeam.Counting);
            if (!measure) StallWatch.At(StallWatch.Hook.Hud, -1);   // hook-level only
            for (int i = 0; i < _modules.Count; i++)
            {
                OverlayModule m = _modules[i];
                if (!IsLive(m) || !FeatureShown(m.Feature)) continue;
                _hud.Source = m.Id;
                long heap0 = measure ? Heap() : -1;
                if (measure) StallWatch.At(StallWatch.Hook.Hud, i);
                try { m.ContributeHud(_hud); }
                catch (Exception ex) { Disable(m, "ContributeHud", ex); }
                if (measure) CountHeap(i, heap0);
            }
            _hud.Source = null;
            StallWatch.At(StallWatch.Hook.Update, -1);
        }

        // ------------------------------------------------------------------
        public void DrawScreens()
        {
            bool measure = MeasurePlan.PerModule(_measure, ForestOverlay.Game.AllocSeam.Counting);
            if (!measure) StallWatch.At(StallWatch.Hook.DrawScreen, -1);   // hook-level only
            for (int i = 0; i < _modules.Count; i++)
            {
                OverlayModule m = _modules[i];
                if (!IsLive(m) || !_drawsScreen[i] || !FeatureShown(m.Feature) || !Shows(m.ScreenPiece)) continue;
                long heap0 = measure ? Heap() : -1;
                if (measure) StallWatch.At(StallWatch.Hook.DrawScreen, i);
                try { m.DrawScreen(); }
                catch (Exception ex) { Disable(m, "DrawScreen", ex); }
                if (measure) CountHeap(i, heap0);
            }
        }

        // Hold to restart's ring (T-0516). Drawn with the overlay hidden too:
        // the key still needs its hold. A throw logs once and stops the ring
        // only (the keys keep working, the hold with no ring).
        private readonly HoldRing _holdRing = new HoldRing();
        private bool _holdRingFailed;

        public void DrawHoldRing()
        {
            if (_holdRingFailed) return;
            try { _holdRing.Draw(_hotkeys); }
            catch (Exception ex)
            {
                _holdRingFailed = true;
                _ctx.Log.LogError("Keys: the hold ring threw and is off until restart (holds still work): " + ex);
            }
        }

        public void DrawScreensAlways()
        {
            bool measure = MeasurePlan.PerModule(_measure, ForestOverlay.Game.AllocSeam.Counting);
            if (!measure) StallWatch.At(StallWatch.Hook.DrawScreenAlways, -1);   // hook-level only
            for (int i = 0; i < _modules.Count; i++)
            {
                OverlayModule m = _modules[i];
                if (!IsLive(m) || !_drawsAlways[i] || !FeatureShown(m.Feature)) continue;
                long heap0 = measure ? Heap() : -1;
                if (measure) StallWatch.At(StallWatch.Hook.DrawScreenAlways, i);
                try { m.DrawScreenAlways(); }
                catch (Exception ex) { Disable(m, "DrawScreenAlways", ex); }
                if (measure) CountHeap(i, heap0);
            }
        }

        /// Why a ticked HUD value shows nothing now (OverlayModule.HudLineIdle),
        /// or null; `module` and `label` as in HudLines. No allocation.
        public GUIContent HudLineIdle(string module, string label)
        {
            if (string.IsNullOrEmpty(module)) return null;
            for (int i = 0; i < _modules.Count; i++)
            {
                OverlayModule m = _modules[i];
                if (!string.Equals(m.Id, module, StringComparison.Ordinal)) continue;
                if (!IsLive(m)) return null;
                try { return m.HudLineIdle(label); }
                catch (Exception ex) { Disable(m, "HudLineIdle", ex); return null; }
            }
            return null;
        }

        // The open command line has every key and click before anything of ours (I-1172): Plugin.OnGUI asks before it
        // draws, and each window's function too, as IMGUI hands a focused window its events before OnGUI (gotcha 128).
        private OverlayModule _inputOwner;
        private Func<bool> _inputFirst;

        public void InputGoesFirst(OverlayModule owner, Func<bool> takes) { _inputOwner = owner; _inputFirst = takes; }

        /// True: this event is the command line's, whoever asks leaves it alone.
        public bool InputTaken()
        {
            Event e = Event.current;
            if (_inputFirst == null || e == null || e.type == EventType.Repaint || e.type == EventType.Layout || !IsLive(_inputOwner)) return false;
            try { return _inputFirst(); }
            catch (Exception ex) { _inputOwner.PanelOpen = false; Disable(_inputOwner, "its keys", ex); return false; }
        }

        public void DrawPanels()
        {
            // The overlay skin (Core/UiKit) only around the panels: the HUD,
            // the notice and the game's own GUI keep the default one.
            GUISkin previous = UiKit.Begin();
            try
            {
                bool measure = MeasurePlan.PerModule(_measure, ForestOverlay.Game.AllocSeam.Counting);
                for (int i = 0; i < _modules.Count; i++)
                {
                    OverlayModule m = _modules[i];
                    if (!m.HasPanel || !m.PanelOpen || !IsLive(m)) continue;
                    long heap0 = measure ? Heap() : -1;
                    try { m.DrawPanel(BaseWindowId + i); if (measure) CountHeap(i, heap0); }
                    catch (Exception ex)
                    {
                        m.PanelOpen = false;
                        Disable(m, "DrawPanel", ex);
                    }
                }
            }
            finally { UiKit.End(previous); }
        }

        // ------------------------------------------------------------------
        // The last frame a panel, or the game's pause menu over a mode, was open (Update's start and end).
        private int _panelFrame = -10;

        private bool PauseOverMode() { return AnyModeOn() && MenuClose.PauseMenuOpen(); }

        /// Esc for the in-world mode that is on (ESC DONE): never the press that closed the overlay
        /// over it. The window closes in the same frame the key goes down, so a mode that asked only
        /// "is it closed?" ended with it (T-0451, PC check 2026-12-22).
        public bool ModeEscDown()
        {
            return ModeEsc.EndsMode(Input.GetKeyDown(KeyCode.Escape), _panelFrame, Time.frameCount);
        }

        private void ApplyPlayerLock()
        {
            if (_ctx.Bridge == null) return;

            // Re-assert if the game cleared it behind us. Opening and
            // closing the ESC menu calls UnLockView, which silently freed
            // the player while one of our panels was still open. Checking
            // the flag is a cheap field read; SetPlayerLocked is only
            // called when it has actually been lost, so LockView's
            // rigidbody work does not run every frame.
            if (_playerLockApplied && _ctx.Bridge.IsPlayerLocked()) return;

            _ctx.Bridge.ResolvePlayerController(_ctx.Player.Transform);

            // Whose lock is it? Opened over the ESC menu (or the book, the
            // inventory) the game already holds the player with LockView,
            // and it releases him itself when that menu closes. Taking the
            // lock over and releasing it on window close called UnLockView
            // under the pause menu - LockMouse hid the cursor and the menu
            // could not be used (author, v0.22.x). Lost while we held it =
            // the game let go, so from then on the lock is ours.
            _gameHeldLock = !_playerLockApplied && _ctx.Bridge.IsPlayerLocked();

            _ctx.Bridge.SetPlayerLocked(true);

            // Not a practice action (author, 2026-10-02): opening the window
            // to look at splits or settings must not spoil a clean session.
            // During a run the window opens over the pause menu only, where
            // the game already holds the player (RunWindowAllowed).
            _playerLockApplied = true;
        }

        private void ReleasePlayerLock()
        {
            if (!_playerLockApplied || _ctx.Bridge == null) return;
            _playerLockApplied = false;

            // The game's own menu still holds him: leave the lock (and the
            // cursor it freed) to the game. Also when the pause menu opened
            // while the window was up (T-0024, author: F2, Esc, F2 freed the
            // camera under the menu and UnLockView's LockMouse hid the
            // cursor); the menu's close unlocks him itself.
            if (_gameHeldLock || MenuClose.PauseMenuOpen()) { _gameHeldLock = false; return; }

            _ctx.Bridge.SetPlayerLocked(false);

            // Rebase before input resumes, so the view stays where the
            // player is actually looking rather than snapping back to
            // whatever the rotator held when the panel opened.
            _ctx.Bridge.RebaseLookAngles();
        }

        public void Shutdown()
        {
            _input.Release();
            _cursor.Release();
            ReleasePlayerLock();
            _cursor.HandBack(false, true);

            for (int i = 0; i < _modules.Count; i++)
            {
                try { _modules[i].Shutdown(); }
                catch (Exception ex) { _ctx.Log.LogWarning("Shutdown of " + _modules[i].Id + ": " + ex.Message); }
            }
        }
    }
}
